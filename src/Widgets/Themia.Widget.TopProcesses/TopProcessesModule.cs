using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Themia.Widget.TopProcesses;

[assembly: ThemiaWidget("topProcesses", typeof(TopProcessesModule))]

namespace Themia.Widget.TopProcesses;

/// <summary>
/// [S-2410] [S-9701] The busiest processes, ranked by processor or memory, one item each or one per program, on the item base in
/// its styles as the other system lists (owner, 2026-12-11, WR-57). SPEC.md beside this file.
/// </summary>
public sealed class TopProcessesModule : IWidgetModule
{
    /// <summary>[S-2017] A click on the card opens Task Manager.</summary>
    internal static CardOpen? Opens => CardOpen.TaskManager;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("topProcesses"),
        ConfigType = typeof(TopProcessesConfig),
        CreateDefault = () => new TopProcessesConfig(),
        Json = TopProcessesJsonContext.Default,
        Keywords = ["processes", "task manager", "apps", "cpu hog", "memory usage", "running"],
        Label = TopProcessesStr.Details_Catalog_Processes_Label.Local(),
        Description = TopProcessesStr.Details_Catalog_Processes_Desc.Local(),
        Glyph = Glyphs.ListLayout,
        Sizing = c => Sizing((TopProcessesConfig)c),
        TransparentSizing = c => Sizing((TopProcessesConfig)c, WidgetGround.Transparent),
        Traits = WidgetTraits.HasItems,
        Links = LinkUse.Of([LinkTopicId.HoveredApp], [LinkTopicId.HoveredApp, LinkTopicId.SelectedApp]),
        Add = new(AddFolderId.System, 1, 0),
    };

    /// <summary>[S-20413] The processes under the head.</summary>
    private static WidgetSizing Sizing(TopProcessesConfig config, WidgetGround ground = WidgetGround.Card)
        => HeadLayout.Over(ItemLayout.Sizing(config, TopProcessesRules.Parts, reading: true, cells: config.Cells(), ground: ground), config.Head);

    /// <summary>[S-3719] Every option is on the selection's page: the widget has no settings page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
        => TopProcessesMenu.Lines(menu, (TopProcessesConfig)config);

    public FrameworkElement CreateView(IWidgetHost host) => new TopProcessesView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(TopProcessesConfig))]
internal sealed partial class TopProcessesJsonContext : JsonSerializerContext;
