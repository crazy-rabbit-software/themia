using Themia.Core.Diagnostics;
using Themia.Core.Shell;
using Themia.Core.SystemData;
using Themia.Sdk;

namespace Themia.App.Services.SystemData;

internal sealed partial class SystemHub
{
    /// <summary>One feed: an open source, its newest snapshot, its watchers and its charted series.</summary>
    internal abstract class Feed(FeedKey key)
    {
        private readonly HashSet<string> _wanted = new(StringComparer.Ordinal);

        public FeedKey Key { get; } = key;

        /// <summary>The period index of the last due read ([S-2503]); none yet at first.</summary>
        public long LastPeriod { get; set; } = long.MinValue;

        /// <summary>[S-24310] How many due reads it has had, counted to the second: until then a source that measures between two reads is read each tick.</summary>
        public int Reads { get; set; }

        public bool Closed { get; protected set; }

        public Dictionary<string, Series> Series { get; } = new(StringComparer.Ordinal);

        /// <summary>
        /// A new series' start: the newest snapshot's reading (null before the first read) and, from a
        /// source with a past ([S-1932]), the history up to it.
        /// </summary>
        protected abstract void Begin(Series series);

        /// <summary>[S-23907] Whether a read of every second is for anybody: a history grows with it, or a widget that can be seen shows it.</summary>
        public abstract bool Wanted { get; }

        /// <summary>Read once; <paramref name="point"/> when the answer adds a point to every series' history.</summary>
        public abstract void Read(bool point);

        /// <summary>[S-24691] Whether it is begun a moment before the tick that shows it.</summary>
        public abstract bool Leads { get; }

        /// <summary>[S-24691] Begin the read the coming tick will ask for.</summary>
        public abstract void ReadAhead();

        /// <summary>[S-24883] Tell everyone holding it what it last read once more: how it is drawn changed, not what it says.</summary>
        public abstract void Again();

        public abstract void Close();

        /// <summary>[S-437] Tell the source whether a watch holds it (<see cref="HubSource.Held"/>).</summary>
        public abstract void Held(bool held);

        /// <summary>
        /// The series for an instance, made on first ask (a watch, or the state wanting it). A new
        /// series gets the newest snapshot's reading at once, without a point; [S-1932] a recording's
        /// series its whole history as well.
        /// </summary>
        public Series SeriesFor(string instance)
        {
            if (Series.TryGetValue(instance, out var series))
            {
                return series;
            }

            series = new Series(instance, SeriesHistory.Capacity(Key.Source));
            Begin(series);
            Series[instance] = series;
            return series;
        }

        /// <summary>[S-2513] The instances the state charts: each kept (its history accruing), any other one dropped once no watch shows it.</summary>
        public void WantSeries(IEnumerable<string> instances)
        {
            _wanted.Clear();
            _wanted.UnionWith(instances);

            foreach (var instance in _wanted)
            {
                SeriesFor(instance);
            }

            foreach (var series in Series.Values.ToArray())
            {
                Release(series);
            }
        }

        /// <summary>[S-24830] Space every history as the feed is read now; <paramref name="before"/>: how far apart its points lie.</summary>
        public void Space(int before)
        {
            foreach (var series in Series.Values)
            {
                series.Space(before, Key.PeriodSeconds);
            }
        }

        /// <summary>Drop a series nothing wants or watches (a drive the meter no longer shows).</summary>
        public void Release(Series series)
        {
            if (series.Watches.Count == 0 && !_wanted.Contains(series.Instance))
            {
                Series.Remove(series.Instance);
            }
        }
    }

    /// <param name="project">[S-2504] What a snapshot is on a chart (<see cref="SeriesProjections"/>); null for a source no meter charts.</param>
    internal sealed class Feed<T>(FeedKey key, HubSource<T> reader, Func<T, string, MeterSample>? project) : Feed(key)
    {
        // The token source is both the cancel handle and the "a read is out" flag ([S-2507]).
        private CancellationTokenSource? _inFlight;
        private bool _pendingPoint;
        private string? _fault;
        private readonly EarlyReading<T> _early = new();

        public bool HasValue { get; private set; }

        public T Value { get; private set; } = default!;

        public List<FeedWatch<T>> Watches { get; } = [];

        public override bool Wanted => Series.Count > 0 || Watches.Exists(static w => w.Seen);

        protected override void Begin(Series series)
        {
            var past = reader.Past;

            foreach (var snapshot in past)
            {
                if (Project(snapshot, series.Instance).Point is { } point)
                {
                    series.Ring.Add(point);
                }
            }

            if (!HasValue)
            {
                return;
            }

            var now = Project(Value, series.Instance);
            series.Latest = now.Reading;

            // [S-1932] A recording's history ends at the reading; a series made after its read has
            // the reading's point too (one made before gets it from that read).
            if (past.Count > 0 && now.Point is { } newest)
            {
                series.Ring.Add(newest);
            }
        }

