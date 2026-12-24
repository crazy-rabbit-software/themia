using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Widget.AirQuality;

/// <summary>A stretch of the curve in one colour.</summary>
public sealed record AirStretch(ColourRole Role, IReadOnlyList<ChartPoint> Spots);

/// <summary>
/// [S-21236] The coming hours' index as a curve <paramref name="Width"/> wide over a base <paramref name="Base"/> down, pure: its
/// whole line for the wash, its stretches (quiet, for a course that is only forecast; caution past the last fine band, critical past the fourth, each cut exactly
/// where it crosses the edge), how high the fine bands end and where each midnight stands.
/// </summary>
public sealed record AirCurve(double Width, double Base, IReadOnlyList<ChartPoint> Line, IReadOnlyList<AirStretch> Stretches, double Limit, IReadOnlyList<(double X, DayOfWeek Day)> Midnights)
{
    /// <summary>The hours drawn: a little under three days in a narrow card, about three and a half in any other.</summary>
    public const int NarrowHours = 64, WideHours = 88;

    /// <summary>The width from which the longer stretch is drawn.</summary>
    public const double WideFrom = 260;

    /// <summary>The scale's two ends as shares of the last fine index (5 and 52 of the European index's 40): the line never lies on the axis, and the limit always has room over it.</summary>
    public const double LeastShare = 5 / 40.0, MostShare = 52 / 40.0;

    /// <summary>The index the fine bands end at: 40, on the US index 100.</summary>
    public static double LimitOf(AirQualityScale scale) => AirQualityRules.Breakpoints(scale)[(int)AirBand.Second];

    /// <summary>The colour of a forecast course while the air stays fine: quiet, the accent is for now (the group's rule).</summary>
    public const ColourRole Course = ColourRole.TextSecondary;

    /// <summary>[S-21236] Where the dot at now stands: the course begins at it, for before now there is none.</summary>
    public ChartPoint Now => Line[0];

    /// <summary>The dot's half: how far in from the edge its middle is, so that it is whole.</summary>
    public const double DotReach = FamilySpace.S2 / 2;

