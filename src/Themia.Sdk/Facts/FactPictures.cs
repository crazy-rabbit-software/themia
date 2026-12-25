using Themia.Core.Widgets;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Facts;

/// <summary>[S-21965] The one picture of a kind, as data. All of them stand in one slot, on one line, with their labels under it.</summary>
public abstract record FactPicture;

/// <summary>A share of a whole: the rail filled from <paramref name="From"/> to <paramref name="To"/>, both ends in words.</summary>
public sealed record FactRail(double To, FactWords? Left = null, FactWords? Right = null, double From = 0) : FactPicture;

/// <summary>A place on a scale and where its two levels begin: the rail filled up to <paramref name="At"/>, a mark at each level.</summary>
/// <param name="Low">The scale's start.</param>
/// <param name="High">Its end.</param>
/// <param name="At">The reading.</param>
/// <param name="Start">What its start is called ("20 °C").</param>
/// <param name="First">The first level, its label ending at its mark ("warm 85").</param>
/// <param name="Second">The second, its label starting at its mark ("95 hot").</param>
public sealed record FactScale(double Low, double High, double At, string Start, FactStop First, FactStop Second) : FactPicture;

/// <summary>A named place: on a scale its value, on a track its share of the width.</summary>
public readonly record struct FactStop(double At, string Label);

/// <summary>Equal steps, each with its word, the present one lit.</summary>
/// <param name="Words">The steps' words, the lowest first.</param>
/// <param name="Now">The present step.</param>
/// <param name="Quiet">The present step is nothing to see (no pollen at all): grey.</param>
public sealed record FactSteps(IReadOnlyList<string> Words, int Now, bool Quiet = false) : FactPicture
{
    /// <summary>[S-22958] Where the value stands on the whole scale, 0..1.</summary>
    public required double At { get; init; }

    /// <summary>[S-22958] The scale's steps, each with its colour.</summary>
    public required IReadOnlyList<GaugeSegment> Regions { get; init; }
}

/// <summary>A stretch of a track in a colour of its own, 0..1; <paramref name="Faint"/>: its lighter step (twilight beside the day).</summary>
public readonly record struct FactStretch(double From, double To, ColourRole Role, bool Faint = false);

/// <summary>A day, or the next one: its stretches, now, and the kind's own moment.</summary>
/// <param name="Stretches">What differs from the rail, drawn in this order.</param>
/// <param name="Now">Where now stands; null: not on it.</param>
/// <param name="Own">The kind's own moment; null: not on it (a sun that does not set).</param>
/// <param name="Labels">The other moments with a name, the more telling first.</param>
public sealed record FactTrack(IReadOnlyList<FactStretch> Stretches, double? Now, FactStop? Own, IReadOnlyList<FactStop> Labels) : FactPicture;

/// <summary>A moon of the cycle: where its date stands, its phase, what is written under it; <paramref name="Own"/>: the kind's own.</summary>
public readonly record struct FactPhase(double At, double Phase, string Label, bool Own = false);

/// <summary>The next phases of the moon by date.</summary>
public sealed record FactCycle(IReadOnlyList<FactPhase> Phases, bool Southern) : FactPicture
{
    /// <summary>[S-22958] How much of the month to the card's own phase is over, 0..1.</summary>
    public required double Over { get; init; }
}

/// <summary>Probes, one tick each, the oldest first: true where one was lost.</summary>
public sealed record FactTicks(IReadOnlyList<bool> Lost, FactWords Left, FactWords Right) : FactPicture
{
    /// <summary>The longer strip under the first on a tall card.</summary>
    public FactTicks? Longer { get; init; }
}

/// <summary>The newest probes as a bare line, <paramref name="Top"/> its height. Only small: the graph is its large form.</summary>
public sealed record FactProbes(IReadOnlyList<double> Values, double Top) : FactPicture;

/// <summary>[S-21965] The pictures laid out: the slot of 34 and the small form 60 wide or at a tile's foot. Pure.</summary>
public static class FactPictures
{
    /// <summary>The bar's top and height in the slot, the line every mark is centred on, and the labels' top.</summary>
    private const double BarTop = 6, BarHigh = FamilyShape.Track, Line = 8, Labels = 18;

    /// <summary>The small form's width beside a head's second line.</summary>
    public const double Beside = 60;

