using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Xunit;
using static Themia.Core.Tests.StyleTiers;

namespace Themia.Widget.WeatherForecast.Tests;

/// <summary>
/// [S-6164] The temperature curve style. Moved with the widget from Core's WeatherStylesTests,
/// unchanged in what they assert.
/// </summary>
public sealed class ForecastCurveTests
{
    [Fact]
    public void S6164_the_warmest_day_is_at_the_top_and_the_coldest_at_the_bottom_on_its_column_s_middle()
    {
        var points = ForecastCurve.Points([10, 20, 15], 10, 20, 50, 4, 104);

        Assert.Equal(new CurvePoint(25, 104), points[0]);
        Assert.Equal(new CurvePoint(75, 4), points[1]);
        Assert.Equal(new CurvePoint(125, 54), points[2]);
    }

    [Fact]
    public void S18781_a_figure_clears_its_line_over_its_whole_width_on_a_steep_stretch()
    {
        // WR-20: three days steeply up: the highs' line under the middle day's figure runs higher at the figure's right edge
        // than at the day's point. Before, the figure stood over its point alone and the line ran into its digits' feet.
        var highs = ForecastCurve.Points([10, 14, 20], 10, 20, 56, 20, 120);
        var run = ForecastCurve.Smooth(highs).Single();
        IReadOnlyList<CurvePoint>[] lines = [ForecastCurve.Edged(run, ForecastCurve.Sample(run), 3, 168)];
        var point = highs[1]!.Value;
        const double width = 24, line = 16;

        var top = ForecastCurve.FigureTop(lines, point.X, width, point, above: true, line);
        var foot = top + line;
        var highest = ForecastCurve.Reach(lines, point.X - (width / 2), point.X + (width / 2), highest: true)!.Value;
        Assert.True(highest < point.Y - 1, "the stretch is steep under the figure");
        Assert.True(foot <= highest - (FamilyShape.Stroke / 2) + 1e-9, $"foot {foot} over the line's highest {highest}");

        // A low's figure under its line clears the line's lowest point under it the same way.
        var lowTop = ForecastCurve.FigureTop(lines, point.X, width, point, above: false, line);
        Assert.True(lowTop >= ForecastCurve.Reach(lines, point.X - (width / 2), point.X + (width / 2), highest: false)!.Value + (FamilyShape.Stroke / 2) - 1e-9);

        // On a flat line the figure stands right over its point, as before.
        IReadOnlyList<CurvePoint>[] flat = [[new CurvePoint(0, 50), new CurvePoint(100, 50)]];
        Assert.Equal(50 - (FamilyShape.Stroke / 2) - line, ForecastCurve.FigureTop(flat, 50, width, new CurvePoint(50, 50), above: true, line), 6);
    }

    [Fact]
    public void S6164_one_temperature_all_week_is_a_flat_line_in_the_middle()
    {
        var points = ForecastCurve.Points([12, 12], 12, 12, 40, 0, 100);

        Assert.All(points, p => Assert.Equal(50, p!.Value.Y));
    }

    [Fact]
    public void S6164_a_day_without_a_value_breaks_the_curve_and_a_lone_day_is_a_dot()
    {
        var points = ForecastCurve.Points([10, 12, null, 14, double.NaN, 9], 9, 14, 40, 0, 100);
        var runs = ForecastCurve.Smooth(points);

        Assert.Null(points[2]);
        Assert.Null(points[4]);
        Assert.Equal(3, runs.Count);
        Assert.Equal([0, 3, 5], runs.Select(r => r.FirstDay));
        Assert.Single(runs[0].Segments);
        Assert.Empty(runs[1].Segments);
        Assert.Empty(runs[2].Segments);
    }

    [Theory]
    [InlineData(new double[] { 8, 16, 13, 12, 4, 17, 11 })]
    [InlineData(new double[] { 1, 2, 30, 31, 32, -5, -5 })]
    [InlineData(new double[] { 0, 0, 10, 10 })]
    public void S6164_the_curve_passes_through_every_day_and_never_swings_past_its_neighbours(double[] values)
    {
        var points = ForecastCurve.Points([.. values.Select(v => (double?)v)], values.Min(), values.Max(), 60, 10, 110);
        var run = Assert.Single(ForecastCurve.Smooth(points));

        Assert.Equal(points[0], run.Start);

        var previous = run.Start;
        for (var i = 0; i < run.Segments.Count; i++)
        {
            var segment = run.Segments[i];
            Assert.Equal(points[i + 1], segment.End);

            // Monotone: both controls inside the band the piece's two ends span, so the curve
            // between two days rises or falls without a bump past either.
            var low = Math.Min(previous.Y, segment.End.Y) - 1e-9;
            var high = Math.Max(previous.Y, segment.End.Y) + 1e-9;
            Assert.InRange(segment.Control1.Y, low, high);
            Assert.InRange(segment.Control2.Y, low, high);
            Assert.True(segment.Control1.X > previous.X && segment.Control2.X < segment.End.X);
            previous = segment.End;
        }
    }

