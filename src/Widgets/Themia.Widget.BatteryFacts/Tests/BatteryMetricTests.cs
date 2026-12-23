using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.BatteryFacts.Tests;

/// <summary>[S-2423] [S-14660] What the battery reports, a single metric each: the feeds, a desktop without one.</summary>
public sealed class BatteryMetricTests
{
    [Fact]
    public void S14660_each_reads_the_charge_and_the_battery_pack_and_charts_nothing()
    {
        var wants = SystemInterests.For(new BatteryTimeConfig(), @"C:\");
        Assert.Equal([FeedKey.Create(SystemSource.Battery), FeedKey.Create(SystemSource.BatteryPack)], wants.Feeds);
        Assert.Empty(wants.Series);
    }

    [Fact]
    public void S14660_a_machine_without_a_battery_is_a_dash_and_why()
    {
        var card = MetricRules.Plain(BatteryKinds.Of("health"), BatteryDetailRules.Sheet(Locale.En, new BatteryPower(false, null, true, false, null), null));
        Assert.Equal("--", card.Figures[0].Text);
        Assert.NotEmpty(card.Off!);
    }

    [Fact]
    public void S14660_the_time_names_itself_full_in_while_charging()
    {
        var charging = new BatteryPower(true, 40, true, true, null);
        var pack = new BatteryPack(false, 50000, 48000, 20000, 15000, 11400, 120, 31, "LION", "Maker", 1);
        var card = MetricRules.Plain(BatteryKinds.Of("time"), BatteryDetailRules.Sheet(Locale.En, charging, pack));

        Assert.Equal(Strings.Get(Locale.En, Str.Details_Battery_FullIn), card.Names[0]);
    }

    [Fact]
    public void S2023_a_click_opens_its_settings_page()
        => Assert.All(BatteryKinds.All, kind => Assert.Equal("ms-settings:batterysaver", kind.Opens!.Target(kind.Create())!.Value));
}
