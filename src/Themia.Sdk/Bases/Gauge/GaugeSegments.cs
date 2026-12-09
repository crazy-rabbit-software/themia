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
/// track cut into them with a gap of whole device pixels between two, which segment a share is in and the colour the value
/// arc takes there (owner, 2026-12-09, WR-37: "the color of the gauge should then change to show the color of the segment
/// the value is currently in").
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
    /// [S-18661] The value arc's role: the one the fill states where it states one (no reading: the disabled role), else the
    /// colour of the segment <paramref name="share"/> is in, the accent on a neutral one and without segments.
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
}
