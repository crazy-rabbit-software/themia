using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-1497] [S-11205] The scratchpad's sizes: the pad takes whatever the card has under its head ([S-20240]); the ink bar is a
/// setting (Ink bar, on by default), a row of 28 tools on the card's bottom inset ([S-6716]) of one
/// height at every size: the inks side by side, then 8, the nibs side by side, then 8, the eraser. It
/// is whole or not there: no tier drops a part of it, so a pad with the bar is never narrower than it.
/// </summary>
public static class ScratchpadLayout
{
    /// <summary>One tool of the bar: the family's icon button.</summary>
    public const double Tool = FamilyShape.IconButton;

    /// <summary>Between the bar's groups (the inks, the nibs, the eraser).</summary>
    public const double GroupGap = FamilySpace.S2;

    /// <summary>
    /// [S-14267] How far a tool's own room reaches past its glyph (or dot) either side: the bar stands that much past the
    /// card's inset, so its first and last glyphs stand on the inset as a line's buttons do ([S-6710]).
    /// </summary>
    public const double Overhang = (Tool - FamilyShape.Icon) / 2;

    /// <summary>The inks, a gap and the eraser.</summary>
    public static double InksWidth(int inks) => (inks * Tool) + GroupGap + Tool;

    /// <summary>The nibs and the gap before them.</summary>
    public static double NibsWidth(int nibs) => (nibs * Tool) + GroupGap;

    /// <summary>[S-651] [S-12481] Undo and full screen, and the gap before them.</summary>
    public const double CommandsWidth = GroupGap + (2 * Tool);

    /// <summary>[S-11205] The whole bar's width: the inks, the nibs, the eraser, undo and full screen with their gaps.</summary>
    public static double BarWidth(int inks, int nibs) => InksWidth(inks) + NibsWidth(nibs) + CommandsWidth;

    /// <summary>[S-11205] The least pad without the bar, the widest and tallest a pad grows, the head's band aside.</summary>
    public static readonly SizeDip Least = new(200, 160);

    public static readonly SizeDip Largest = new(800, 600);

    /// <summary>
    /// [S-11205] [S-20240] A free range, 200..800 × 160..600 (a new one 320 × 260, or as wide as the bar) under the head's band; with the ink bar on, never
    /// narrower than the whole bar in the card's inset (6 inks, 3 nibs: 384).
    /// </summary>
    public static WidgetSizing Sizing(ScratchpadConfig config, int inks, int nibs)
    {
        ArgumentNullException.ThrowIfNull(config);
        var least = PartRules.Shows(config, ScratchpadPart.Tools) ? Math.Max(Least.Width, BarWidth(inks, nibs) + (2 * FamilySpace.Inset)) : Least.Width;
        return HeadLayout.Over(WidgetSizing.Range(new(least, Least.Height), new(Math.Max(least, 320), 260), Largest), config.Head);
    }
}
