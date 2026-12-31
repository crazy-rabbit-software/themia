using Microsoft.UI.Dispatching;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Time;
using Themia.Sdk;

namespace Themia.App.Services.SystemData;

/// <summary>
/// [S-2500] The one place system widgets get their figures from: CPU, memory, disk, network, battery,
/// GPU, processes, ping. Owned by the host for the app's lifetime (<see cref="AppServices.System"/>);
/// a view watches in Attach and lets go in Detach, and never reads a counter or sends a probe itself.
/// <para>
/// [S-2501] [S-2503] Each source (plus its target: the ping host) is read once per tick of the hub's
/// one cadence however many widgets show it. [S-2513] What it reads is what every widget in every view
/// needs (<see cref="SetInterests"/>), from app start, so a view switched to already has its history
/// ([S-2504]); a watch holds a feed too (a render, a preview). [S-2505] A feed with neither is dropped
/// with its history, and its source closed.
/// </para>
/// <para>
/// UI thread only: every read, delivery and callback happens on the dispatcher, async reads come
/// back to it, and the system events that ask for a read ([S-2509]) are marshalled onto it.
/// </para>
/// </summary>
internal sealed partial class SystemHub : ISystemFeeds, IDisposable
{
    private const string Scope = "system-hub";

    private readonly Ticker _ticker;
    private readonly DispatcherQueue _dispatcher;
    private readonly FeedTable<Feed> _feeds;
    private readonly List<Feed> _order = [];

    private SystemInterests _interests = SystemInterests.None;
    private IDisposable? _tick;

    /// <summary>What <see cref="_tick"/> was asked for.</summary>
    private TimeSpan _every;

    /// <summary>[S-24830] The cadence the histories are spaced by.</summary>
    private int _seconds = SystemCadence.TickSeconds;
    private bool _ticking;
    private bool _subscribing;
    private bool _joinedDuringTick;
    private bool _disposed;

    private readonly SystemMachine _machine;

    /// <param name="machine">[S-1931] What it reads: this PC unless a render hands it the sample machine.</param>
    public SystemHub(Ticker ticker, DispatcherQueue dispatcher, SystemMachine? machine = null)
    {
        ArgumentNullException.ThrowIfNull(ticker);
        ArgumentNullException.ThrowIfNull(dispatcher);
        _ticker = ticker;
        _dispatcher = dispatcher;
        _machine = machine ?? new ThisPc(ticker);
        _feeds = new FeedTable<Feed>(OpenFeed);
    }

