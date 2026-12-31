using Themia.Core.Sync;
using Themia.Core.Time;

namespace Themia.Core.SystemData;

/// <summary>
/// [S-2503] When the hub reads. One app-wide cadence, never one widget's ([S-24830]: the user sets it for all): every system
/// figure on the desktop (the meters, the GPU tile, the details, the process list) moves on the same
/// second, so a CPU meter and a memory meter side by side never disagree about when "now" was. Pure,
/// so the arithmetic is tested without a dispatcher.
/// </summary>
public static class SystemCadence
{
    /// <summary>[S-24830] The hub's one ticker subscription, in seconds: every source is read this often, each second unless the user set it slower.</summary>
    public static int TickSeconds => UpdateCadence.Amount(UpdateCadence.Current, HostCadences.System);

    /// <summary>
    /// [S-2512] A ping is a packet to somebody else's host, so a prober asks every five seconds at most: on the
    /// same boundaries as everything else. Its history spacing is this too.
    /// </summary>
    private const int PingSeconds = 5;

    /// <summary>
    /// [S-2514] The battery pack (the driver's rate, voltage, temperature and capacity) is asked every
    /// fifth tick too: each ask is a round of IOCTLs the firmware answers from its embedded
    /// controller, and what moves between Windows' own power events (each of which re-reads it at
    /// once, [S-2509]) is the rate, which a details tile reads, not charts.
    /// </summary>
    private const int BatteryPackSeconds = 5;

    /// <summary>
    /// [S-24310] The process list (owner, 2026-12-26: "every 5 seconds"): each ask makes Windows write down every process and thread of
    /// the PC, some 8 ms of processor time, the most any one source costs. The widgets naming programs move this seldom, the figures
    /// beside them every second.
    /// </summary>
    private const int ProcessesSeconds = 5;

    /// <summary>
    /// [S-23907] A source without a history (the process list, the addresses, the battery pack) that only widgets nobody can see now
    /// ask for: one in a view no display shows, or under a window that covers it. Read this seldom, its last answer is there when
    /// the widget is seen again, and the first tick after that reads it afresh.
    /// </summary>
    private const int IdleSeconds = 10;

    /// <summary>The hub's wake, as a span.</summary>
    public static TimeSpan Tick => TimeSpan.FromSeconds(TickSeconds);

    /// <summary>[S-2503] [S-2512] [S-2514] How many seconds apart a source is read (and its history points lie).</summary>
    /// <param name="tick">The hub's tick; none: the one in force.</param>
    public static int PeriodSeconds(SystemSource source, int? tick = null) => Math.Max(LeastSeconds(source), tick ?? TickSeconds);

    /// <summary>How often a source is read at most, whatever the user's cadence.</summary>
    public static int LeastSeconds(SystemSource source) => source switch
    {
        SystemSource.Ping => PingSeconds,
        SystemSource.BatteryPack => BatteryPackSeconds,
        SystemSource.Processes => ProcessesSeconds,
        _ => 1,
    };

    /// <summary>
    /// [S-24830] How often the hub wakes with these feeds open: as the user says; each second while a rate waits for the second read it is
    /// measured by, or while a source is read every five and the user's tick is no part of that.
    /// </summary>
    public static int WakeSeconds(IEnumerable<(SystemSource Source, int Reads)> feeds, int? tick = null)
    {
        ArgumentNullException.ThrowIfNull(feeds);
        var every = tick ?? TickSeconds;
        return feeds.Any(f => Begins(f.Source, f.Reads) || PeriodSeconds(f.Source, every) % every != 0) ? 1 : every;
    }

    /// <summary>[S-24830] Whether a source is read on the user's cadence as they see it; the address the internet sees is asked when the network changes.</summary>
    public static bool Follows(SystemSource source) => source is not SystemSource.PublicAddress;

    /// <summary>
    /// [S-24310] Whether a source's first read is only what its second is measured from: a program's share of the processor is what it
    /// used since the read before, so the first knows of none, and the second follows it a second later, not a period. [S-24830] So with every rate:
    /// on a slow cadence a card would else say nothing for a minute.
    /// </summary>
    public static bool Measures(SystemSource source) => source is SystemSource.Processes or SystemSource.Cpu or SystemSource.CpuCores or SystemSource.Processor
        or SystemSource.DiskActivity or SystemSource.Network or SystemSource.Gpu;

    /// <summary>[S-24310] Whether a source read <paramref name="reads"/> times waits for the second read its figures are measured by.</summary>
    public static bool Begins(SystemSource source, int reads) => Measures(source) && reads < 2;

    /// <summary>
    /// Whether a source last read in period <paramref name="lastPeriod"/> is due at
    /// <paramref name="now"/>: its own period index moved on ([S-26]). <paramref name="period"/> is the
    /// index to remember once it has been read. A clock that went backwards (a correction) is due
    /// too, so a source never waits out the jump. <paramref name="idle"/>: nobody sees what it says ([S-23907]); its periods
    /// are others than the usual ones, so it is due at once when that ends. <paramref name="reads"/>: how often it has been read ([S-24310], <see cref="Measures"/>).
    /// </summary>
    public static bool IsDue(long lastPeriod, DateTimeOffset now, SystemSource source, out long period, bool idle = false, int reads = int.MaxValue, int? tick = null)
    {
        var every = tick ?? TickSeconds;
        var seconds = Begins(source, reads) ? 1 : PeriodSeconds(source, every);
        period = TickSchedule.PeriodIndex(now, TimeSpan.FromSeconds(idle ? Math.Max(seconds, IdleSeconds) : seconds));
        return period != lastPeriod;
    }
}
