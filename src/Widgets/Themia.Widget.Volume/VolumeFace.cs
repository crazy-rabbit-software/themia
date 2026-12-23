using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;

namespace Themia.Widget.Volume;

/// <summary>
/// [S-19750] The volume as one item of the bases (the session lead's design, told the owner 2026-12-09: "Volume and Brightness
/// are the item with a slider where the item's second line is"): the speaker in its state as the lead (a press mutes), the
/// kind's own name as the title (WR-77's single readings; no device named, [S-12801]), the slider part in the subtitle's place
/// ([S-19740]) and the level as the value; on the tile the level is its bar. The widget maps its level to the item; the base
/// lays it out.
/// </summary>
public static class VolumeFace
{
    /// <summary>[S-19750] Its item's parts: the lead, the title, the value, the level's bar (drawn on the tile alone) and the slider.</summary>
    public static ItemShape Shape { get; } = new(Lead: true, Subtitle: false, End: true, Bar: true, Note: false, Reading: true, BarAt: ItemBarAt.Value, Slider: true);

    /// <summary>
    /// [S-19750] How its item is drawn: every part, the value's room held to "100 %" (WR-15: the value and the slider's end never
    /// move as the level runs, [S-19407]).
    /// </summary>
    public static ItemDraw Draw(Locale locale) => new([], Shape) { Held = TileValues.Percent(locale) };

    /// <summary>[S-19750] Its card: its base's own (<see cref="ItemBases.Face"/>), the value a share ("100 %").</summary>
    public static WidgetSizing Sizing(VolumeConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        // [S-18656] On the thin row its name gives way: down to the lead, the slider's least travel and the value.
        var line = ItemLayout.WidestLine([VolumeStr.Widget_Volume_Label.Text()]);
        return config.OnBase == ItemBase.Thin
            ? ItemBases.Face(ItemBase.Thin, Shape, line, ItemSliders.ThinValue)
            : ItemBases.Face(config.OnBase, Shape, line, ItemLayout.ReadingWidth);
    }

    /// <summary>
    /// [S-19751] The item for a device at <paramref name="level"/> (0..1; null: no device to set, <paramref name="reason"/> why):
    /// muted, the speaker crossed out, the slider at 0 and the level it goes back to in the disabled role; read-only
    /// (<paramref name="canSet"/> false) the slider greyed and the speaker no control. No device keeps the face (WR-48): the
    /// speaker and the slider disabled at the middle ([S-1940], [S-1941]), the value "--" disabled, the reason its tooltip.
    /// </summary>
    public static Item Item(double? level, bool muted, bool canSet, string? reason, Action mute, Action<double> set, Action<bool> held)
    {
        var title = VolumeStr.Widget_Volume_Label.Text();
        if (level is not { } at)
        {
            return new Item(
                "volume",
                title,
                new ItemLead(Glyphs.Volume3, ColourRole.TextDisabled),
                End: new ItemEnd(ItemEndKind.Reading, "--", Role: ColourRole.TextDisabled),
                Bar: ItemBar.Track,
                Tooltip: reason ?? string.Empty,
                Muted: true)
            {
                Slider = new ItemSlider(Unavailable.Share * 100, set, Enabled: false, Name: reason ?? title) { Held = held },
            };
        }

        var percent = VolumeRules.Percent(at);
        var words = Formatting.Percent(percent / 100.0);
        var pressName = (muted ? Str.Mixer_Unmute : Str.Mixer_Mute).Text();
        return new Item(
            "volume",
            title,
            new ItemLead(AudioLook.OutputGlyph(at, muted), canSet ? ColourRole.TextSecondary : ColourRole.TextDisabled) { Press = canSet ? mute : null, PressName = canSet ? pressName : string.Empty },
            End: ItemEnd.Percent(Strings.Current, percent / 100.0) with { Role = muted || !canSet ? ColourRole.TextDisabled : ColourRole.TextPrimary },
            Bar: new ItemBar(muted ? 0 : percent / 100.0),
            Tooltip: muted ? $"{title} {words} · {Str.WidgetsB_Mixer_Detail_Muted.Text()}" : $"{title} {words}",
            Muted: muted)
        {
            Slider = new ItemSlider(muted ? 0 : percent, set, Enabled: canSet, Name: $"{title} {words}") { Held = held },
        };
    }
}
