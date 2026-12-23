using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21960]..[S-21974] The one plan of the one-fact card: its forms, its ladder, what it never does.</summary>
public sealed class FactCardPlanTests
{
    private static FactCourse Hours(bool other = false) => new([.. Enumerable.Range(0, 26).Select(i => 10 + (5 * Math.Sin(i / 4.0)))], 0, 20)
    {
        Now = "Now",
        Other = other,
        Hours = [.. Enumerable.Range(1, 23).Select(i => new FactHour(i + 1, $"{i % 12} PM", i))],
        Peaks = [new FactPeak(7, "15°")],
    };

    private static FactLine Row(string name, string value) => FactLine.Of(name, value);

    /// <summary>A live fact with everything a card may have.</summary>
    private static FactCard Full(bool other = false) => new(FactClass.Live, ["CPU temperature", "CPU temp"], [FactFigure.Of("64", " °C"), FactFigure.Of("64", "°")])
    {
        Tags = ["CPU"],
        Dot = FactFigure.Of("64"),
        Level = new FactLevel("Normal"),
        Context = [new FactWords("CPU load 31 %", "load 31 %"), "board sensor"],
        SmallPicture = new FactRail(0.5),
        Picture = new FactRail(0.5, "Low", "High"),
        Rows = [Row("CPU load", "31 %"), Row("CPU speed", "3.41 GHz"), Row("CPU fan", "1,200 rpm"), Row("Case", "41 °C")],
        Causes = new FactCauses("Using the processor most", [Row("Chrome", "8 %"), Row("Teams", "4 %"), Row("Explorer", "1 %")]),
        Graph = Hours(other),
    };

    private static FactCard Moment() => new(FactClass.Moment, ["Sunset"], [FactFigure.Of(new TimeOnly(16, 38))])
    {
        Note = FactSay.In(new TimeSpan(5, 56, 0)),
        Context = ["Daylight 8h 31m", "2 minutes later than yesterday"],
        Rows = [Row("First light tomorrow", "7:31 AM") with { }, Row("Sunrise tomorrow", "8:05 AM")],
    };

    private static FactCard Constant() => new(FactClass.Constant, ["CPU cores", "Cores"], [FactFigure.Of("8")])
    {
        Context = ["16 threads", "2 sockets"],
        Rows = [Row("Threads", "16"), Row("Base speed", "3.40 GHz")],
        Picture = new FactRail(0.4),
        SmallPicture = new FactRail(0.4),
        Graph = Hours(),
    };

    private static double Size(FactPlan plan) => plan.Parts.OfType<FactText>().Single(t => t.Spot == FactSpot.Figure).Runs[0].Step.FontSize;

    [Fact]
    public void S21962_the_form_turns_at_its_box()
    {
        (double, double, FactForm)[] at =
        [
            (29, 400, FactForm.Dot), (59, 39, FactForm.Dot), (30, 40, FactForm.Tag), (59, 400, FactForm.Tag), (60, 49, FactForm.Line), (800, 49, FactForm.Line),
            (60, 50, FactForm.Small), (99, 400, FactForm.Small), (100, 50, FactForm.Two), (259, 87, FactForm.Two), (100, 88, FactForm.Stack), (259, 800, FactForm.Stack),
            (260, 50, FactForm.Head), (800, 129, FactForm.Head), (260, 130, FactForm.Tall), (800, 800, FactForm.Tall),
        ];
        Assert.All(at, a => Assert.Equal(a.Item3, FactCardPlan.Form(a.Item1, a.Item2)));
    }

    [Fact]
    public void S21960_a_live_fact_is_60_high_new_a_moment_and_a_constant_one_line()
    {
        Assert.Equal((300, 60), FactCardPlan.Natural(FactClass.Live));
        Assert.Equal((300, 30), FactCardPlan.Natural(FactClass.Moment));
        Assert.Equal((300, 30), FactCardPlan.Natural(FactClass.Constant));
        Assert.Equal((160, 130), FactCardPlan.NaturalGauge);
    }

