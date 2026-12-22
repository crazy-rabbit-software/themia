using System.Text.Json;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Themia.Widget.Cpu;
using Themia.Widget.ScreenTime;
using Themia.Widget.TopProcesses;
using Xunit;

namespace Themia.Widget.ScreenTimeApps.Tests;

/// <summary>
/// [S-7400]..[S-7402] Screen time's apps are a widget of their own (WR-85): its own kind beside the Screen time reading, as Top
/// processes is beside CPU; the apps' figures its own parts; its settings stored and copied.
/// </summary>
public sealed class ScreenTimeAppsKindTests
{
    private static WidgetDescriptor Apps => new ScreenTimeAppsModule().Descriptor;

    [Fact]
    public void S7400_the_app_list_is_its_own_kind_with_items_and_no_style()
    {
        Assert.Equal(new WidgetId("screenTimeApps"), Apps.Id);
        Assert.Equal(WidgetTraits.HasItems, Apps.Traits);
        Assert.IsNotAssignableFrom<IStyled>(new ScreenTimeAppsConfig());

        // It lights and picks the app pointed at for the view's other widgets, and follows them and the day picked.
        Assert.Equal([LinkTopicId.HoveredApp, LinkTopicId.SelectedApp], Apps.Links.Publishes);
        Assert.Equal([LinkTopicId.HoveredApp, LinkTopicId.SelectedApp, LinkTopicId.SelectedDate], Apps.Links.Follows);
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
    public void S7401_the_apps_figures_are_its_parts_and_screen_time_has_none()
    {
        Assert.Equal([ScreenTimeAppsPart.Percent], new ScreenTimeAppsConfig().HiddenParts);
        Assert.DoesNotContain(typeof(ScreenTimeConfig).GetInterfaces(), i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IHasParts<>));
        Assert.False(typeof(IKitRows).IsAssignableFrom(typeof(ScreenTimeConfig)));

        // The average is a window's alone: a day's average is its time.
        IHasParts<ScreenTimeAppsPart> day = new ScreenTimeAppsConfig { Period = ScreenTimePeriod.Day };
        IHasParts<ScreenTimeAppsPart> week = new ScreenTimeAppsConfig { Period = ScreenTimePeriod.Week };
        Assert.False(day.Offers(ScreenTimeAppsPart.Average));
        Assert.True(day.Offers(ScreenTimeAppsPart.Percent));
        Assert.True(week.Offers(ScreenTimeAppsPart.Average));
    }

    [Fact]
    public void S7400_every_setting_is_stored_read_back_and_kept_by_clone()
    {
        var config = new ScreenTimeAppsConfig { Period = ScreenTimePeriod.Month, HiddenParts = [ScreenTimeAppsPart.Average] };
        var json = JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig);
        var back = Assert.IsType<ScreenTimeAppsConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        var copy = (ScreenTimeAppsConfig)back.Clone();
        Assert.Equal((ScreenTimePeriod.Month, false, true, new WidgetId("screenTimeApps")),
            (copy.Period, PartRules.Shows(copy, ScreenTimeAppsPart.Average), PartRules.Shows(copy, ScreenTimeAppsPart.Percent), back.Kind));
        var node = System.Text.Json.Nodes.JsonNode.Parse(json)!;
        Assert.Null(node["style"]);
        Assert.Null(node["lines"]);
        Assert.Null(node["rows"]);
    }
}
