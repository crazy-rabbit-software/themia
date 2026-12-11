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
    public static WidgetSizing Sizing(ItemBase? itemBase, ItemShape shape, double widestLine, double end, GaugeSpec gauge, IReadOnlyList<string>? words = null, bool aSwitch = false)
    {
        if (itemBase is not { } on)
        {
            return GaugeLayout.Sizing(gauge);
        }

        var place = ItemControls.Place(on, shape.Controls);
        return ItemBases.Face(on, shape, widestLine, end + Beside(place, shape.Controls, words ?? [], aSwitch));
    }

    /// <summary>
    /// [S-18691] [S-18692] The room controls on the value's row take (12 before them): the slot's text button (its widest
    /// <paramref name="words"/>, at the row's button size) or switch, and an icon square for every further control the kind
    /// states (a switch's state of two, the alarm ringing, its one), at most three; the thin row's squares. The tile's one takes none across.
    /// </summary>
    public static double Beside(ControlsPlace place, int stated, IReadOnlyList<string> words, bool aSwitch = false)
    {
        ArgumentNullException.ThrowIfNull(words);
        return place switch
        {
            ControlsPlace.Slot => FamilySpace.S3 + Math.Max(aSwitch ? ControlsRules.SwitchWidth : 0, Words(words, ItemLayout.ActionButton(ItemStyle.List)))
                + (Math.Max(Math.Min(stated, ItemControls.MostShown) - 1, aSwitch && words.Count > 0 ? 1 : 0) * (ItemControls.Gap + ItemControls.SlotSquare)),
            ControlsPlace.Inline => FamilySpace.S3 + ItemControls.Width(Math.Min(stated, ItemControls.MostShown)),
            _ => 0,
        };
    }

    /// <summary>The widest of <paramref name="words"/> as a text button of <paramref name="button"/>'s size, estimated.</summary>
    public static double Words(IReadOnlyList<string> words, ItemButton button)
    {
        ArgumentNullException.ThrowIfNull(words);
        return words.Count == 0 ? 0 : Math.Ceiling((words.Select(HeroFit.Ems).Max() * button.Type.FontSize) + (2 * button.Padding));
    }
}
