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
using Themia.Widget.ViewSwitcher;

[assembly: ThemiaWidget("viewSwitcher", typeof(ViewSwitcherModule))]

namespace Themia.Widget.ViewSwitcher;

/// <summary>[S-24610] The view switcher: the display's view bar as a widget. Its behaviour is SPEC.md beside this file.</summary>
public sealed class ViewSwitcherModule : IWidgetModule
{
    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("viewSwitcher"),
        ConfigType = typeof(ViewSwitcherConfig),
        CreateDefault = () => new ViewSwitcherConfig(),
        Json = ViewSwitcherJsonContext.Default,
        Label = ViewSwitcherStr.ViewSwitcher_Label.Local(),
        Description = ViewSwitcherStr.ViewSwitcher_Desc.Local(),
        Glyph = Glyphs.View,
        Keywords = ["screen", "space", "desktop", "workspace", "switch", "views", "pages", "pager", "view bar"],
        Sizing = c => Natural((ViewSwitcherConfig)c),
        Traits = WidgetTraits.None,
        Colours = static c => c is ViewSwitcherConfig { Style: ViewBarType.Inline or ViewBarType.Dots } ? [CommonSlots.Main(Str.Widget_Colours_Selected)] : [],
        // Beside the fence: what arranges the desktop itself.
        Add = new(AddFolderId.Files, 0, 6),
    };

    public FrameworkElement CreateView(IWidgetHost host) => new ViewSwitcherView(host);

    /// <summary>[S-24614] A new one is about as large as the view bar with three views on it.</summary>
    private static WidgetSizing Natural(ViewSwitcherConfig config)
    {
        var icons = config.Labels == ViewBarLabels.IconOnly;
        return config.Style switch
        {
            ViewBarType.Dots => WidgetSizing.Of(110, 40),
            ViewBarType.Select or ViewBarType.Cycle => WidgetSizing.Of(icons ? 80 : 160, 40),
            ViewBarType.Arrows => WidgetSizing.Of(icons ? 120 : 220, 40),
            _ => WidgetSizing.Of(icons ? 120 : 320, 40),
        };
    }

    /// <summary>[S-24610] Under the style its labels, as the view bar's own card has them; [S-24613] then whether it stands on every view.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        if (config is not ViewSwitcherConfig switcher)
        {
            return;
        }

        if (ViewSwitchRules.UsesLabels(switcher.Style))
        {
            List<(ViewBarLabels, string)> labels =
            [
                (ViewBarLabels.IconAndText, Str.Shell_ViewBar_LabelsIconAndText.Text()),
                (ViewBarLabels.IconOnly, Str.Shell_ViewBar_LabelsIconOnly.Text()),
                (ViewBarLabels.TextOnly, Str.Shell_ViewBar_LabelsTextOnly.Text()),
            ];
            menu.StyleLines.Add(menu.Choice(Glyphs.Tag, Str.BarMenus_ViewBar_Labels.Text(), labels, switcher.Labels, value => switcher.Labels = value));
        }

        menu.Lines.Add(menu.Toggle(Glyphs.View, ViewSwitcherStr.ViewSwitcher_EveryView.Text(), switcher.EveryView, on => switcher.EveryView = on));
    }
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ViewSwitcherConfig))]
internal sealed partial class ViewSwitcherJsonContext : JsonSerializerContext;
