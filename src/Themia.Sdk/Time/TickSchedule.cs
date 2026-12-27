namespace Themia.Core.Time;

/// <summary>
/// When a shared clock timer should next wake. Pure, so the drift rules are testable without a
/// dispatcher.
/// </summary>
public static class TickSchedule
{
    /// <summary>
    /// Waking exactly on a boundary rounds down roughly half the time, because timers fire a hair
    /// early and the formatter then renders the *previous* second for a whole tick. Landing just
    /// after the boundary is always correct, so every delay carries this bias.
    /// </summary>
    public static readonly TimeSpan Bias = TimeSpan.FromMilliseconds(15);

    /// <summary>
    /// Time from <paramref name="now"/> until just after the next whole <paramref name="interval"/>.
    /// Re-computed on every tick rather than using a repeating timer, so a late wake does not push
    /// the whole schedule permanently off the second.
    /// </summary>
    public static TimeSpan DelayToNextBoundary(DateTimeOffset now, TimeSpan interval)
    {
        if (interval <= TimeSpan.Zero)
        {
            return Bias;
        }

        var ticksIntoPeriod = now.Ticks % interval.Ticks;
        var remaining = TimeSpan.FromTicks(interval.Ticks - ticksIntoPeriod);

        if (remaining < Bias)
        {
            remaining += interval;
        }

        return remaining + Bias;
    }

    /// <summary>
    /// [S-24691] How long before a tick what is read off the UI thread is begun: such a read takes some 15 ms, and what is there when the
    /// tick draws costs no picture of its own.
    /// </summary>
    public static readonly TimeSpan Lead = TimeSpan.FromMilliseconds(60);

    /// <summary>[S-24691] The next wake of a timer whose tick is due in <paramref name="delay"/>: the lead before it where one is wanted and there is time for it, else the tick.</summary>
    public static (TimeSpan Delay, bool IsLead) Wake(TimeSpan delay, bool leads)
        => leads && delay >= 2 * Lead ? (delay - Lead, true) : (delay, false);

    /// <summary>
    /// [S-24691] From the lead to its own tick, due at <paramref name="due"/>. Never the boundary after <paramref name="now"/>: a lead that woke late would
    /// skip its tick. A clock set meanwhile holds no tick up.
    /// </summary>
    public static TimeSpan AfterLead(DateTimeOffset due, DateTimeOffset now)
    {
        var left = due - now;
        return left < TimeSpan.FromMilliseconds(1) ? TimeSpan.FromMilliseconds(1) : left > Lead + Bias ? Lead : left;
    }

    /// <summary>[S-20084] A wake this much after it was due is on record: every widget stood still meanwhile.</summary>
    public static readonly TimeSpan LateLimit = TimeSpan.FromSeconds(5);

    /// <summary>
    /// [S-20084] How late a wake due at <paramref name="due"/> came, when that is worth saying; null otherwise. Both on
    /// a clock that only runs forward (milliseconds since the PC started), so a clock set by hand is no pause.
    /// </summary>
    public static TimeSpan? Late(long due, long now)
        => TimeSpan.FromMilliseconds(now - due) is var late && late >= LateLimit ? late : null;

    /// <summary>
    /// The period index <paramref name="now"/> falls in. A subscriber fires when its index changes,
    /// which is how a once-a-minute widget shares a one-second timer without firing every second.
    /// </summary>
    public static long PeriodIndex(DateTimeOffset now, TimeSpan interval)
        => interval <= TimeSpan.Zero ? now.Ticks : now.Ticks / interval.Ticks;

    /// <summary>
    /// [S-1825] The cadences the shared timer supports: whole seconds under a minute (at least one),
    /// and once a minute for anything slower. Every request under a minute used to collapse to one
    /// second, so a meter asked to read every 5 s read every second and its chart spanned a fifth
    /// of its span; <see cref="PeriodIndex"/> already fires a 5 s subscriber once per 5 s period.
    /// </summary>
    public static TimeSpan Normalise(TimeSpan interval)
        => interval >= TimeSpan.FromMinutes(1)
            ? TimeSpan.FromMinutes(1)
            : TimeSpan.FromSeconds(Math.Max(1, Math.Round(interval.TotalSeconds)));
}
