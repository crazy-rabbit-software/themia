using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.App.Widgets.Meters;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.Gpu;

[assembly: ThemiaWidget("gpu", typeof(GpuModule))]

namespace Themia.Widget.Gpu;

/// <summary>[S-430] One graphics adapter's load, its last hour and its facts, in one design ([S-21400]). SPEC.md beside this file.</summary>
public sealed class GpuModule : IWidgetModule
{
    /// <summary>[S-2014] A click on the card opens Task Manager.</summary>
    internal static CardOpen? Opens => CardOpen.TaskManager;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("gpu"),
        ConfigType = typeof(GpuConfig),
        CreateDefault = () => new GpuConfig(),
        Json = GpuJsonContext.Default,
        Keywords = ["graphics", "vram", "nvidia", "amd", "video card", "system monitor"],
        Label = GpuStr.WidgetsA_Catalog_Gpu_Label.Local(),
        Description = GpuStr.Shell_Meters_GpuDescription.Local(),
        Glyph = Glyphs.Gpu,
        Traits = WidgetTraits.None,
        Colours = static c => CommonSlots.Meter(c, CommonSlots.Load),
        Sizing = c => Sizing((GpuConfig)c),
        Links = LinkUse.Of([], [LinkTopicId.HoveredInstant]),
        Add = new(AddFolderId.System, 0, 2),
        Merges = GpuMerges.All,
    };

    /// <summary>[S-20959] The meters' one design at every size, under its title bar.</summary>
    internal static WidgetSizing Sizing(GpuConfig config) => HeadLayout.Over(MeterLayout.NaturalIn(config), config.Head);

    /// <summary>[S-3719] Every option is on the selection's page: the widget has no settings page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        GpuMenu.Lines(menu, (GpuConfig)config, GpuAdapters.List());
    }

    public FrameworkElement CreateView(IWidgetHost host) => new MeterCard(host, new GpuMeter());
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(GpuConfig))]
internal sealed partial class GpuJsonContext : JsonSerializerContext;