    [Fact]
    public void S11146_the_curve_shows_the_days_its_width_holds_in_like_columns_and_every_part()
    {
        var config = new WeatherForecastConfig { Style = ForecastStyle.Curve };
        var plan = ForecastCurve.Plan(new WidgetArea(300, 160), config);

        Assert.Equal(5, plan.Days);
        Assert.Equal(60, plan.ColumnWidth, 6);
        Assert.True(plan.Icon && plan.Low && plan.Precipitation);
        Assert.Equal(148 - ForecastCurve.Parts(true), plan.ChartHeight, 6);
        Assert.False(ForecastCurve.Plan(new WidgetArea(304, 160), new WeatherForecastConfig { Style = ForecastStyle.Curve, HiddenDetails = [ForecastDetail.Precipitation] }).Precipitation);

        // The points stand under the highs' figures and over the lows', the stroke inside the band.
        Assert.Equal(17, plan.Top);
        Assert.Equal(plan.ChartHeight - 16 - 1, plan.Bottom);
    }

    [Fact]
    public void S11146_S14410_the_curve_is_a_60_day_a_new_one_five_and_its_days_what_its_width_reaches()
    {
        var config = new WeatherForecastConfig { Style = ForecastStyle.Curve };
        var sizing = WeatherForecastLayout.Sizing(config);

        Assert.Equal(5 * 60.0, sizing.Natural.Width);
        // [S-6755] The chart is the one band (72 new, 48 least) and the figures' two Caption lines.
        Assert.Equal(12 + ForecastCurve.Parts(true) + 104 + 12, sizing.Natural.Height);

        // [S-14502] A card two days wider shows seven days; its height is the chart's, never a count.
        Assert.Equal(7, ForecastCurve.Plan(new WidgetArea(7 * 60, 300), config).Days);
    }

    [Fact]
    public void S20742_the_curve_gives_up_the_rain_the_lows_and_the_skies_in_order_and_ends_with_today()
    {
        var config = new WeatherForecastConfig { Style = ForecastStyle.Curve };
        ForecastCurvePlan At(double width, double height) => ForecastCurve.Plan(new WidgetArea(width, height), config);

        var last = ForecastCurveForm.Today;
        for (var height = 10.0; height <= 800; height += 10)
        {
            var plan = At(300, height);
            Assert.True(plan.Form <= last, $"{height}: {plan.Form} after {last}");
            last = plan.Form;
            if (plan.Form != ForecastCurveForm.Today)
            {
                // The parts and the chart fill the slot to its inset, the chart no higher than the card is wide (S-20748), the lines
                // never flatter than their least.
                var parts = ForecastCurve.Parts(plan.Precipitation, plan.Icon);
                Assert.Equal(Math.Min(height - 12, parts + 300 + ForecastCurve.Figures), parts + plan.ChartHeight, 6);
                Assert.True(plan.Bottom - plan.Top >= ForecastCurve.LinesLeast - FamilyShape.Stroke, $"{height}: {plan}");
            }
        }

        Assert.Equal(ForecastCurveForm.Full, last);
        Assert.Equal([ForecastCurveForm.Today, ForecastCurveForm.Line, ForecastCurveForm.Highs, ForecastCurveForm.Temperatures],
            new[] { 60.0, 80, 100, 120 }.Select(h => At(300, h).Form));
        Assert.DoesNotContain(ForecastCurveForm.Column, Enumerable.Range(2, 79).Select(h => At(300, h * 10).Form));

        // Rain left out by the user: nothing to give up first.
        config.HiddenDetails = [ForecastDetail.Precipitation];
        Assert.Equal(ForecastCurveForm.Temperatures, At(300, 400).Form);
    }

    [Theory]
    [InlineData(90, 0)]
    [InlineData(100, 2)]
    [InlineData(300, 5)]
    [InlineData(350, 5)]
    [InlineData(800, 13)]
    [InlineData(3840, 14)]
    public void S20742_the_days_share_the_width_and_none_is_cut(double width, int days)
    {
        var plan = ForecastCurve.Plan(new WidgetArea(width, 400), new WeatherForecastConfig { Style = ForecastStyle.Curve });
        Assert.Equal(days == 0 ? ForecastCurveForm.Column : ForecastCurveForm.Full, plan.Form);
        Assert.Equal(days == 0 ? 9 : days, plan.Days);
        Assert.Equal(width, days == 0 ? plan.ColumnWidth : plan.Days * plan.ColumnWidth, 6);
    }

    [Theory]
    [InlineData(20, 80, ForecastCurveForm.Today, 1)]
    [InlineData(20, 400, ForecastCurveForm.Today, 1)]
    [InlineData(60, 60, ForecastCurveForm.Today, 1)]
    [InlineData(60, 160, ForecastCurveForm.Column, 3)]
    [InlineData(40, 400, ForecastCurveForm.Column, 9)]
    [InlineData(90, 1200, ForecastCurveForm.Column, 14)]
    public void S20748_a_narrow_column_stacks_its_days(double width, double height, ForecastCurveForm form, int days)
    {
        var plan = ForecastCurve.Plan(new WidgetArea(width, height), new WeatherForecastConfig { Style = ForecastStyle.Curve });
        Assert.Equal((form, days), (plan.Form, plan.Days));
        Assert.True(form != ForecastCurveForm.Column || plan.ChartHeight >= ForecastCurve.StackedDay);
    }

