using Themia.App.Services;
using Themia.App.Widgets.Meters;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Network.Tests;

/// <summary>[S-1191] The network reading: download over upload, two items of one list.</summary>
public sealed class NetworkTests
{
    private static readonly ReadoutText Worst = ReadoutRules.Split(Formatting.Rate(1023 * 1024));

    [Fact]
    public void S1191_download_and_upload_are_two_items_two_items_tall()
    {
        var kind = ModuleCatalog.Of(new WidgetId("network"));
        var sizing = kind.SizingOf();
        Assert.Equal(2 * 60, sizing.Natural.Height);
        Assert.Equal(sizing.Min.Height, sizing.Natural.Height);
        Assert.True(sizing.KeepsHeight);
        Assert.Equal(MeterSizing.Item(Worst, items: 2).Min.Width, sizing.Min.Width);
        Assert.True(sizing.Min.Width >= 12 + 36 + 8 + 12 + Themia.Sdk.Items.ItemLayout.ValueWidth(Worst) + 12);
        Assert.Equal(SizeStretch.Ceiling, sizing.Max.Width); // relaxed, [S-12411]
        Assert.Equal(["number", "graphBehind", "graphBelow"], WidgetStyles.For(new WidgetId("network")).Select(s => s.Name));
        Assert.Equal(SystemInterests.Chart(SystemSource.Network).Series, SystemInterests.For(new NetworkConfig(), @"C:\").Series);
    }

    [Fact]
    public void S1191_each_direction_is_its_arrow_its_name_and_its_rate_without_a_bar()
    {
        var items = new NetworkMeter().Items(new MeterReading(0.4, Formatting.Rate(3.4 * 1024 * 1024), true, Value: 3.4 * 1024 * 1024, Second: 286 * 1024), ColourRole.Accent);
        Assert.Equal(["down", "up"], items.Select(i => i.Id));
        Assert.All(items, i => Assert.Null(i.Bar));
        Assert.Equal(ReadoutRules.Split(Formatting.Rate(286 * 1024)).Value, items[1].End!.Value);

        // No reading: both "--", the line saying why (WR-10).
        var none = new NetworkMeter().Items(MeterReading.Unavailable("Not connected"), ColourRole.Accent);
        Assert.All(none, i => Assert.Equal(("--", "Not connected"), (i.End!.Value, i.Subtitle)));
    }
}
