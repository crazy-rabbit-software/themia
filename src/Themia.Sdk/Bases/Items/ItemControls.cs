using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>
/// [S-18690] One control of an item's controls part (WR-59, WR-63): its glyph, its name (its tooltip, accessible name and menu line), whether it acts now (WR-12: greyed, never gone) and what it does.
/// A switch (<see cref="On"/> set) is the alarm's on/off: drawn as the family's switch wherever it stands.
/// </summary>
/// <param name="Glyph">A Segoe Fluent code point.</param>
/// <param name="Name">Its words: tooltip, accessible name, its menu line.</param>
/// <param name="Run">What a press (or a switch's flip) does.</param>
/// <param name="Enabled">Whether it acts now.</param>
/// <param name="On">A switch's state; null for a button.</param>
/// <param name="Keep">Which control stays where not all fit: the lower first; equal ones in their order (the primary is 0).</param>
public sealed record ItemControl(string Glyph, string Name, Action Run, bool Enabled = true, bool? On = null, int Keep = 0)
{
    /// <summary>Whether it is a switch.</summary>
    public bool IsSwitch => On is not null;

    /// <summary>
    /// [S-19746] A first control that is no main action (the mixer's mute on every row, [S-2771]): drawn as the plain icon square,
    /// never the accent the primary takes (WR-71), so a list of such items reads as a column of quiet buttons.
    /// </summary>
    public bool Quiet { get; init; }

    /// <summary>
    /// [S-19781] The primary drawn in the accent where it is not the first of its controls (now playing's play/pause between
    /// previous and next, which keep their order left to right); null: the first is (<see cref="ItemControls.Primary"/>).
    /// </summary>
    public bool? Main { get; init; }
}

/// <summary>[S-18690] Where an item's controls stand on its base.</summary>
public enum ControlsPlace
{
    /// <summary>No controls.</summary>
    None,

    /// <summary>
    /// [S-18691] The row item's button slot, on the value's row after the value block, ending on the item's right inset (WR-64,
    /// WR-67): every control an icon square (WR-71) or the switch, at most <see cref="ItemControls.MostShown"/> (WR-69);
    /// the row stays 60.
    /// </summary>
    Slot,

    /// <summary>[S-18692] Inline after the thin row's value, on its right inset (WR-64), icon squares, at most <see cref="ItemControls.MostShown"/>.</summary>
    Inline,

    /// <summary>[S-18693] The tile's top right corner, in its head band (WR-68): the primary alone, an icon square or the switch.</summary>
    Corner,
}

/// <summary>
/// [S-18690]..[S-18693] The controls part of the bases (WR-59, WR-63: the timers' controls; the session lead's design): an ordered
/// list of controls, the first the primary, standing where its base puts them (<see cref="Place"/>): the row item's button slot
/// on the value's row (WR-67: never a line of their own under it), inline in the thin row, the tile's top right corner (WR-68),
/// under the gauge's name; never more than three on a face (WR-69). What a face has no
/// room for is dropped by <see cref="ItemControl.Keep"/>; every control, on the face or dropped, is a line of the item's menu
/// (one list feeds both). Pure.
/// </summary>
public static class ItemControls
{
    /// <summary>An icon control's square: the thin row's button height (WR-45).</summary>
    public const double Square = FamilyShape.SmallButton;

    /// <summary>
    /// [S-18691] A control's square in the row item's slot: the row's button height. Every control there is an icon square of
    /// this one size, the primary too (WR-70, owner 2026-12-11: "the buttons dont have the same size ... they shoudl have the
    /// same size"; WR-71: "start and pause should also be icon buttons", "generally if possible for these widgets it should
    /// just be icon buttons").
    /// </summary>
    public const double SlotSquare = FamilyShape.Button;

    /// <summary>Between two controls.</summary>
    public const double Gap = FamilySpace.S1;

    /// <summary>
    /// [S-18697] The most controls a face shows (WR-69, owner 2026-12-11: "i would say max should be 3 buttons"): the row's slot,
    /// the thin row and the gauge; the rest are the card's menu's alone.
    /// </summary>
    public const int MostShown = 3;

