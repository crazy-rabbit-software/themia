using Themia.Sdk.Items;

namespace Themia.Sdk.Kit;

/// <summary>[S-6717] A point of a chart's line, in the band's own DIPs.</summary>
public readonly record struct ChartPoint(double X, double Y);

/// <summary>
/// [S-18696] One segment of a bar cut in segments: its share of the bar's length, how much of it is filled (0..1), its fill's role.
/// </summary>
public readonly record struct BarSegment(double Share, double Fill, ColourRole Role);

/// <summary>[S-18696] A segment laid along its bar: where it starts, how long it is, how much of that is filled, its fill's role.</summary>
public readonly record struct BarSegmentRect(double Left, double Width, double Filled, ColourRole Role);

/// <summary>
/// [S-6717] The Chart block: one series in the accent at 2 with a 16 % wash under it, a second series
/// tertiary; Caution or Critical stand in for the accent only while the reading is over its threshold.
/// A meter is a 4 track (round) with an accent fill (along its length or up a column), a ring of stroke 2
/// over its track (a gauge is the gauge base's own arc). Axis
/// labels are Caption tertiary, at the two ends at most. A history band runs edge to edge at the
/// card's bottom and takes what the Readout leaves; rings and bars grow with the box but keep their
/// stroke and track.
/// </summary>
public static class ChartRules
{
    /// <summary>
    /// The role of a reading's series: Critical at or past <paramref name="critical"/>, Caution at or
    /// past <paramref name="caution"/>, the accent below (no threshold, always the accent). No green: a
    /// healthy reading is the accent ([S-6706]).
    /// </summary>
    public static ColourRole Role(double reading, double? caution = null, double? critical = null)
    {
        if (critical is { } bad && reading >= bad)
        {
            return ColourRole.Critical;
        }

        return caution is { } warn && reading >= warn ? ColourRole.Caution : ColourRole.Accent;
    }

    /// <summary>
    /// The line through <paramref name="values"/> (each 0..1, clamped; not finite is 0) across a band
    /// <paramref name="width"/> × <paramref name="height"/>: evenly spaced, the stroke kept inside the
    /// band (a 0 sits half a stroke above the bottom, a 1 half a stroke under the top). Fewer than two
    /// values draw no line.
    /// </summary>
    public static IReadOnlyList<ChartPoint> Line(IReadOnlyList<double> values, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count < 2 || !(width > 0) || !(height > 0))
        {
            return [];
        }

        var points = new ChartPoint[values.Count];
        for (var i = 0; i < values.Count; i++)
        {
            points[i] = new ChartPoint(i * width / (values.Count - 1), Y(values[i], height));
        }

