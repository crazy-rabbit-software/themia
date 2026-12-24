using System.Text.Json;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.WeatherForecast.Tests;

/// <summary>[S-21211]..[S-21216] The forecast's one arrangement: its forms, its days' places, a day's cells, the curve, its saved styles.</summary>
public sealed class ForecastPlanTests
{
    private static readonly DateOnly Today = new(2026, 12, 23);
    private static readonly WidgetDescriptor Kind = new WeatherForecastModule().Descriptor;

    private static readonly ForecastWeek Week = ForecastWeek.Of(
        [.. Enumerable.Range(0, 14).Select(i => new ForecastDay(Today.AddDays(i), i % 3 == 0 ? 61 : 3, 4 + (i % 4), 10 + (i % 6), i % 3 == 0 ? 2.6 : 0) { PrecipitationChance = i % 3 == 0 ? 75 : 5, WindMax = 20 })],
        Today,
        Locale.En);

    private static double Measure(AnswerText text, TypeStep step) => text.Runs.Sum(r => r.Text.Length * r.On(step).FontSize * 0.55);

    private static readonly ForecastWidths Widths = ForecastWidths.Of(Week, Measure);

    private static AnswerBox Box(double width, double height, bool bare = false)
        => new(width, height, AnswerPlan.FormOf(width, height) == AnswerForm.Panel ? 30 : 0, bare);

    private static ForecastPlan At(ForecastStyle style, double width, double height, bool bare = false)
        => ForecastPlan.Of(style, Box(width, height, bare), Week.Days.Count, bare ? 10 : 0, Widths.Stacks(width, bare));

    public static TheoryData<ForecastStyle> Styles => [.. Enum.GetValues<ForecastStyle>()];

    [Theory]
    [InlineData(ForecastStyle.Table, 300, 270)]
    [InlineData(ForecastStyle.Curve, 300, 270)]
    [InlineData(ForecastStyle.Grid, 320, 290)]
    public void S21211_a_new_card_and_its_title_bar(ForecastStyle style, double width, double height)
    {
        var config = new WeatherForecastConfig { Style = style };
        Assert.Equal((width, height), (Kind.Sizing(config).Natural.Width, Kind.Sizing(config).Natural.Height));
        Assert.Empty(Kind.Sizing(config).Problems());
        config.Head.Place = HeadPlace.Hidden;
        Assert.Equal(height - HeadLayout.NaturalBand, Kind.Sizing(config).Natural.Height);
    }

    [Theory]
    [InlineData(ForecastStyle.Table, 60, 60, ForecastForm.Today)]
    [InlineData(ForecastStyle.Table, 80, 200, ForecastForm.Stack)]
    [InlineData(ForecastStyle.Grid, 120, 200, ForecastForm.Narrow)]
    [InlineData(ForecastStyle.Curve, 120, 200, ForecastForm.Narrow)]
    [InlineData(ForecastStyle.Table, 300, 80, ForecastForm.Today)]
    [InlineData(ForecastStyle.Grid, 300, 110, ForecastForm.Table)]
    [InlineData(ForecastStyle.Curve, 300, 190, ForecastForm.Table)]
    [InlineData(ForecastStyle.Curve, 160, 200, ForecastForm.Curve)]
    [InlineData(ForecastStyle.Grid, 300, 130, ForecastForm.Grid)]
    [InlineData(ForecastStyle.Table, 300, 270, ForecastForm.Table)]
    public void S21211_the_form_a_box_takes(ForecastStyle style, double width, double height, ForecastForm form)
        => Assert.Equal(form, At(style, width, height).Form);

    [Fact]
    public void S21210_the_sentence_stands_where_four_rows_stay_under_it()
    {
        Assert.False(At(ForecastStyle.Table, 300, 205).Says);
        Assert.True(At(ForecastStyle.Table, 300, 206).Says);
        Assert.False(At(ForecastStyle.Grid, 300, 185).Says);
        Assert.True(At(ForecastStyle.Grid, 300, 186).Says);
    }

