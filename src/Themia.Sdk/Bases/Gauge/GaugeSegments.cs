using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Gauge;

/// <summary>
/// [S-18660] One segment of the gauge's arc (owner, 2026-12-09, WR-36: "the arcs should also have the option to have
/// segments, those segments should for example show the air quality segments, they are optional though and can also be
/// colored"): a range of the share, <paramref name="From"/>..<paramref name="To"/> (0..1), and its colour role; none is the
/// neutral track.
/// </summary>
public readonly record struct GaugeSegment(double From, double To, ColourRole? Role = null);

/// <summary>One stretch of the track as drawn, in degrees on the ring (<see cref="GaugeLayout.Start"/> clockwise), its ends round where they are the arc's own.</summary>
public readonly record struct GaugeSpan(double From, double To, ColourRole? Role, bool RoundStart, bool RoundEnd);

/// <summary>
/// [S-18660] [S-18661] The gauge's segments, pure: the list a widget gives checked (in order, no overlap, inside 0..1), the
/// track cut into them with a gap of whole device pixels between two, which segment a share is in, and the value's arc cut
/// into the same segments, each stretch in its own segment's colour (owner, 2026-12-10, WR-43: "the gauge should always show
/// the segments, when the value is over the segment value as well"; "the gauge should only show inside of the segment with
/// the given color, not all of the segements in the max segment color").
/// </summary>
public static class GaugeSegments
{
    /// <summary>
    /// [S-18660] <paramref name="segments"/> as the gauge takes them: each a range inside 0..1 with its end past its start,
    /// in order, none overlapping the next (touching is fine). Anything else is the widget's bug: it throws.
    /// </summary>
    public static IReadOnlyList<GaugeSegment> Checked(IReadOnlyList<GaugeSegment>? segments)
    {
        if (segments is null || segments.Count == 0)
        {
            return [];
        }

        var last = 0.0;
        foreach (var s in segments)
        {
            if (!double.IsFinite(s.From) || !double.IsFinite(s.To) || s.From < last || s.To <= s.From || s.To > 1)
            {
                throw new ArgumentException($"gauge segments must be in order inside 0..1 without overlap: {s.From}..{s.To} after {last}", nameof(segments));
            }

            last = s.To;
        }

        return segments;
    }

    /// <summary>
    /// [S-18660] The whole track as segments: <paramref name="segments"/> (checked) and the neutral track in every stretch
    /// they leave open, so the track is always the whole arc. None given: one neutral segment, the plain track.
    /// </summary>
    public static IReadOnlyList<GaugeSegment> Whole(IReadOnlyList<GaugeSegment>? segments)
    {
        var given = Checked(segments);
        var whole = new List<GaugeSegment>(given.Count * 2 + 1);
        var at = 0.0;
        foreach (var s in given)
        {
            if (s.From > at)
            {
                whole.Add(new GaugeSegment(at, s.From));
            }

            whole.Add(s);
            at = s.To;
        }

        if (at < 1)
        {
            whole.Add(new GaugeSegment(at, 1));
        }

        return whole;
    }

    /// <summary>
    /// [S-18661] Which of the <see cref="Whole"/> track's segments <paramref name="share"/> is in: a share on a boundary
    /// belongs to the upper segment, 1 (and past it) to the last, under 0 or not finite to the first.
    /// </summary>
    public static int At(IReadOnlyList<GaugeSegment> whole, double share)
    {
        ArgumentNullException.ThrowIfNull(whole);
        var s = double.IsFinite(share) ? Math.Clamp(share, 0, 1) : 0;
        var at = 0;
        for (var i = 1; i < whole.Count; i++)
        {
            if (whole[i].From <= s)
            {
                at = i;
            }
        }

        return at;
    }

    /// <summary>
    /// [S-18661] The role at the value's tip: the one the fill states where it states one (no reading: the disabled role),
    /// else the colour of the segment <paramref name="share"/> is in, the accent on a neutral one and without segments.
    /// </summary>
    public static ColourRole ArcRole(IReadOnlyList<GaugeSegment>? segments, double share, ColourRole? stated)
    {
        if (stated is { } role)
        {
            return role;
        }

        var whole = Whole(segments);
        return whole[At(whole, share)].Role ?? ColourRole.Accent;
    }

