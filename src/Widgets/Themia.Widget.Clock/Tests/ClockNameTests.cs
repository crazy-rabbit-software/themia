using Themia.App.Shell.Config;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Faces;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Clock.Tests;

/// <summary>[S-25140]..[S-25143] A clock's own name: how it is kept, where it stands and what is said of the city it stands for.</summary>
public sealed class ClockNameTests
{
    private const string Family = "\U0001F468\u200D\U0001F469\u200D\U0001F467";

    /// <summary>Tokyo is a day ahead of every zone west of it then.</summary>
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);

    private static ClockCity? City(ClockConfig config) => ClockFormatter.City(Now, config, Locale.En);

    private static string Plain(string text) => text.Trim('\u2068', '\u2069');

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("  \t ", null)]
    [InlineData("\u200D\u200F", null)]
    [InlineData("  Mum  ", "Mum")]
    [InlineData("Office\nNew York", "Office New York")]
    [InlineData("Office\u2028New York\r", "Office New York")]
    [InlineData("\u05D0\u05DE\u05D0", "\u05D0\u05DE\u05D0")]
    [InlineData(Family + " Mum", Family + " Mum")]
    public void S25140_a_name_is_one_line_without_spaces_round_it(string? typed, string? kept)
        => Assert.Equal(kept, ClockConfig.CleanName(typed));

    [Fact]
    public void S25140_a_long_name_is_cut_between_letters_never_inside_one()
    {
        Assert.Equal(new string('x', ClockConfig.MaxName), ClockConfig.CleanName(new string('x', 60)));
        Assert.Equal(new string('x', 35), ClockConfig.CleanName(new string('x', 35) + Family));
        Assert.Equal(new string('x', 39), ClockConfig.CleanName(new string('x', 39) + "e\u0301"));
        Assert.Equal(new string('x', 39), ClockConfig.CleanName(new string('x', 39) + " y"));
    }

    [Fact]
    public void S25140_a_new_clock_has_no_name_and_a_hand_edited_one_is_cleaned()
    {
        Assert.Null(new ClockConfig().Name);
        var config = new ClockConfig { Name = " Mum\n" };
        Assert.Single(config.Repair());
        Assert.Equal("Mum", config.Name);
        Assert.Empty(config.Repair());
    }

    [Fact]
    public void S25140_the_name_is_typed_on_the_clocks_page_and_an_empty_box_takes_it_away()
    {
        var saves = 0;
        var config = new ClockConfig { TimeZoneId = "Asia/Tokyo" };
        SettingsAsk Line()
        {
            var menu = new WidgetMenuLines(() => saves++);
            ClockMenu.Lines(menu, config);
            return menu.Lines.OfType<SettingsAsk>().Single();
        }

        Assert.Equal((ClockStr.Clock_NameLabel.Text(), "Tokyo"), (Line().Text, Line().Placeholder));
        Line().Done(" Mum ");
        Assert.Equal(("Mum", 1), (config.Name, saves));
        Line().Done(string.Empty);
        Assert.Equal((null, 2), (config.Name, saves));
    }

    [Fact]
    public void S25141_the_name_stands_in_the_citys_place_and_what_follows_stays()
    {
        var tokyo = new ClockConfig { TimeZoneId = "Asia/Tokyo", OffsetMode = ClockOffsetMode.Utc };
        var named = new ClockConfig { TimeZoneId = "Asia/Tokyo", OffsetMode = ClockOffsetMode.Utc, Name = "Mum" };
        Assert.Equal("Mum", Plain(City(named)!.Name));
        Assert.Contains("UTC+9", City(named)!.Relations[0], StringComparison.Ordinal);
        Assert.Equal(City(tokyo)!.Relations, City(named)!.Relations);
        Assert.Empty(City(named)!.Shorter);
    }

    [Fact]
    public void S25141_a_clock_on_this_pcs_own_time_has_its_name_alone()
    {
        var own = City(new ClockConfig { Name = "Home", OffsetMode = ClockOffsetMode.Local })!;
        Assert.Equal("Home", Plain(own.Name));
        Assert.Empty(own.Relations);
        Assert.Null(City(new ClockConfig()));
    }

    [Fact]
    public void S25141_a_zone_that_is_not_found_is_said_before_the_name()
    {
        var missing = new ClockConfig { TimeZoneId = "Etc/Nowhere", Name = "Mum" };
        Assert.Equal(ClockStr.Clock_ZoneMissing.Text(Locale.En), City(missing)!.Name);
        Assert.Null(ClockFormatter.Tip(missing, cut: false));
    }

    [Theory]
    [InlineData(null, "Asia/Tokyo", true, null)]
    [InlineData("Mum", null, false, null)]
    [InlineData("Mum", null, true, "Mum")]
    [InlineData("Mum", "Asia/Tokyo", false, "Tokyo")]
    [InlineData("Mum", "Asia/Tokyo", true, "Mum\nTokyo")]
    [InlineData("tokyo", "Asia/Tokyo", false, null)]
    public void S25142_the_tip_says_the_city_the_name_stands_for_and_a_cut_name_whole(string? name, string? zone, bool cut, string? tip)
        => Assert.Equal(tip, ClockFormatter.Tip(new ClockConfig { Name = name, TimeZoneId = zone }, cut));

    [Fact]
    public void S25143_a_name_has_a_direction_of_its_own()
        => Assert.Equal("\u2068\u05D0\u05DE\u05D0\u2069", City(new ClockConfig { Name = "\u05D0\u05DE\u05D0" })!.Name);
}
