using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Gallery;

namespace Themia.Core.Widgets;

/// <summary>What the gallery draws in its main area.</summary>
public enum GalleryMode
{
    /// <summary>One picture, full-bleed, still: a file, the photo of the day, or a layout with one picture to show.</summary>
    Single = 0,

    /// <summary>One picture at a time on the slideshow's timer.</summary>
    Slideshow = 1,

    Grid = 2,

    Scatter = 3,

    Mosaic = 4,
}

/// <summary>
/// [S-767] [S-11207] What the gallery draws, from its config and the pictures it has: never from its
/// size. The size only scales what is drawn.
/// </summary>
/// <param name="Mode">What the main area draws.</param>
/// <param name="Pictures">How many pictures the main area holds (1 for Single and Slideshow).</param>
/// <param name="Controls">Offer the previous / pause / next bar on hover (the slideshow's).</param>
/// <param name="MainWidth">The main picture area's width.</param>
/// <param name="MainHeight">The main picture area's height.</param>
/// <param name="Columns">The grid's columns (what the card's width holds), else 1.</param>
/// <param name="Rows">The grid's rows (what the card's height holds), else 1.</param>
public sealed record GalleryPlan(
    GalleryMode Mode,
    int Pictures,
    bool Controls,
    double MainWidth,
    double MainHeight,
    int Columns = 1,
    int Rows = 1)
{
    /// <summary>
    /// [S-11207] The plan for <paramref name="config"/> with <paramref name="available"/> pictures in
    /// <paramref name="area"/> (the view's slot): a picture file or the photo of the day is one still
    /// picture; the slideshow one at a time with its counter and its hover bar; the grid as many cells across and down as
    /// its box holds ([S-14500], <see cref="Cells"/>); the scatter and the mosaic as many pictures as their box holds
    /// (<see cref="ShownIn"/>). Fewer pictures than that show what there is; one alone is that picture, full-bleed.
    /// </summary>
    public static GalleryPlan For(WidgetArea area, GalleryConfig config, int available)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.IsSingleSource || available <= 1)
        {
            return Single(area);
        }

        return config.Style switch
        {
            GalleryStyle.Grid => Grid(area, available),
            GalleryStyle.Scatter => Many(GalleryMode.Scatter, Scatters(area) ? ShownIn(area) : 1, area, available),
            GalleryStyle.Mosaic => Many(GalleryMode.Mosaic, ShownIn(area), area, available),
            _ => new GalleryPlan(GalleryMode.Slideshow, 1, true, area.Width, area.Height),
        };
    }

    /// <summary>[S-20876] The grid's plan: every cell a picture, the tiles sharing the card evenly.</summary>
    private static GalleryPlan Grid(WidgetArea area, int available)
    {
        var (columns, rows) = GridOf(area, available);
        return Many(GalleryMode.Grid, columns * rows, area, available) with { Columns = columns, Rows = rows };
    }

    /// <summary>
    /// [S-20876] The grid's columns and rows: as many tiles of <see cref="CellSide"/> as the card holds, sharing it evenly, so a
    /// tile is between that side and just under two of them and no room is left over. With fewer pictures than cells the grid
    /// is a smaller one with every cell filled: the tiles closest to square that leave out the fewest pictures.
    /// </summary>
    public static (int Columns, int Rows) GridOf(WidgetArea area, int available)
    {
        var across = Cells(area.Width, GalleryConfig.DefaultColumns);
        var down = Cells(area.Height, GalleryConfig.DefaultRows);
        var most = Math.Clamp(available, 1, GalleryArrangement.MaxTiles);
        if (across * down <= most || !area.IsMeasured)
        {
            return (across, down);
        }

        var best = (Columns: 1, Rows: 1);
        var least = double.MaxValue;
        for (var columns = 1; columns <= Math.Min(across, most); columns++)
        {
            for (var rows = 1; rows <= Math.Min(down, most / columns); rows++)
            {
                var shape = ((area.Width + Gap) / columns - Gap) / ((area.Height + Gap) / rows - Gap);
                var left = 1 - ((double)columns * rows / most);
                var score = Math.Abs(Math.Log(shape)) + (LeftOut * left);
                if (score < least)
                {
                    (best, least) = ((columns, rows), score);
                }
            }
        }

        return best;
    }

    /// <summary>[S-20876] What leaving out every picture weighs against a tile's shape (the logarithm of its width over its height).</summary>
    private const double LeftOut = 1.5;

    /// <summary>[S-20877] Whether a card is deep enough to scatter prints in: half a tile on its shorter side; under that one picture fills it.</summary>
    public static bool Scatters(WidgetArea area) => Math.Min(area.Width, area.Height) >= CellSide / 2;

    private static GalleryPlan Many(GalleryMode mode, int wanted, WidgetArea area, int available)
    {
        var pictures = Math.Min(Math.Min(wanted, available), GalleryArrangement.MaxTiles);
        return pictures <= 1 ? Single(area) : new GalleryPlan(mode, pictures, false, area.Width, area.Height);
    }

    /// <summary>[S-2760] One picture, the whole slot: no title, credit or file name under it at any size.</summary>
    private static GalleryPlan Single(WidgetArea area)
        => new(GalleryMode.Single, 1, false, area.Width, area.Height);

    /// <summary>[S-11207] A grid cell's side: 96 (no Cell size setting, [S-2449] retired).</summary>
    public const double CellSide = 3 * FamilyShape.IconLarge;

    /// <summary>
    /// [S-11207] [S-14410] How many pictures a scatter or a mosaic shows in <paramref name="area"/>: as many grid cells
    /// (96 and the gap) as its width and height hold, 1..<see cref="GalleryConfig.MaxShown"/>. The card's, never a setting
    /// (owner, 2026-11-20: "Anything that's just 'how many of the same item' ... follows the card's size"): a new one
    /// (320 × 240) six.
    /// </summary>
    public static int ShownIn(WidgetArea area)
    {
        static int Along(double length) => double.IsFinite(length) ? (int)Math.Floor((length + Gap + LayoutMath.Tolerance) / (CellSide + Gap)) : 0;
        return Math.Clamp(Math.Max(1, Along(area.Width)) * Math.Max(1, Along(area.Height)), 1, GalleryConfig.MaxShown);
    }

    /// <summary>
    /// [S-20885] How wide a sticker's outline is drawn in a card of <paramref name="width"/> by <paramref name="height"/>: what the
    /// setting says on a new card, the same share of a smaller or larger sticker, at least 1.
    /// </summary>
    public static double OutlineAt(double setting, double width, double height)
        => Math.Max(1, setting * Math.Min(width, height) / Math.Min(Natural.Width, Natural.Height));

    /// <summary>[S-11207] The gap between grid cells.</summary>
    public const double Gap = FamilySpace.S1;

    /// <summary>[S-11207] A new gallery of any style but a grid.</summary>
    public static readonly SizeDip Natural = new(320, 240);

    /// <summary>[S-11207] The grid's length on one axis: <paramref name="count"/> cells of 96, 4 apart.</summary>
    public static double GridLength(int count) => (count * (CellSide + Gap)) - Gap;

    /// <summary>
    /// [S-11207] [S-14410] [S-14500] How many grid cells a length holds at their side and gap
    /// (<see cref="GalleryConfig.MinCells"/>..<see cref="GalleryConfig.MaxCells"/>; the cells stretch to fill it): the
    /// card's, never a setting; before the box is measured, <paramref name="unmeasured"/>.
    /// </summary>
    public static int Cells(double length, int unmeasured)
        => double.IsFinite(length) && length > 0
            ? Math.Clamp((int)Math.Floor((length + Gap + LayoutMath.Tolerance) / (CellSide + Gap)), GalleryConfig.MinCells, GalleryConfig.MaxCells)
            : unmeasured;

    /// <summary>
    /// [S-11207] [S-14500] The gallery's sizes (headerless, its default): the grid's cells of 96, 4 apart, full-bleed, a new
    /// one <see cref="GalleryConfig.DefaultColumns"/> across and <see cref="GalleryConfig.DefaultRows"/> down, every cell between (as many cells as it
    /// holds, stretched to fill it); everything else a free range, 160..800 × 120..600, a new one 320 × 240.
    /// </summary>
    public static WidgetSizing Sizing(GalleryConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.Style == GalleryStyle.Grid && !config.IsSingleSource)
        {
            return WidgetSizing.Of(GridLength(GalleryConfig.DefaultColumns), GridLength(GalleryConfig.DefaultRows));
        }

        return WidgetSizing.Of(Natural.Width, Natural.Height);
    }
}

