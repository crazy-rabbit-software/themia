using Themia.Core.Widgets;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>[S-22604] What a bar says, which decides its colour and how strong it is.</summary>
public enum MeterTone
{
    /// <summary>What was read.</summary>
    First,

    /// <summary>The second of two directions, on the first one's bar.</summary>
    Second,

    /// <summary>[S-22609] The part of a bar in a region that says "careful".</summary>
    Caution,

    /// <summary>[S-22609] The part of a bar in a region that says "too much", or too little.</summary>
    Critical,

    /// <summary>Asked in vain.</summary>
    Missed,
}

/// <summary>One bar, from <paramref name="Top"/> to <paramref name="Bottom"/> of the card.</summary>
public readonly record struct MeterBar(double X, double Width, double Top, double Bottom, MeterTone Tone);

/// <summary>[S-22604] Where the bars stand on a card: from <paramref name="Top"/> to <paramref name="Bottom"/> over its foot, <paramref name="Side"/> from its sides.</summary>
public readonly record struct MeterField(double Top, double Bottom, double Side);

/// <summary>
/// [S-22604] The bar chart of a meter (WR-178): bars in a space of their own, in the margins the gauge and the bar have too; never behind a text
/// or in the title bar. Pure.
/// </summary>
public static class MeterBars
{
    /// <summary>The least a bar takes with the gap after it, and that gap.</summary>
    public const double Pitch = FamilySpace.S2, Gap = FamilyShape.Stroke;

    /// <summary>[S-24834] The same in one processor's small graph.</summary>
    private const double FinePitch = FamilySpace.S1, FineGap = FamilyShape.Hairline;

    /// <summary>The least height of a bar, so a reading of nothing is a bar still and only a gap is none.</summary>
    public const double Least = FamilyShape.Stroke;

    /// <summary>How strong a bar is on its card: a track is quiet, what is read strong.</summary>
    public static double Strength(MeterTone tone, bool bare) => tone switch
    {
        MeterTone.Missed => 1,
        _ => 0.9,
    };

    /// <summary>A tone's colour.</summary>
    public static ColourRole RoleOf(MeterTone tone) => tone switch
    {
        MeterTone.Second => ColourRole.AccentSecond,
        MeterTone.Missed or MeterTone.Critical => ColourRole.Critical,
        MeterTone.Caution => ColourRole.Caution,
        _ => ColourRole.Accent,
    };

    /// <summary>How many updates stand in <paramref name="width"/>, in the bars and in a line alike.</summary>
    internal static int Updates(double width, bool fine = false) => Math.Min(Slots(width, fine ? FinePitch : Pitch, fine ? FineGap : Gap), MeterSpanTrack.MostReadings);

    /// <summary>
    /// [S-23522] Where the history of <paramref name="facts"/> stands in a field <paramref name="width"/> wide, as bars or as a
    /// <paramref name="line"/>: what lets it glide (<see cref="GlideClock"/>); null without a history that moves on.
    /// </summary>
    public static ChartLive? Live(MeterFacts facts, bool line, double width)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (facts.Bare || facts.Level || facts.Cores.Count > 0 || !(width > 0))
        {
            return null;
        }

