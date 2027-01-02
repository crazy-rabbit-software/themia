using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Widget.RecycleBin;

[assembly: ThemiaWidget("recycleBin", typeof(RecycleBinModule))]

namespace Themia.Widget.RecycleBin;

/// <summary>[S-4860] The Recycle Bin: how full it is, with Empty. SPEC.md beside this file.</summary>
public sealed class RecycleBinModule : IWidgetModule
{
    /// <summary>[S-2034] What a click on the card opens ([S-2000]).</summary>
    internal static CardOpen? Opens => CardOpen.Place(RecycleBinState.Target);

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("recycleBin"),
        ConfigType = typeof(RecycleBinConfig),
        CreateDefault = () => new RecycleBinConfig(),
        Json = RecycleBinJsonContext.Default,
        Keywords = ["trash", "bin", "deleted", "empty", "restore", "wastebasket", "deleted files"],
        Label = RecycleBinStr.WidgetsC_Location_RecycleBin.Local(),
        Description = RecycleBinStr.RecycleBin_Desc.Local(),
        Glyph = Glyphs.RecycleBin,
        Sizing = config => HeadLayout.Over(MeterLayout.Slim, ((RecycleBinConfig)config).Head),
        Traits = WidgetTraits.TitleButtons,
        Colours = static _ => [CommonSlots.Graph, .. CommonSlots.Filling],
        Add = new(AddFolderId.Files, 0, 3),
    };

    public FrameworkElement CreateView(IWidgetHost host) => new RecycleBinView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(RecycleBinConfig))]
internal sealed partial class RecycleBinJsonContext : JsonSerializerContext;