        private MeterSample Project(T value, string instance)
        {
            try
            {
                return project is null
                    ? throw new NotSupportedException($"{Key} has no charted series")
                    : project(value, instance);
            }
            catch (Exception ex)
            {
                Log.Error(Scope, $"could not project {Key} series '{instance}'", ex);
                return new MeterSample(Failed(), null);
            }
        }

        public override bool Leads => reader is { IsAsync: true, Leads: true };

        public override void ReadAhead()
        {
            if (!Closed && _inFlight is null)
            {
                _early.Begin(early: true);
                _ = ReadAsync();
            }
        }

        public override void Read(bool point)
        {
            if (Closed)
            {
                return;
            }

            if (reader.IsAsync)
            {
                // [S-2507] One read at a time: a tick while one is out is served by its answer.
                // [S-24691] A tick takes the answer it was begun for; a refresh asks for a new one.
                if (_early.Take(Environment.TickCount64, out var early) && point)
                {
                    Deliver(early, point: true);
                    return;
                }

                _pendingPoint |= point;
                _early.Ask();

                if (_inFlight is null)
                {
                    _early.Begin(early: false);
                    _ = ReadAsync();
                }

                return;
            }

            T value;

            try
            {
                value = reader.Read();
                Note(null);
            }
            catch (Exception ex)
            {
                Note(ex);
                return;
            }

            Deliver(value, point);
        }

        private async Task ReadAsync()
        {
            var read = new CancellationTokenSource();
            _inFlight = read;

            try
            {
                var value = await reader.ReadAsync(read.Token).ConfigureAwait(true);

                // An answer for a source that has been closed belongs to nobody.
                if (Closed || !ReferenceEquals(_inFlight, read))
                {
                    return;
                }

                Note(null);
                if (_early.Keep(value, Environment.TickCount64))
                {
                    return;
                }

                var point = _pendingPoint;
                _pendingPoint = false;
                Deliver(value, point);
            }
            catch (OperationCanceledException)
            {
                // ignore: cancelled by Close; nobody is left to show it to
            }
            catch (Exception ex)
            {
                // Fire-and-forget from a tick: an escape here would go unobserved.
                Note(ex);
                _pendingPoint = false;
            }
            finally
            {
                // The task that made the source owns it on every path: Close only cancels.
                if (ReferenceEquals(_inFlight, read))
                {
                    _inFlight = null;
                }

                read.Dispose();
            }
        }

        /// <summary>A failing source is logged when it starts failing and when it recovers, never once per tick.</summary>
        private void Note(Exception? error)
        {
            var fault = error?.Message;

            if (fault == _fault)
            {
                return;
            }

            _fault = fault;

            if (error is null)
            {
                Log.Info(Scope, $"{Key} reads again");
            }
            else
            {
                Log.Error(Scope, $"could not read {Key}", error);
            }
        }

        public override void Again()
        {
            if (!Closed && HasValue)
            {
                Deliver(Value, point: false);
            }
        }

        /// <summary>One snapshot: its series (a point each on a cadence read), then its watchers.</summary>
        private void Deliver(T value, bool point)
        {
            HasValue = true;
            Value = value;

            foreach (var series in Series.Values.ToArray())
            {
                var sample = Project(value, series.Instance);
                var added = point ? sample.Point : null;

                series.Latest = sample.Reading;

                if (added is { } p)
                {
                    series.Ring.Add(p);
                }

                foreach (var watch in series.Watches.ToArray())
                {
                    watch.Notify(new SeriesUpdate(sample.Reading, added));
                }
            }

            foreach (var watch in Watches.ToArray())
            {
                watch.Notify(value);
            }
        }

        public override void Held(bool held)
        {
            if (Closed)
            {
                return;
            }

            try
            {
                reader.Held(held);
            }
            catch (Exception ex)
            {
                Log.Error(Scope, $"{Key} could not take whether a widget shows it", ex);
            }
        }

        public override void Close()
        {
            if (Closed)
            {
                return;
            }

            Closed = true;
            var read = _inFlight;
            _inFlight = null;

            // Cancel only: ReadAsync's finally disposes it, on the continuation this releases.
            read?.Cancel();

            try
            {
                reader.Close();
            }
            catch (Exception ex)
            {
                Log.Error(Scope, $"closing {Key} failed", ex);
            }
        }
    }

    /// <summary>[S-2504] One charted series: its history ring and newest reading, kept here so a view built again reads the same.</summary>
    internal sealed class Series(string instance, int capacity)
    {
        public string Instance { get; } = instance;

