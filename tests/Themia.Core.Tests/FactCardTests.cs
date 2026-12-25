using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21960]..[S-21978] What a one-fact card's record says, how large it is by itself and what it may ask for.</summary>
public sealed class FactCardTests
{
    private static FactCard Air() => new(FactClass.Live, ["Air quality"], [FactFigure.Of("Fair 25"), FactFigure.Of("25")])
    {
        Level = new FactLevel("Fair"),
        Context = ["PM2.5 the most", "up to 31 at 3 PM"],
    };

    [Fact]
    public void S21960_a_live_fact_is_60_high_new_a_moment_and_a_constant_one_line()
    {
        Assert.Equal((300, 60), FactSizes.Natural(FactClass.Live));
        Assert.Equal((300, 30), FactSizes.Natural(FactClass.Moment));
        Assert.Equal((300, 30), FactSizes.Natural(FactClass.Constant));
        Assert.Equal((160, 130), FactSizes.Gauge);
    }

    /// <summary>[S-21971] One line and the fact's own graph, and nothing that no card says.</summary>
    [Fact]
    public void S21971_a_card_asks_for_its_line_and_its_own_graph_alone()
        => Assert.Equal((true, false, true, false, false), (FactReach.Card.Context, FactReach.Card.Causes, FactReach.Card.Graph, FactReach.Card.Other, FactReach.Card.Wide));

    [Fact]
    public void S21976_a_level_holds_every_word_its_reading_can_get()
    {
        var words = new double[] { 20, 80, 130, 180, 250, 400 }.Select(i => FactLevels.Air(Locale.En, AirQualityScale.Us, i)).ToList();
        Assert.Equal(6, words.Select(w => w.Word).Distinct().Count());
        Assert.All(words, level => Assert.Equal(words.Select(w => w.Word), level.Said!.Held.Select(h => h.Ways[0])));
    }

    /// <summary>[S-21978] A level's colour brings its own ground where the card has none; no reading, no colour, no plate.</summary>
    [Fact]
    public void S21978_a_figure_that_warns_has_a_ground()
    {
        ColourRole? Plate(ColourRole? role) => (Air() with { Level = new FactLevel("Word", role) }).Plate;
        Assert.Equal(ColourRole.CriticalGround, Plate(ColourRole.Critical));
        Assert.Equal(ColourRole.CautionGround, Plate(ColourRole.Caution));
        Assert.Null(Plate(null));
        Assert.Null((Air() with { Level = null }).Plate);
        Assert.Null(FactCard.Unread(FactClass.Live, ["CPU temperature"], ["CPU"], new FactWords("Not reported")).Plate);
    }

    [Fact]
    public void S21964_a_word_the_figure_holds_is_not_said_again()
        => Assert.Equal("Air quality · Fair 25 · PM2.5 the most · up to 31 at 3 PM", Air().Tooltip);

    [Fact]
    public void S21963_two_figures_written_alike_are_one()
    {
        Assert.Equal(FactFigure.Of("4.87", " GHz"), FactFigure.Of("4.87", " GHz"));
        Assert.NotEqual(FactFigure.Of("4.87", " GHz"), FactFigure.Of("4.87", " MHz"));
    }

    [Fact]
    public void S21969_without_a_reading_the_card_says_why()
    {
        var said = MeterWalk.Told(FactMeter.Of(FactCard.Unread(FactClass.Live, ["Wind"], [], "No connection")), 300, 60, hidden: true);
        Assert.Contains("--", said);
        Assert.Contains("No connection", said);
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
