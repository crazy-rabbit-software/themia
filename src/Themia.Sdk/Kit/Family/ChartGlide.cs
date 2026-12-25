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

/// <summary>One draw's glide: how many slots it moves over (0 settled), from how far to the right (DIPs) and how long.</summary>
public readonly record struct GlideStep(GlideAct Act, int Moved = 0, double From = 0, TimeSpan Over = default);

/// <summary>
/// [S-6334] A chart's glide from draw to draw (<see cref="ChartGlide"/>'s rules over time): a live history that moved one or two slots on
/// at a steady pace starts a glide, the same slot drawn again keeps the one that runs, anything else (another history, another width, an
/// unsteady pace, the first move) is drawn settled. The one clock of every graph, a line's and the bars'. Pure: the time is handed in.
/// </summary>
public sealed class GlideClock
{
    private ChartLive? _live;
    private long _movedAt;
    private (long Slot, double Width, long Until, int Moved)? _running;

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

            // The first move of a history, or an unsteady one: there is no pace to glide at yet.
            _running = over is { } time ? (at.Slot, width, now + (long)time.TotalMilliseconds, moved) : null;
            return over is { } glides ? new GlideStep(GlideAct.Start, moved, moved * at.Step, glides) : default;
        }

        if (live is { } same && was?.Slot == same.Slot)
        {
            if (_running is { } running && running.Slot == same.Slot && Math.Abs(running.Width - width) < 0.5 && now < running.Until)
            {
                return new GlideStep(GlideAct.Keep, running.Moved);
            }
        }
        else
        {
            // Another history, one that jumped, or none: its pace starts again.
            _movedAt = 0;
        }

        _running = null;
        return default;
    }
}

/// <summary>
/// [S-6334] Smooth graphs (WR-72, owner 2026-12-11: "for the whole application there should be a smooth mode that can be
/// enabled that smoothens out the graph movements over time. so that they dont jitter every second."): the rules of a
/// live history's glide, pure. With the mode on a line that moved a slot on is drawn where it stood and glides to where it
/// stands now over the time the last slot took, so it arrives as the next reading does: the window scrolls evenly instead
/// of stepping. The slots that left the window are drawn before its first (<see cref="Lead"/>) so the line reaches the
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

    /// <summary>The time a glide takes: what the window took for its last move (<paramref name="sinceMs"/>); null where that is no steady cadence.</summary>
    public static TimeSpan? Over(long sinceMs) => sinceMs is >= ShortestMs and <= LongestMs ? TimeSpan.FromMilliseconds(sinceMs) : null;

    /// <summary>
    /// The samples drawn before <paramref name="now"/>'s first while the line glides <paramref name="moved"/> slots of
    /// <paramref name="step"/>: those of <paramref name="before"/> (the last draw's) that left the window, each where it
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

            lead.Add(sample with { X = x });
        }

        if (lead.Count > 0)
        {
            lead.Insert(0, lead[0] with { X = lead[0].X - step });
        }

        return lead;
    }
}