        public SampleRing<SeriesPoint> Ring { get; private set; } = new(capacity);

        /// <summary>[S-24830] The same history on points <paramref name="to"/> seconds apart (<see cref="SeriesHistory.Spaced"/>).</summary>
        public void Space(int from, int to)
        {
            if (from == to)
            {
                return;
            }

            var points = SeriesHistory.Spaced(Ring.Newest(Ring.Count), from, to);
            Ring = new(SeriesHistory.Points(to));
            foreach (var point in points)
            {
                Ring.Add(point);
            }
        }

        public MeterReading? Latest { get; set; }

        public List<SeriesWatch> Watches { get; } = [];
    }
}

/// <summary>[S-2506] One widget's hold on a feed's snapshots. Dispose to let go; twice is once.</summary>
internal sealed class FeedWatch<T> : IFeedWatch<T>
{
    private readonly SystemHub _hub;
    private readonly SystemHub.Feed<T> _feed;
    private readonly Action<T> _onSample;
    private readonly Action<Exception>? _faults;
    private readonly Sight? _sight;
    private bool _disposed;

    internal FeedWatch(SystemHub hub, SystemHub.Feed<T> feed, Action<T> onSample, Action<Exception>? faults, Sight? sight)
    {
        _sight = sight;
        _hub = hub;
        _feed = feed;
        _onSample = onSample;
        _faults = faults;
    }

    public FeedKey Key => _feed.Key;

    /// <summary>Whether the feed has been read yet.</summary>
    public bool HasValue => _feed.HasValue;

    /// <summary>The newest snapshot; meaningful only when <see cref="HasValue"/>.</summary>
    public T Value => _feed.Value;

    /// <summary>[S-23906] Whether the widget that shows it can be seen.</summary>
    internal bool Seen => _sight?.Look() != false;

    /// <summary>[S-2510] Read now (a Refresh command).</summary>
    public void Refresh()
    {
        if (!_disposed)
        {
            _hub.Refresh(_feed);
        }
    }

    internal void Notify(T value)
    {
        if (_disposed || _sight?.Misses(this, () => Notify(_feed.Value)) == true)
        {
            return;
        }

        try
        {
            _onSample(value);
        }
        catch (Exception ex)
        {
            SystemHub.ReportFault(ex, _faults, _feed.Key);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _sight?.Forget(this);
        _feed.Watches.Remove(this);
        _hub.Leave(_feed);
    }
}

/// <summary>[S-2504] [S-2506] One widget's hold on a charted series. Dispose to let go; twice is once.</summary>
internal sealed class SeriesWatch : ISeriesWatch
{
    private readonly SystemHub _hub;
    private readonly SystemHub.Feed _feed;
    private readonly SystemHub.Series _series;
    private readonly Action<SeriesUpdate> _onUpdate;
    private readonly Action<Exception>? _faults;
    private readonly Sight? _sight;
    private bool _disposed;

    internal SeriesWatch(SystemHub hub, SystemHub.Feed feed, SystemHub.Series series, Action<SeriesUpdate> onUpdate, Action<Exception>? faults, Sight? sight)
    {
        _sight = sight;
        _hub = hub;
        _feed = feed;
        _series = series;
        _onUpdate = onUpdate;
        _faults = faults;
    }

    public SeriesInterest Interest => new(_feed.Key, _series.Instance);

    /// <summary>The newest reading, or null before the first read has come back.</summary>
    public MeterReading? Latest => _series.Latest;

    /// <summary>How many points the history holds.</summary>
    public int Count => _series.Ring.Count;

    /// <summary>How many points were ever added: the newest point's absolute position ([S-1121]).</summary>
    public long Added => _series.Ring.Added;

    /// <summary>The newest <paramref name="max"/> points, oldest first (a copy).</summary>
    public SeriesPoint[] History(int max) => _series.Ring.Newest(max);

    /// <summary>[S-2510] Read now: a probe unless one is out.</summary>
    public void Refresh()
    {
        if (!_disposed)
        {
            _hub.Refresh(_feed);
        }
    }

    internal void Notify(SeriesUpdate update)
    {
        // [S-23906] What it missed is in the history: the newest reading is all it is told, once.
        if (_disposed || _sight?.Misses(this, () => Notify(new SeriesUpdate(_series.Latest ?? update.Reading, null))) == true)
        {
            return;
        }

        try
        {
            _onUpdate(update);
        }
        catch (Exception ex)
        {
            SystemHub.ReportFault(ex, _faults, _feed.Key);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _sight?.Forget(this);
        _series.Watches.Remove(this);
        _feed.Release(_series);
        _hub.Leave(_feed);
    }
}