    /// <summary>[S-18693] The tile's one control (WR-68: "in the tile view there should just be one button").</summary>
    public const int TileMost = 1;

    /// <summary>
    /// [S-18690] Where a kind's controls stand on <paramref name="itemBase"/>, for the most controls it ever shows
    /// (<paramref name="stated"/>, its shape's): the place never changes with the state, so the card never changes its size.
    /// </summary>
    public static ControlsPlace Place(ItemBase itemBase, int stated) => stated <= 0
        ? ControlsPlace.None
        : itemBase switch
        {
            ItemBase.Thin => ControlsPlace.Inline,
            ItemBase.Tile => ControlsPlace.Corner,
            _ => ControlsPlace.Slot,
        };

    /// <summary>[S-18690] [S-18697] The most controls <paramref name="place"/> holds: the row's slot and the thin row three, the tile one.</summary>
    public static int Most(ControlsPlace place) => place switch
    {
        ControlsPlace.Slot => MostShown,
        ControlsPlace.Inline => MostShown,
        ControlsPlace.Corner => TileMost,
        _ => 0,
    };

    /// <summary>
    /// [S-18690] The controls a face shows at <paramref name="place"/>: the <see cref="Most"/> lowest <see cref="ItemControl.Keep"/>
    /// (equal ones in their order), drawn in their own order.
    /// </summary>
    public static IReadOnlyList<ItemControl> Shown(IReadOnlyList<ItemControl> controls, ControlsPlace place) => Kept(controls, Most(place));

    /// <summary>[S-18690] The controls a face at <paramref name="place"/> has no room for: they are its menu's lines (as every control is).</summary>
    public static IReadOnlyList<ItemControl> Dropped(IReadOnlyList<ItemControl> controls, ControlsPlace place)
    {
        ArgumentNullException.ThrowIfNull(controls);
        var shown = Shown(controls, place);
        return [.. controls.Where(c => !shown.Contains(c))];
    }

    /// <summary>The <paramref name="most"/> controls kept by <see cref="ItemControl.Keep"/>, in their own order.</summary>
    public static IReadOnlyList<ItemControl> Kept(IReadOnlyList<ItemControl> controls, int most)
    {
        ArgumentNullException.ThrowIfNull(controls);
        if (controls.Count <= most)
        {
            return controls;
        }

        var kept = controls.Select((c, i) => (c, i)).OrderBy(p => p.c.Keep).ThenBy(p => p.i).Take(Math.Max(0, most)).Select(p => p.i).ToHashSet();
        return [.. controls.Where((_, i) => kept.Contains(i))];
    }

    /// <summary>The width of <paramref name="count"/> icon squares, <see cref="Gap"/> apart.</summary>
    public static double Width(int count) => count <= 0 ? 0 : (count * Square) + ((count - 1) * Gap);

    /// <summary>[S-18691] The width of <paramref name="count"/> squares in the row item's slot.</summary>
    public static double SlotWidth(int count) => count <= 0 ? 0 : (count * SlotSquare) + ((count - 1) * Gap);

    /// <summary>
    /// [S-19781] Which of <paramref name="controls"/> is drawn as the primary (the accent): the first that says it is
    /// (<see cref="ItemControl.Main"/>), else the first that says nothing and is not quiet ([S-19746]), else none (-1).
    /// </summary>
    public static int Primary(IReadOnlyList<ItemControl> controls)
    {
        ArgumentNullException.ThrowIfNull(controls);
        for (var i = 0; i < controls.Count; i++)
        {
            if (controls[i].Main == true)
            {
                return i;
            }
        }

        return controls.Count > 0 && controls[0].Main is null && !controls[0].Quiet ? 0 : -1;
    }

    /// <summary>How many icon squares stand in <paramref name="width"/>.</summary>
    public static int Fits(double width) => double.IsFinite(width) && width >= Square ? (int)Math.Floor((width + Gap) / (Square + Gap)) : 0;
}