    /// <summary>The slot's height at the user's text size: its labels' line at the foot.</summary>
    public static double Slot => Labels + Math.Ceiling(FamilyType.Caption.LineHeight);

    /// <summary>What a mark at a level, the own moment, now, a moon and a tick measure.</summary>
    private const double Mark = 10, Own = 14, Dot = FamilySpace.S2, Disc = FamilyShape.Icon, Tick = 12, Answered = 8;

    /// <summary>The least room between two labels.</summary>
    private const double Apart = FamilySpace.S2;

    /// <summary>How many ticks a strip has: the most that stand 4 or more apart.</summary>
    private static readonly int[] Counts = [60, 30, 20, 15, 12];

    /// <summary>The height of <paramref name="picture"/>'s small form <paramref name="width"/> wide; 0: it has none there.</summary>
    public static double Small(FactPicture? picture, double width) => picture switch
    {
        FactRail or FactSteps => BarHigh,
        FactScale => width < 76 ? 0 : BarHigh,
        FactTicks => Tick,
        FactProbes => width < 80 ? 16 : 20,
        _ => 0,
    };

    /// <summary>The small form in a box, bare: no words. <paramref name="height"/>: what <see cref="Small"/> gave its card, whatever the width drawn.</summary>
    public static IReadOnlyList<FactPart> LaySmall(FactPicture picture, double x, double y, double width, double height, ColourRole role)
    {
        var parts = new List<FactPart>();
        switch (picture)
        {
            case FactRail rail:
                Rail(parts, x, y, width, rail.From, rail.To, role);
                break;
            case FactScale scale:
                Scale(parts, scale, x, y - BarTop, width, role);
                break;
            case FactSteps steps:
                Steps(parts, steps, x, y, width, role);
                break;
            case FactTicks ticks:
                Strip(parts, ticks.Lost, x, y, width);
                break;
            case FactProbes probes:
                parts.Add(new FactSpark(FactSpot.Picture, new GraphBox(x, y, width, height), probes.Values, probes.Top));
                break;
        }

        return parts;
    }

    /// <summary>The picture in its slot with its labels; <paramref name="room"/>: what a wording is given, its widest value's.</summary>
    public static IReadOnlyList<FactPart> Lay(FactPicture picture, double x, double y, double width, ColourRole role, FactMeasure measure, Func<string, double> room)
    {
        ArgumentNullException.ThrowIfNull(measure);
        ArgumentNullException.ThrowIfNull(room);
        var parts = new List<FactPart>();
        var words = new Written(parts, x, y + Labels, width, measure, room);
        switch (picture)
        {
            case FactRail rail:
                Rail(parts, x, y + BarTop, width, rail.From, rail.To, role);
                words.Ends(rail.Left, rail.Right);
                break;
            case FactTicks ticks:
                Strip(parts, ticks.Lost, x, y + 2, width);
                words.Ends(ticks.Left, ticks.Right);
                break;
            case FactScale scale:
                Scale(parts, scale, x, y, width, role);

                // The first level's label ends at its mark, the second's starts at its own, the start stands only with both. With no room for both
                // the one the value is nearer to stands, the second's then on the left of its mark where the right is too narrow.
                var warm = At(scale, scale.First.At, width) - words.Wide(scale.First.Label);
                var hot = At(scale, scale.Second.At, width);
                void Label(double at, string label)
                {
                    if (words.Free(at, label))
                    {
                        words.At(at, label, ColourRole.TextSecondary);
                    }
                }

                if (words.Free(warm, scale.First.Label) && words.Free(hot, scale.Second.Label) && At(scale, scale.First.At, width) + Apart <= hot)
                {
                    Label(warm, scale.First.Label);
                    Label(0, scale.Start);
                    Label(hot, scale.Second.Label);
                }
                else if (Math.Abs(scale.At - scale.Second.At) < Math.Abs(scale.At - scale.First.At))
                {
                    Label(words.Free(hot, scale.Second.Label) ? hot : hot - words.Wide(scale.Second.Label), scale.Second.Label);
                }
                else
                {
                    Label(warm, scale.First.Label);
                }

                break;
            case FactSteps steps:
                Steps(parts, steps, x, y + BarTop, width, role);
                StepWords(words, steps, width);
                break;
            case FactTrack track:
                Bar(parts, x, y + BarTop, width, ColourRole.Track);
                foreach (var (from, to, colour, _) in track.Stretches)
                {
                    var left = Math.Round(Math.Clamp(from, 0, 1) * width);
                    Bar(parts, x + left, y + BarTop, Math.Round(Math.Clamp(to, 0, 1) * width) - left, colour);
                }

                if (track.Now is { } now)
                {
                    Put(parts, x + Within(now * width, Dot, width), y + Line - (Dot / 2), Dot, Dot, ColourRole.Accent, Dot / 2);
                }

                if (track.Own is { } own)
                {
                    Put(parts, x + Within(own.At * width, FamilyShape.Stroke, width), y + Line - (Own / 2), FamilyShape.Stroke, Own, ColourRole.TextPrimary, 1);
                    words.Under(own.At * width, own.Label, ColourRole.TextPrimary);
                }

                // Without room for the own moment's name no other one stands in its place: a wider card has its own, and the other would go again.
                foreach (var label in track.Own is { } named && words.Wide(named.Label) > width ? [] : track.Labels)
                {
                    words.Under(label.At * width, label.Label, ColourRole.TextTertiary);
                }

                break;
            case FactCycle cycle:
                Bar(parts, x, y + BarTop, width, ColourRole.Track);
                foreach (var phase in cycle.Phases)
                {
                    parts.Add(new FactMoon(FactSpot.Picture, new GraphBox(x + Within(phase.At * width, Disc, width), y + Line - (Disc / 2), Disc, Disc), phase.Phase, cycle.Southern));
                }

                foreach (var phase in cycle.Phases.OrderByDescending(p => p.Own))
                {
                    words.Under(phase.At * width, phase.Label, phase.Own ? ColourRole.TextPrimary : ColourRole.TextTertiary);
                }

                break;
        }

        return parts;
    }

