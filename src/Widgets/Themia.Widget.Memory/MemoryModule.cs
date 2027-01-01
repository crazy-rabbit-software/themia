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
using Themia.Widget.Memory;

[assembly: ThemiaWidget("memory", typeof(MemoryModule))]

namespace Themia.Widget.Memory;

/// <summary>[S-1130] Physical memory, on the meters' card ([S-20950]). SPEC.md beside this file.</summary>
public sealed class MemoryModule : IWidgetModule
{
    /// <summary>[S-2012] A click on the card opens Task Manager.</summary>
    internal static CardOpen? Opens => CardOpen.TaskManager;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("memory"),
        ConfigType = typeof(MemoryConfig),
        CreateDefault = () => new MemoryConfig(),
        Json = MemoryJsonContext.Default,
        Keywords = ["ram", "usage", "performance", "task manager", "system monitor"],
        Label = MemoryStr.WidgetsA_Catalog_Memory_Label.Local(),
        Description = MemoryStr.WidgetsA_Catalog_Memory_Description.Local(),
        Glyph = Glyphs.Memory,
        Sizing = c => Sizing((MemoryConfig)c),
        Traits = WidgetTraits.None,
        Colours = static c => CommonSlots.Meter(c, CommonSlots.Load),
        Links = LinkUse.Of([], [LinkTopicId.HoveredInstant]),
        Add = new(AddFolderId.System, 0, 1),
    };

    /// <summary>[S-20959] The meters' one design at every size, under its title bar.</summary>
    internal static WidgetSizing Sizing(MemoryConfig config) => HeadLayout.Over(MeterLayout.NaturalIn(config), config.Head);

    /// <summary>[S-20965] The span its graph, its peak and its average are of.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
        => MeterMenuLines.Add(menu, (MemoryConfig)config);

    public FrameworkElement CreateView(IWidgetHost host) => new MeterCard(host, new MemoryMeter());
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(MemoryConfig))]
internal sealed partial class MemoryJsonContext : JsonSerializerContext;
