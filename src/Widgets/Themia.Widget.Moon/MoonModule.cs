using Themia.Core.Links;
using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Widget.Moon;

[assembly: ThemiaWidget("moon", typeof(MoonModule))]

namespace Themia.Widget.Moon;

/// <summary>[S-21260] The moon where the observer is: when it is full, whether it is up tonight, and its path. SPEC.md beside this file.</summary>
public sealed class MoonModule : IWidgetModule
{
    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("moon"),
        ConfigType = typeof(MoonConfig),
        CreateDefault = () => new MoonConfig(),
        Json = MoonJsonContext.Default,
        Keywords = ["moon phase", "full moon", "new moon", "moonrise", "moonset", "lunar", "astronomy"],
        Label = MoonStr.WidgetsC_Moon_Label.Local(),
        Description = MoonStr.WidgetsC_Moon_Desc.Local(),
        Glyph = Glyphs.Moon,
        Sizing = c => MoonLayout.Sizing((MoonConfig)c),
        Traits = WidgetTraits.None,
        Colours = static _ => [new(ColourRole.Moon, Str.Groups_Recipe_Moon.Local())],
        Links = LinkUse.None,
        Add = new(AddFolderId.Weather, 1, 2),
    };

    /// <summary>[S-3719] Every option is on the selection's page: the widget has no settings page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
        => MoonMenu.Lines(menu, (MoonConfig)config);

    public FrameworkElement CreateView(IWidgetHost host) => new MoonView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(MoonConfig))]
internal sealed partial class MoonJsonContext : JsonSerializerContext;