    private static double At(FactScale scale, double value, double width)
        => Math.Round(Math.Clamp((value - scale.Low) / (scale.High - scale.Low), 0, 1) * width);

    /// <summary>The left of a mark <paramref name="size"/> wide centred on <paramref name="at"/>, held inside the picture.</summary>
    private static double Within(double at, double size, double width) => Math.Round(Math.Clamp(at - (size / 2), 0, Math.Max(0, width - size)));

    private static void Rail(List<FactPart> parts, double x, double y, double width, double from, double to, ColourRole role)
    {
        Bar(parts, x, y, width, ColourRole.Track);
        var (start, end) = (Math.Round(Math.Clamp(from, 0, 1) * width), Math.Round(Math.Clamp(to, 0, 1) * width));
        if (double.IsFinite(to) && to > from)
        {
            // A share over nothing is at least a dot.
            end = Math.Max(end, Math.Min(width, start + BarHigh));
            Bar(parts, x + start, y, end - start, role);
        }
    }

    private static void Scale(List<FactPart> parts, FactScale scale, double x, double y, double width, ColourRole role)
    {
        Rail(parts, x, y + BarTop, width, 0, (scale.At - scale.Low) / (scale.High - scale.Low), role);
        foreach (var stop in new[] { scale.First, scale.Second })
        {
            Put(parts, x + At(scale, stop.At, width), y + Line - (Mark / 2), FamilyShape.Hairline, Mark, ColourRole.TextSecondary, 0);
        }
    }

    private static (double Left, double Width) Step(int step, int count, double width)
    {
        var each = (width + FamilyShape.Stroke) / count;
        var left = Math.Round(step * each);
        return (left, Math.Round((step + 1) * each) - FamilyShape.Stroke - left);
    }

    private static void Steps(List<FactPart> parts, FactSteps steps, double x, double y, double width, ColourRole role)
    {
        for (var i = 0; i < steps.Words.Count; i++)
        {
            var (left, wide) = Step(i, steps.Words.Count, width);
            Bar(parts, x + left, y, wide, i != steps.Now ? ColourRole.Track : steps.Quiet ? ColourRole.TextTertiary : role);
        }
    }

