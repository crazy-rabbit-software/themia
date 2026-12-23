using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>A point of the forecast curve, in DIPs from the chart's top-left corner.</summary>
public readonly record struct CurvePoint(double X, double Y);

/// <summary>One cubic Bézier piece of a curve: from the previous piece's end (or the run's start) to <see cref="End"/>.</summary>
public readonly record struct CurveSegment(CurvePoint Control1, CurvePoint Control2, CurvePoint End);

/// <summary>
/// An unbroken stretch of the curve: the days in a row that have a value. A day without one breaks
/// the curve rather than being drawn through ([S-6164]); a run of one day is a dot.
/// </summary>
/// <param name="FirstDay">The index of the run's first day.</param>
/// <param name="Start">Where it starts.</param>
/// <param name="Segments">The pieces after <see cref="Start"/>, one per following day.</param>
public sealed record CurveRun(int FirstDay, CurvePoint Start, IReadOnlyList<CurveSegment> Segments);

/// <summary>[S-20742] How much of the temperature curve a box holds, the richest first.</summary>
public enum ForecastCurveForm
{
    /// <summary>The days, their skies, the highs and the lows, the rain under them.</summary>
    Full,

    /// <summary>The same without the rain.</summary>
    Temperatures,

    /// <summary>The days, their skies and the highs.</summary>
    Highs,

    /// <summary>The days and the highs.</summary>
    Line,

    /// <summary>[S-20748] The days under each other, each its name over its high: a column too narrow for two of the curve's.</summary>
    Column,

    /// <summary>Today alone, as an item: no box for a curve or for three days.</summary>
    Today,
}

/// <summary>What the temperature-curve style draws at one size ([S-6164]).</summary>
/// <param name="Form">[S-20742] The form the box holds; the three parts below follow it.</param>
/// <param name="Days">How many days are shown: the first ones, as many as have a column's width.</param>
/// <param name="ColumnWidth">Each day's column; a day's point sits on its middle.</param>
/// <param name="Icon">The sky's glyph under each day's label.</param>
/// <param name="Low">The lows as a second line, under the highs.</param>
/// <param name="Precipitation">The precipitation under each column.</param>
/// <param name="ChartHeight">The chart's band: the lines and the figures over and under them.</param>
public sealed record ForecastCurvePlan(ForecastCurveForm Form, int Days, double ColumnWidth, bool Icon, bool Low, bool Precipitation, double ChartHeight)
{
    /// <summary>Where the warmest point sits in the band: under its figure's Caption line, the stroke kept inside.</summary>
    public double Top => FamilyType.Caption.LineHeight + (FamilyShape.Stroke / 2);

    /// <summary>Where the coldest point sits: over the lows' figures when they are drawn, the stroke kept inside.</summary>
    public double Bottom => ChartHeight - (Low ? FamilyType.Caption.LineHeight : 0) - (FamilyShape.Stroke / 2);
}

/// <summary>
/// [S-6164] The forecast's temperature curve: each day's high (and, with the height, its low) as a
/// point on its column's middle, against the range of the days shown, joined by a smooth line that
/// never swings past a day's own value, drawn by the Chart block ([S-6717]). Pure geometry, tested;
/// the view only draws it.
/// </summary>
public static class ForecastCurve
{
    /// <summary>The narrowest column that holds "Today" and "-18°".</summary>
    public const double ColumnMin = 48;

    /// <summary>What the low line adds: its figures' line and the family's gap between the two lines.</summary>
    public static double LowCost => FamilyType.Caption.LineHeight + FamilySpace.S2;

    /// <summary>Between two parts of a column.</summary>
    public const double Gap = FamilySpace.S1;

    /// <summary>Each smooth piece is drawn as this many straight steps (the Chart block draws polylines).</summary>
    public const int StepsPerDay = 12;

    /// <summary>[S-11146] A new card's column a day.</summary>
    public const double ColumnStart = 56;

    /// <summary>[S-11146] [S-6755] What the chart writes besides its lines: the highs' figures over them and the lows' under them, a Caption line each.</summary>
    public const double Figures = 2 * FamilyType.CaptionLine;

