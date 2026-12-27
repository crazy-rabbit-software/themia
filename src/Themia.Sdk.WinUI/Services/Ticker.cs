using Microsoft.UI.Dispatching;
using Themia.Core.Diagnostics;
using Themia.Core.Shell;
using Themia.Core.Time;

namespace Themia.App.Services;

/// <summary>
/// One timer for the whole desktop.
/// <para>
/// A widget layer is mostly idle, so what actually costs power is how often the process wakes.
/// Every clock shares this ticker rather than owning a timer: the cadence is the finest any
/// subscriber asked for, it drops to once a minute the moment nothing needs seconds, it stops
/// entirely when nothing is subscribed or the surface is hidden, and each wake is re-aligned to the
/// next real boundary so the displayed time never drifts behind the system clock.
/// </para>
/// </summary>
public sealed class Ticker : IDisposable
{
    private const string Scope = "ticker";

    private readonly DispatcherQueueTimer _timer;
    private readonly List<Subscription> _subscriptions = [];

    private bool _paused;
    private bool _still;
    private bool _disposed;

    /// <summary>[S-20084] When the armed timer is due, in milliseconds since the PC started.</summary>
    private long _due;

    public Ticker(DispatcherQueue dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        _timer = dispatcher.CreateTimer();
        _timer.IsRepeating = false;
        _timer.Tick += OnTick;
    }

    /// <summary>The cadence the timer is currently running at. Exposed for diagnostics.</summary>
    public TimeSpan CurrentCadence { get; private set; } = TimeSpan.FromMinutes(1);

    /// <summary>How many subscriptions are live. Exposed for diagnostics: the switch check ([S-1883]).</summary>
    public int SubscriptionCount => _subscriptions.Count;

    /// <summary>
    /// [S-22452] The ticker of a picture: a subscriber is called once, as it subscribes, and never again, so what a view was
    /// shown at (a sample's moment, a state's) stands however long the picture takes. Unlike <see cref="SetPaused"/>, whose end
    /// calls everyone.
    /// </summary>
    public bool Still
    {
        get => _still;
        set
        {
            if (_still != value)
            {
                _still = value;
                Reschedule();
            }
        }
    }

    /// <summary>Subscribe at a cadence. Dispose the result to unsubscribe; the timer stops when the last one goes.</summary>
    public IDisposable Subscribe(TimeSpan interval, Action onTick)
    {
        ArgumentNullException.ThrowIfNull(onTick);
        ObjectDisposedException.ThrowIf(_disposed, this);

        // [S-23906] Once a minute is no work worth leaving out, and a clock uncovered between two minutes must be right at once.
        var every = TickSchedule.Normalise(interval);
        var subscription = new Subscription(this, every, onTick, _faultSink, every < TimeSpan.FromMinutes(1) ? _sight : null);
        _subscriptions.Add(subscription);
        subscription.Fire();
        Reschedule();
        return subscription;
    }

    /// <summary>
    /// [S-2506] Subscribe outside any fault scope: for a shared service (the system hub) that is
    /// subscribed from inside whichever widget's Attach happens to need it first, and must not report
    /// its own failures to that widget's card. Such a subscriber catches its own failures.
    /// </summary>
    public IDisposable SubscribeUnscoped(TimeSpan interval, Action onTick)
    {
        ArgumentNullException.ThrowIfNull(onTick);
        ObjectDisposedException.ThrowIf(_disposed, this);

        var subscription = new Subscription(this, TickSchedule.Normalise(interval), onTick, null, null);
        _subscriptions.Add(subscription);
        subscription.Fire();
        Reschedule();
        return subscription;
    }

    /// <summary>
    /// [S-891] [S-2506] Where failures of a subscription made now would be reported: the card whose
    /// Attach or ApplyConfig is running, or null. The system hub keeps it per watch, so a widget whose
    /// callback throws gets its own error card.
    /// </summary>
    public Action<Exception>? CurrentFaultSink => _faultSink;

    /// <summary>[S-23906] Whether the card whose Attach or ApplyConfig is running can be seen; the hub keeps it per watch as it does <see cref="CurrentFaultSink"/>.</summary>
    public Sight? CurrentSight => _sight;

