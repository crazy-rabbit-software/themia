using System.Text.Json;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Widget.Clock;
using Xunit;

namespace Themia.Widget.Clock.Tests;

/// <summary>[S-21474] What a city's line says beside its name; [S-21475] the successors of the clock's cut styles.</summary>
public sealed class ClockCityTests
{
    private static TimeZoneInfo Zone(double hours) => TimeZoneInfo.CreateCustomTimeZone($"z{hours}", TimeSpan.FromHours(hours), null, null);

    private static IReadOnlyList<string> Said(int hourHere, double here, double there, ClockOffsetMode mode)
        => ClockFormatter.Relations(new DateTimeOffset(2026, 12, 23, hourHere, 42, 0, TimeSpan.FromHours(here)), Zone(there), Zone(here), mode, Locale.En);

    [Fact]
    public void S21474_a_city_says_how_far_it_is_and_the_day_only_where_its_date_is_another()
    {
        Assert.Equal(["8h ahead"], Said(10, 1, 9, ClockOffsetMode.Local));
        Assert.Equal(["tomorrow, 8h ahead", "tomorrow"], Said(20, 1, 9, ClockOffsetMode.Local));
        Assert.Equal(["yesterday, 9h behind", "yesterday"], Said(4, 1, -8, ClockOffsetMode.Local));
        Assert.Equal(["same time as here"], Said(23, 1, 1, ClockOffsetMode.Local));
        Assert.Equal(["tomorrow"], Said(20, 1, 9, ClockOffsetMode.None));
        Assert.Empty(Said(10, 1, 9, ClockOffsetMode.None));
        Assert.Equal(["tomorrow, UTC+9", "tomorrow"], Said(20, 1, 9, ClockOffsetMode.Utc));
    }

    [Fact]
    public void S21474_half_hours_and_three_quarters_are_said_whole()
    {
        Assert.Equal(["4h 30m ahead"], Said(10, 1, 5.5, ClockOffsetMode.Local));
        Assert.Equal(["4h 45m ahead"], Said(10, 1, 5.75, ClockOffsetMode.Local));
        Assert.Equal(["4h 30m behind"], Said(10, 1, -3.5, ClockOffsetMode.Local));
        Assert.Equal(["45m ahead"], Said(10, 5, 5.75, ClockOffsetMode.Local));
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    [InlineData(Locale.Id)]
    [InlineData(Locale.Ja)]
    public void S21473_S21474_a_time_and_a_length_of_time_read_as_the_apps_formatter_writes_them(Locale locale)
    {
        var now = new DateTimeOffset(2026, 12, 23, 15, 5, 9, TimeSpan.Zero);
        foreach (var use24 in new[] { true, false })
        {
            var says = ClockFormatter.Says(now, new ClockConfig { TimeZoneId = "Etc/UTC", HiddenParts = [] }, locale, use24);
            var figures = says.Hour + says.Between + says.Minute + says.Between + says.Second;
            var whole = LocaleFormat.Time(locale, new TimeOnly(15, 5, 9), use24 ? HourCycle.H24 : HourCycle.H12, seconds: true);
            Assert.Contains(figures, whole, StringComparison.Ordinal);
            Assert.Equal(whole.Length, figures.Length + (use24 ? 0 : says.Meridiem!.Length + (whole.Contains(' ', StringComparison.Ordinal) ? 1 : 0)));
        }

        foreach (var apart in new[] { new TimeSpan(4, 45, 0), TimeSpan.FromHours(8) })
        {
            Assert.Contains(Formatting.Duration(locale, apart), ClockFormatter.LocalText(apart, locale), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void S21474_the_other_side_of_the_date_line_is_a_day_apart_at_almost_the_same_time()
        => Assert.Equal(["tomorrow, 24h ahead", "tomorrow"], Said(10, -10, 14, ClockOffsetMode.Local));

    [Fact]
    public void S21474_without_a_city_there_is_no_line_and_a_missing_zone_says_so()
    {
        var now = new DateTimeOffset(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);
        Assert.Null(ClockFormatter.City(now, new ClockConfig(), Locale.En));
        Assert.Equal("Tokyo", ClockFormatter.City(now, new ClockConfig { TimeZoneId = "Asia/Tokyo" }, Locale.En)!.Name);
        var missing = ClockFormatter.City(now, new ClockConfig { TimeZoneId = "Etc/Nowhere" }, Locale.En)!;
        Assert.Equal(ClockStr.Clock_ZoneMissing.Text(Locale.En), missing.Name);
        Assert.Empty(missing.Relations);
    }

    [Theory]
    [InlineData("stacked", ClockStyle.Digital)]
    [InlineData("minimal", ClockStyle.Digital)]
    [InlineData("thin", ClockStyle.Digital)]
    [InlineData("row", ClockStyle.Digital)]
    [InlineData("tile", ClockStyle.Digital)]
    [InlineData("flip", ClockStyle.Flip)]
    [InlineData("word", ClockStyle.Word)]
    public void S21475_a_saved_clock_of_a_cut_style_loads_as_its_successor(string stored, ClockStyle style)
    {
        var config = JsonSerializer.Deserialize($$"""{"style":"{{stored}}"}""", ClockJsonContext.Default.ClockConfig)!;
        WidgetStyles.Repair(config);
        Assert.Equal(style, config.Style);
    }
}
