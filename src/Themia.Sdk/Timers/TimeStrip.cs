using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Timers;

/// <summary>[S-21514] What a segment's fill means.</summary>
public enum TimeTone
{
    /// <summary>Still to come: the track alone.</summary>
    Ahead,

    /// <summary>Past, or set: the accent, faded.</summary>
    Past,

    /// <summary>Now, today, the next ring: the accent.</summary>
    Now,

    /// <summary>Set, but switched off: grey.</summary>
    Off,
}

/// <summary>[S-21514] A segment: its share of the strip, its tone, how much of it is filled.</summary>
public readonly record struct TimeSegment(double Length, TimeTone Tone = TimeTone.Ahead, double Filled = 1);

/// <summary>[S-21514] Where a strip's labels stand.</summary>
public enum TimeLabelsAt
{
    /// <summary>One a segment, each under the middle of its own.</summary>
    Middle,

    /// <summary>The same, the first at the strip's start and the last at its end.</summary>
    Span,

    /// <summary>One an edge, spread evenly from end to end (a clock scale).</summary>
    Edges,

    /// <summary>Two texts, at the strip's two ends; the second may be missing.</summary>
    Ends,
}

/// <summary>[S-21514] A label; an empty one is not drawn.</summary>
public readonly record struct TimeLabel(string Text, ColourRole Role = ColourRole.TextSecondary);

/// <summary>[S-21514] One wording of the labels. <paramref name="LeastSegment"/>: a label whose segment is narrower is left out.</summary>
public sealed record TimeLabels(TimeLabelsAt At, IReadOnlyList<TimeLabel> Labels, double LeastSegment = 0);

/// <summary>
/// [S-21514] The strip under a figure: the whole span as segments, its labels in wordings, the longest first (the first whose labels
/// all stay apart; the last one leaves out those in the way). With no segments it is <see cref="Says"/>, one line in its place.
/// </summary>
public sealed record TimeStrip(IReadOnlyList<TimeSegment> Segments, IReadOnlyList<TimeLabels> Labels)
{
    /// <summary>A sentence instead of a strip ("Rings once, does not repeat").</summary>
    public string? Says { get; init; }

    public static TimeStrip Line(string sentence) => new([], []) { Says = sentence };
}

/// <summary>[S-21514] A strip laid out: its bars and its labels, in whole DIPs. Pure.</summary>
public static class TimeStripLayout
{
    /// <summary>The gap between segments, and in the bar at a card's foot.</summary>
    public const double Gap = FamilySpace.S1, FootGap = 2;

    /// <summary>The least room between two labels, and at the last wording.</summary>
    private const double Apart = 6, LeastApart = FamilySpace.S1;

    /// <summary>The height of <paramref name="strip"/> with its labels.</summary>
    public static double Height(TimeStrip strip, double textScale)
    {
        ArgumentNullException.ThrowIfNull(strip);
        var line = TimeSteps.Line(FamilyType.CaptionSize, textScale);
        return strip.Says is not null ? line : FamilyShape.Track + (strip.Labels.Count > 0 ? FamilySpace.S1 + line : 0);
    }

    /// <summary>The bars of <paramref name="segments"/> over <paramref name="width"/>: every one its track, and its fill where it has one.</summary>
    public static IEnumerable<TimeBar> Bars(IReadOnlyList<TimeSegment> segments, double x, double y, double width, double height, double gap, TimePart part)
    {
        ArgumentNullException.ThrowIfNull(segments);
        var boxes = Boxes(segments, width, gap);
        for (var i = 0; i < segments.Count; i++)
        {
            var (from, to) = boxes[i];
            yield return new TimeBar(new GraphBox(x + from, y, to - from, height), ColourRole.Track, 1, part);
            var filled = Math.Round((to - from) * Math.Clamp(segments[i].Filled, 0, 1));
            if (segments[i].Tone != TimeTone.Ahead && filled > 0)
            {
                var role = segments[i].Tone == TimeTone.Off ? ColourRole.TextTertiary : ColourRole.Accent;
                yield return new TimeBar(new GraphBox(x + from, y, filled, height), role, segments[i].Tone == TimeTone.Past ? FamilyShape.SecondShade : 1, part) { Fill = true };
            }
        }
    }

    /// <summary>The labels of the first wording that stays apart, else of the last with those in the way left out.</summary>
    public static IEnumerable<TimeText> Labels(TimeStrip strip, double x, double y, double width, TimeMeasures m)
    {
        ArgumentNullException.ThrowIfNull(strip);
        ArgumentNullException.ThrowIfNull(m);
        if (strip.Labels.Count == 0)
        {
            return [];
        }

        var segments = Boxes(strip.Segments, width, Gap);
        var laid = strip.Labels.Select(l => Lay(l, segments, width, m)).ToList();
        var chosen = laid.FindIndex(labels => Clear(labels, Apart, width));
        var placed = chosen >= 0 ? laid[chosen] : Thinned(laid[^1], width);
        var line = m.Line(FamilyType.CaptionSize);
        return placed.Select(p => new TimeText(p.Label.Text, FamilyType.CaptionSize, false, p.Label.Role, new GraphBox(x + p.From, y, p.To - p.From, line), TimeAlign.Start, TimePart.StripLabel));
    }

