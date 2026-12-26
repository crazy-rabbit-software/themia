using System.Text.Json;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Tests;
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

    private static double Measure(AnswerText text, TypeStep step) => text.Runs.Sum(r => r.Text.Sum(c => c is '°' or '-' ? 0.4 : 0.55) * r.On(step).FontSize);

    private static readonly ForecastWidths Widths = ForecastWidths.Of(Week, Measure);

    private static AnswerBox Box(ForecastStyle style, double width, double height, bool bare = false)
        => new(width, height, Bar(style, width, height), bare);

    /// <summary>The bar a card of this size has.</summary>
    private static double Bar(ForecastStyle style, double width, double height) => width >= AnswerBox.PanelWidth && height - 30 >= ForecastPlan.LeastBody(style) ? 30 : 0;

    private static ForecastPlan At(ForecastStyle style, double width, double height, bool bare = false, bool old = false)
        => ForecastPlan.Of(style, Box(style, width, height, bare), Week.Days.Count, Widths, bare ? 10 : 0, old);

    public static TheoryData<ForecastStyle> Styles => [.. Enum.GetValues<ForecastStyle>()];

    [Theory]
    [InlineData(ForecastStyle.Table, 300, 214)]
    [InlineData(ForecastStyle.Curve, 300, 214)]
    [InlineData(ForecastStyle.Grid, 320, 234)]
    public void S21211_a_new_card_and_its_title_bar(ForecastStyle style, double width, double height)
    {
        var config = new WeatherForecastConfig { Style = style };
        Assert.Equal((width, height), (Kind.Sizing(config).Natural.Width, Kind.Sizing(config).Natural.Height));
        Assert.Empty(Kind.Sizing(config).Problems());
        config.Head.Place = HeadPlace.Hidden;
        Assert.Equal(height - HeadLayout.NaturalBand, Kind.Sizing(config).Natural.Height);
    }

    [Fact]
    public void S24474_the_tables_columns_are_the_same_whatever_the_days_say()
    {
        ForecastWeek Of(int days, double low, double high, double rain, double chance)
            => ForecastWeek.Of([.. Enumerable.Range(0, days).Select(i => new ForecastDay(Today.AddDays(i), 61, low, high, rain) { PrecipitationChance = chance })], Today, Locale.En);
        (double, double, double, double, double) Columns(ForecastWeek week)
            => ForecastWidths.Of(week, Measure) is var w ? (w.Name, w.Chance, w.Amount, w.Low, w.High) : default;

        var plain = Columns(Week);
        Assert.Equal(plain, Columns(Of(14, 1, 2, 0, 0)));
        Assert.Equal(plain, Columns(Of(7, -32, -21, 128, 100)));
        Assert.Equal(plain, Columns(Of(1, 88, 108, 9.8, 100)));
    }

    [Theory]
    [InlineData(ForecastStyle.Table, 50, 200, ForecastForm.Today)]
    [InlineData(ForecastStyle.Table, 60, 20, ForecastForm.Narrow)]
    [InlineData(ForecastStyle.Grid, 60, 160, ForecastForm.Narrow)]
    [InlineData(ForecastStyle.Curve, 200, 20, ForecastForm.Narrow)]
    [InlineData(ForecastStyle.Table, 160, 60, ForecastForm.Table)]
    [InlineData(ForecastStyle.Grid, 120, 200, ForecastForm.Narrow)]
    [InlineData(ForecastStyle.Curve, 120, 200, ForecastForm.Curve)]
    [InlineData(ForecastStyle.Curve, 110, 200, ForecastForm.Narrow)]
    [InlineData(ForecastStyle.Table, 300, 80, ForecastForm.Table)]
    [InlineData(ForecastStyle.Grid, 300, 110, ForecastForm.Grid)]
    [InlineData(ForecastStyle.Grid, 300, 90, ForecastForm.Table)]
    [InlineData(ForecastStyle.Curve, 300, 90, ForecastForm.Table)]
    [InlineData(ForecastStyle.Curve, 300, 100, ForecastForm.Curve)]
    [InlineData(ForecastStyle.Curve, 300, 130, ForecastForm.Curve)]
    [InlineData(ForecastStyle.Curve, 300, 170, ForecastForm.Curve)]
    [InlineData(ForecastStyle.Curve, 160, 180, ForecastForm.Curve)]
    [InlineData(ForecastStyle.Grid, 300, 130, ForecastForm.Grid)]
    [InlineData(ForecastStyle.Table, 300, 270, ForecastForm.Table)]
    public void S21211_the_form_a_box_takes(ForecastStyle style, double width, double height, ForecastForm form)
        => Assert.Equal(form, At(style, width, height).Form);

    [Fact]
    public void S21210_the_body_is_the_days_alone_from_its_top_to_the_cards_foot()
    {
        foreach (var style in Enum.GetValues<ForecastStyle>())
        {
            foreach (var bar in new[] { 30, 0 })
            {
                // A card without a title bar is the same card less the bar's band: the same style, never another one.
                var plan = ForecastPlan.Of(style, new AnswerBox(300, 184 + bar, bar), Week.Days.Count, Widths);
                Assert.Equal((style.ToString(), 184), (plan.Form.ToString(), plan.Height));
            }
        }
    }

    [Fact]
    public void S21210_the_title_bar_says_the_sentence_longest_first()
        => Assert.Equal(ForecastSay.Answer(Week), ForecastSheet.Bar(Week).Select(words => string.Concat(words.Select(run => run.Text))));

    [Theory]
    [MemberData(nameof(Styles))]
    public void S21211_in_every_box_the_days_stand_inside_apart_and_a_bigger_one_shows_no_fewer(ForecastStyle style)
    {
        foreach (var bare in new[] { false, true })
        {
            for (var width = 20; width <= 800; width += 10)
            {
                (ForecastForm Form, int Whole) last = default;
                for (var height = 20; height <= 800; height += 10)
                {
                    var plan = At(style, width, height, bare);
                    var places = plan.Lay(Week.Days.Count);
                    var at = $"{style} {width}x{height} {plan.Form}";
                    Assert.True(plan.Height <= Box(style, width, height).Body + 1e-9, at);
                    Assert.All(places, p => Assert.True(p.X >= 0 && p.X + p.Width <= Math.Max(width, plan.ItemWidth) + 1e-9 && p.Y >= 0 && p.Y < plan.Height, at));
                    Assert.All(places, p => Assert.True(p.X == Math.Round(p.X) && p.Y == Math.Round(p.Y), $"{at}: a whole DIP"));
                    Assert.All(places.Zip(places.Skip(1)), p => Assert.True(p.Second.X >= p.First.X + p.First.Width || p.Second.Y >= p.First.Bottom || p.Second.X + p.Second.Width <= p.First.X, $"{at}: apart"));

                    var whole = places.Count(p => p.Bottom <= plan.Height + 1e-9);
                    if (plan.Form == last.Form && height > 60 && Bar(style, width, height) == Bar(style, width, height - 10))
                    {
                        Assert.True(whole >= last.Whole, $"{at}: {whole} after {last.Whole}");
                    }

                    last = (plan.Form, whole);
                }
            }
        }
    }

    [Fact]
    public void S21213_wide_the_days_run_down_whole_columns_that_do_not_scroll()
    {
        var two = At(ForecastStyle.Table, 1000, 214);
        Assert.Equal((2, 6), (two.Across, two.Down));
        var places = two.Lay(14);
        Assert.Equal(12, places.Count);
        Assert.Equal((0, 0.0, 150.0), (places[0].Index, places[0].X, places[5].Y));
        Assert.Equal((6, 500.0, 0.0), (places[6].Index, places[6].X, places[6].Y));
        Assert.Equal(0, two.LastFirst(14));
        Assert.False(two.More(14, 0));

        // No more in a column than the held days need, so the last one is never empty.
        Assert.Equal((2, 7), (At(ForecastStyle.Table, 1000, 700).Across, At(ForecastStyle.Table, 1000, 700).Down));
        Assert.Equal((3, 5), (At(ForecastStyle.Table, 1500, 700).Across, At(ForecastStyle.Table, 1500, 700).Down));
    }

    /// <summary>[S-24471] The table has its title bar down to one row, and the same rows under it; the cells and the curve from where one line of them stands.</summary>
    [Fact]
    public void S21211_the_title_bar_stands_wherever_a_day_does_under_it()
    {
        for (var height = 210; height >= 60; height -= 10)
        {
            Assert.Equal((30.0, ForecastForm.Table, 30.0), (Bar(ForecastStyle.Table, 300, height), At(ForecastStyle.Table, 300, height).Form, At(ForecastStyle.Table, 300, height).ItemHeight));
        }

        Assert.Equal((0.0, 0.0, 0.0), (Bar(ForecastStyle.Table, 300, 50), Bar(ForecastStyle.Grid, 300, 120), Bar(ForecastStyle.Curve, 300, 120)));
        Assert.Equal((ForecastForm.Grid, ForecastForm.Curve), (At(ForecastStyle.Grid, 300, 130).Form, At(ForecastStyle.Curve, 300, 130).Form));
    }

    /// <summary>Days stand in columns only where each says all that one column says there, so no wider card loses a part.</summary>
    [Fact]
    public void S21213_a_wider_table_never_loses_a_part_to_its_columns()
    {
        (bool Low, bool Chance, bool Bar, bool Said, bool Amount) last = default;
        for (var width = 160; width <= 1600; width += 10)
        {
            var plan = At(ForecastStyle.Table, width, 300);
            var holds = Widths.Holds(plan.ItemWidth, false);
            Assert.True((!last.Bar || holds.Bar) && (!last.Said || holds.Said) && (!last.Amount || holds.Amount) && (!last.Chance || holds.Chance) && holds.Low, $"{width}: {holds} after {last}");
            Assert.Equal(width < 900, plan.Across == 1);
            last = holds;
        }
    }

    private static IEnumerable<(string At, ForecastPlan Plan, IReadOnlyList<(ForecastPlace Place, IReadOnlyList<ForecastCell> Cells)> Days)> Every(ForecastStyle style, bool old)
        => from w in Enumerable.Range(2, 32).Concat([38, 45, 52, 60, 80])
           from h in Enumerable.Range(2, 14).Concat([18, 24, 40])
           from bare in new[] { false, true }
           from bar in Bar(style, w * 10, h * 10) > 0 ? new[] { 30, 0 } : [0]
           let plan = ForecastPlan.Of(style, new AnswerBox(w * 10, h * 10, bar, bare), Week.Days.Count, Widths, bare ? 10 : 0, old)
           where plan.Form != ForecastForm.Curve
           let marked = plan.MarkedDay(Week.Days.Count, 0)
           select ($"{style} {w * 10}x{h * 10} bar {bar}{(bare ? " bare" : "")} {plan.Form}", plan, (IReadOnlyList<(ForecastPlace, IReadOnlyList<ForecastCell>)>)
               [.. plan.Lay(Week.Days.Count).Select(p => (p, ForecastRow.Of(plan.Form, Week, Week.Days[p.Index], plan.PartsWidth, plan.ItemHeight, bare, Widths, Measure, old, p.Index == marked, plan.Keeps)))]);

    /// <summary>Every part of every day stands inside its box and over no other, fresh and old, and from 60 wide each says its day and its high.</summary>
    [Theory]
    [MemberData(nameof(Styles))]
    public void S21211_every_part_of_a_day_stands_inside_its_box_over_no_other(ForecastStyle style)
    {
        foreach (var old in new[] { false, true })
        {
            foreach (var (at, plan, days) in Every(style, old))
            {
                foreach (var (place, cells) in days)
                {
                    var boxes = cells.Select(c =>
                    {
                        var wide = c.Kind == ForecastCellKind.Text ? Measure(c.Text!, c.Step) : c.Box.Width;
                        var left = c.Middle ? c.Box.X + ((c.Box.Width - wide) / 2) : c.End ? c.Box.X + c.Box.Width - wide : c.Box.X;
                        return (c, Left: left, Right: left + wide, c.Box.Y, Foot: c.Box.Y + c.Box.Height);
                    }).ToList();
                    if (boxes.Find(b => b.Left < 0 || b.Right > (b.c.Kind == ForecastCellKind.Mark && plan is { Form: ForecastForm.Narrow, Keeps: true } ? plan.ItemWidth + 20 : place.Width) + 1e-6 || b.Y < 0 || b.Foot > place.Height + 1e-6) is { c: not null } out_)
                    {
                        Assert.Fail($"{at}: {out_.c} out of its box");
                    }

                    foreach (var (i, a) in boxes.Index())
                    {
                        if (boxes.Skip(i + 1).FirstOrDefault(b => a.Right > b.Left + 1e-6 && b.Right > a.Left + 1e-6 && a.Foot > b.Y && b.Foot > a.Y) is { c: not null } under)
                        {
                            Assert.Fail($"{at}: {a.c} over {under.c}");
                        }
                    }

                    var day = Week.Days[place.Index];
                    if (plan.Lists)
                    {
                        Assert.Contains(cells, c => c.Text?.Words.StartsWith(WeatherReport.Degrees(day.High), StringComparison.Ordinal) == true);
                        Assert.True(cells.Any(c => c.Text?.Words == ForecastRow.Name(Week, day) || c.Kind == ForecastCellKind.Mark), at);
                    }
                }
            }
        }
    }

    /// <summary>[S-21218] An old forecast is marked once, by the bar or by a day, wherever the card holds the glyph beside what it says; every other day is what it was.</summary>
    [Theory]
    [MemberData(nameof(Styles))]
    public void S21218_an_old_forecast_is_marked_once_and_its_other_days_say_what_they_said(ForecastStyle style)
    {
        foreach (var ((at, plan, days), (_, _, fresh)) in Every(style, old: true).Zip(Every(style, old: false)))
        {
            var room = at.Contains(" 20x20 ", StringComparison.Ordinal) || at.Contains(" 30x20 ", StringComparison.Ordinal) || at.Contains(" 30x30 ", StringComparison.Ordinal);
            Assert.True(days.Sum(d => d.Cells.Count(c => c.Kind == ForecastCellKind.Mark)) == (plan.Marks && !room ? 1 : 0), at);
            foreach (var (now, before) in days.Zip(fresh))
            {
                var marked = now.Cells.Any(c => c.Kind == ForecastCellKind.Mark);
                Assert.Contains(now.Cells, c => c.Kind == ForecastCellKind.Sky || before.Cells.All(b => b.Kind != ForecastCellKind.Sky));
                Assert.True(marked || Words(now.Cells).SequenceEqual(Words(before.Cells)), at);
                Assert.True(Words(before.Cells).Length - Words(now.Cells).Length <= (marked ? 1 : 0), at);
            }
        }
    }

    [Fact]
    public void S21218_the_mark_stays_in_the_top_line_and_at_its_end()
    {
        ForecastPlan Old(ForecastStyle style, double width, double height) => ForecastPlan.Of(style, new AnswerBox(width, height), 14, Widths, old: true);
        Assert.Equal((0, 3), (Old(ForecastStyle.Table, 300, 120).MarkedDay(14, 0), Old(ForecastStyle.Table, 300, 120).MarkedDay(14, 3)));
        Assert.Equal((3, 7), (Old(ForecastStyle.Grid, 320, 200).MarkedDay(14, 0), Old(ForecastStyle.Grid, 320, 200).MarkedDay(14, 1)));

        // A line of days has it at its end, beside them; a narrow column in the first row.
        var line = Old(ForecastStyle.Table, 600, 20);
        Assert.Equal((5, true), (line.MarkedDay(14, 0), line.Keeps));
        Assert.All(line.Lay(6), p => Assert.Equal(96, p.Width));
        Assert.Equal((2, false), (Old(ForecastStyle.Table, 60, 160).MarkedDay(14, 2), Old(ForecastStyle.Table, 60, 160).Keeps));
        Assert.Equal(7, Old(ForecastStyle.Table, 1000, 214).MarkedDay(14, 0));
        Assert.Equal(-1, At(ForecastStyle.Table, 300, 300, old: true).MarkedDay(14, 0));
    }

    /// <summary>WR-157: no larger card without a title bar leaves out the high, the sky or the low that a smaller one of its form says.</summary>
    [Fact]
    public void S21211_a_wider_row_says_no_less()
    {
        ForecastSmall? last = null;
        for (var width = 60; width <= 160; width++)
        {
            var says = Widths.Narrow(width, false);
            Assert.True(says is not null, $"{width}");
            Assert.True(last is not { } was || ((!was.Sky || says.Value.Sky) && (!was.Low || says.Value.Low) && (!was.Sky || says.Value.Name.FontSize >= was.Name.FontSize)), $"{width}: {says} after {last}");
            last = says;
        }

        Assert.True(last is { Sky: true, Low: true });
    }

    /// <summary>[S-21211] Under 60 wide today alone: the high always, the sky with it where the card is high enough.</summary>
    [Fact]
    public void S21211_the_smallest_cards_say_the_high_and_show_the_sky()
    {
        IReadOnlyList<ForecastCell> Small(double width, double height, bool old = false) => ForecastRow.Of(ForecastForm.Today, Week, Week.Days[0], width, height, false, Widths, Measure, old, old);
        var high = WeatherReport.Degrees(Week.Days[0].High);
        Assert.Equal(ForecastCellKind.Sky, Assert.Single(Small(20, 20)).Kind);
        Assert.Equal([high], Words(Small(40, 20)));
        Assert.Equal([ForecastCellKind.Sky, ForecastCellKind.Text], Small(40, 40).Select(c => c.Kind));
        Assert.Equal(["Today", high], Words(Small(50, 60)));

        // The mark takes neither from them.
        Assert.Equal([ForecastCellKind.Mark, ForecastCellKind.Text], Small(40, 20, old: true).Select(c => c.Kind));
        Assert.Equal([ForecastCellKind.Sky, ForecastCellKind.Mark], Small(20, 40, old: true).Select(c => c.Kind).Take(2));
    }

    /// <summary>WR-158: a card too narrow for rows has days under each other once two of them stand.</summary>
    [Fact]
    public void S21211_a_very_narrow_high_card_has_days_under_each_other()
    {
        Assert.Equal((true, 60.0, 7), (At(ForecastStyle.Table, 40, 400).Lists, At(ForecastStyle.Table, 40, 400).ItemHeight, At(ForecastStyle.Table, 40, 400).Lay(14).Count));
        Assert.False(At(ForecastStyle.Table, 40, 110).Lists);
        Assert.False(At(ForecastStyle.Table, 20, 400).Lists);
    }

    /// <summary>WR-21: the high stands at one place in every row, the marked one too, and the low before it at every width.</summary>
    [Fact]
    public void S21218_the_mark_moves_no_high()
    {
        foreach (var (form, width) in new[] { (ForecastForm.Narrow, 130.0), (ForecastForm.Table, 170), (ForecastForm.Table, 300) })
        {
            GraphBox High(bool marked) => ForecastRow.Of(form, Week, Week.Days[0], width, 30, false, Widths, Measure, marked, marked).Single(c => c.Text?.Words == WeatherReport.Degrees(Week.Days[0].High)).Box;
            Assert.Equal(High(false), High(true));
            var cells = Cells(form, width, 30);
            Assert.True(cells.Single(c => c.Text?.Words == WeatherReport.Degrees(Week.Days[0].Low)).Box.X < High(false).X);
        }
    }

    [Fact]
    public void S21212_one_column_is_cut_by_the_foot_and_scrolls_by_whole_days()
    {
        var plan = At(ForecastStyle.Table, 300, 224);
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

        // The size a grid has on its card holds its lines whole without one too: the cells stand closer.
        var (natural, high) = ForecastPlan.Natural(ForecastStyle.Grid, 0);
        var closer = At(ForecastStyle.Grid, natural, high + 30, bare: true);
        Assert.Equal(4, closer.Gap);
        Assert.All(closer.Lay(6), p => Assert.True(p.Bottom <= closer.Height));
    }

    private static IReadOnlyList<ForecastCell> Cells(ForecastForm form, double width, double height, int day = 0, bool bare = false)
        => ForecastRow.Of(form, Week, Week.Days[day], width, height, bare, Widths, Measure);

    private static string[] Words(IEnumerable<ForecastCell> cells) => [.. cells.Where(c => c.Text is not null).Select(c => c.Text!.Words)];

    [Fact]
    public void S21212_a_row_says_more_the_wider_it_is()
    {
        var (low, high) = (WeatherReport.Degrees(4), WeatherReport.Degrees(10));
        Assert.Equal(["Today", "75%", low, high], Words(Cells(ForecastForm.Table, 240, 30)));
        Assert.Equal(["Today", "75%", low, high], Words(Cells(ForecastForm.Table, 300, 30)));
        Assert.Equal(["Today", "Light rain", "75%", low, high], Words(Cells(ForecastForm.Table, 400, 30)));
        Assert.Equal(["Today", "Light rain", "75%", "2.6 mm", low, high], Words(Cells(ForecastForm.Table, 520, 30)));

        // A dry day says neither a chance nor an amount.
        Assert.DoesNotContain(Words(Cells(ForecastForm.Table, 520, 30, day: 1)), w => w.Contains('%') || w.Contains("mm", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(ForecastForm.Narrow, 60, 160, 30)]
    [InlineData(ForecastForm.Table, 160, 800, 30)]
    [InlineData(ForecastForm.Grid, 80, 81, 100)]
    public void S21212_a_days_parts_stand_apart_inside_its_inset(ForecastForm form, int from, int to, double height)
    {
        for (var width = from; width < to; width += 5)
        {
            foreach (var day in new[] { 0, 1 })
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
        foreach (var height in new double[] { 100, 136, 149, 150, 184, 219, 220, 269, 270, 500 })
        {
            var plot = ForecastCurve.Of(Week, 5, 300, height, Widths);
            Assert.All(plot.Words, w => Assert.True(w.Top >= 0 && w.Top + AnswerType.Caption.LineHeight <= height, $"{height}: {w}"));
            foreach (var word in plot.Words.Where(w => w.Text.Words.EndsWith('°')))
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
        Assert.DoesNotContain("75%", Of(149));
        Assert.Null(ForecastCurve.Of(Week, 5, 300, 149, Widths).Axis);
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
