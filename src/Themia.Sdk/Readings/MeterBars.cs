using Themia.Core.Widgets;
using Themia.Sdk.Bases.Gauge;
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

    /// <summary>What is still to come (a battery's way to empty).</summary>
    Ahead,

    /// <summary>A stretch asked in vain.</summary>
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

    /// <summary>The least height of a bar, so a reading of nothing is a bar still and only a gap is none.</summary>
    public const double Least = FamilyShape.Stroke;

    /// <summary>How strong a bar is on its card: a track is quiet, what is read strong.</summary>
    public static double Strength(MeterTone tone, bool bare) => tone switch
    {
        MeterTone.Missed => 1,
        MeterTone.Ahead => bare ? 0.45 : 0.35,
        _ => 0.9,
    };

    /// <summary>The bars of <paramref name="facts"/> in a field <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static IReadOnlyList<MeterBar> Of(MeterFacts facts, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (facts.Bare || width <= 0 || height <= 0)
        {
            return [];
        }

        if (facts.Cores.Count > 0)
        {
            return Cores(facts, width, height);
        }

        if (facts is { Level: true, Share: { } share })
        {
            return Filled(facts, share, width, height);
        }

        MeterPlot?[] plots = facts.Directions.Count > 1 ? [facts.Directions[0].Plot, facts.Directions[1].Plot] : [facts.Plot];
        return plots.OfType<MeterPlot>().FirstOrDefault() is { } plot ? Bars(facts, plots, plot, width, height) : [];
    }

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
        var parts = new List<(double From, double To, MeterTone Tone)>();
        foreach (var region in GaugeSegments.Whole(Regions(facts, share)))
        {
            if (region.From < share)
            {
                var tone = region.Role switch { ColourRole.Critical => MeterTone.Critical, ColourRole.Caution => MeterTone.Caution, _ => plain };
                parts.Add((region.From, Math.Min(region.To, share), tone));
            }
        }

        return parts;
    }

    /// <summary>[S-22609] The regions that count at <paramref name="share"/>: a low one only while the share is in it.</summary>
    internal static IReadOnlyList<GaugeSegment> Regions(MeterFacts facts, double share)
        => [.. facts.Regions.Where(r => r.Role is null || r.From > 0 || MeterPressures.AsRead(share) <= r.To)];

    /// <summary>How many bars of at least <paramref name="pitch"/> with their gap stand in <paramref name="width"/>.</summary>
    private static int Slots(double width, double pitch) => Math.Max(1, (int)Math.Floor((width + Gap) / pitch));

    /// <summary>The bar at <paramref name="index"/> from the left: the first begins at one side, the last ends at the other, none is cut.</summary>
    private static (double From, double To) Slot(int index, int slots, double width)
        => (Math.Round(index * (width + Gap) / slots), Math.Round((index + 1) * (width + Gap) / slots) - Gap);

    /// <summary>[S-22610] A bar a processor, side by side over the whole field, each up to its load now.</summary>
    private static List<MeterBar> Cores(MeterFacts facts, double width, double height)
    {
        var bars = new List<MeterBar>();
        var count = facts.Cores.Count;
        var pitch = width / count;
        var gap = pitch >= Pitch ? Gap : pitch >= FamilyShape.Track ? FamilyShape.Hairline : 0;

        // More processors than whole DIPs have room for touch, none left out.
        double At(int i) => i == count ? width + gap : gap > 0 ? Math.Round(i * (width + gap) / count) : i * pitch;
        for (var i = 0; i < count; i++)
        {
            var (x, end) = (At(i), At(i + 1) - gap);
            if (end > x)
            {
                var load = facts.Cores[i];
                var under = 0.0;
                foreach (var part in Parts(facts, load, MeterTone.First))
                {
                    var to = Math.Clamp(Math.Round(part.To * height), under == 0 ? Least : under, height);
                    if (to > under)
                    {
                        bars.Add(new(x, end - x, height - to, height - under, part.Tone));
                        under = to;
                    }
                }

                if (under == 0 && double.IsFinite(load))
                {
                    bars.Add(new(x, end - x, height - Least, height, MeterTone.First));
                }
            }
        }

        return bars;
    }

    private static List<MeterBar> Bars(MeterFacts facts, MeterPlot?[] plots, MeterPlot plot, double width, double height)
    {
        var parts = plot.Span.Means.Count;
        var bars = new List<MeterBar>();
        if (parts < 2)
        {
            return bars;
        }

        var past = width * (plot.Ahead is { } way ? Math.Clamp(way.At, 0, 1) : 1);
        var size = Math.Max(1, (int)Math.Ceiling(Pitch * parts / Math.Max(past, Pitch)));

        // Whole bars on whole DIPs from side to side, the newest on now: as many as have room for the least one.
        var slots = Slots(width, Math.Max(Pitch, past * size / parts));
        var ahead = plot.Ahead is null ? 0 : Math.Clamp((int)Math.Round(slots * (1 - (past / width))), 0, slots);
        var columns = plots.Select(p => p is null ? [] : Joined(p.Span, size)).ToList();
        var most = columns.Max(c => c.Count);
        double Value(int series, int fromNow) => fromNow < columns[series].Count ? columns[series][^(fromNow + 1)] : double.NaN;
        double Sum(int fromNow) => Enumerable.Range(0, columns.Count).Select(i => Value(i, fromNow)).Where(double.IsFinite).DefaultIfEmpty(double.NaN).Sum();
        var shown = Math.Min(most, slots - ahead);
        var highest = Enumerable.Range(0, shown).Select(Sum).Where(double.IsFinite).DefaultIfEmpty(0).Max();
        var top = Math.Max(plot.Top ?? highest, plot.Floor);
        double Tall(double value) => Math.Round(Math.Clamp(value / top, 0, 1) * height);
        void Add(int slot, double from, double to, MeterTone tone)
        {
            var (x, end) = Slot(slots - ahead - 1 - slot, slots, width);
            if (end > x && to > from)
            {
                bars.Add(new(x, end - x, height - to, height - from, tone));
            }
        }

        for (var i = shown - 1; i >= 0; i--)
        {
            var under = 0.0;
            for (var series = 0; series < columns.Count; series++)
            {
                if (Value(series, i) is var value && double.IsFinite(value))
                {
                    var to = Math.Max(under + (series == 0 ? Least : 0), under + Tall(value));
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

        if (plot.Missed is { } missed && missed.Contains(true))
        {
            var asked = Joined(missed.Select(static m => m ? 1.0 : 0).ToList(), plot.Span.Last, size, static v => v.Max());
            for (var i = Math.Min(shown, asked.Count) - 1; i >= 0; i--)
            {
                if (asked[^(i + 1)] > 0 && !double.IsFinite(Value(0, i)))
                {
                    Add(i, 0, Least, MeterTone.Missed);
                }
            }
        }

        for (var i = 1; i <= ahead; i++)
        {
            var tall = Math.Max(Least, Math.Round(Math.Clamp(plot.Ahead!.Now + ((plot.Ahead.End - plot.Ahead.Now) * i / ahead), 0, 1) * height));
            Add(-i, 0, tall, MeterTone.Ahead);
        }

        return bars;
    }

    /// <summary>The means joined, the newest one now's own value: the bar that moves is the reading.</summary>
    private static List<double> Joined(MeterSpan span, int size)
    {
        var joined = Joined(span.Means, span.Last, size, static v => v.Average());
        if (joined.Count > 0 && double.IsFinite(joined[^1]) && double.IsFinite(span.Now))
        {
            joined[^1] = span.Now;
        }

        return joined;
    }

    /// <summary>The parts joined <paramref name="size"/> by size by their absolute numbers, so a bar keeps its readings as the span moves on.</summary>
    private static List<double> Joined(IReadOnlyList<double> parts, long last, int size, Func<IEnumerable<double>, double> join)
    {
        // An offset of whole joined parts keeps the numbers of a series just begun over zero.
        var first = last - parts.Count + 1 + ((long)parts.Count * size);
        return [.. parts.Select((value, i) => (Id: (first + i) / size, Value: value)).GroupBy(p => p.Id, p => p.Value).Select(g =>
        {
            double[] held = [.. g.Where(double.IsFinite)];
            return held.Length == 0 ? double.NaN : join(held);
        })];
    }
}