    /// <summary>Every step's word under its left end where all have their room; else the present one's, the highest's and the lowest's.</summary>
    private static void StepWords(Written words, FactSteps steps, double width)
    {
        var count = steps.Words.Count;
        if (count == 0)
        {
            return;
        }

        bool Holds(int i) => words.Wide(steps.Words[i]) + 6 <= Step(i, count, width).Width;
        if (Enumerable.Range(0, count).All(Holds))
        {
            for (var i = 0; i < count; i++)
            {
                words.At(Step(i, count, width).Left, steps.Words[i], i == steps.Now ? ColourRole.TextPrimary : ColourRole.TextTertiary);
            }

            return;
        }

        var now = Math.Clamp(steps.Now, 0, count - 1);
        words.At(Math.Clamp(Step(now, count, width).Left, 0, Math.Max(0, width - words.Wide(steps.Words[now]))), steps.Words[now], ColourRole.TextPrimary);
        foreach (var (i, left) in new[] { (count - 1, width - words.Wide(steps.Words[^1])), (0, 0.0) })
        {
            if (i != now && words.Free(left, steps.Words[i]))
            {
                words.At(left, steps.Words[i], ColourRole.TextTertiary);
            }
        }
    }

    private static void Strip(List<FactPart> parts, IReadOnlyList<bool> lost, double x, double y, double width)
    {
        if (lost.Count == 0)
        {
            return;
        }

        var count = Counts.FirstOrDefault(c => width / c >= 4 && c <= lost.Count, Math.Min(Counts[^1], lost.Count));
        var step = count > 1 ? (width - FamilyShape.Stroke) / (count - 1) : 0;
        for (var i = 0; i < count; i++)
        {
            // A tick that stands for several probes is lost where one of them was.
            var (from, to) = (i * lost.Count / count, (i + 1) * lost.Count / count);
            var bad = Enumerable.Range(from, Math.Max(1, to - from)).Any(p => lost[p]);
            var high = bad ? Tick : Answered;
            Put(parts, x + Math.Round(i * step), y + ((Tick - high) / 2), FamilyShape.Stroke, high, bad ? ColourRole.Critical : ColourRole.TextTertiary, 1);
        }
    }

    private static void Bar(List<FactPart> parts, double x, double y, double width, ColourRole role)
        => Put(parts, x, y, width, BarHigh, role, Math.Min(BarHigh, Math.Max(0, width)) / 2);

    private static void Put(List<FactPart> parts, double x, double y, double width, double height, ColourRole role, double radius)
    {
        if (width > 0 && height > 0)
        {
            parts.Add(new FactShape(FactSpot.Picture, new GraphBox(x, y, width, height), role, radius));
        }
    }

    /// <summary>The labels' line: a label that would touch one written before is left out.</summary>
    private sealed class Written(List<FactPart> parts, double x, double y, double width, FactMeasure measure, Func<string, double> held)
    {
        private readonly List<(double Left, double Right)> _taken = [];

        public double Wide(string text) => measure(text, FamilyType.Caption);

        public bool Free(double left, string text)
        {
            var right = left + Wide(text);
            return left >= 0 && right <= width && _taken.All(t => left >= t.Right + Apart || right <= t.Left - Apart);
        }

        public void At(double left, string text, ColourRole role)
        {
            var wide = Wide(text);
            left = Math.Round(left);
            if (text.Length == 0 || left < 0 || left + wide > width)
            {
                return;
            }

            _taken.Add((left, left + wide));
            parts.Add(new FactText(FactSpot.Picture, new GraphBox(x + left, y, wide, Math.Ceiling(FamilyType.Caption.LineHeight)), [new FactRun(text, FamilyType.Caption, role)]));
        }

        /// <summary>Centred under <paramref name="at"/>, pushed in to stay on the picture.</summary>
        public void Under(double at, string text, ColourRole role)
        {
            var left = Math.Round(Math.Clamp(at - (Wide(text) / 2), 0, Math.Max(0, width - Wide(text))));
            if (Free(left, text))
            {
                At(left, text, role);
            }
        }

        /// <summary>Both ends in words, the right one only beside the whole left one, each with its widest value's room.</summary>
        public void Ends(FactWords? left, FactWords? right)
        {
            var room = width;
            if (left?.Ways.FirstOrDefault(w => held(w) <= width) is { } start)
            {
                At(0, start, ColourRole.TextSecondary);
                room -= held(start) + FamilySpace.ColumnGap;
            }

            if (right?.Ways.FirstOrDefault(w => held(w) <= room) is { } end)
            {
                At(width - Wide(end), end, ColourRole.TextSecondary);
            }
        }
    }
}