    /// <summary>[S-11146] [S-6755] The chart (the lines and their figures) of a new card: the one band (<see cref="ChartSizing"/>) and its figures.</summary>
    public const double ChartStart = ChartSizing.BandNatural + Figures;

    /// <summary>[S-20742] The least height between the warmest and the coldest point: a rise and a fall still read (<see cref="Themia.Sdk.Items.GraphForms.PlotLeast"/>).</summary>
    public const double LinesLeast = Themia.Sdk.Items.GraphForms.PlotLeast;

    /// <summary>[S-20742] The fewest days a curve runs through.</summary>
    public const int LeastDays = 2;

    /// <summary>[S-20748] The fewest days a column stacks; with room for fewer it shows today and its sky.</summary>
    public const int LeastStacked = 3;

    /// <summary>[S-20748] A stacked day at its natural size: its name's line, its high's and the gap to the next day.</summary>
    public static double StackedDay => FamilyType.Caption.LineHeight + FamilyType.Body.LineHeight + FamilySpace.S1;

    /// <summary>[S-20748] What a column of stacked days keeps over the first and under the last.</summary>
    public const double StackedPad = FamilySpace.S2;

    /// <summary>[S-20748] About as wide as a day's name in Caption ("Today"), for a plan made before one is measured.</summary>
    public static double NameWidth => FamilyType.EstimateWidth(FamilyType.Caption, 5);

    /// <summary>[S-20748] What a stacked day <paramref name="name"/> wide is drawn at in a card <paramref name="width"/> wide, at most its natural size.</summary>
    public static double StackedScale(double width, double name)
        => name > 0 ? Math.Min(1, Math.Max(0, width - (2 * FamilySpace.CentredInsetAt(width))) / name) : 1;

    /// <summary>[S-11146] What a column holds besides the chart: the day, the 16 glyph and the rain if on, 4 apart.</summary>
    public static double Parts(bool precipitation, bool icon = true)
        => FamilyType.Body.LineHeight + Gap + (icon ? FamilyShape.Icon + Gap : 0) + (precipitation ? FamilyType.Caption.LineHeight + Gap : 0);

    /// <summary>[S-20742] The height <paramref name="form"/> needs inside the insets: its parts, its figures' lines and the least lines.</summary>
    public static double Need(ForecastCurveForm form)
        => Parts(form == ForecastCurveForm.Full, form != ForecastCurveForm.Line)
            + (FamilyType.Caption.LineHeight * (form <= ForecastCurveForm.Temperatures ? 2 : 1)) + LinesLeast;

    /// <summary>
    /// [S-20742] The days a card <paramref name="width"/> wide runs its curve through: one a <see cref="ColumnStart"/> column in whole
    /// cells, at most every day there is, and two from the width of two <see cref="ColumnMin"/> columns up; 0 where it holds no two.
    /// </summary>
    public static int DaysIn(double width, ItemGrid grid)
    {
        var days = Math.Min(WeatherForecastConfig.MostDays, (int)Math.Floor((width + LayoutMath.Tolerance) / ItemSize.Optimal(ColumnStart, grid)));
        return days >= LeastDays ? days : width >= LeastDays * ColumnMin ? LeastDays : 0;
    }