        var steps = MeterCourse.Of(facts.Directions.Count > 1 ? [facts.Directions[0].Plot, facts.Directions[1].Plot] : [facts.Plot], width);
        return steps.Last <= 0 || steps.Slots < 2 ? null : new ChartLive(steps.Last, line ? width / (steps.Slots - 1) : (width + Gap) / steps.Slots);
    }

    /// <summary>The bars of <paramref name="facts"/> in a field <paramref name="width"/> by <paramref name="height"/>.</summary>
    /// <param name="lead">[S-23522] While they glide, how many bars that left the field are drawn before its first; each then stands exactly a slot from the next, not on a whole DIP.</param>
    /// <param name="scale">[S-24902] The display's: the processors' bars are laid in its pixels.</param>
    public static IReadOnlyList<MeterBar> Of(MeterFacts facts, double width, double height, int lead = 0, double scale = 1)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (facts.Bare || width <= 0 || height <= 0)
        {
            return [];
        }

        if (facts.Cores.Count > 0)
        {
            // [S-24834] Each processor's history where they all have room for one, else each one's load now.
            IEnumerable<MeterBar> bars = Histories(facts, width, height, scale) is { Count: > 0 } histories ? histories
                : Cells(facts, width, height, scale).Count > 0 ? [] : Cores(facts, width, height, scale);
            return [.. bars.Select(bar => new MeterBar(bar.X / scale, bar.Width / scale, bar.Top / scale, bar.Bottom / scale, bar.Tone))];
        }

        if (facts is { Level: true, Share: { } share })
        {
            return Filled(facts, share, width, height);
        }

        MeterPlot?[] plots = facts.Directions.Count > 1 ? [facts.Directions[0].Plot, facts.Directions[1].Plot] : [facts.Plot];
        return plots.OfType<MeterPlot>().FirstOrDefault() is { } plot ? Bars(facts, plots, plot, width, height, lead) : [];
    }

    /// <summary>[S-24834] The cells of the processors' histories; empty: there are none, or no room for them.</summary>
    internal static IReadOnlyList<GraphBox> Cells(MeterFacts facts, double width, double height, double scale)
        => HasHistories(facts) ? CoreGrid.Of(facts.Cores.Count, width, height, scale) : [];

    private static bool HasHistories(MeterFacts facts) => facts.CoreCourses.Count > 0 && facts.CoreCourses.Count == facts.Cores.Count;

    /// <summary>[S-22605] A share without a history: bars of the field's height, as many as the share fills of the width.</summary>
    private static List<MeterBar> Filled(MeterFacts facts, double share, double width, double height)
    {
        var count = Slots(width, Pitch);
        var filled = !double.IsFinite(share) || share <= 0 ? 0 : Math.Clamp((int)Math.Round(share * count), 1, share < 1 ? Math.Max(1, count - 1) : count);

        // [S-22609] A bar in a region has its colour.
        MeterTone Tone(int bar) => Parts(facts, share, MeterTone.First).LastOrDefault(p => p.From * count <= bar + 0.5, (0, 0, MeterTone.First)).Tone;

        var bars = new List<MeterBar>(count);
        for (var i = 0; i < count; i++)
        {
            var (x, end) = Slot(i, count, width);
            if (end > x && i < filled)
            {
                bars.Add(new(x, end - x, 0, height, Tone(i)));
            }
        }

        return bars;
    }

    /// <summary>[S-22609] A share cut at its regions: what of it is in one has that region's tone, all else <paramref name="plain"/>.</summary>
    internal static IReadOnlyList<(double From, double To, MeterTone Tone)> Parts(MeterFacts facts, double share, MeterTone plain)
    {
        if (!double.IsFinite(share) || share <= 0)
        {
            return [];
        }

        share = Math.Min(share, 1);

        // [S-24831] What runs down has one colour, that of how much is left: a full charge is not red at its foot.
        if (Falls(facts))
        {
            return [(0, share, ToneOf(At(facts.Regions, share), plain))];
        }

        // [S-24694] Under every region it is one part, as most bars of a graph are: nothing to work out for each.
        if (Under(facts.Regions, share))
        {
            return [(0, share, plain)];
        }

        var parts = new List<(double From, double To, MeterTone Tone)>();
        foreach (var region in GaugeSegments.Whole(facts.Regions))
        {
            if (region.From < share)
            {
                parts.Add((region.From, Math.Min(region.To, share), ToneOf(region.Role, plain)));
            }
        }

        return parts;
    }

    /// <summary>[S-24831] Whether little is what warns (a battery's charge): its first region has a colour.</summary>
    internal static bool Falls(MeterFacts facts) => facts.Regions is [{ Role: not null }, ..];

    /// <summary>[S-24831] The colour of the region <paramref name="share"/> is in, its upper end with it; null: none.</summary>
    internal static ColourRole? At(IReadOnlyList<GaugeSegment> regions, double share)
        => regions.Where(r => MeterPressures.AsRead(share) <= r.To).Select(static r => r.Role).FirstOrDefault();

    private static MeterTone ToneOf(ColourRole? role, MeterTone plain) => role switch { ColourRole.Critical => MeterTone.Critical, ColourRole.Caution => MeterTone.Caution, _ => plain };

    private static bool Under(IReadOnlyList<GaugeSegment> regions, double share)
    {
        for (var i = 0; i < regions.Count; i++)
        {
            if (regions[i].From < share)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>How many bars of at least <paramref name="pitch"/> with their gap stand in <paramref name="width"/>.</summary>
    private static int Slots(double width, double pitch, double gap = Gap) => Math.Max(1, (int)Math.Floor((width + gap) / pitch));

    /// <summary>The bar at <paramref name="index"/> from the left: the first begins at one side, the last ends at the other, none is cut.</summary>
    internal static (double From, double To) Slot(int index, int slots, double width, double gap = Gap)
        => (Math.Round(index * (width + gap) / slots), Math.Round((index + 1) * (width + gap) / slots) - gap);

    /// <summary>[S-22610] A bar a processor, each up to its load now, in pixels.</summary>
    private static IEnumerable<MeterBar> Cores(MeterFacts facts, double width, double height, double scale)
    {
        var least = CoreGrid.Whole(Least, scale);
        foreach (var (place, i) in CoreGrid.Loads(facts.Cores.Count, width, height, scale).Select(static (p, i) => (p, i)))
        {
            var load = facts.Cores[i];
            var (foot, under) = (place.Y + place.Height, 0.0);
            foreach (var part in Parts(facts, load, MeterTone.First))
            {
                var to = Math.Min(Math.Max(Math.Round(part.To * place.Height), under == 0 ? least : under), place.Height);
                if (to > under)
                {
                    yield return new(place.X, place.Width, foot - to, foot - under, part.Tone);
                    under = to;
                }
            }

            if (under == 0 && double.IsFinite(load))
            {
                yield return new(place.X, place.Width, foot - Math.Min(least, place.Height), foot, MeterTone.First);
            }
        }
    }

    /// <summary>[S-24834] [S-24902] Each processor's history in its cell, in pixels; none where they have no room.</summary>
    private static List<MeterBar> Histories(MeterFacts facts, double width, double height, double scale)
    {
        if (!HasHistories(facts))
        {
            return [];
        }

        var gap = CoreGrid.Whole(FineGap, scale);
        var (cells, slots) = CoreGrid.Bars(facts.Cores.Count, width, height, scale, CoreGrid.Whole(FinePitch, scale), gap, most => MeterCourse.Within([facts.CoreCourses[0]], most).Slots);
        return [.. cells.SelectMany((cell, i) => Bars(facts, [facts.CoreCourses[i]], facts.CoreCourses[i], cell.Width, cell.Height, 0, new Fine(slots, gap, CoreGrid.Whole(Least, scale)))
            .Select(bar => bar with { X = bar.X + cell.X, Top = bar.Top + cell.Y, Bottom = bar.Bottom + cell.Y }))];
    }

    /// <summary>A small graph's bars, in pixels: how many have room, the gap between them and the least height of one.</summary>
    private readonly record struct Fine(int Most, double Gap, double Least);

    /// <summary>[S-22604] One update, one bar, or [S-24221] one step of a chosen span: the newest is the bar at the right, the next one pushes it on as it is. No bar is drawn over again.</summary>
    private static List<MeterBar> Bars(MeterFacts facts, MeterPlot?[] plots, MeterPlot plot, double width, double height, int lead, Fine? fine = null)
    {
        var bars = new List<MeterBar>();
        var steps = fine is { } small ? MeterCourse.Within(plots, small.Most) : MeterCourse.Of(plots, width);
        var least = fine?.Least ?? Least;
        var slots = steps.Slots;
        double Value(int series, int fromNow) => steps.Value(series, fromNow);
        double Sum(int fromNow)
        {
            var sum = double.NaN;
            for (var i = 0; i < plots.Length; i++)
            {
                if (Value(i, fromNow) is var value && double.IsFinite(value))
                {
                    sum = double.IsNaN(sum) ? value : sum + value;
                }
            }

            return sum;
        }

        var shown = Math.Min(slots + lead, steps.Known);
        var highest = Enumerable.Range(0, Math.Min(slots, shown)).Select(Sum).Where(double.IsFinite).DefaultIfEmpty(0).Max();
        var top = Math.Max(plot.Top ?? highest, plot.Floor);
        (double From, double To) Even(int index) => (index * (width + Gap) / slots, ((index + 1) * (width + Gap) / slots) - Gap);
        double Tall(double value) => Math.Round(Math.Clamp(value / top, 0, 1) * height);
        void Add(int fromNow, double from, double to, MeterTone tone)
        {
            var (x, end) = lead > 0 ? Even(slots - 1 - fromNow) : Slot(slots - 1 - fromNow, slots, width, fine?.Gap ?? Gap);
            if (end > x && to > from)
            {
                bars.Add(new(x, end - x, height - to, height - from, tone));
            }
        }

        for (var i = shown - 1; i >= 0; i--)
        {
            if (!double.IsFinite(Value(0, i)) && steps.Missed(i))
            {
                Add(i, 0, least, MeterTone.Missed);
                continue;
            }

            var under = 0.0;
            for (var series = 0; series < plots.Length; series++)
            {
                if (Value(series, i) is var value && double.IsFinite(value))
                {
                    var to = Math.Max(under + (series == 0 ? least : 0), under + Tall(value));
                    if (series == 0 && plot.Top is 1 && facts.Regions.Count > 0)
                    {
                        // [S-22609] Only what stands in a region has its colour.
                        var at = under;
                        foreach (var part in Parts(facts, Math.Max(value, 0.0001), MeterTone.First))
                        {
                            var end = part.To >= Math.Min(value, 1) ? Math.Min(to, height) : Tall(part.To);
                            Add(i, at, end, part.Tone);
                            at = Math.Max(at, end);
                        }
                    }
                    else
                    {
                        Add(i, under, Math.Min(to, height), series == 0 ? MeterTone.First : MeterTone.Second);
                    }

                    under = Math.Min(to, height);
                }
            }
        }

        return bars;
    }
}