    [Theory]
    [MemberData(nameof(Styles))]
    public void S21211_in_every_box_the_days_stand_inside_apart_and_a_bigger_one_shows_no_fewer(ForecastStyle style)
    {
        foreach (var bare in new[] { false, true })
        {
            for (var width = 20; width <= 800; width += 10)
            {
                (ForecastForm Form, bool Says, int Whole) last = default;
                for (var height = 20; height <= 800; height += 10)
                {
                    var plan = At(style, width, height, bare);
                    var places = plan.Lay(Week.Days.Count);
                    var at = $"{style} {width}x{height} {plan.Form}";
                    Assert.True(plan.Top + plan.Height <= Box(width, height).Body + 1e-9, at);
                    Assert.All(places, p => Assert.True(p.X >= 0 && p.X + p.Width <= Math.Max(width, plan.ItemWidth) + 1e-9 && p.Y >= 0 && p.Y < plan.Height, at));
                    Assert.All(places, p => Assert.True(p.X == Math.Round(p.X) && p.Y == Math.Round(p.Y), $"{at}: a whole DIP"));
                    Assert.All(places.Zip(places.Skip(1)), p => Assert.True(p.Second.X >= p.First.X + p.First.Width || p.Second.Y >= p.First.Bottom || p.Second.X + p.Second.Width <= p.First.X, $"{at}: apart"));

                    var whole = places.Count(p => p.Bottom <= plan.Height + 1e-9);
                    if (plan.Form == last.Form && plan.Says == last.Says)
                    {
                        Assert.True(whole >= last.Whole, $"{at}: {whole} after {last.Whole}");
                    }

                    last = (plan.Form, plan.Says, whole);
                }
            }
        }
    }

    [Fact]
    public void S21213_wide_the_days_run_down_whole_columns_that_do_not_scroll()
    {
        var two = At(ForecastStyle.Table, 640, 270);
        Assert.Equal((2, 6), (two.Across, two.Down));
        var places = two.Lay(14);
        Assert.Equal(12, places.Count);
        Assert.Equal((0, 0.0, 150.0), (places[0].Index, places[0].X, places[5].Y));
        Assert.Equal((6, 320.0, 0.0), (places[6].Index, places[6].X, places[6].Y));
        Assert.Equal(0, two.LastFirst(14));
        Assert.False(two.More(14, 0));

        // No more in a column than the held days need, so the last one is never empty.
        Assert.Equal((2, 7), (At(ForecastStyle.Table, 640, 700).Across, At(ForecastStyle.Table, 640, 700).Down));
        Assert.Equal((3, 5), (At(ForecastStyle.Table, 900, 700).Across, At(ForecastStyle.Table, 900, 700).Down));
        Assert.Equal((1, 0), (At(ForecastStyle.Table, 590, 270).Across, At(ForecastStyle.Table, 590, 270).Down));
    }

    [Fact]
    public void S21212_one_column_is_cut_by_the_foot_and_scrolls_by_whole_days()
    {
        var plan = At(ForecastStyle.Table, 300, 280);
        Assert.Equal(7, plan.Lay(14).Count);
        Assert.True(plan.Lay(14)[^1].Bottom > plan.Height);
        Assert.True(plan.More(14, 0));
        var end = plan.LastFirst(14);
        Assert.False(plan.More(14, end));
        Assert.Equal(13, plan.Lay(14, end)[^1].Index);
        Assert.True(plan.Lay(14, end)[^1].Bottom <= plan.Height);
    }

    [Theory]
    [InlineData(300, 3)]
    [InlineData(320, 4)]
    [InlineData(390, 4)]
    [InlineData(400, 5)]
    public void S21214_a_grids_cells_keep_their_size_the_room_at_the_right(double width, int across)
    {
        var plan = At(ForecastStyle.Grid, width, 290);
        Assert.Equal((across, 80, 100), (plan.Across, plan.ItemWidth, plan.ItemHeight));

        // On no card a gap stands between them.
        var bare = At(ForecastStyle.Grid, 350, 300, bare: true);
        Assert.Equal((4, 90, 110), (bare.Across, bare.Lay(14)[1].X, bare.Lay(14)[4].Y));
    }

    private static IReadOnlyList<ForecastCell> Cells(ForecastForm form, double width, double height, int day = 0, bool bare = false)
        => ForecastRow.Of(form, Week, Week.Days[day], width, height, bare, Widths, Measure);

    private static string[] Words(IEnumerable<ForecastCell> cells) => [.. cells.Where(c => c.Text is not null).Select(c => c.Text!.Words)];

    /// <summary>At any text size the narrowest card says the day's high: with no room for its words the reading stays and the day's name goes.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(1.25)]
    [InlineData(1.6)]
    public void S21211_a_narrow_card_never_loses_its_reading(double text)
    {
        for (var width = 40; width < 100; width++)
        {
            var words = AnswerPlan.Lay(ForecastSheet.Small(Week, null), new AnswerBox(width, 160), (says, step) => Measure(says, step) * text).Pieces.Where(p => p.Text is not null).ToList();
            Assert.True(words.Any(p => p.Text!.Words.Contains(WeatherReport.Degrees(Week.Days[0].High), StringComparison.Ordinal) && p.Right <= width), $"{width}: {string.Join(" / ", words.Select(w => w.Text!.Words))}");
        }
    }

