using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Widget.ViewSwitcher;

/// <summary>[S-24610] What one view switcher remembers: how it offers the views, what names them, and whether it stands on every view.</summary>
public sealed class ViewSwitcherConfig : WidgetConfig, IStyled, IOnEveryView
{
    private static readonly StyleOption[] Modes =
    [
        StyleOption.Of(ViewBarType.Inline, Str.Shell_ViewBar_TypeInline.Local(), 0xF0E2),
        StyleOption.Of(ViewBarType.Select, Str.Shell_ViewBar_TypeSelect.Local(), 0xE70D),
        StyleOption.Of(ViewBarType.Dots, Str.Shell_ViewBar_TypeDots.Local(), 0xE712),
        StyleOption.Of(ViewBarType.Arrows, Str.Shell_ViewBar_TypeArrows.Local(), 0xE8AB),
        StyleOption.Of(ViewBarType.Cycle, Str.Shell_ViewBar_TypeCycle.Local(), 0xE76C),
    ];

    /// <summary>[S-24610] The view bar's own styles, by its own enum: one more there is one more here.</summary>
    [JsonConverter(typeof(StyleJsonConverter<ViewBarType>))]
    public ViewBarType Style { get; set; } = ViewBarType.Inline;

    /// <summary>[S-24610] What names a view, as on the view bar; the dots have none.</summary>
    [JsonConverter(typeof(StyleJsonConverter<ViewBarLabels>))]
    public ViewBarLabels Labels { get; set; } = ViewBarLabels.IconAndText;

    /// <summary>[S-24613] A new one stands on every view: one on a single view is gone after its first click.</summary>
    public bool EveryView { get; set; } = true;

    public string? EveryViewId { get; set; }

    IReadOnlyList<StyleOption> IStyled.Styles => Modes;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (ViewBarType)value;
    }

    public override WidgetConfig Clone() => new ViewSwitcherConfig
    {
        Style = Style,
        Labels = Labels,
        EveryView = EveryView,
        EveryViewId = EveryViewId,
    };

    public override IReadOnlyList<string> Repair()
    {
        if (Enum.IsDefined(Labels))
        {
            return [];
        }

        Labels = ViewBarLabels.IconAndText;
        return ["view switcher labels unknown; icon and text"];
    }
}