    /// <summary>[S-21519] Whether <paramref name="strip"/> stands whole in <paramref name="width"/>: its sentence, or every segment as wide as it is high with a wording that says all its labels or both ends of the span.</summary>
    public static bool Stands(TimeStrip strip, double width, TimeMeasures m)
    {
        ArgumentNullException.ThrowIfNull(strip);
        ArgumentNullException.ThrowIfNull(m);
        if (strip.Says is { } says)
        {
            return m.Wide(says, FamilyType.CaptionSize, false) <= width;
        }

        if (strip.Segments.Count == 0 || width - (Gap * (strip.Segments.Count - 1)) < strip.Segments.Count * FamilyShape.Track)
        {
            return false;
        }

        if (strip.Labels.Count == 0)
        {
            return true;
        }

        var segments = Boxes(strip.Segments, width, Gap);
        var laid = strip.Labels.Select(l => Lay(l, segments, width, m)).ToList();
        if (laid.Exists(l => l.Count > 0 && Clear(l, Apart, width)))
        {
            return true;
        }

        var last = laid[^1];
        return strip.Labels[^1].At != TimeLabelsAt.Middle && last.Count > 1 && Thinned(last, width) is { Count: > 1 } kept && kept[0] == last[0] && kept[^1] == last[^1];
    }

    private readonly record struct Placed(TimeLabel Label, double From, double To);

    /// <summary>Each segment's start and end, whole DIPs; one too short for a DIP keeps one.</summary>
    private static (double From, double To)[] Boxes(IReadOnlyList<TimeSegment> segments, double width, double gap)
    {
        var whole = segments.Sum(s => Math.Max(0, s.Length));
        var room = Math.Max(0, width - (gap * Math.Max(0, segments.Count - 1)));
        var boxes = new (double, double)[segments.Count];
        var (at, before) = (0.0, 0.0);
        for (var i = 0; i < segments.Count; i++)
        {
            before += Math.Max(0, segments[i].Length);
            var end = whole > 0 ? Math.Round(room * before / whole) + (gap * i) : 0;
            boxes[i] = (Math.Min(at, width), Math.Min(Math.Max(at + 1, end), Math.Max(width, 0)));
            at = boxes[i].Item2 + gap;
        }

        return boxes;
    }

    private static List<Placed> Lay(TimeLabels labels, (double From, double To)[] segments, double width, TimeMeasures m)
    {
        var placed = new List<Placed>();
        var count = labels.Labels.Count;
        for (var i = 0; i < count; i++)
        {
            var label = labels.Labels[i];
            if (label.Text.Length == 0 || (labels.At is TimeLabelsAt.Middle or TimeLabelsAt.Span && (i >= segments.Length || segments[i].To - segments[i].From < labels.LeastSegment)))
            {
                continue;
            }

            var wide = m.Wide(label.Text, FamilyType.CaptionSize, false);
            var middle = labels.At switch
            {
                TimeLabelsAt.Middle or TimeLabelsAt.Span => (segments[i].From + segments[i].To) / 2,
                TimeLabelsAt.Edges => count > 1 ? width * i / (count - 1) : 0,
                _ => i == 0 ? 0 : width,
            };
            var from = labels.At != TimeLabelsAt.Middle && i == 0 ? 0 : labels.At != TimeLabelsAt.Middle && i == count - 1 ? width - wide : Math.Round(middle - (wide / 2));

            // A label wider than its short segment at an end keeps inside the strip.
            from = Math.Max(0, Math.Min(from, width - wide));
            placed.Add(new Placed(label, from, from + wide));
        }

        return placed;
    }

    private static bool Clear(List<Placed> labels, double apart, double width)
    {
        for (var i = 0; i < labels.Count; i++)
        {
            if (labels[i].To > width || (i > 0 && labels[i].From < labels[i - 1].To + apart))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The first and the last stay; of the others those that touch neither the one before nor the last.</summary>
    private static List<Placed> Thinned(List<Placed> labels, double width)
    {
        var kept = new List<Placed>();
        for (var i = 0; i < labels.Count; i++)
        {
            var last = labels[^1];
            var free = kept.Count == 0 || labels[i].From >= kept[^1].To + LeastApart;
            if (labels[i].To <= width && free && (i == labels.Count - 1 || labels[i].To + LeastApart <= last.From))
            {
                kept.Add(labels[i]);
            }
        }

        // Not even the two ends stand apart: the last alone.
        return kept.Count == 0 && labels.Count > 0 && labels[^1].To <= width ? [labels[^1]] : kept;
    }
}