    [Theory]
    [InlineData(300, 100, false)]
    [InlineData(110, 100, false)]
    [InlineData(20, 80, false)]
    [InlineData(60, 160, false)]
    [InlineData(240, 120, true)]
    [InlineData(300, 230, true)]
    public void S20748_the_title_bar_gives_way_before_the_days_do(double width, double height, bool head)
        => Assert.Equal(head, Headed(width, height));

    /// <summary>Whether the frame stands the title bar over the curve in that card ([S-20791]).</summary>
    private static bool Headed(double width, double height)
        => HeadForms.Fit(width, height, HeadLayout.NaturalBand, 60, ForecastCurve.Room) == HeadForm.Bar;

    [Fact]
    public void S20748_in_a_tall_card_the_lines_rise_no_higher_than_it_is_wide()
    {
        var plan = ForecastCurve.Plan(new WidgetArea(200, 760), new WeatherForecastConfig { Style = ForecastStyle.Curve });
        Assert.Equal((3, 200 + ForecastCurve.Figures), (plan.Days, plan.ChartHeight));
    }

    [Fact]
    public void S20748_a_wider_card_never_shows_fewer_days_for_its_title_bar()
    {
        var config = new WeatherForecastConfig { Style = ForecastStyle.Curve };
        for (var height = 20.0; height <= 400; height += 10)
        {
            var last = 0;
            for (var width = 100.0; width <= 800; width += 10)
            {
                var slot = new WidgetArea(width, height - FamilySpace.Inset);
                var headed = Headed(width, height);
                var plan = ForecastCurve.Plan(headed ? HeadLayout.Body(slot) : slot, config);
                Assert.True(!headed || plan.Form < ForecastCurveForm.Column, $"{width}x{height}: a title bar over {plan.Form}");
                Assert.True(plan.Days >= last, $"{width}x{height}: {plan.Days} after {last}");
                last = plan.Days;
            }
        }
    }

    [Fact]
    public void S6164_the_smooth_line_is_drawn_as_straight_steps_through_every_day()
    {
        var points = ForecastCurve.Points([8, 16, 12], 8, 16, 50, 0, 100);
        var run = Assert.Single(ForecastCurve.Smooth(points));
        var line = ForecastCurve.Sample(run, 4);

        Assert.Equal(1 + (2 * 4), line.Count);
        Assert.Equal(points[0], line[0]);
        Assert.Equal(points[1], line[4]);
        Assert.Equal(points[2], line[8]);
        for (var k = 1; k < line.Count; k++)
        {
            Assert.True(line[k].X > line[k - 1].X);
            Assert.InRange(line[k].Y, -1e-9, 100 + 1e-9);
        }
    }

    [Fact]
    public void S16439_a_run_on_the_first_or_last_day_is_held_out_to_that_edge_of_the_plot()
    {
        // Three days of 60, the card 200 wide: the line runs from the left edge to the card's right edge.
        var points = ForecastCurve.Points([10, 20, 15], 10, 20, 60, 0, 100);
        var run = Assert.Single(ForecastCurve.Smooth(points));
        var edged = ForecastCurve.Edged(run, ForecastCurve.Sample(run, 2), 3, 200);

        Assert.Equal((0.0, points[0]!.Value.Y), (edged[0].X, edged[0].Y));
        Assert.Equal((200.0, points[2]!.Value.Y), (edged[^1].X, edged[^1].Y));

        // A gap stays a gap: a run that ends before the last day is not held out to the right.
        var broken = ForecastCurve.Smooth(ForecastCurve.Points([10, 20, null, 15], 10, 20, 60, 0, 100));
        var first = ForecastCurve.Edged(broken[0], ForecastCurve.Sample(broken[0], 2), 4, 240);
        Assert.Equal(0, first[0].X);
        Assert.Equal(90, first[^1].X, 6);

        // One day alone is a line across the plot, never no plot (it was nothing at 60 × 168).
        var lone = Assert.Single(ForecastCurve.Smooth(ForecastCurve.Points([12], 12, 12, 60, 0, 100)));
        Assert.Equal([new CurvePoint(0, 50), new CurvePoint(30, 50), new CurvePoint(60, 50)], ForecastCurve.Edged(lone, ForecastCurve.Sample(lone), 1, 60));
    }

    [Fact]
    public void S16440_with_nothing_read_the_curve_is_a_flat_line_across_the_plot()
    {
        Assert.Equal([new CurvePoint(0, 60), new CurvePoint(300, 60)], ForecastCurve.Unread(300, 20, 100));
    }
}
