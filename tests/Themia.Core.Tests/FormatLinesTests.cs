using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24372] The regional formats' lines, as every page that has them shows them.</summary>
public sealed class FormatLinesTests
{
    private const WidgetFormats All = WidgetFormats.Clock | WidgetFormats.WeekStart | WidgetFormats.Temperature;

    private static readonly RegionValues Windows = new(Use24Hour: false, WeekStartDay.Sunday, TemperatureUnit.Fahrenheit);

    private static IReadOnlyList<SettingsChoice> Lines(RegionPreferences region, WidgetFormats formats = All) => FormatLines.Of(formats, region, Windows, set => set(region));

    [Fact]
    public void S24372_each_format_asked_for_is_a_line_and_no_other()
    {
        Assert.Equal(["Time format", "Start of week", "Temperature unit"], Lines(new()).Select(l => l.Text));
        Assert.Equal([FormatLines.WeekStart], Lines(new(), WidgetFormats.WeekStart).Select(l => l.Key));
        Assert.Empty(Lines(new(), WidgetFormats.None));
    }

    [Fact]
    public void S3771_each_format_offers_what_windows_says_first_and_says_so_while_it_follows_it()
    {
        var region = new RegionPreferences();
        Assert.Equal(["Windows (12-hour)", "Windows (Sunday)", "Windows (°F)"], Lines(region).Select(l => l.Value));
        Assert.All(Lines(region), l => Assert.True(l.Options[0].Holds));

        Lines(region)[0].Options.Single(o => o.Key == "timeFormat/TwentyFour").Pick();
        Assert.Equal("24-hour", Lines(region)[0].Value);
    }

    [Theory]
    [InlineData(0, "timeFormat/TwentyFour")]
    [InlineData(1, "weekStart/Saturday")]
    [InlineData(2, "temperatureUnit/Celsius")]
    public void S24372_a_pick_writes_its_format_alone_and_the_one_that_holds_writes_nothing(int at, string option)
    {
        var region = new RegionPreferences();
        Lines(region)[at].Options.Single(o => o.Key == option).Pick();

        Assert.Equal(
            (at == 0 ? ClockHours.TwentyFour : ClockHours.System, at == 1 ? FirstWeekday.Saturday : FirstWeekday.System, at == 2 ? TemperatureScale.Celsius : TemperatureScale.System),
            (region.Clock, region.WeekStart, region.Temperature));

        var stored = 0;
        FormatLines.Of(All, region, Windows, _ => stored++)[at].Options.Single(o => o.Holds).Pick();
        Assert.Equal(0, stored);
    }
}
