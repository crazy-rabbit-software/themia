namespace Themia.Sdk.Kit;

/// <summary>
/// [S-6334] Where a live history stands in its window: the absolute index of its newest drawn slot (it grows by one each
/// time the window moves a slot on) and how far apart two slots are drawn (DIPs). A chart that states it may glide
/// (<see cref="ChartGlide"/>); one that does not is drawn settled.
/// </summary>
public readonly record struct ChartLive(long Slot, double Step);

/// <summary>[S-6334] What one draw of a live history does with its glide.</summary>
public enum GlideAct
{
    /// <summary>Drawn where it stands, nothing gliding.</summary>
    Settle,

    /// <summary>A glide starts with this draw.</summary>
    Start,

    /// <summary>The same slot again while its glide runs: drawn as the glide's draw was, the glide going on.</summary>
    Keep,
}

/// <summary>One draw's glide: over how many slots left of the window it passes (0 settled), from how far to the right (DIPs) and how long.</summary>
public readonly record struct GlideStep(GlideAct Act, int Moved = 0, double From = 0, TimeSpan Over = default);

/// <summary>
/// [S-6334] [S-24108] A chart's glide from draw to draw (<see cref="ChartGlide"/>'s rules over time). A live history that moved one or two slots on
/// at a steady pace glides on from wherever it stands at that moment, at the history's usual pace, never at the last interval's: a reading that
/// comes early or late changes nothing one sees. It stays <see cref="ChartGlide.Reserve"/> of a slot behind, which is what it glides on over while a
/// reading is late. The same slot drawn again keeps the glide that runs; anything else (another history, another width, an unsteady pace, the first
/// move) is drawn settled. The one clock of every graph, a line's and the bars'. Pure: the time is handed in.
/// </summary>
public sealed class GlideClock
{
    /// <summary>A glide under way: at <paramref name="Since"/> it stood <paramref name="Slots"/> to the right, and is home after <paramref name="Over"/> ms.</summary>
    private readonly record struct Run(double Width, long Since, double Slots, double Over)
    {
        public double Left(long now) => Over > 0 ? Math.Max(0, Slots * (1 - ((now - Since) / Over))) : 0;

        /// <summary>The slots left of the window it passes over.</summary>
        public int Passes => (int)Math.Ceiling(Slots - 0.0001);
    }

    private ChartLive? _live;
    private long _movedAt;
    private double _pace;
    private int _paced;
    private Run? _running;

    /// <summary>Whether the last draw left a glide under way.</summary>
    public bool Gliding => _running is not null;

    /// <summary>The chart is drawn <paramref name="width"/> wide at <paramref name="now"/> (ms); <paramref name="live"/> null where it may not glide (the switch off, no live history).</summary>
    public GlideStep Step(ChartLive? live, double width, long now)
    {
        var was = _live;
        _live = live;
        var moved = ChartGlide.Moved(was, live);
        if (live is { } at && moved > 0)
        {
            var over = _movedAt > 0 ? ChartGlide.Over(now - _movedAt) : null;
            _movedAt = now;
            if (over is not { } time)
            {
                // The first move of a history, or an unsteady one: there is no pace to glide at yet.
                (_running, _pace) = (null, 0);
                return default;
            }

            (_pace, _paced) = ChartGlide.Pace(_pace, _paced, time.TotalMilliseconds / moved);
            var left = _running is { } runs && Math.Abs(runs.Width - width) < 0.5 ? runs.Left(now) : 0;
            var slots = left + moved;
            if (slots > ChartGlide.MostBehind)
            {
                slots = moved;
            }

            var run = new Run(width, now, slots, slots * _pace / ChartGlide.Haste(slots - moved));
            _running = run;
            return new GlideStep(GlideAct.Start, run.Passes, slots * at.Step, TimeSpan.FromMilliseconds(run.Over));
        }

        if (live is { } same && was?.Slot == same.Slot)
        {
            if (_running is { } running && Math.Abs(running.Width - width) < 0.5 && running.Left(now) > 0)
            {
                return new GlideStep(GlideAct.Keep, running.Passes);
            }
        }
        else
        {
            // Another history, one that jumped, or none: its pace starts again.
            (_movedAt, _pace) = (0, 0);
        }

        _running = null;
        return default;
    }
}

