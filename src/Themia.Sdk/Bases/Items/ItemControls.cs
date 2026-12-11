using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>
/// [S-18690] One control of an item's controls part (WR-59, WR-63): its glyph, its name (its tooltip and accessible name, and the
/// words of the primary where it is drawn as a text button), whether it acts now (WR-12: greyed, never gone) and what it does.
/// A switch (<see cref="On"/> set) is the alarm's on/off: drawn as the family's switch wherever it stands.
/// </summary>
/// <param name="Glyph">A Segoe Fluent code point.</param>
/// <param name="Name">Its words: tooltip, accessible name, a text button's label, its menu line.</param>
/// <param name="Run">What a press (or a switch's flip) does.</param>
/// <param name="Enabled">Whether it acts now.</param>
/// <param name="On">A switch's state; null for a button.</param>
/// <param name="Keep">Which control stays where not all fit: the lower first; equal ones in their order (the primary is 0).</param>
public sealed record ItemControl(string Glyph, string Name, Action Run, bool Enabled = true, bool? On = null, int Keep = 0)
{
    /// <summary>Whether it is a switch.</summary>
    public bool IsSwitch => On is not null;
}

/// <summary>[S-18690] Where an item's controls stand on its base.</summary>
public enum ControlsPlace
{
    /// <summary>No controls.</summary>
    None,

    /// <summary>
    /// [S-18691] The row item's one button slot, after the value block on the item's right inset (WR-64): a kind of one control; the row stays 60. A kind of one
    /// control in a state of two (the alarm ringing: Snooze, Dismiss) keeps both there, the second an icon square.
    /// </summary>
    Slot,

    /// <summary>[S-18691] A line of their own under the row item (60 + 30), ending on its right inset (WR-64): a kind of two or more controls.</summary>
    Line,

    /// <summary>[S-18692] Inline after the thin row's value, on its right inset (WR-64), icon squares, at most <see cref="ItemControls.ThinMost"/>.</summary>
    Inline,

    /// <summary>[S-18693] A band at the tile's foot over its bar, ending on its right inset (WR-64), icon squares, at most <see cref="ItemControls.TileMost"/>.</summary>
    Band,
}

/// <summary>
/// [S-18690]..[S-18694] The controls part of the bases (WR-59, WR-63: the timers' controls; the session lead's design): an ordered
/// list of controls, the first the primary, standing where its base puts them (<see cref="Place"/>): the row item's button slot
/// (one) or a line under it (two or more), inline in the thin row, a band in the tile, under the gauge's name. What a face has no
/// room for is dropped by <see cref="ItemControl.Keep"/>; every control, on the face or dropped, is a line of the item's menu
/// (one list feeds both). Pure.
/// </summary>
public static class ItemControls
{
    /// <summary>An icon control's square: the thin row's button height (WR-45).</summary>
    public const double Square = FamilyShape.SmallButton;

    /// <summary>Between two controls.</summary>
    public const double Gap = FamilySpace.S1;

    /// <summary>[S-18691] The row item's controls line: 8 under the face's texts, a square, the inset under it (the row's 60 + 30).</summary>
    public const double LineBand = FamilySpace.S2 + Square;

    /// <summary>[S-18692] The thin row's most controls: its title keeps its room at the row's natural 300.</summary>
    public const int ThinMost = 3;

    /// <summary>[S-18693] The tile's controls band over its bar: a square and the tile's gap (110 × 126 with controls).</summary>
    public const double TileBand = Square + TileLayout.Gap;

    /// <summary>[S-18693] The tile's most controls: the icon squares its inset's width holds (3 at 110).</summary>
    public static int TileMost => Fits(TileLayout.Width - (2 * FamilySpace.Inset));

    /// <summary>
    /// [S-18690] Where a kind's controls stand on <paramref name="itemBase"/>, for the most controls it ever shows
    /// (<paramref name="stated"/>, its shape's): the place never changes with the state, so the card never changes its size.
    /// </summary>
    public static ControlsPlace Place(ItemBase itemBase, int stated) => stated <= 0
        ? ControlsPlace.None
        : itemBase switch
        {
            ItemBase.Thin => ControlsPlace.Inline,
            ItemBase.Tile => ControlsPlace.Band,
            _ => stated == 1 ? ControlsPlace.Slot : ControlsPlace.Line,
        };

    /// <summary>[S-18690] The most controls <paramref name="place"/> holds: the slot two (its kind's one and a state's second), the line all, the thin row and the tile three.</summary>
    public static int Most(ControlsPlace place) => place switch
    {
        ControlsPlace.Slot => 2,
        ControlsPlace.Line => int.MaxValue,
        ControlsPlace.Inline => ThinMost,
        ControlsPlace.Band => TileMost,
        _ => 0,
    };

    /// <summary>
    /// [S-18690] The controls a face shows at <paramref name="place"/>: the <see cref="Most"/> lowest <see cref="ItemControl.Keep"/>
    /// (equal ones in their order), drawn in their own order.
    /// </summary>
    public static IReadOnlyList<ItemControl> Shown(IReadOnlyList<ItemControl> controls, ControlsPlace place) => Kept(controls, Most(place));

    /// <summary>[S-18694] The controls a face at <paramref name="place"/> has no room for: they are its menu's lines (as every control is).</summary>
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

    /// <summary>How many icon squares stand in <paramref name="width"/>.</summary>
    public static int Fits(double width) => double.IsFinite(width) && width >= Square ? (int)Math.Floor((width + Gap) / (Square + Gap)) : 0;

    /// <summary>[S-18691] What the controls add to a row item's natural height for <paramref name="stated"/> controls: the line under two or more.</summary>
    public static double RowAdds(int stated) => stated >= 2 ? LineBand : 0;
}