    /// <summary>
    /// [S-19681] The value's text role (owner, 2026-12-16, WR-100: "also show the value in the gauge color if it is in a special
    /// segment like the yellow or red segment. dont show it in primary color when it is in the normal range"): the colour of
    /// the value arc's tip where that is a warning (<see cref="Warns"/>: Caution, Critical), else the plain text colour, never
    /// the accent. The tip is the last stretch <see cref="Value"/> draws, so a share on a boundary is the lower segment's, as
    /// its arc is; no stretch (share 0) the first segment's. <paramref name="stated"/> is the arc's role where the fill states
    /// one (a kind's own pressure without segments). No reading (null, not finite): the disabled role.
    /// </summary>
    public static ColourRole TextRole(IReadOnlyList<GaugeSegment>? segments, double? share, ColourRole? stated)
    {
        if (share is not { } s || !double.IsFinite(s))
        {
            return ColourRole.TextDisabled;
        }

        var spans = Value(segments, s, 0, stated);
        var tip = spans.Count > 0 ? spans[^1].Role ?? ColourRole.Accent : ArcRole(segments, 0, stated);
        return Warns(tip) ? tip : ColourRole.TextPrimary;
    }

    /// <summary>[S-19681] Whether <paramref name="role"/> is a warning colour the gauge's value takes: Caution or Critical.</summary>
    public static bool Warns(ColourRole role) => role is ColourRole.Caution or ColourRole.Critical;

    /// <summary>
    /// [S-18661] The gap between two segments in degrees on a ring of <paramref name="radius"/> (the stroke's middle), the
    /// face drawn at <paramref name="pixels"/> device pixels a DIP: <see cref="GaugeLayout.Gap"/> rounded to whole device
    /// pixels, never under one.
    /// </summary>
    public static double GapDegrees(double radius, double pixels)
    {
        if (radius <= 0 || !double.IsFinite(pixels) || pixels <= 0)
        {
            return 0;
        }

        var dip = Math.Max(1, Math.Round(GaugeLayout.Gap * pixels, MidpointRounding.AwayFromZero)) / pixels;
        return 2 * Math.Asin(Math.Min(1, dip / (2 * radius))) * 180 / Math.PI;
    }

    /// <summary>
    /// [S-18661] The track as drawn: each segment of the <see cref="Whole"/> track over its share of the sweep, cut back by
    /// half of <paramref name="gap"/> degrees at each end that meets another (flat there), round at the arc's own two ends.
    /// </summary>
    public static IReadOnlyList<GaugeSpan> Track(IReadOnlyList<GaugeSegment>? segments, double gap)
    {
        var whole = Whole(segments);
        var half = Math.Max(0, gap) / 2;
        var spans = new List<GaugeSpan>(whole.Count);
        for (var i = 0; i < whole.Count; i++)
        {
            var (first, last) = (i == 0, i == whole.Count - 1);
            var from = GaugeLayout.Angle(whole[i].From) + (first ? 0 : half);
            var to = GaugeLayout.Angle(whole[i].To) - (last ? 0 : half);
            if (to > from)
            {
                spans.Add(new GaugeSpan(from, to, whole[i].Role, first, last));
            }
        }

        return spans;
    }

    /// <summary>
    /// [S-18663] The value's arc as drawn (WR-43): the <see cref="Track"/>'s stretches up to <paramref name="share"/>, each in
    /// its own segment's colour (the accent on a neutral one and without segments; <paramref name="stated"/> on all of them
    /// where the fill states a role), cut by the same gaps, so the segments show under the value too. The last stretch ends
    /// at the value, round there; a value that ends in a gap ends flat at the segment before it. No reading, or none: nothing.
    /// </summary>
    public static IReadOnlyList<GaugeSpan> Value(IReadOnlyList<GaugeSegment>? segments, double share, double gap, ColourRole? stated = null)
    {
        if (!double.IsFinite(share) || share <= 0)
        {
            return [];
        }

        var end = GaugeLayout.Angle(share);
        var spans = new List<GaugeSpan>();
        foreach (var span in Track(segments, gap))
        {
            if (span.From >= end)
            {
                break;
            }

            var tip = end <= span.To;
            spans.Add(new GaugeSpan(span.From, tip ? end : span.To, stated ?? span.Role ?? ColourRole.Accent, span.RoundStart, tip || span.RoundEnd));
        }

        return spans;
    }
}