    /// <summary>
    /// [S-891] Route tick failures of the subscriptions made while the result is held to
    /// <paramref name="onFault"/>, as well as to the log. A widget card holds one around its view's
    /// Attach and ApplyConfig, which is where views subscribe, so a view that throws on a tick is
    /// replaced by its error card instead of failing silently every second. UI thread only (the
    /// ticker is); scopes nest.
    /// </summary>
    /// <param name="onFault">Told of a tick that threw.</param>
    /// <param name="sight">[S-23906] Whether the card can be seen: its ticks of less than a minute wait while it cannot. Null: it ticks on unseen.</param>
    public IDisposable CatchFaults(Action<Exception> onFault, Sight? sight = null)
    {
        ArgumentNullException.ThrowIfNull(onFault);
        return new FaultScope(this, onFault, sight);
    }

    /// <summary>
    /// [S-24062] What the running fault scope says, to be entered again later: a view told by a feed of the host's that knows no card
    /// (a device's list, a synced answer) draws inside it, so a failure is its card's and what it watches from there is its card's too.
    /// </summary>
    public Guard Hold() => new(this, _faultSink, _sight);

    /// <summary>[S-24062] A card's fault scope held for a view's own callbacks. Dispose it with the view's watches.</summary>
    public sealed class Guard(Ticker owner, Action<Exception>? sink, Sight? sight) : IDisposable
    {
        private bool _disposed;

        /// <summary>Enter it: subscriptions made while the result is held report to the card and wait while nobody sees it.</summary>
        public IDisposable Enter() => new FaultScope(owner, sink, sight);

        /// <summary>Run <paramref name="act"/> inside it now, or once the card is in sight again where nobody sees it; a failure is the card's.</summary>
        public void Run(Action act)
        {
            ArgumentNullException.ThrowIfNull(act);
            if (_disposed || sight?.Misses(this, () => Run(act)) == true)
            {
                return;
            }

            try
            {
                using var scope = Enter();
                act();
            }
            catch (Exception ex)
            {
                Log.Error(Scope, "a view failed to take a feed's reading", ex);
                sink?.Invoke(ex);
            }
        }

        public void Dispose()
        {
            _disposed = true;
            sight?.Forget(this);
        }
    }

    /// <summary>[S-23862] After a pass over the subscribers: the host lays what they changed, where a layout that throws can still be caught.</summary>
    public Action? Passed { get; set; }

    /// <summary>
    /// [S-24691] Called <see cref="TickSchedule.Lead"/> before a tick of every second, for what is read off this thread and shown by that tick; null: no
    /// such wake. One owner, the system hub.
    /// </summary>
    public Action? Leads
    {
        get => _leads;
        set
        {
            if (_leads != value)
            {
                _leads = value;
                Reschedule();
            }
        }
    }

    private Action? _leads;
    private DateTimeOffset _dueAt;
    private bool _isLead;

    private Action<Exception>? _faultSink;
    private Sight? _sight;

    private sealed class FaultScope : IDisposable
    {
        private readonly Ticker _owner;
        private readonly Action<Exception>? _previous;
        private readonly Sight? _previousSight;
        private bool _disposed;