        return points;
    }

    /// <summary>
    /// The height in a band <paramref name="height"/> tall at which a value (0..1, clamped; not finite
    /// is 0) is drawn: the stroke kept inside the band, so 0, 1 and the newest point are never cut in
    /// half at its edge.
    /// </summary>
    public static double Y(double fraction, double height)
    {
        var v = double.IsFinite(fraction) ? Math.Clamp(fraction, 0, 1) : 0;
        return height - (v * Math.Max(0, height - FamilyShape.Stroke)) - (FamilyShape.Stroke / 2);
    }

    /// <summary>
    /// A bar's fill on a track <paramref name="width"/> wide, from <paramref name="from"/> to
    /// <paramref name="to"/> (fractions, clamped and put in order): its left edge and width.
    /// </summary>
    public static (double Left, double Width) Bar(double width, double to, double from = 0)
    {
        if (!(width > 0))
        {
            return (0, 0);
        }

        var a = Math.Clamp(double.IsFinite(from) ? from : 0, 0, 1);
        var b = Math.Clamp(double.IsFinite(to) ? to : 0, 0, 1);
        var (lo, hi) = a <= b ? (a, b) : (b, a);
        return (lo * width, (hi - lo) * width);
    }

    /// <summary>
    /// [S-24200] A bar as drawn: its track (none at no strength) and what is filled from <paramref name="from"/> to <paramref name="to"/>, cut out of the track's shape. A range
    /// with a start of its own is a dot at least.
    /// </summary>
    public static IReadOnlyList<BarPiece> Drawn(GraphBox box, double radius, double to, double from, ColourRole role, double strength, bool upright, (ColourRole Role, double Strength) track)
    {
        var (length, thick) = upright ? (box.Height, box.Width) : (box.Width, box.Height);
        var (left, width) = Bar(length, to, from);
        var (start, end) = (left, left > 0 ? left + width : BarPiece.Reach(length, length > 0 ? width / length : 0));
        if (left > 0 && width < thick)
        {
            start = Math.Clamp(left + ((width - thick) / 2), 0, Math.Max(0, length - thick));
            end = Math.Min(length, start + thick);
        }

        var pieces = new List<BarPiece>(2);
        if (track.Strength > 0)
        {
            pieces.Add(new(box, track.Role, track.Strength) { Radius = radius, Upright = upright });
        }

        if (end > start)
        {
            pieces.Add(BarPiece.Filled(box, radius, start, end, role, strength, upright));
        }

        return pieces;
    }

    /// <summary>[S-18696] A bar's segments as drawn: a round track each, and what of it is filled.</summary>
    public static IReadOnlyList<BarPiece> Drawn(GraphBox box, IReadOnlyList<BarSegment> segments)
    {
        var pieces = new List<BarPiece>();
        foreach (var rect in Segments(box.Width, segments))
        {
            var own = new GraphBox(box.X + rect.Left, box.Y, rect.Width, box.Height);
            pieces.AddRange(Drawn(own, box.Height / 2, rect.Width > 0 ? rect.Filled / rect.Width : 0, 0, rect.Role, 1, upright: false, (ColourRole.Track, 1)));
        }

        return pieces;
    }

    /// <summary>[S-18696] Between two segments of a bar: the family's least space.</summary>
    public const double SegmentGap = FamilySpace.S1;

    /// <summary>
    /// [S-18696] [S-8115] The segments along a bar <paramref name="width"/> long: the gaps taken first, the rest shared by the
    /// segments' shares, the first on the bar's start and the last on its end; a bar too short for its gaps lays them touching.
    /// </summary>
    public static IReadOnlyList<BarSegmentRect> Segments(double width, IReadOnlyList<BarSegment> segments, double gap = SegmentGap)
    {
        ArgumentNullException.ThrowIfNull(segments);
        if (segments.Count == 0 || !(width > 0) || !double.IsFinite(width))
        {
            return [];
        }

        var gaps = gap * (segments.Count - 1);
        if (gaps >= width)
        {
            gap = 0;
            gaps = 0;
        }

        var room = width - gaps;
        var total = segments.Sum(s => Math.Max(0, s.Share));
        var rects = new BarSegmentRect[segments.Count];
        var left = 0.0;
        for (var i = 0; i < segments.Count; i++)
        {
            // The last ends on the bar's end exactly, whatever the shares add up to.
            var share = total > 0 ? Math.Max(0, segments[i].Share) / total : 1.0 / segments.Count;
            var w = i == segments.Count - 1 ? Math.Max(0, width - left) : room * share;
            var fill = double.IsFinite(segments[i].Fill) ? Math.Clamp(segments[i].Fill, 0, 1) : 0;
            rects[i] = new BarSegmentRect(left, w, w * fill, segments[i].Role);
            left += w + gap;
        }

        return rects;
    }

    /// <summary>A ring's sweep in degrees for <paramref name="fraction"/> (clamped; not finite is none), from twelve, clockwise.</summary>
    public static double Sweep(double fraction) => double.IsFinite(fraction) ? Math.Clamp(fraction, 0, 1) * 360 : 0;

    /// <summary>
    /// [S-6717] The box a ring's figure stands in, centred in its hole: three quarters of the hole wide
    /// and half of it tall (the hole is the ring less its stroke either side), so a readout set in it
    /// clears the arc on every side.
    /// </summary>
    public static (double Width, double Height) Hole(double ring)
    {
        var hole = Math.Max(0, ring - (2 * FamilyShape.Stroke));
        return (hole * 0.75, hole / 2);
    }
}
