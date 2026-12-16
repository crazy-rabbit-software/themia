using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>
/// [S-19740]..[S-19744] The slider part of the item bases (the session lead's design, 2026-12-09: "Volume and Brightness are the
/// item with a slider where the item's second line is; the Mixer is a list of those items"): an item may carry a track the user
/// drags (<see cref="ItemSlider"/>), the family's slider. Where it stands is its base's: on the row item in the place of the
/// subtitle, under the title (the lead before them, the value block after); on the thin row between the name and the value,
/// on the one line; never on the tile, which shows the value and the item's bar instead. Its room on the thin row is a share
/// of what the lead and the value leave, never under its least travel, so the sliders of a list stand at one place in every
/// row. Pure.
/// </summary>
public static class ItemSliders
{
    /// <summary>[S-19741] The slider's least travel: the family's (<see cref="ControlsRules.MinSlider"/>, 80).</summary>
    public const double Least = ControlsRules.MinSlider;

    /// <summary>[S-19741] The slider's band: as tall as its thumb (<see cref="ControlsRules.SliderThumb"/>, 22), the rail on its middle.</summary>
    public const double Band = ControlsRules.SliderThumb;

    /// <summary>
    /// [S-19742] The slider's share of the room the thin row's name and slider stand in (the mixer's rule since [S-449]): three
    /// fifths, the name the rest, so every row's slider starts at one place.
    /// </summary>
    public const double Share = 0.6;

    /// <summary>[S-19742] Between the thin row's name and its slider.</summary>
    public const double Gap = FamilySpace.S2;

    /// <summary>[S-19742] The least of a name a thin row keeps beside its slider: the start of a word (four insets, 48).</summary>
    public const double NameLeast = 4 * FamilySpace.Inset;

    /// <summary>
    /// [S-19740] Whether an item in <paramref name="style"/> draws its slider: the row item (List) and the thin row (Column list);
    /// never the tile, a table, a dense row or a kind's own columns.
    /// </summary>
    public static bool Shows(ItemStyle style) => style is ItemStyle.List or ItemStyle.ColumnList;

    /// <summary>
    /// [S-19743] Whether an item in <paramref name="style"/> draws its bar where it has <paramref name="slider"/>: a slider shown is
    /// the share, so the bar beside it is not drawn; the tile, which draws no slider, draws the bar along its foot.
    /// </summary>
    public static bool DrawsBar(ItemStyle style, bool slider) => ItemLayout.DrawsBar(style) && !(slider && Shows(style));

    /// <summary>
    /// [S-19741] The row item's middle with a slider: the title's line (Body) over the slider's band, 42, centred down the 60 row
    /// as every part of an item whose bar lies at its value (9 over and under it).
    /// </summary>
    public static double RowStack => FamilyType.Body.LineHeight + Band;

    /// <summary>
    /// [S-19742] The thin row's name and slider in <paramref name="room"/> (what the lead, the value block and their gaps leave):
    /// the slider <see cref="Share"/> of it, never under <see cref="Least"/>; the name what is left after <see cref="Gap"/>.
    /// </summary>
    public static (double Name, double Slider) Split(double room)
    {
        room = double.IsFinite(room) ? Math.Max(0, room) : 0;
        var slider = Math.Min(room, Math.Max(Least, Math.Floor(room * Share)));
        return (Math.Max(0, room - slider - Gap), slider);
    }

    /// <summary>
    /// [S-19784] The thin row's name and slider where the item may have no name to draw (<paramref name="named"/> false: its
    /// title and subtitle all left out): the slider takes the whole room, no empty share before it; else <see cref="Split(double)"/>.
    /// </summary>
    public static (double Name, double Slider) Split(double room, bool named)
        => named ? Split(room) : (0, double.IsFinite(room) ? Math.Max(0, room) : 0);

    /// <summary>
    /// [S-19791] The thin row's name and slider in <paramref name="room"/> where the name goes first (<c>ItemSlider.NameWhole</c>):
    /// the name its <paramref name="name"/> width, the slider the rest after <see cref="Gap"/>, never under <see cref="Least"/>
    /// (the name then cut).
    /// </summary>
    public static (double Name, double Slider) NameFirst(double room, double name)
    {
        room = double.IsFinite(room) ? Math.Max(0, room) : 0;
        name = double.IsFinite(name) ? Math.Max(0, name) : 0;
        var slider = Math.Min(room, Math.Max(Least, room - name - Gap));
        return (Math.Max(0, room - slider - Gap), slider);
    }

    /// <summary>
    /// [S-19791] The thin row's middle that holds a name <paramref name="name"/> wide whole beside the slider's least
    /// (<see cref="NameFirst"/>).
    /// </summary>
    public static double NameFirstMiddle(double name) => (double.IsFinite(name) ? Math.Max(0, name) : 0) + Gap + Least;

    /// <summary>
    /// [S-19744] The room an item's middle takes at its card's least, on <paramref name="itemBase"/>: without a slider its texts'
    /// (<paramref name="line"/>); with one on the row item the wider of the texts and the slider's least travel (the title stands
    /// over it), on the thin row the start of the name, the gap and the slider's least.
    /// </summary>
    public static double Middle(ItemBase itemBase, bool slider, double line)
    {
        line = double.IsFinite(line) ? Math.Max(0, line) : 0;
        return !slider ? line
            : itemBase switch
            {
                ItemBase.Thin => Math.Min(line, NameLeast) + Gap + Least,
                ItemBase.Row => Math.Max(line, Least),
                _ => line,
            };
    }

    /// <summary>[S-19744] A share's value block on the thin row: "100 %" in its words' type (BodyStrong), 40.</summary>
    public static double ThinValue => Math.Ceiling(HeroFit.Ems("100 %") * FamilyType.BodyStrong.FontSize);

    /// <summary>
    /// [S-19744] A list's least width where its items carry a slider: its inset, a lead, the middle's least, the value block of a
    /// share ("100 %") where <paramref name="shape"/> has an end, and its controls beside it where it states some (the mixer's
    /// mute, <see cref="BaseStyles.Beside"/>), on the row item or the thin row; never under the list's own least.
    /// </summary>
    public static double ListLeast(ItemStyle style, ItemShape shape)
    {
        var itemBase = ItemBases.Of(style) ?? ItemBase.Row;
        var lead = shape.Lead ? ItemBases.LeadSide(itemBase) + FamilySpace.GlyphGap : 0;
        var end = !shape.End ? 0
            : FamilySpace.S3 + (itemBase == ItemBase.Thin ? ThinValue : ItemLayout.ReadingWidth);
        var controls = BaseStyles.Beside(ItemControls.Place(itemBase, shape.Controls), shape.Controls);
        return Math.Max(ItemLayout.LeastWidth, Math.Ceiling((2 * FamilySpace.Inset) + lead + Middle(itemBase, true, NameLeast) + end + controls));
    }
}