    [Fact]
    public void S21974_every_class_and_state_holds_in_every_box()
    {
        FactPlans.Hold(Full());
        FactPlans.Hold(Full(other: true));
        FactPlans.Hold(Full() with { Stale = new TimeOnly(8, 12) });
        FactPlans.Hold(Full() with { Graph = null });
        FactPlans.Hold(Full(), gauge: true);
        FactPlans.Hold(Moment());
        FactPlans.Hold(Constant());
        FactPlans.Hold(FactCard.Unread(FactClass.Live, ["Precipitation", "Rain"], ["Rain"], new FactWords("No connection", "Offline")));
        FactPlans.Hold(new FactCard(FactClass.Live, ["PC up time"], [FactFigure.Of(new TimeSpan(2, 5, 0))]));
    }

    [Fact]
    public void S21974_every_box_from_20_to_800_holds_and_a_larger_one_never_says_the_figure_smaller()
    {
        foreach (var card in new[] { Full(), Moment(), Constant() })
        {
            for (var height = 20; height <= 800; height += 13)
            {
                var last = 0.0;
                for (var width = 100; width <= 800; width += 13)
                {
                    FactPlans.Hold(card, width, height, bare: false, gauge: false);
                    var size = Size(FactPlans.Of(card, width, height));
                    Assert.True(size >= last, $"{card.Names[0]} {width}x{height}: {size} after {last}");
                    last = size;
                }
            }
        }
    }

    [Fact]
    public void S21966_the_ladder_adds_the_picture_then_the_graph_or_rows_and_an_other_graph_only_from_200()
    {
        var natural = FactPlans.Of(Full(), 300, 60);
        Assert.True(natural.Shows(FactSpot.Context));
        Assert.False(natural.Shows(FactSpot.Rows) || natural.Shows(FactSpot.Graph));
        Assert.True(FactPlans.Of(Full(), 300, 200).Shows(FactSpot.Graph));
        Assert.False(FactPlans.Of(Full(other: true), 800, 199).Shows(FactSpot.Graph));
        var large = FactPlans.Of(Full(), 600, 400);
        Assert.All(new[] { FactSpot.Picture, FactSpot.Rows, FactSpot.Causes, FactSpot.Graph }, spot => Assert.True(large.Shows(spot), $"{spot}"));
    }

    [Fact]
    public void S21964_what_is_said_already_is_no_row_unless_it_is_another_fact()
    {
        var card = Full() with { Graph = null, Causes = null, Rows = [Row("The same", "64 °C"), Row("CPU load", "31 %")] };
        IEnumerable<string> Named(FactCard c) => FactPlans.Of(c, 300, 400).Parts.OfType<FactRowsPart>().SelectMany(r => r.Lines).Select(l => l.Row.Name);
        Assert.DoesNotContain("The same", Named(card));
        Assert.Contains("The same", Named(card with { Rows = [card.Rows[0] with { Keeps = true }] }));
    }

    [Fact]
    public void S21966_rows_shorten_their_names_together_and_never_cut_one()
    {
        var card = Moment() with
        {
            Rows = [FactLine.Of("First light tomorrow", new TimeOnly(7, 31), "First light"), FactLine.Of("Sunrise tomorrow", new TimeOnly(8, 5), "Sunrise")],
        };
        string[] Named(double width) => [.. FactPlans.Of(card, width, 400).Parts.OfType<FactRowsPart>().SelectMany(r => r.Lines).Select(l => l.Row.Name)];
        Assert.Equal(["First light tomorrow", "Sunrise tomorrow"], Named(400));
        Assert.Equal(["First light", "Sunrise"], Named(190));
    }