    /// <summary>
    /// [S-6164] [S-11146] [S-14502] [S-20742] The curve for the box: the days its width holds, their columns sharing it from edge to
    /// edge, none cut; the richest form its height holds, the chart taking what the form's parts leave.
    /// </summary>
    public static ForecastCurvePlan Plan(WidgetArea area, WeatherForecastConfig config, double? name = null)
    {
        ArgumentNullException.ThrowIfNull(config);
        var days = DaysIn(area.Width, area.Grid());
        // The slot is less the top inset already.
        var height = WeatherForecastLayout.ContentHeight(area);
        var form = config.DrawsPrecipitation ? ForecastCurveForm.Full : ForecastCurveForm.Temperatures;
        while (form < ForecastCurveForm.Column && height + LayoutMath.Tolerance < Need(form))
        {
            form++;
        }

        if (days == 0 || form == ForecastCurveForm.Column)
        {
            // [S-20748] No room for two columns side by side: as many days as the height holds under each other.
            // The parts are few and stand in the middle, so the column keeps 8 over and under them, not the inset.
            var room = height + (2 * (FamilySpace.Inset - StackedPad));
            var stacked = days > 0 || FamilyType.Caption.FontSize * StackedScale(area.Width, name ?? NameWidth) + LayoutMath.Tolerance < ScaleFloor.Text
                ? 0 : Math.Min(WeatherForecastConfig.MostDays, (int)Math.Floor((room + LayoutMath.Tolerance) / StackedDay));
            if (stacked >= LeastStacked)
            {
                return new ForecastCurvePlan(ForecastCurveForm.Column, stacked, area.Width, false, false, false, room / stacked);
            }

            return new ForecastCurvePlan(ForecastCurveForm.Today, 1, area.Width, true, true, false, 0);
        }

        var icon = form != ForecastCurveForm.Line;
        var rain = form == ForecastCurveForm.Full;

        // [S-20748] The lines rise no higher than the card is wide: in a tall card the highs and the lows stay one picture, the wash runs on to the foot.
        var chart = Math.Min(height - Parts(rain, icon), Math.Max(ChartStart, area.Width + Figures));
        return new ForecastCurvePlan(form, days, area.Width / days, icon, form <= ForecastCurveForm.Temperatures, rain, chart);
    }

    /// <summary>
    /// [S-20791] The room the curve needs under a title bar: two of its columns, their names, figures and lines. In a smaller card the bar
    /// gives way, as it names the widget and the days are what it is for; the curve has its own forms for that card.
    /// </summary>
    public static Themia.Sdk.Bases.Head.HeadItem Room { get; } = new(LeastDays * ColumnMin, 84, Own: true);

    /// <summary>
    /// The smooth line of a run as straight steps for the Chart block: its start, then
    /// <paramref name="perSegment"/> points along each piece, ending on every day's own point.
    /// </summary>
    public static IReadOnlyList<CurvePoint> Sample(CurveRun run, int perSegment = StepsPerDay)
    {
        ArgumentNullException.ThrowIfNull(run);
        perSegment = Math.Max(1, perSegment);
        var points = new List<CurvePoint>((run.Segments.Count * perSegment) + 1) { run.Start };
        var from = run.Start;

        foreach (var segment in run.Segments)
        {
            for (var k = 1; k <= perSegment; k++)
            {
                var t = (double)k / perSegment;
                var u = 1 - t;
                var x = (u * u * u * from.X) + (3 * u * u * t * segment.Control1.X) + (3 * u * t * t * segment.Control2.X) + (t * t * t * segment.End.X);
                var y = (u * u * u * from.Y) + (3 * u * u * t * segment.Control1.Y) + (3 * u * t * t * segment.Control2.Y) + (t * t * t * segment.End.Y);
                points.Add(k == perSegment ? segment.End : new CurvePoint(x, y));
            }

            from = segment.End;
        }

        return points;
    }

    /// <summary>
    /// [S-16439] A run's line (<paramref name="line"/>, its <see cref="Sample"/>) held out to the plot's edges (owner,
    /// 2026-11-19: "Plot edge to edge", the plot and its fill reach the card's edges): a run that starts on the first day
    /// starts at the left edge at that day's height, one that ends on the last of <paramref name="days"/> ends at the plot's
    /// right edge (<paramref name="end"/>: the days' columns' end, or the card's where it is wider) at its height. A gap in
    /// the days stays a gap. A run of one day held out to an edge is a line too (one day alone: across the whole plot).
    /// </summary>
    public static IReadOnlyList<CurvePoint> Edged(CurveRun run, IReadOnlyList<CurvePoint> line, int days, double end)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(line);
        if (line.Count == 0)
        {
            return line;
        }

        var edged = new List<CurvePoint>(line.Count + 2);
        if (run.FirstDay == 0 && line[0].X > 0)
        {
            edged.Add(line[0] with { X = 0 });
        }

