using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;

namespace Themia.Widget.Brightness;

/// <summary>
/// [S-19755] The display brightness as one item of the bases (the session lead's design, told the owner 2026-12-09: "Volume and
/// Brightness are the item with a slider where the item's second line is"): the sun as the lead, the kind's own name as the
/// title (no display named, [S-12801]), the slider part in the subtitle's place ([S-19740]) and the level as the value; on the
/// tile the level is its bar. The widget maps its level to the item; the base lays it out.
/// </summary>
public static class BrightnessFace
{
    /// <summary>[S-19755] Its item's parts: the lead, the title, the value, the level's bar (drawn on the tile alone) and the slider.</summary>
    public static ItemShape Shape { get; } = new(Lead: true, Subtitle: false, End: true, Bar: true, Note: false, Reading: true, BarAt: ItemBarAt.Value, Slider: true);

    /// <summary>[S-19755] How its item is drawn: every part, the value's room held to "100 %" (WR-15, [S-19407]).</summary>
    public static ItemDraw Draw(Locale locale) => new([], Shape) { Held = TileValues.Percent(locale) };

    /// <summary>[S-19755] Its card: its base's own (<see cref="ItemBases.Face"/>), the value a share ("100 %").</summary>
    public static WidgetSizing Sizing(BrightnessConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        // [S-18656] On the thin row its name gives way: down to the lead, the slider's least travel and the value.
        var line = ItemLayout.WidestLine([BrightnessStr.Panels_Brightness_Label.Text()]);
        return config.OnBase == ItemBase.Thin
            ? ItemBases.Face(ItemBase.Thin, Shape, line, ItemSliders.ThinValue)
            : ItemBases.Face(config.OnBase, Shape, line, ItemLayout.ReadingWidth);
    }

    /// <summary>
    /// [S-19756] The item at <paramref name="level"/> (0..100). No level (no display with a brightness, not this one's, or not
    /// looked at yet) keeps the face (WR-48, [S-4445]): the sun and the slider disabled at the middle ([S-1941]), the value "--"
    /// disabled, <paramref name="reason"/> its tooltip (none while the displays are not looked at yet, [S-12813]).
    /// </summary>
    public static Item Item(int? level, string? reason, Action<double> set, Action<bool> held)
    {
        var title = BrightnessStr.Panels_Brightness_Label.Text();
        if (level is not { } at)
        {
            return new Item(
                "brightness",
                title,
                new ItemLead(Glyphs.Brightness, ColourRole.TextDisabled),
                End: new ItemEnd(ItemEndKind.Reading, "--", Role: ColourRole.TextDisabled),
                Bar: ItemBar.Track,
                Tooltip: reason ?? string.Empty,
                Muted: true)
            {
                Slider = new ItemSlider(Unavailable.Slider(null), set, Enabled: false, Name: reason ?? title) { Held = held },
            };
        }

        at = Math.Clamp(at, 0, 100);
        var words = BrightnessStr.Panels_Brightness_Level.Format(("level", Formatting.Percent(at / 100.0)));
        return new Item(
            "brightness",
            title,
            new ItemLead(Glyphs.Brightness),
            End: ItemEnd.Percent(Strings.Current, at / 100.0),
            Bar: new ItemBar(at / 100.0),
            Tooltip: words)
        {
            Slider = new ItemSlider(at, set, Name: words) { Held = held },
        };
    }
}