    [Fact]
    public void S21212_a_row_says_more_the_wider_it_is()
    {
        var (low, high) = (WeatherReport.Degrees(4), WeatherReport.Degrees(10));
        Assert.Equal(["Today", "75%", $"{high} {low}"], Words(Cells(ForecastForm.Table, 240, 30)));
        Assert.Equal(["Today", "75%", low, high], Words(Cells(ForecastForm.Table, 300, 30)));
        Assert.Equal(["Today", "Light rain", "75%", low, high], Words(Cells(ForecastForm.Table, 400, 30)));
        Assert.Equal(["Today", "Light rain", "75%", "2.6 mm", low, high], Words(Cells(ForecastForm.Table, 520, 30)));

        // A dry day says neither a chance nor an amount.
        Assert.DoesNotContain(Words(Cells(ForecastForm.Table, 520, 30, day: 1)), w => w.Contains('%') || w.Contains("mm", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(ForecastForm.Stack, 60, 100, 20)]
    [InlineData(ForecastForm.Narrow, 100, 160, 30)]
    [InlineData(ForecastForm.Table, 160, 800, 30)]
    [InlineData(ForecastForm.Grid, 80, 81, 100)]
    public void S21212_a_days_parts_stand_apart_inside_its_inset(ForecastForm form, int from, int to, double height)
    {
        for (var width = from; width < to; width += 5)
        {
            // A stack says today over its rows.
            foreach (var day in form == ForecastForm.Stack ? new[] { 1, 2 } : [0, 1])
            {
                var cells = Cells(form, width, height, day);
                var at = $"{form} {width}";
                Assert.NotEmpty(cells);
                Assert.All(cells, c => Assert.True(c.Box.X >= 0 && c.Box.X + c.Box.Width <= width + 1e-9 && c.Box.Y >= 0 && c.Box.Y + c.Box.Height <= height, $"{at} {c}"));
                if (form == ForecastForm.Grid)
                {
                    Assert.All(cells.Zip(cells.Skip(1)), p => Assert.True(p.Second.Box.Y >= p.First.Box.Y + p.First.Box.Height, at));
                    continue;
                }

                var across = cells.OrderBy(c => c.Box.X).ToList();
                Assert.All(across.Zip(across.Skip(1)), p => Assert.True(p.Second.Box.X >= p.First.Box.X + p.First.Box.Width - 1e-9, $"{at}: {p}"));
                Assert.Equal(across[0].Box.X, width - across[^1].Box.X - across[^1].Box.Width, 6);
            }
        }
    }

    [Fact]
    public void S21212_every_rows_columns_stand_at_one_place()
    {
        double[] Bars(int day) => [.. Cells(ForecastForm.Table, 300, 30, day).Where(c => c.Kind == ForecastCellKind.Range).SelectMany(c => new[] { c.Box.X, c.Box.Width })];
        Assert.All(Enumerable.Range(1, 13), day => Assert.Equal(Bars(0), Bars(day)));

        // The bar is the day's low to its high on the scale of all held days, 4 to 15.
        var range = Cells(ForecastForm.Table, 300, 30, 1).Single(c => c.Kind == ForecastCellKind.Range).Range;
        Assert.Equal((1 / 11.0, 7 / 11.0), (range.From, range.To));
    }

    // ---- the curve ----------------------------------------------------------------------------------------

    [Theory]
    [InlineData(160, 2)]
    [InlineData(300, 5)]
    [InlineData(800, 13)]
    [InlineData(1200, 14)]
    public void S21215_the_days_share_the_curves_width(double width, int days)
    {
        var plan = At(ForecastStyle.Curve, width, 270);
        var places = plan.Lay(14);
        Assert.Equal(days, places.Count);
        Assert.Equal((0.0, width), (places[0].X, places[^1].X + places[^1].Width));
        Assert.All(places.Zip(places.Skip(1)), p => Assert.Equal(p.First.X + p.First.Width, p.Second.X));
    }

    [Fact]
    public void S21215_the_warmest_stands_highest_and_the_lines_reach_both_edges()
    {
        var plot = ForecastCurve.Of(Week, 5, 300, 184, Widths);
        var high = Assert.Single(plot.Highs);
        Assert.Equal((0.0, 300.0), (high[0].X, high[^1].X));
        Assert.Equal((high[0].Y, high[^1].Y), (high[1].Y, high[^2].Y));
        Assert.Equal([30.0, 90, 150, 210, 270], high.Skip(1).Take(5).Select(p => p.X));

        // The highs rise day by day; every low stands under its high; the rain has the room under both.
        Assert.All(high.Skip(1).Take(5).Zip(high.Skip(2).Take(4)), p => Assert.True(p.Second.Y < p.First.Y));
        Assert.All(plot.Lows[0].Zip(high), p => Assert.True(p.First.Y > p.Second.Y));
        Assert.All(plot.Rain, r => Assert.True(plot.Lows[0].Max(p => p.Y) <= plot.Axis - r.Height));
        Assert.Equal(2, plot.Rain.Count);
    }

    [Fact]
    public void S21215_a_day_with_no_figure_breaks_the_line_and_one_temperature_is_level()
    {
        ForecastDay[] days = [.. Week.Days.Take(5).Select((d, i) => i == 2 ? d with { High = null } : d)];
        var broken = ForecastCurve.Of(Week with { Days = days }, 5, 300, 184, Widths);
        Assert.Equal(2, broken.Highs.Count);
        Assert.Equal((0.0, 90.0, 210.0, 300.0), (broken.Highs[0][0].X, broken.Highs[0][^1].X, broken.Highs[1][0].X, broken.Highs[1][^1].X));

        var level = Week with { Days = [.. Week.Days.Take(3).Select(d => d with { High = 8, Low = 8 })] };
        Assert.Single(ForecastCurve.Of(level, 3, 300, 184, ForecastWidths.Of(level, Measure)).Highs[0].Select(p => p.Y).Distinct());
        Assert.Equal((0.0, 1.0), ForecastCurve.Scale([null, double.NaN]));
    }

    [Fact]
    public void S21215_a_figure_clears_its_line_over_its_whole_width_and_every_word_stays_inside()
    {
        foreach (var height in new double[] { 114, 149, 150, 184, 219, 220, 269, 270, 500 })
        {
            var plot = ForecastCurve.Of(Week, 5, 300, height, Widths);
            Assert.All(plot.Words, w => Assert.True(w.Top >= 0 && w.Top + AnswerType.Caption.LineHeight <= height, $"{height}: {w}"));
            Assert.Equal(height >= 150, plot.Lined);
            foreach (var word in plot.Words.Where(w => plot.Lined && w.Text.Words.EndsWith('°')))
            {
                var (from, to) = (word.X - (Widths.SmallHigh / 2), word.X + (Widths.SmallHigh / 2));
                foreach (var line in plot.Highs.Concat(plot.Lows))
                {
                    for (var x = from; x <= to; x++)
                    {
                        var k = Enumerable.Range(0, line.Count - 1).First(k => line[k + 1].X >= x);
                        var y = line[k].Y + ((line[k + 1].Y - line[k].Y) * (x - line[k].X) / (line[k + 1].X - line[k].X));
                        Assert.False(y > word.Top + 1 && y < word.Top + AnswerType.Caption.LineHeight - 1, $"{height}: a line through {word.Text.Words} at {x}");
                    }
                }
            }
        }
    }

    [Fact]
    public void S21215_a_higher_curve_says_the_amount_then_the_wind()
    {
        string[] Of(double height) => [.. ForecastCurve.Of(Week, 5, 300, height, Widths).Words.Select(w => w.Text.Words)];
        Assert.Contains("75%", Of(184));
        Assert.DoesNotContain("2.6 mm", Of(184));
        Assert.Contains("2.6 mm", Of(220));
        Assert.DoesNotContain(WeatherReport.Wind(20), Of(220));
        Assert.Contains(WeatherReport.Wind(20), Of(270));
    }

    // ---- its config ---------------------------------------------------------------------------------------

    [Theory]
    [InlineData("list", ForecastStyle.Table)]
    [InlineData("rowList", ForecastStyle.Curve)]
    [InlineData("table", ForecastStyle.Table)]
    [InlineData("grid", ForecastStyle.Grid)]
    [InlineData("curve", ForecastStyle.Curve)]
    public void S21216_a_saved_style_that_went_opens_as_the_one_that_took_its_facts(string style, ForecastStyle opens)
    {
        var json = $$"""{ "style": "{{style}}", "density": "Compact", "columnTitles": true, "hiddenDetails": ["Precipitation"], "latitude": 47.4, "longitude": 8.5, "locationName": "Zurich" }""";
        var config = JsonSerializer.Deserialize(json, WeatherForecastJsonContext.Default.WeatherForecastConfig)!;
        Assert.Equal(style is "list" or "rowList", WidgetStyles.Repair(config) is { } said && said.Contains("retired", StringComparison.Ordinal));
        Assert.Equal((opens, 47.4, "Zurich"), (config.Style, config.Latitude!.Value, config.LocationName));
        Assert.Empty(config.Repair());
    }

    [Fact]
    public void S21216_it_keeps_its_place_its_style_and_its_title_bar_and_asks_for_every_day()
    {
        var config = new WeatherForecastConfig { Style = ForecastStyle.Curve, LocationName = "Zurich" };
        config.Head.Title = "Next days";
        var copy = (WeatherForecastConfig)config.Clone();
        Assert.Equal((ForecastStyle.Curve, "Zurich", "Next days"), (copy.Style, copy.LocationName, copy.Head.Title));
        Assert.Equal(14, config.ForecastDays);
        Assert.Equal([ItemStyle.Table, null, ItemStyle.Grid], Enum.GetValues<ForecastStyle>().Select(s => ((IListLayout)new WeatherForecastConfig { Style = s }).ListKind));
    }
}