        edged.AddRange(line);
        if (run.FirstDay + run.Segments.Count == days - 1 && line[^1].X < end)
        {
            edged.Add(line[^1] with { X = end });
        }

        return edged;
    }

    /// <summary>
    /// [S-18781] Where a day's figure stands down the chart (WR-20: "Nothing is drawn over text"): a high's box over its line, a
    /// low's under it, clear of the line over the figure's whole width (<paramref name="width"/> about <paramref name="centre"/>),
    /// not only at the day's point: on a steep stretch the line runs higher (or lower) under the figure's edge than at its
    /// middle. The box's foot stands half the stroke over the line's highest point under it (its top half the stroke under
    /// the lowest point, for a low); where no line runs under it, over its own <paramref name="point"/>.
    /// </summary>
    /// <param name="lines">The series' lines as drawn (each run's <see cref="Sample"/>, held out to the edges).</param>
    /// <param name="line">The figure's line height.</param>
    public static double FigureTop(IEnumerable<IReadOnlyList<CurvePoint>> lines, double centre, double width, CurvePoint point, bool above, double line)
    {
        var half = Math.Max(0, width) / 2;
        var reach = Reach(lines, centre - half, centre + half, highest: above);
        var edge = FamilyShape.Stroke / 2;
        return above
            ? Math.Min(point.Y, reach ?? point.Y) - edge - line
            : Math.Max(point.Y, reach ?? point.Y) + edge;
    }

    /// <summary>
    /// [S-18781] The highest (least y, <paramref name="highest"/>) or lowest point of <paramref name="lines"/> between
    /// <paramref name="from"/> and <paramref name="to"/> across, each line straight between its points; null where none runs there.
    /// </summary>
    public static double? Reach(IEnumerable<IReadOnlyList<CurvePoint>> lines, double from, double to, bool highest)
    {
        ArgumentNullException.ThrowIfNull(lines);
        double? best = null;
        void Take(double y) => best = best is not { } held ? y : highest ? Math.Min(held, y) : Math.Max(held, y);
        foreach (var points in lines)
        {
            if (points.Count == 1 && points[0].X >= from && points[0].X <= to)
            {
                Take(points[0].Y);
            }

            for (var k = 0; k + 1 < points.Count; k++)
            {
                var (a, b) = points[k].X <= points[k + 1].X ? (points[k], points[k + 1]) : (points[k + 1], points[k]);
                var lo = Math.Max(from, a.X);
                var hi = Math.Min(to, b.X);
                if (lo > hi)
                {
                    continue;
                }

                var dx = b.X - a.X;
                double At(double x) => dx > 0 ? a.Y + ((b.Y - a.Y) * (x - a.X) / dx) : Math.Min(a.Y, b.Y);
                Take(At(lo));
                Take(At(hi));
                if (dx <= 0)
                {
                    Take(Math.Max(a.Y, b.Y));
                }
            }
        }

        return best;
    }

    /// <summary>
    /// [S-16440] The curve with no forecast to draw (WR-10: "the default values in the graph"): a flat line across the
    /// plot, from its left edge to <paramref name="end"/>, in the band's middle between <paramref name="top"/> and
    /// <paramref name="bottom"/>, never no chart.
    /// </summary>
    public static IReadOnlyList<CurvePoint> Unread(double end, double top, double bottom)
    {
        var y = top + ((bottom - top) / 2);
        return [new CurvePoint(0, y), new CurvePoint(Math.Max(1, end), y)];
    }

    /// <summary>
    /// The range the curves share: the highs' and the lows' together (or the highs' alone without a
    /// low curve), and the temperature now when it is marked ([S-6172]), so the now mark is always on
    /// the chart rather than pinned to its edge. Nothing usable is the range 0..1.
    /// </summary>
    public static (double Coldest, double Warmest) Scale(IEnumerable<double?> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var coldest = double.MaxValue;
        var warmest = double.MinValue;

        foreach (var value in values)
        {
            if (value is { } v && double.IsFinite(v))
            {
                coldest = Math.Min(coldest, v);
                warmest = Math.Max(warmest, v);
            }
        }

        return coldest <= warmest ? (coldest, warmest) : (0, 1);
    }

    /// <summary>Down the chart: the warmest at <paramref name="top"/>, the coldest at <paramref name="bottom"/>, one temperature in the middle.</summary>
    public static double Y(double value, double coldest, double warmest, double top, double bottom)
    {
        var span = warmest - coldest;
        var share = span > 0 && double.IsFinite(span) ? Math.Clamp((warmest - value) / span, 0, 1) : 0.5;
        return top + (share * (bottom - top));
    }

    /// <summary>
    /// Where each day's value sits: across, its column's middle; down, its place between the warmest
    /// (<paramref name="top"/>) and the coldest (<paramref name="bottom"/>) of the range. A range of
    /// one temperature puts every point in the middle. A missing or unusable value is null.
    /// </summary>
    public static IReadOnlyList<CurvePoint?> Points(
        IReadOnlyList<double?> values, double coldest, double warmest, double columnWidth, double top, double bottom)
    {
        ArgumentNullException.ThrowIfNull(values);
        var points = new CurvePoint?[values.Count];

        for (var i = 0; i < values.Count; i++)
        {
            if (values[i] is not { } v || !double.IsFinite(v))
            {
                continue;
            }

            points[i] = new CurvePoint((i + 0.5) * columnWidth, Y(v, coldest, warmest, top, bottom));
        }

        return points;
    }

    /// <summary>
    /// The smooth curve through <paramref name="points"/>: a monotone cubic (Fritsch–Carlson), so
    /// between two days it rises or falls without overshooting either: the top of the curve is a
    /// day's high, never a bump the forecast did not say. A null point breaks it into runs.
    /// </summary>
    public static IReadOnlyList<CurveRun> Smooth(IReadOnlyList<CurvePoint?> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        var runs = new List<CurveRun>();
        var i = 0;

        while (i < points.Count)
        {
            if (points[i] is null)
            {
                i++;
                continue;
            }

            var first = i;
            var run = new List<CurvePoint>();
            while (i < points.Count && points[i] is { } p)
            {
                run.Add(p);
                i++;
            }

            runs.Add(new CurveRun(first, run[0], Segments(run)));
        }

        return runs;
    }

    private static List<CurveSegment> Segments(List<CurvePoint> p)
    {
        var n = p.Count;
        var segments = new List<CurveSegment>(Math.Max(0, n - 1));
        if (n < 2)
        {
            return segments;
        }

        // Secant slopes, then tangents: the mean of the neighbours where they agree in sign, flat
        // at a turn, limited so no piece leaves the box its two ends span.
        var slope = new double[n - 1];
        for (var k = 0; k < n - 1; k++)
        {
            var dx = p[k + 1].X - p[k].X;
            slope[k] = dx > 0 ? (p[k + 1].Y - p[k].Y) / dx : 0;
        }

        var tangent = new double[n];
        tangent[0] = slope[0];
        tangent[n - 1] = slope[n - 2];
        for (var k = 1; k < n - 1; k++)
        {
            tangent[k] = slope[k - 1] * slope[k] <= 0 ? 0 : (slope[k - 1] + slope[k]) / 2;
        }

        for (var k = 0; k < n - 1; k++)
        {
            if (slope[k] == 0)
            {
                tangent[k] = 0;
                tangent[k + 1] = 0;
                continue;
            }

            var a = tangent[k] / slope[k];
            var b = tangent[k + 1] / slope[k];
            var h = (a * a) + (b * b);
            if (h > 9)
            {
                var t = 3 / Math.Sqrt(h);
                tangent[k] = t * a * slope[k];
                tangent[k + 1] = t * b * slope[k];
            }
        }

        for (var k = 0; k < n - 1; k++)
        {
            var third = (p[k + 1].X - p[k].X) / 3;
            segments.Add(new CurveSegment(
                new CurvePoint(p[k].X + third, p[k].Y + (tangent[k] * third)),
                new CurvePoint(p[k + 1].X - third, p[k + 1].Y - (tangent[k + 1] * third)),
                p[k + 1]));
        }

        return segments;
    }
}
