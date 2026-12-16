using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>
/// [S-18700] A single-item kind whose Style picker is its base (the timers, WR-59, WR-63): Row (the default), Thin row, Tile,
/// and Gauge where an arc means something; one picker, no base line beside it ([S-18686]: <see cref="IItemBase.OffersBase"/>
/// false). Its options' words and glyphs are the bases' own, so every such kind offers them alike.
/// </summary>
public static class BaseStyles
{
    /// <summary>The Row option for <paramref name="value"/>.</summary>
    public static StyleOption Row<T>(T value) where T : struct, Enum => StyleOption.Of(value, Str.Items_Base_Row.Local(), 0xEA37);

    /// <summary>The Thin row option for <paramref name="value"/>.</summary>
    public static StyleOption Thin<T>(T value) where T : struct, Enum => StyleOption.Of(value, Str.Items_Base_Thin.Local(), 0xE8FD);

    /// <summary>The Tile option for <paramref name="value"/>.</summary>
    public static StyleOption Tile<T>(T value) where T : struct, Enum => StyleOption.Of(value, Str.Items_Base_Tile.Local(), 0xF0E2);

    /// <summary>The Gauge option for <paramref name="value"/>.</summary>
    public static StyleOption Gauge<T>(T value) where T : struct, Enum => StyleOption.Of(value, Str.Items_Base_Gauge.Local(), 0xEC4A);

    /// <summary>
    /// [S-18700] The card of one item on <paramref name="itemBase"/> (null: the gauge, <paramref name="gauge"/>): the base's own
    /// sizing (<see cref="ItemBases.Face"/>, <see cref="GaugeLayout.Sizing"/>), its controls part counted
    /// (<see cref="ItemShape.Controls"/>, <see cref="GaugeSpec.Controls"/>). <paramref name="end"/> is the value block's width;
    /// controls beside the texts (the slot, the thin row's) add theirs (<see cref="Beside"/>).
    /// </summary>
    public static WidgetSizing Sizing(ItemBase? itemBase, ItemShape shape, double widestLine, double end, GaugeSpec gauge, bool aSwitch = false, bool whole = false)
    {
        if (itemBase is not { } on)
        {
            return GaugeLayout.Sizing(gauge);
        }

        var place = ItemControls.Place(on, shape.Controls);
        return ItemBases.Face(on, shape, widestLine, end + Beside(place, shape.Controls, aSwitch), whole: whole);
    }

    /// <summary>
    /// [S-18691] [S-18692] The room controls on the value's row take (12 before them): an icon square for every control the
    /// kind states, at most three, at the slot's size on the row and the small one on the thin row (WR-71: icon buttons, no
    /// words), and at least a switch where the kind has one (<paramref name="aSwitch"/>). The tile's one takes none across.
    /// </summary>
    public static double Beside(ControlsPlace place, int stated, bool aSwitch = false)
    {
        var shown = Math.Min(stated, ItemControls.MostShown);
        return place switch
        {
            ControlsPlace.Slot => FamilySpace.S3 + Math.Max(aSwitch ? ControlsRules.SwitchWidth : 0, ItemControls.SlotWidth(shown)),
            ControlsPlace.Inline => FamilySpace.S3 + Math.Max(aSwitch ? ControlsRules.SwitchWidth : 0, ItemControls.Width(shown)),
            _ => 0,
        };
    }

    /// <summary>
    /// [S-18656] The gap before an item's inline controls in <paramref name="room"/> (what the name and that gap share on the
    /// line): the 12 while the name has room, then what is left of it, down to none where the name is gone, the controls then
    /// standing the glyph gap after the lead.
    /// </summary>
    public static double BeforeControls(double room) => double.IsFinite(room) ? Math.Clamp(room, 0, FamilySpace.S3) : FamilySpace.S3;
}