        public FaultScope(Ticker owner, Action<Exception>? sink, Sight? sight)
        {
            _owner = owner;
            _previous = owner._faultSink;
            _previousSight = owner._sight;
            owner._faultSink = sink;
            owner._sight = sight;
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                _owner._faultSink = _previous;
                _owner._sight = _previousSight;
            }
        }
    }

    /// <summary>
    /// Stop waking while the surface cannot be seen (every widget window hidden, or the session
    /// locked). Resuming ticks immediately so nothing shows a stale time for up to a minute.
    /// </summary>
    public void SetPaused(bool paused)
    {
        if (_paused == paused || _disposed)
        {
            return;
        }

        _paused = paused;

        if (paused)
        {
            _timer.Stop();
            return;
        }

        if (!_still)
        {
            foreach (var subscription in _subscriptions.ToArray())
            {
                subscription.Fire();
            }
        }

        Reschedule();
    }

    private void Remove(Subscription subscription)
    {
        _subscriptions.Remove(subscription);
        Reschedule();
    }

    private void Reschedule()
    {
        if (_disposed || _paused)
        {
            return;
        }

        if (_still || _subscriptions.Count == 0)
        {
            _timer.Stop();
            return;
        }

        var finest = TimeSpan.FromMinutes(1);
        foreach (var subscription in _subscriptions)
        {
            if (subscription.Interval < finest)
            {
                finest = subscription.Interval;
            }
        }

        CurrentCadence = finest;
        var now = DateTimeOffset.Now;
        var delay = TickSchedule.DelayToNextBoundary(now, finest);
        _due = Environment.TickCount64 + (long)delay.TotalMilliseconds;
        _dueAt = now + delay;
        (_timer.Interval, _isLead) = TickSchedule.Wake(delay, _leads is not null && finest <= TimeSpan.FromSeconds(1));
        _timer.Start();
    }

    /// <summary>[S-24691] The wake before the tick: what takes a while is begun, and the tick comes when it was due.</summary>
    private void Lead()
    {
        _isLead = false;
        try
        {
            _leads?.Invoke();
        }
        catch (Exception ex)
        {
            // The tick comes all the same: what was to be begun is read by it.
            Log.Error(Scope, "what leads the tick threw", ex);
        }

        _timer.Interval = TickSchedule.AfterLead(_dueAt, DateTimeOffset.Now);
        _timer.Start();
    }

    private void OnTick(DispatcherQueueTimer sender, object args)
    {
        if (_disposed || _paused || _still)
        {
            return;
        }

        if (_isLead)
        {
            Lead();
            return;
        }

        // [S-20084] No reason of Themia's own holds the widgets here: the PC slept, or this thread was busy or starved.
        if (TickSchedule.Late(_due, Environment.TickCount64) is { } late)
        {
            Log.Warn(Scope, $"woke {late.TotalSeconds:0} s late; the widgets stood still that long (the PC slept, or Themia got no time to run)");
        }

        var now = DateTimeOffset.Now;
        foreach (var subscription in _subscriptions.ToArray())
        {
            // A minute subscriber sharing a one-second timer must still only run on the minute.
            if (subscription.ShouldFire(now))
            {
                subscription.Tick();
            }
        }

        Passed?.Invoke();
        Reschedule();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _timer.Tick -= OnTick;
        _timer.Stop();
        _subscriptions.Clear();
    }

    /// <summary>
    /// One subscription a view keeps at a cadence that can change (a clock's seconds, a refresh setting): remade only
    /// when the cadence changed, none at all for <see cref="TimeSpan.Zero"/> or without a ticker. Every view's
    /// "resubscribe when the interval moved" is this. Safe against the immediate first tick calling back into it.
    /// </summary>
    public sealed class Slot : IDisposable
    {
        private IDisposable? _subscription;
        private TimeSpan _interval;
        private bool _armed;

        /// <summary>The cadence asked for last.</summary>
        public TimeSpan Interval => _interval;

        /// <summary>
        /// Call <paramref name="onTick"/> every <paramref name="interval"/> on <paramref name="ticker"/>. True when it subscribed now (a new
        /// subscription ticks at once, so the caller has nothing left to draw); false when it held that cadence already
        /// or ticks not at all.
        /// </summary>
        public bool Set(Ticker? ticker, TimeSpan interval, Action onTick)
        {
            var wanted = ticker is not null && interval > TimeSpan.Zero;
            if (interval == _interval && wanted == _armed)
            {
                return false;
            }

            _subscription?.Dispose();
            _subscription = null;
            _interval = interval;
            _armed = wanted;
            if (wanted)
            {
                _subscription = ticker!.Subscribe(interval, onTick);
            }

            return wanted;
        }

        /// <summary>No more ticks; the next <see cref="Set"/> subscribes afresh.</summary>
        public void Dispose()
        {
            _subscription?.Dispose();
            _subscription = null;
            _interval = TimeSpan.Zero;
            _armed = false;
        }
    }

    private sealed class Subscription(Ticker owner, TimeSpan interval, Action onTick, Action<Exception>? onFault, Sight? sight) : IDisposable
    {
        private long _lastPeriod = -1;
        private bool _disposed;

        public TimeSpan Interval { get; } = interval;

        public bool ShouldFire(DateTimeOffset now)
        {
            var period = TickSchedule.PeriodIndex(now, Interval);
            if (period == _lastPeriod)
            {
                return false;
            }

            _lastPeriod = period;
            return true;
        }

        /// <summary>A tick's own: left out while nobody sees the card ([S-23906]).</summary>
        public void Tick()
        {
            if (!_disposed && sight?.Misses(this, Fire) != true)
            {
                Fire();
            }
        }

        public void Fire()
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                onTick();
            }
            catch (Exception ex)
            {
                // One misbehaving widget must not stop the clock for every other widget.
                Log.Error(Scope, "a tick subscriber threw", ex);
                ReportFault(ex);
            }
        }

        private void ReportFault(Exception error)
        {
            if (onFault is null)
            {
                return;
            }

            try
            {
                onFault(error);
            }
            catch (Exception ex)
            {
                Log.Error(Scope, "reporting a tick failure threw", ex);
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            sight?.Forget(this);
            owner.Remove(this);
        }
    }
}
