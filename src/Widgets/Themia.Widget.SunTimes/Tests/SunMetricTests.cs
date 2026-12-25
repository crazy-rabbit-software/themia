using System.Text.Json;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.Sdk.WinUI;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.SunTimes.Tests;

/// <summary>[S-11115] [S-14690] [S-22445] The sun's times, a single metric each: their records, their place.</summary>
public sealed class SunMetricTests
{
    /// <summary>Zurich at the summer solstice's midday (UTC+2).</summary>
    private static readonly DateTimeOffset Noon = new(2026, 6, 21, 12, 0, 0, TimeSpan.FromHours(2));

    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("+2", TimeSpan.FromHours(2), null, null);

    [Fact]
    public void S11115_each_time_is_worked_out_from_the_sky_and_is_a_card_of_its_own()
    {
        var cards = Enum.GetValues<SunTimeKind>().Select(k => SunTimeRules.Card(k, Noon, 47.37, 8.54, Zone)).ToList();

        Assert.All(cards, c => Assert.Null(c.Off));
        Assert.All(cards, c => Assert.True(char.IsDigit(c.Figures[0].Text[0]), c.Figures[0].Text));
        Assert.Equal(cards.Count, cards.Select(c => c.Names[0]).Distinct().Count());
        Assert.Equal(cards.Count, cards.Select(c => c.Figures[0].Text).Distinct().Count());
    }

    [Fact]
    public void S11115_inside_the_polar_circle_a_rise_or_set_that_does_not_happen_is_no_reading_with_its_reason()
        => Assert.All(new[] { SunTimeKind.Sunrise, SunTimeKind.Sunset }, k => Assert.Equal("light all day", Assert.Single(SunTimeRules.Card(k, Noon, 78.2, 15.6, Zone).Off!).Ways[0]));

    [Fact]
    public void S22445_every_time_holds_in_every_box_and_only_daylight_has_a_year()
    {
        foreach (var kind in Enum.GetValues<SunTimeKind>())
        {
            var card = SunTimeRules.Card(kind, Noon, 47.37, 8.54, Zone, year: true);
            MeterWalk.Holds(card);
            Assert.Equal(kind == SunTimeKind.Daylight, card.Graph is not null);
        }
    }

    [Fact]
    public void S22445_a_time_never_stands_without_a_name_from_40_by_40()
        => Assert.All(Enum.GetValues<SunTimeKind>(), kind => Assert.All(new[] { (40.0, 40.0), (50, 40), (60, 60), (100, 30) }, box
            => Assert.True(FactPlans.Of(SunTimeRules.Card(kind, Noon, 47.37, 8.54, Zone), box.Item1, box.Item2).Shows(FactSpot.Name), $"{kind} {box}")));

    [Fact]
    public void S22445_the_short_name_says_that_it_is_the_sun_before_the_bare_word()
    {
        Assert.Equal(["Sunrise", "Sun ↑", "Rise"], SunTimeRules.Card(SunTimeKind.Sunrise, Noon, 47.37, 8.54, Zone).Tags);
        Assert.Equal(["Sunset", "Sun ↓", "Set"], SunTimeRules.Card(SunTimeKind.Sunset, Noon, 47.37, 8.54, Zone).Tags);
    }

    [Fact]
    public void S14690_a_time_card_keeps_its_place()
    {
        var config = new SolarNoonConfig { Latitude = 46.2, Longitude = 6.1 };
        var back = (SolarNoonConfig)JsonSerializer.Deserialize(JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig), StateJson.WidgetConfig)!;
        Assert.Equal((46.2, 6.1), (back.Latitude!.Value, back.Longitude!.Value));
        Assert.Equal(SunTimeKind.Noon, ((SolarNoonConfig)back.Clone()).Time);

        var menu = new WidgetMenuLines(() => { });
        ((IWidgetModule)new SunriseModule()).MenuLines(menu, new SunriseConfig());
        Assert.NotEmpty(menu.Lines);
    }
}