/// <summary>
/// [S-6334] Smooth graphs (WR-72, owner 2026-12-11: "for the whole application there should be a smooth mode that can be
/// enabled that smoothens out the graph movements over time. so that they dont jitter every second."): the rules of a
/// live history's glide, pure. With the mode on a line that moved a slot on is drawn where it stood and glides to where it
/// stands now at the history's usual pace, on from wherever the last glide had come to: the window scrolls evenly instead
/// of stepping, and does not stand still before a late reading ([S-24108]). The slots that left the window are drawn before its first (<see cref="Lead"/>) so the line reaches the
/// plot's edge all the way. Nothing here runs between two readings: the chart is still drawn once a reading, and what moves
/// it in between is the compositor (<c>Chart</c>).
/// </summary>
public static class ChartGlide
{
    /// <summary>The most slots one draw glides over: a larger step is another history (a span, a device), drawn settled.</summary>
    public const int MostSlots = 2;

    /// <summary>The shortest time between two slots a glide runs over (ms): a faster window is drawn settled.</summary>
    public const long ShortestMs = 200;

    /// <summary>The longest time between two slots a glide runs over (ms): a slower window (a pause, a sleep) is drawn settled.</summary>
    public const long LongestMs = 15_000;

    /// <summary>[S-24108] How far behind its newest reading a glide stays, in slots: a reading this late still finds it gliding.</summary>
    public const double Reserve = 0.5;

    /// <summary>[S-24108] The furthest a glide may be behind, in slots: from there it starts at its last move again.</summary>
    public const double MostBehind = 3;

    /// <summary>[S-24108] The most a glide's speed leaves the pace to come back to its <see cref="Reserve"/>, and the share of the way it makes good in a slot.</summary>
    private const double MostHaste = 0.1, Regain = 0.1;

    /// <summary>
    /// [S-24108] The time one slot usually takes (ms), after one that took <paramref name="last"/>: the mean of the <paramref name="count"/> before it
    /// (<paramref name="before"/>) and it, from <see cref="Usual"/> on moving a little with each, so one late reading is no other pace; one twice as
    /// long or as short is another cadence, taken at once.
    /// </summary>
    public static (double Pace, int Count) Pace(double before, int count, double last)
        => before <= 0 || count <= 0 || last > 2 * before || last < before / 2
            ? (last, 1)
            : (before + ((last - before) / Math.Min(count + 1, Usual)), Math.Min(count + 1, Usual));

    /// <summary>[S-24108] How many slots make a usual pace.</summary>
    private const int Usual = 20;

    /// <summary>[S-24108] A glide's speed against the pace, with <paramref name="behind"/> slots left as a reading came: 1 at its reserve, a little less under it, a little more over it.</summary>
    public static double Haste(double behind) => 1 + Math.Clamp((behind - Reserve) * Regain, -MostHaste, MostHaste);

    /// <summary>
    /// How many slots the window moved on between two draws, where that glides: 1 to <see cref="MostSlots"/> at the same
    /// spacing; 0 for the same slot, a history that went back or jumped, another spacing (a resize), or no live history.
    /// </summary>
    public static int Moved(ChartLive? before, ChartLive? now)
    {
        if (before is not { } was || now is not { } live || !(live.Step > 0) || Math.Abs(live.Step - was.Step) > 0.01)
        {
            return 0;
        }

        var slots = live.Slot - was.Slot;
        return slots is >= 1 and <= MostSlots ? (int)slots : 0;
    }

    /// <summary>What the window took for its last move (<paramref name="sinceMs"/>), as a time a pace is taken from; null where that is no steady cadence.</summary>
    public static TimeSpan? Over(long sinceMs) => sinceMs is >= ShortestMs and <= LongestMs ? TimeSpan.FromMilliseconds(sinceMs) : null;

    /// <summary>
    /// The samples drawn before <paramref name="now"/>'s first while the line glides <paramref name="moved"/> slots of
    /// <paramref name="step"/>: those of <paramref name="before"/> (the last draw's, its own lead with them) that left the window, each where it
    /// stood less the move, and the oldest held out one slot more, so the line starts at the plot's edge when the glide
    /// does. None for a history still growing in (its first sample only moved) or with nothing drawn before.
    /// </summary>
    public static IReadOnlyList<ChartSample> Lead(IReadOnlyList<ChartSample> before, IReadOnlyList<ChartSample> now, int moved, double step)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(now);
        if (moved <= 0 || !(step > 0) || before.Count == 0 || now.Count == 0)
        {
            return [];
        }

        var shift = moved * step;
        var edge = now[0].X - (step / 2);
        var lead = new List<ChartSample>();
        foreach (var sample in before)
        {
            var x = sample.X - shift;
            if (x >= edge)
            {
                break;
            }

            // Further left than any glide begins it is never seen.
            if (x < now[0].X - ((MostBehind + 0.5) * step))
            {
                continue;
            }

            lead.Add(sample with { X = x });
        }

        if (lead.Count > 0)
        {
            lead.Insert(0, lead[0] with { X = lead[0].X - step });
        }

        return lead;
    }
}