    /// <summary>
    /// [S-21236] The axis: "Now" and each midnight's day where it has its room, and the midnights that get a tick, those with their day's
    /// name alone: a tick with no name says nothing.
    /// </summary>
    public (IReadOnlyList<AnswerLabel> Labels, IReadOnlyList<double> Ticks) Axis(string now, Func<DayOfWeek, string> name, AnswerMeasure measure, double inset)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(measure);
        var named = Midnights
            .Select(m => (m.X, Label: new AnswerLabel(m.X + FamilySpace.S1, name(m.Day), AnswerAnchor.Start)))
            .Where(m => m.Label.At + measure(m.Label.Text, AnswerType.Caption) + inset <= Width)
            .ToList();
        IReadOnlyList<AnswerLabel> labels = [.. AnswerAxis.Lay([new(0, now, AnswerAnchor.Start, Now: true), .. named.Select(m => m.Label)], Width, measure, inset).Select(b => b.Label)];
        return (labels, [.. named.Where(m => labels.Contains(m.Label)).Select(m => m.X)]);
    }

    /// <summary>What the limit's word keeps from its hairline.</summary>
    public const double WordGap = 1;

    /// <summary>
    /// [S-21236] Where the limit's word (<paramref name="wide"/>) stands: over its hairline at the start, else at the end where the curve is
    /// over the limit there, else under it the same way where the curve is over it at both; null: no room, and then no hairline either.
    /// </summary>
    public (AnswerAnchor Side, double Top)? WordAt(double inset, double wide)
    {
        var tall = AnswerType.Caption.LineHeight;
        var end = inset + wide + FamilyShape.Stroke;
        if (wide + (2 * inset) > Width)
        {
            return null;
        }

        foreach (var (over, top) in new[] { (true, Limit - tall - WordGap), (false, Limit + WordGap) })
        {
            bool Free(double from, double to) => Stretches.Where(s => (s.Role != Course) == over).All(s => s.Spots[^1].X <= from || s.Spots[0].X >= to);
            if (top >= 0 && top + tall <= Base && (Free(0, end) ? AnswerAnchor.Start : Free(Width - end, Width) ? AnswerAnchor.End : (AnswerAnchor?)null) is { } side)
            {
                return (side, top);
            }
        }

        return null;
    }

    /// <summary>The curve of <paramref name="hours"/> on <paramref name="scale"/>; null with fewer than two of them or no room.</summary>
    public static AirCurve? Of(AirQualityScale scale, IReadOnlyList<AirPoint> hours, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(hours);
        IReadOnlyList<AirPoint> drawn = [.. hours.Take(width < WideFrom ? NarrowHours : WideHours)];
        if (drawn.Count < 2 || width <= DotReach || height <= FamilySpace.S1)
        {
            return null;
        }

        var edges = AirQualityRules.Breakpoints(scale);
        var limit = LimitOf(scale);
        var least = limit * LeastShare;
        var most = Math.Max(limit * MostShare, drawn.Max(h => h.Index));
        double Down(double index) => height - (Math.Clamp((index - least) / (most - least), 0, 1) * (height - FamilySpace.S1));

        // By the clock, not by the count: an hour the answer left out leaves its room.
        var first = drawn[0].At;
        var span = (drawn[^1].At - first).TotalHours;
        double Across(DateTime at) => DotReach + ((at - first).TotalHours / span * (width - DotReach));
        List<ChartPoint> line = [.. drawn.Select(h => new ChartPoint(Across(h.At), Down(h.Index)))];

        List<(double X, DayOfWeek Day)> midnights = [];
        for (var day = first.Date.AddDays(1); day <= drawn[^1].At; day = day.AddDays(1))
        {
            midnights.Add((Across(day), day.DayOfWeek));
        }

        return new AirCurve(width, height, line, Coloured(line, Down(limit), Down(edges[(int)AirBand.Fourth])), Down(limit), midnights);
    }

    /// <summary>The line cut where it crosses the caution edge and the critical one (a smaller y is a higher index).</summary>
    private static IReadOnlyList<AirStretch> Coloured(List<ChartPoint> line, double caution, double critical)
    {
        ColourRole RoleOf(double y) => y < critical ? ColourRole.Critical : y < caution ? ColourRole.Caution : Course;
        List<AirStretch> stretches = [];
        List<ChartPoint> run = [line[0]];
        ColourRole? role = null;
        for (var i = 1; i < line.Count; i++)
        {
            var (from, to) = (line[i - 1], line[i]);
            var cuts = new[] { caution, critical }
                .Where(edge => (from.Y - edge) * (to.Y - edge) < 0)
                .Select(edge => new ChartPoint(from.X + ((edge - from.Y) / (to.Y - from.Y) * (to.X - from.X)), edge))
                .OrderBy(cut => cut.X);
            foreach (var next in cuts.Append(to))
            {
                var here = RoleOf((run[^1].Y + next.Y) / 2);
                if (role is { } was && was != here)
                {
                    stretches.Add(new AirStretch(was, run));
                    run = [run[^1]];
                }

                role = here;
                run.Add(next);
            }
        }

        stretches.Add(new AirStretch(role!.Value, run));
        return stretches;
    }
}

/// <summary>[S-21237] The six bands as a row of marks, only the current one lit.</summary>
public static class AirMarks
{
    /// <summary>A mark's height and the room between two.</summary>
    public const double Height = FamilyShape.Track, Gap = 2;

    /// <summary>Each mark's left edge and width in <paramref name="width"/>, and its colour: the band's for the current one, the rail's (null) else.</summary>
    public static IReadOnlyList<(double X, double Width, ColourRole? Lit)> Of(AirBand band, double width)
    {
        var count = Enum.GetValues<AirBand>().Length;
        var each = Math.Max(0, (width - (Gap * (count - 1))) / count);
        return [.. Enumerable.Range(0, count).Select(i => (i * (each + Gap), each, i == (int)band ? AirQualityRules.ArcRole(AirQualityRules.Tone(band)) : (ColourRole?)null))];
    }
}