    [Fact]
    public void S21969_without_a_reading_the_card_says_why_and_draws_nothing_else_and_an_old_one_since_when()
    {
        var off = FactCard.Unread(FactClass.Live, ["Wind"], [], "No connection");
        foreach (var (width, height) in FactPlans.Sizes)
        {
            var plan = FactPlans.Of(off, width, height);
            Assert.Contains("--", FactPlans.Texts(plan));
            Assert.DoesNotContain(plan.Parts, p => p.Spot is FactSpot.Picture or FactSpot.Rows or FactSpot.Causes or FactSpot.Graph);
        }

        Assert.Contains("No connection", FactPlans.Texts(FactPlans.Of(off, 300, 60)));
        Assert.Contains(FactPlans.Texts(FactPlans.Of(Full() with { Stale = new TimeOnly(8, 12) }, 300, 60)), t => t == AnswerSay.From(Strings.Current, new TimeOnly(8, 12)));
    }

    [Fact]
    public void S21970_the_gauge_stands_from_100_by_90_and_is_the_card_under_it()
    {
        Assert.Contains(FactPlans.Of(Full(), 160, 130, gauge: true).Parts, p => p is FactArc);
        Assert.DoesNotContain(FactPlans.Of(Full(), 99, 130, gauge: true).Parts, p => p is FactArc);
        Assert.DoesNotContain(FactPlans.Of(Full(), 300, 89, gauge: true).Parts, p => p is FactArc);
    }

    [Theory]
    [InlineData("4:38 PM", "4:38| PM")]
    [InlineData("3h 41m", "3|h |41|m")]
    [InlineData("1,013 hPa", "1,013| hPa")]
    [InlineData("-3 °C", "-3| °C")]
    [InlineData("Li-ion", "Li-ion|")]
    [InlineData("80%", "80|%")]
    public void S21963_a_written_reading_is_its_numbers_and_their_units(string text, string parts)
        => Assert.Equal(parts, string.Join('|', FactFigure.Read(text).Parts.SelectMany(p => new[] { p.Number, p.Unit })));

    [Fact]
    public void S21963_a_length_a_time_and_a_share_are_worded_by_the_app_s_formatter()
    {
        var (length, time) = (new TimeSpan(3, 41, 0), new TimeOnly(16, 38));
        Assert.Equal(Formatting.Duration(length), FactFigure.Of(length).Text);
        Assert.Equal(LocaleFormat.Time(time), FactFigure.Of(time).Text);
        Assert.Equal(Formatting.Percent(0.42), FactFigure.Percent(0.42).Text);
        Assert.Contains(Formatting.Duration(length), FactSay.In(length).Ways[0], StringComparison.Ordinal);
        Assert.Contains(LocaleFormat.Time(time), FactSay.Since(time).Ways[0], StringComparison.Ordinal);
        Assert.Contains(LocaleFormat.Time(time), FactSay.Until(time).Ways[0], StringComparison.Ordinal);
    }

    [Fact]
    public void S21967_a_service_s_hours_start_an_hour_before_now_and_name_their_hours_or_from_two_days_on_their_days()
    {
        var first = new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);
        List<(DateTimeOffset At, double? Value)> hours = [.. Enumerable.Range(0, 100).Select(i => (first.AddHours(i), (double?)i))];
        var (values, words) = FactHours.Of(Locale.En, hours, h => h.At, h => h.Value, first.AddHours(1.5), 24);
        Assert.Equal((26, 0, 1, 25), (values.Count, values[0], values[1], values[^1]));
        Assert.Equal((2, 11), (words[0].At, words[0].Hour));
        Assert.Equal("Thu", words.Single(w => w.Hour == 0).Label);

        var (_, days) = FactHours.Of(Locale.En, hours, h => h.At, h => h.Value, first.AddHours(1.5), 96);
        Assert.Equal(["Thu", "Fri", "Sat", "Sun"], days.Select(d => d.Label));
        Assert.All(days, d => Assert.Null(d.Hour));
        Assert.Empty(FactHours.Of(Locale.En, hours, h => h.At, h => h.Value, first.AddHours(-1), 24).Values);
    }

    [Fact]
    public void S21967_a_scale_widens_by_its_step_never_to_a_value()
        => Assert.Equal((-10, 30), FactCourse.Scale([-3, 24, double.NaN], 0, 20, 10));
}