/// <summary>[S-769] The slideshow's hover item's controls.</summary>
public static class GalleryControls
{
    /// <summary>
    /// [S-769] [S-18713] The slideshow's hover bar on the picture base: its foot item in the thin row over the picture's foot, shown
    /// under the pointer and with the keyboard focus, no words ([S-2760]: none on a picture), its controls Previous, Pause or
    /// Resume (the primary, in the accent where it stands) and Next (<see cref="Slideshow"/>).
    /// </summary>
    public static PictureSpec Bar { get; } = new(
        Item: ItemBase.Thin,
        At: PictureItemAt.Over,
        Shown: PictureItemShown.Pointer,
        Shape: new ItemShape(Lead: false, Subtitle: false, End: false, Bar: false, Note: false),
        Controls: 3,
        Titled: false);

    /// <summary>
    /// [S-20884] The bar in a card's size: its three buttons at the band's end where the band holds them, larger in a larger card;
    /// Pause or Resume alone in the middle of a narrower one; none in a card too flat or narrow for a button.
    /// </summary>
    public static PictureSpec BarAt(WidgetArea area)
    {
        if (!PictureSpec.FootPressed(area.Height))
        {
            return PictureSpec.Bare;
        }

        var bar = Bar.Banded(area.Width, area.Height, GalleryPlan.Natural);
        if (area.Width >= ItemControls.Width(Bar.Controls) + (2 * FamilySpace.InsetAt(area.Width)))
        {
            return bar;
        }

        // As wide as the button with the row's own insets about it: it stands in the band's middle.
        var side = ItemControls.Square + (2 * FamilySpace.LeastInset);
        return area.Width < side ? PictureSpec.Bare
            : bar with { Controls = 1, ItemFit = new PictureItemFit(side + FamilySpace.S1, side + FamilySpace.S1, 1) };
    }

    /// <summary>
    /// [S-769] [S-1113] Previous, Pause or Resume, Next: the order every transport has and the bar had, left to right; Pause or
    /// Resume the primary in the accent where it stands ([S-19781], <see cref="ItemControl.Main"/>).
    /// </summary>
    public static IReadOnlyList<ItemControl> Slideshow(bool paused, Action previous, Action toggle, Action next) =>
    [
        new ItemControl(Glyphs.Previous, GalleryStr.WidgetsB_Gallery_Previous.Text(), previous, Keep: 1) { Main = false },
        paused
            ? new ItemControl(Glyphs.Play, GalleryStr.WidgetsB_Gallery_Resume.Text(), toggle) { Main = true }
            : new ItemControl(Glyphs.Pause, GalleryStr.WidgetsB_Gallery_Pause.Text(), toggle) { Main = true },
        new ItemControl(Glyphs.Next, GalleryStr.WidgetsB_Gallery_Next.Text(), next, Keep: 1) { Main = false },
    ];
}
