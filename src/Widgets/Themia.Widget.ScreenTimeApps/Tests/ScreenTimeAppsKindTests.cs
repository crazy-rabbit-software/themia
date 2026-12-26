using System.Text.Json;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Widget.Cpu;
using Themia.Widget.ScreenTime;
using Themia.Widget.TopProcesses;
using Xunit;

namespace Themia.Widget.ScreenTimeApps.Tests;

/// <summary>
/// [S-7400] [S-7402] Screen time's apps are a widget of their own (WR-85): its own kind beside the Screen time reading, as Top
/// processes is beside CPU; its settings stored and copied.
/// </summary>
public sealed class ScreenTimeAppsKindTests
{
    private static WidgetDescriptor Apps => new ScreenTimeAppsModule().Descriptor;

    [Fact]
    public void S7400_the_app_list_is_its_own_kind_with_items_and_styles()
    {
        Assert.Equal(new WidgetId("screenTimeApps"), Apps.Id);
        Assert.Equal(WidgetTraits.HasItems, Apps.Traits);
        Assert.Equal(6, ((IStyled)new ScreenTimeAppsConfig()).Styles.Count);

        // It lights and picks the app pointed at for the view's other widgets, and follows them and the day picked.
        Assert.Equal([LinkTopicId.HoveredApp, LinkTopicId.SelectedApp], Apps.Links.Publishes);
        Assert.Equal([LinkTopicId.HoveredApp, LinkTopicId.SelectedApp, LinkTopicId.SelectedDate], Apps.Links.Follows);
    }

    [Fact]
    public void S24633_a_new_card_is_as_high_as_its_style_is_read_by()
    {
        static SizeDip Of(ScreenTimeAppsStyle style) => Apps.Sizing(new ScreenTimeAppsConfig { Style = style }).Natural;
        Assert.All(Enum.GetValues<ScreenTimeAppsStyle>(), s => Assert.Equal(300, Of(s).Width));
        Assert.Equal(
            (220d, 180d, 210d, 60d, 100d, 180d),
            (Of(ScreenTimeAppsStyle.Bars).Height, Of(ScreenTimeAppsStyle.Columns).Height, Of(ScreenTimeAppsStyle.List).Height, Of(ScreenTimeAppsStyle.Split).Height, Of(ScreenTimeAppsStyle.Gauge).Height, Of(ScreenTimeAppsStyle.Areas).Height));
    }

    [Fact]
    public void S7402_it_stands_to_screen_time_as_top_processes_to_cpu()
    {
        var cpu = new CpuModule().Descriptor.Add!;
        var processes = new TopProcessesModule().Descriptor.Add!;
        var reading = new ScreenTimeModule().Descriptor.Add!;
        var list = Apps.Add!;

        Assert.Equal((AddFolderId.System, AddFolderId.System), (list.Shelf, reading.Shelf));
        Assert.Equal(processes.Shelf, cpu.Shelf);
        Assert.Equal(processes.Group - cpu.Group, list.Group - reading.Group);
        Assert.Equal(processes.Group, list.Group);
    }

    [Fact]
    public void S7400_every_setting_is_stored_read_back_and_kept_by_clone()
    {
        var config = new ScreenTimeAppsConfig { Period = ScreenTimePeriod.Month, Style = ScreenTimeAppsStyle.Gauge };
        var json = JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig);
        var back = Assert.IsType<ScreenTimeAppsConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        var copy = (ScreenTimeAppsConfig)back.Clone();
        Assert.Equal((ScreenTimePeriod.Month, ScreenTimeAppsStyle.Gauge, new WidgetId("screenTimeApps")), (copy.Period, copy.Style, back.Kind));
        var node = System.Text.Json.Nodes.JsonNode.Parse(json)!;
        Assert.Null(node["density"]);
        Assert.Null(node["lines"]);
        Assert.Null(node["rows"]);
        Assert.Null(node["hiddenParts"]);
    }
}
