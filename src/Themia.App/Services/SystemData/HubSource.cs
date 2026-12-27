using Themia.Core.SystemData;
using Themia.Core.Widgets;

namespace Themia.App.Services.SystemData;

/// <summary>
/// [S-2501] One meter reading and the point it adds to its chart: null when the reading is not a
/// sample (unavailable, the counters' first collection), so a gap is never drawn as a zero.
/// </summary>
internal readonly record struct MeterSample(MeterReading Reading, SeriesPoint? Point)
{
    /// <summary>
    /// [S-1167] [S-1172] A reading with a fraction is a sample even when it is not available (an
    /// unanswered probe plots on the baseline). A window-scaled chart plots the value, a share chart
    /// the fraction.
    /// </summary>
    public static MeterSample Of(MeterReading reading, ChartScale scale)
        => reading.Fraction is { } fraction
            ? new(reading, new SeriesPoint(
                scale.FollowsWindow ? reading.Value ?? fraction : fraction,
                reading.Second is { } second && double.IsFinite(second) ? second : double.NaN,
                Missed: !reading.Available))
            : new(reading, null);
}

/// <summary>
/// [S-2500] [S-1931] The machine the hub reads: where each source's readings come from. This PC
/// (<see cref="ThisPc"/>) is read on the hub's cadence and on Windows' events; a recording (the
/// sample machine) is one moment, read once per feed and again only on a Refresh.
/// </summary>
internal abstract class SystemMachine
{
    /// <summary>Whether its readings move: the hub then ticks and listens to Windows' events.</summary>
    public abstract bool Live { get; }

    /// <summary>[S-22452] The moment its newest readings are of.</summary>
    public abstract DateTimeOffset Now { get; }

    /// <summary>[S-22452] Since when its session totals count (<see cref="ISystemFeeds.Started"/>).</summary>
    public abstract DateTimeOffset Started { get; }

    /// <summary>A reader of <paramref name="source"/> (<paramref name="target"/>: a ping host, else empty); the hub opens it.</summary>
    public abstract HubSource<T> Open<T>(SourceId<T> source, string target);

    /// <summary>[S-14961] Its network adapters as the Adapter line lists them (<see cref="NetworkAdapterRules.Ordered"/>).</summary>
    public abstract IReadOnlyList<NetworkAdapterEntry> Adapters();
}

/// <summary>
/// [S-2501] One place system figures come from, read by the hub alone: at most once per due tick,
/// however many widgets show it. What it holds between reads (a PDH query, a GPU session, a pinned
/// buffer) is taken in <see cref="Open"/> and given back in <see cref="Close"/>, which the hub calls
/// when the first feed starts reading it and when the last one is dropped ([S-2505]).
/// </summary>
internal abstract class HubSource
{
    /// <summary>Take what reads need. Called once, before the first read.</summary>
    public virtual void Open()
    {
    }

    /// <summary>
    /// [S-437] Whether any watch holds the feed now: a widget on a view a display shows ([S-1880]) or a
    /// render, as against one only in a hidden view, which the state's want keeps read ([S-2513]).
    /// Called when the first watch joins and when the last one lets go of a feed that lives on; for a
    /// source that holds something only a figure on screen needs (the NVIDIA library). Close lets go of
    /// both.
    /// </summary>
    public virtual void Held(bool held)
    {
    }

    /// <summary>Give it back; nothing reads after this. Called once.</summary>
    public virtual void Close()
    {
    }
}

/// <summary>A source of <typeparamref name="T"/> snapshots.</summary>
internal abstract class HubSource<T> : HubSource
{
    /// <summary>
    /// Whether a read is a round trip ([S-2507]): run with <see cref="ReadAsync"/>, one at a time,
    /// rather than on the tick with <see cref="Read"/>.
    /// </summary>
    public virtual bool IsAsync => false;

    /// <summary>[S-24691] Whether its answer is there within the same moment as a rule, so it is begun a moment before the tick that shows it.</summary>
    public virtual bool Leads => false;

    /// <summary>One read on the UI thread's tick. A throw is logged by the hub and delivers nothing.</summary>
    public virtual T Read() => throw new NotSupportedException($"{GetType().Name} reads asynchronously");

    /// <summary>One read that takes a while (a probe, a pool sample); the continuation comes back to the UI thread.</summary>
    public virtual Task<T> ReadAsync(CancellationToken token) => Task.FromResult(Read());

    /// <summary>
    /// [S-1932] What the source read before its first read here, oldest first: a recording's history
    /// (the sample machine's, [S-1931]), so a chart is full from its first frame. This PC has none: its
    /// history accrues read by read ([S-2504]).
    /// </summary>
    public virtual IReadOnlyList<T> Past => [];
}