    /// <summary>The reader for a feed's source, with what its snapshots mean on a chart; opened here, when the feed is made.</summary>
    private Feed OpenSource(FeedKey key) => key.Source switch
    {
        SystemSource.Cpu => Make(key, Sources.Cpu, SeriesProjections.Cpu),
        SystemSource.Memory => Make(key, Sources.Memory, SeriesProjections.Memory),
        SystemSource.Performance => Make(key, Sources.Performance),
        SystemSource.Processor => Make(key, Sources.Processor),
        SystemSource.CpuCores => Make(key, Sources.CpuCores, SeriesProjections.Cores),
        SystemSource.Processes => Make(key, Sources.Processes),
        SystemSource.DiskActivity => Make(key, Sources.DiskActivity, SeriesProjections.Disk),
        SystemSource.LocalAddresses => Make(key, Sources.LocalAddresses),
        SystemSource.PublicAddress => Make(key, Sources.PublicAddress),
        SystemSource.Network => Make(key, Sources.Network, SeriesProjections.Network),
        SystemSource.Battery => Make(key, Sources.Battery, SeriesProjections.Battery),
        SystemSource.BatteryPack => Make(key, Sources.BatteryPack),
        SystemSource.Gpu => Make(key, Sources.Gpu, SeriesProjections.Gpu),
        SystemSource.Ping => Make(key, Sources.Ping, SeriesProjections.Ping),
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "not a hub source"),
    };

    /// <param name="project">[S-2504] What a snapshot is on a meter's chart; null for a source no meter charts.</param>
    private Feed<T> Make<T>(FeedKey key, SourceId<T> source, Func<T, string, MeterSample>? project = null)
    {
        var reader = _machine.Open(source, key.Target);

        try
        {
            reader.Open();
        }
        catch (Exception ex)
        {
            // Reads will say what is missing; the feed still exists so its widgets are not left hanging.
            Log.Error(Scope, $"could not open {key}", ex);
        }

        return new Feed<T>(key, reader, project);
    }

    /// <inheritdoc />
    public DateTimeOffset Now => _machine.Now;

    /// <inheritdoc />
    public DateTimeOffset Started => _machine.Started;

    /// <summary>[S-14961] The network adapters of the machine it reads (this PC, or the sample PC in a render), for the Adapter line.</summary>
    public IReadOnlyList<Themia.Core.Widgets.NetworkAdapterEntry> Adapters() => _machine.Adapters();

    /// <summary>Open feeds (each one source read). Exposed for diagnostics (the switch check, [S-2511]).</summary>
    public int FeedCount => _feeds.Count;

    /// <summary>Feeds the state wants ([S-2513]).</summary>
    public int WantedCount => _feeds.Wanted;

    /// <summary>Charted series kept, over every feed.</summary>
    public int SeriesCount => _order.Sum(f => f.Series.Count);

    /// <summary>Whether the hub holds its one ticker subscription ([S-2511]).</summary>
    public bool HoldsTicker => _tick is not null;

    /// <summary>
    /// [S-2513] Read what the widgets of every view need: feeds newly wanted are opened and read at
    /// once, series newly wanted start their history, and what nothing wants or holds any more is
    /// dropped. Called with the whole state's interests at start and on every state change; a change
    /// that wants the same is nothing.
    /// </summary>
    public void SetInterests(SystemInterests interests)
    {
        ArgumentNullException.ThrowIfNull(interests);

        if (_disposed || interests.SameAs(_interests))
        {
            return;
        }

        _interests = interests;

        var dropped = _feeds.Want(interests.Feeds, out var created);

        foreach (var gone in dropped)
        {
            Close(gone);
        }

        foreach (var feed in _order)
        {
            feed.WantSeries(interests.Series.Where(s => s.Key == feed.Key).Select(s => s.Instance));
        }

        if (created.Count > 0)
        {
            ReadNew();
        }

        UpdateTicker();
    }

    /// <summary>
    /// [S-2506] Watch a source's snapshots. Never calls back from inside this call: the current value,
    /// when there is one, is <see cref="FeedWatch{T}.Value"/>; every read after this is
    /// <paramref name="onSample"/>, on the UI thread. Dispose to let go.
    /// </summary>
    public FeedWatch<T> Watch<T>(SourceId<T> source, Action<T> onSample, string? target = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(onSample);
        ObjectDisposedException.ThrowIf(_disposed, this);

        var key = FeedKey.Create(source.Source, target);

        if (Join(key) is not Feed<T> feed)
        {
            // A SourceId declared with the wrong snapshot type: a programming error, caught on first use.
            throw new InvalidOperationException($"{key} does not read {typeof(T).Name}");
        }

        var watch = new FeedWatch<T>(this, feed, onSample, _ticker.CurrentFaultSink, _ticker.CurrentSight);
        feed.Watches.Add(watch);
        return watch;
    }

    /// <summary>
    /// [S-2504] [S-2506] Watch one charted series. The reading and the history so far are on the watch
    /// at once; each read after this is <paramref name="onUpdate"/>, with the point it added.
    /// </summary>
    IFeedWatch<T> ISystemFeeds.Watch<T>(SourceId<T> source, Action<T> onSample, string? target) => Watch(source, onSample, target);

    ISeriesWatch ISystemFeeds.WatchSeries(SeriesInterest series, Action<SeriesUpdate> onUpdate) => WatchSeries(series, onUpdate);

    public SeriesWatch WatchSeries(SeriesInterest series, Action<SeriesUpdate> onUpdate)
    {
        ArgumentNullException.ThrowIfNull(onUpdate);
        ObjectDisposedException.ThrowIf(_disposed, this);

        var feed = Join(series.Key);
        var held = feed.SeriesFor(series.Instance ?? string.Empty);
        var watch = new SeriesWatch(this, feed, held, onUpdate, _ticker.CurrentFaultSink, _ticker.CurrentSight);
        held.Watches.Add(watch);
        return watch;
    }

    private Feed Join(FeedKey key)
    {
        var feed = _feeds.Join(key, out var created);

        // [S-437] The first watch: a widget on screen reads it now (before its first read below).
        if (_feeds.Holders(key) == 1)
        {
            feed.Held(true);
        }

        if (created)
        {
            // A new feed is read now, through the due path, so nothing reads twice. A feed made from
            // inside a delivery (a widget that starts a second watch on a reading) is read at the end
            // of that pass.
            if (_ticking)
            {
                _joinedDuringTick = true;
                UpdateTicker();
            }
            else if (!UpdateTicker())
            {
                OnTick();
            }
        }

        return feed;
    }

    private Feed OpenFeed(FeedKey key)
    {
        var feed = OpenSource(key);
        _order.Add(feed);
        _order.Sort(static (a, b) => a.Key.Source != b.Key.Source
            ? a.Key.Source.CompareTo(b.Key.Source)
            : string.CompareOrdinal(a.Key.Target, b.Key.Target));
        UpdateEventHooks();
        UpdateLead();
        return feed;
    }

    /// <summary>Called by a watch's Dispose. The feed goes when the state does not want it either.</summary>
    internal void Leave(Feed feed)
    {
        if (_disposed)
        {
            return;
        }

        var gone = _feeds.Leave(feed.Key, out var known);

        if (!known)
        {
            Log.Warn(Scope, $"a watch on {feed.Key} let go of a feed it did not hold");
            return;
        }

        if (gone is not null)
        {
            Close(gone);
            UpdateTicker();
        }
        else if (_feeds.Holders(feed.Key) == 0)
        {
            // [S-437] The last watch let go of a feed a hidden view still wants.
            feed.Held(false);
        }
    }

    /// <summary>
    /// [S-2510] Read a feed's source now, out of cadence (Refresh): a reading, and a point in its
    /// history — a probe asked for is a probe made.
    /// </summary>
    internal void Refresh(Feed feed)
    {
        if (!_disposed && _feeds.TryGet(feed.Key, out var live) && ReferenceEquals(live, feed))
        {
            feed.Read(point: true);
        }
    }

    /// <summary>[S-2509] Read every feed of a source now (a system event said its figures changed): a reading, no point.</summary>
    private void RefreshSource(SystemSource source)
    {
        foreach (var feed in _order.ToArray())
        {
            if (feed.Key.Source == source && !feed.Closed)
            {
                feed.Read(point: false);
            }
        }
    }

    /// <summary>[S-2503] Hold the one ticker subscription while any feed is open. True when it subscribed (which ticks at once).</summary>
    private bool UpdateTicker()
    {
        // [S-1931] A recording is one moment: each feed is read once, when it is made.
        if (_feeds.Count == 0 || !_machine.Live)
        {
            _tick?.Dispose();
            _tick = null;
            UpdateLead();
            return false;
        }

        // A subscription ticks at once, and that tick may end what asked for the quick one: looked at again here, never from inside it.
        if (_subscribing)
        {
            return false;
        }

        _subscribing = true;
        var subscribed = false;
        try
        {
            while (!_disposed && (Pace() is var every) && (_tick is null || every != _every))
            {
                _tick?.Dispose();
                _every = every;
                _tick = _ticker.SubscribeUnscoped(every, OnTick);
                subscribed = true;
            }
        }
        finally
        {
            _subscribing = false;
        }

        UpdateLead();
        return subscribed;
    }

    /// <summary>[S-24830] How often the hub wakes for the feeds that are open.</summary>
    private TimeSpan Pace() => TimeSpan.FromSeconds(SystemCadence.WakeSeconds(_order.Select(static f => (f.Key.Source, f.Reads))));

    /// <summary>
    /// [S-24830] The user's cadence as it is now: every history is spaced anew, so its graphs go on, and each source is read next on the new
    /// one's own tick. Nothing where it is the same.
    /// </summary>
    public void ApplyCadence()
    {
        if (_disposed || SystemCadence.TickSeconds == _seconds)
        {
            return;
        }

        var before = _seconds;
        _seconds = SystemCadence.TickSeconds;
        var now = DateTimeOffset.Now;
        foreach (var feed in _order)
        {
            feed.Space(SystemCadence.PeriodSeconds(feed.Key.Source, before));
            SystemCadence.IsDue(feed.LastPeriod, now, feed.Key.Source, out var period, idle: !feed.Wanted, reads: feed.Reads);
            feed.LastPeriod = feed.Reads == 0 ? feed.LastPeriod : period;
        }

        UpdateTicker();

        // [S-24883] What stands is drawn again now, on its new history: the next reading may be a minute away.
        foreach (var feed in _order.ToArray())
        {
            feed.Again();
        }
    }

    /// <summary>The feeds just made, read now (each is due: it has never been read).</summary>
    private void ReadNew()
    {
        if (_ticking)
        {
            _joinedDuringTick = true;
        }
        else
        {
            OnTick();
        }
    }

    /// <summary>[S-23907] A widget came into sight again: what was read seldom meanwhile is read now, not at the next second.</summary>
    public void SeenAgain()
    {
        if (_tick is not null)
        {
            OnTick();
        }
    }

    private void OnTick()
    {
        // A subscription made from inside a tick ticks at once; the outer pass already covers it.
        if (_disposed || _ticking)
        {
            return;
        }

        _ticking = true;

        try
        {
            var now = DateTimeOffset.Now;
            ReadDue(now);

            // Only the feeds made during the pass are due again: their first read.
            for (var pass = 0; _joinedDuringTick && pass < 4; pass++)
            {
                _joinedDuringTick = false;
                ReadDue(now);
            }

            _joinedDuringTick = false;
        }
        catch (Exception ex)
        {
            // The hub is every system widget's clock: one bad pass must not stop the next.
            Log.Error(Scope, "a hub tick failed", ex);
        }
        finally
        {
            _ticking = false;
        }

        // [S-24830] Once every rate has its second read the tick is the user's.
        if (_tick is not null)
        {
            UpdateTicker();
        }
    }

    /// <summary>[S-2501] [S-2503] Read each source whose own period moved on, in source order.</summary>
    private void ReadDue(DateTimeOffset now)
    {
        foreach (var feed in _order.ToArray())
        {
            if (!feed.Closed && SystemCadence.IsDue(feed.LastPeriod, now, feed.Key.Source, out var period, idle: !feed.Wanted, reads: feed.Reads))
            {
                var began = SystemCadence.Begins(feed.Key.Source, feed.Reads);
                feed.Reads = Math.Min(feed.Reads + 1, 2);
                if (began && !SystemCadence.Begins(feed.Key.Source, feed.Reads))
                {
                    // The next is a period's: never an instant after this one, over which a rate would be measured.
                    SystemCadence.IsDue(feed.LastPeriod, now, feed.Key.Source, out period, idle: !feed.Wanted, reads: feed.Reads);
                }

                feed.LastPeriod = period;
                feed.Read(point: true);
            }
        }
    }

    /// <summary>[S-24691] The wake before the tick is asked for only while a source begins there.</summary>
    private void UpdateLead() => _ticker.Leads = _tick is not null && _order.Exists(static f => f.Leads) ? ReadAhead : null;

    /// <summary>[S-24691] Begin what the coming tick will ask of the sources read off this thread.</summary>
    private void ReadAhead()
    {
        var tick = DateTimeOffset.Now + (2 * TickSchedule.Lead);
        foreach (var feed in _order)
        {
            if (feed.Leads && SystemCadence.IsDue(feed.LastPeriod, tick, feed.Key.Source, out _, idle: !feed.Wanted, reads: feed.Reads))
            {
                feed.ReadAhead();
            }
        }
    }

    private void Close(Feed feed)
    {
        _order.Remove(feed);
        feed.Close();
        UpdateEventHooks();
        UpdateLead();
        Log.Debug(Scope, $"closed {feed.Key}: nothing wants or holds it");
    }

    /// <summary>
    /// A subscriber's callback threw. Logged, and handed to the card it belongs to ([S-891]) so the
    /// view is replaced by its error card; every other subscriber still gets the reading.
    /// </summary>
    internal static void ReportFault(Exception error, Action<Exception>? sink, FeedKey key)
    {
        Log.Error(Scope, $"a subscriber of {key} threw", error);

        if (sink is null)
        {
            return;
        }

        try
        {
            sink(error);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "reporting a subscriber failure threw", ex);
        }
    }

    /// <summary>A reading that says the source failed, for a series whose projection threw.</summary>
    private static MeterReading Failed() => MeterReading.Unavailable(Str.WidgetsB_Meters_Error.Text());

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _tick?.Dispose();
        _tick = null;

        foreach (var feed in _feeds.Clear())
        {
            feed.Close();
        }

        _order.Clear();
        UpdateEventHooks();
        UpdateLead();
    }
}
