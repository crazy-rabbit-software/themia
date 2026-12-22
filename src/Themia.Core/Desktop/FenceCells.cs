using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-13040] A fence as a region of the desktop icon grid, in fractions of its display: its title bar is
/// <see cref="FenceGrid.TitleCells"/> rows of the widget grid ([S-06]), its body under it whole icon boxes of the
/// fence's own item size and style ([S-19950], <see cref="Box"/>), whole cells of that grid, so its icons stand on the same
/// grid lines free icons do. The cells themselves are <see cref="FenceGrid.Layout"/>'s, the
/// one layout. Pure.
/// </summary>
public static class FenceCells
{
    /// <summary>[S-13040] The title bar's height on <paramref name="screen"/>, as a fraction of it: whole grid rows; none on an unusable screen.</summary>
    public static double TitleHeight(ScreenMetrics screen)
        => screen.IsUsable ? FenceGrid.TitleCells / (double)GridGeometry.GridDims(screen).Rows : 0;

    /// <summary>
    /// [S-19950] One icon box of <paramref name="config"/>'s fence on <paramref name="screen"/>, as fractions: the cell of its
    /// own item size and style in whole grid cells (<see cref="DesktopGrid.IconSize"/>), whatever the desktop's icons are.
    /// [S-19957] A List's row is stretched across the body (<see cref="Of"/>), so any whole grid cells are a width of it: its
    /// box here is one grid cell wide.
    /// </summary>
    public static (double W, double H) Box(IHoldsDesktopItems config, ScreenMetrics screen)
    {
        var look = DesktopLook.Of(config);
        var box = DesktopGrid.IconSize(look.Cell, screen);
        return look.IsRow && screen.IsUsable ? (1 / (double)GridGeometry.GridDims(screen).Cols, box.H) : box;
    }

    /// <summary>
    /// [S-20210] The room between two of <paramref name="config"/>'s boxes on <paramref name="ground"/>, as fractions of
    /// <paramref name="screen"/>: one cell of its widget grid both ways on a Transparent fence (<see cref="FenceGrid.GapOf"/>).
    /// </summary>
    public static (double W, double H) Gap(IHoldsDesktopItems config, ScreenMetrics screen, WidgetGround ground)
    {
        var cells = FenceGrid.GapOf(DesktopLook.Of(config).Kind, ground);
        return cells > 0 && screen.IsUsable && GridGeometry.GridDims(screen) is var grid ? (cells / (double)grid.Cols, cells / (double)grid.Rows) : default;
    }

    /// <summary>[S-20210] What <paramref name="fence"/> stands on now, under the app-wide fill in force: what its items' room follows.</summary>
    public static WidgetGround GroundOf(WidgetInstance fence) => WidgetGrounds.Of(WidgetGrounds.AppWide, fence);

    /// <summary>[S-20210] The body of <paramref name="fence"/>, a widget whose config is <paramref name="config"/>, on what it stands on now.</summary>
    public static FenceGrid.Layout Of(WidgetInstance fence, IHoldsDesktopItems config, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(fence);
        return Of(fence.Rect, config, screen, GroundOf(fence));
    }

    /// <summary>
    /// [S-13040] The body of the fence at <paramref name="fence"/> as cells of its own box (<see cref="Box"/>), from its
    /// scroll; a rolled-up fence's body has no height (it shows none). [S-20210] On <paramref name="ground"/>, its card unless said.
    /// </summary>
    public static FenceGrid.Layout Of(FracRect fence, IHoldsDesktopItems config, ScreenMetrics screen, WidgetGround ground = WidgetGround.Card)
    {
        ArgumentNullException.ThrowIfNull(config);
        var box = Box(config, screen);
        var gap = Gap(config, screen, ground);
        var title = TitleHeight(screen);
        return FenceGrid.Body(DesktopLook.Of(config).Kind, fence.X, fence.Y + title, fence.W, config.RolledUp ? 0 : Math.Max(0, fence.H - title), box.W, box.H, Math.Max(0, config.Scroll), gap.W, gap.H);
    }

    /// <summary>
    /// [S-13019] [S-19345] A fence's title bar's height and one icon box (<paramref name="box"/>, fractions) in the DIPs of
    /// its card's content on the display <paramref name="screen"/> is its view's metrics on: the layout's DIPs, as that
    /// display draws its cells (at zoom 1 on square cells, [S-19602]). Each display its own layout.
    /// </summary>
    public static (double Title, SizeDip Box) InContent(ScreenMetrics screen, (double W, double H) box)
        => (TitleHeight(screen) * screen.Height, new SizeDip(box.W * screen.Width, box.H * screen.Height));

    /// <summary>The box of item <paramref name="index"/> of <paramref name="layout"/>, as a rect of its display.</summary>
    public static FracRect Cell(FenceGrid.Layout layout, int index)
    {
        var (x, y, w, h) = layout.Cell(index);
        return new FracRect(x, y, w, h);
    }

    /// <summary>
    /// [S-13012] [S-19610] The box <paramref name="config"/>'s widget stands in now, from its stored box
    /// <paramref name="stored"/> on a layout of <paramref name="grid"/>: a rolled-up fence the title rows of its open box
    /// (<see cref="FenceGrid.TitleCells"/> rows, never taller than the box), every other widget its box. The one rule for
    /// what is painted, hit, joined and counted as taken: a layout keeps a fence's open box rolled up or not, and its config
    /// holds no height (WR-94).
    /// </summary>
    public static FracRect Standing(FracRect stored, WidgetConfig config, GridSpace grid)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config is IHoldsDesktopItems { RolledUp: true } && grid.Rows > 0
            ? stored with { H = Math.Min(stored.H, FenceGrid.TitleCells / (double)grid.Rows) }
            : stored;
    }

    /// <summary>[S-13012] <see cref="Standing(FracRect, WidgetConfig, GridSpace)"/> on <paramref name="screen"/>'s grid; the stored box on an unusable one.</summary>
    public static FracRect Standing(FracRect stored, WidgetConfig config, ScreenMetrics screen)
        => screen.IsUsable ? Standing(stored, config, GridGeometry.GridDims(screen)) : stored;

    /// <summary>[S-13012] Where <paramref name="widget"/> of a layout of <paramref name="grid"/> stands now (<see cref="Standing(FracRect, WidgetConfig, GridSpace)"/>).</summary>
    public static FracRect Standing(WidgetInstance widget, GridSpace grid)
    {
        ArgumentNullException.ThrowIfNull(widget);
        return Standing(widget.Rect, widget.Config, grid);
    }

    /// <summary>
    /// [S-13012] The limits a gesture on <paramref name="config"/>'s card takes on <paramref name="screen"/>: a rolled-up fence
    /// is its title rows tall, no taller nor shorter (a resize then changes its width alone); every other card its own
    /// <paramref name="limits"/>.
    /// </summary>
    public static SizeLimits? Standing(SizeLimits? limits, WidgetConfig config, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (limits is null || config is not IHoldsDesktopItems { RolledUp: true } || !screen.IsUsable)
        {
            return limits;
        }

        var title = TitleHeight(screen);
        return limits with { Height = limits.Height with { Min = title, Max = title }, Follow = null };
    }

    /// <summary>
    /// [S-13012] What a gesture that ended at <paramref name="landed"/> (the box the card stood in, <see cref="Standing(FracRect, WidgetConfig, GridSpace)"/>)
    /// stores for <paramref name="widget"/>: a rolled-up fence keeps its stored height, the open one it unrolls to (a move or a
    /// resize of its title bar moves it or makes it wider); every other widget the box itself.
    /// </summary>
    public static FracRect Landed(WidgetInstance widget, FracRect landed)
    {
        ArgumentNullException.ThrowIfNull(widget);
        return widget.Config is IHoldsDesktopItems { RolledUp: true } ? landed with { H = widget.Rect.H } : landed;
    }

    /// <summary>
    /// [S-13040] [S-13012] A fence's rect as the grid holds it: its corner on the nearest grid lines, its width whole boxes
    /// (at least one), its height its title bar's rows and whole boxes under it (at least one): its open box, rolled up or
    /// not ([S-19610]). Unchanged on an unusable screen or box. [S-20210] <paramref name="gap"/> stands between two boxes.
    /// </summary>
    public static FracRect Snap(FracRect fence, ScreenMetrics screen, (double W, double H) box, (double W, double H) gap = default)
    {
        if (!screen.IsUsable || !fence.IsFinite || !(box.W > 0) || !(box.H > 0))
        {
            return fence;
        }

        var grid = GridGeometry.GridDims(screen);
        var (w, h) = Pitches(screen, box, gap);
        return new FracRect(grid.X(grid.Col(fence.X)), grid.Y(grid.Row(fence.Y)), w.Nearest(fence.W), h.Nearest(fence.H));
    }

    /// <summary>[S-20210] The rect of <paramref name="fence"/>, whose config is <paramref name="config"/>, as the grid holds it on what it stands on now.</summary>
    public static FracRect Snap(WidgetInstance fence, IHoldsDesktopItems config, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(fence);
        return Snap(fence.Rect, screen, Box(config, screen), Gap(config, screen, GroundOf(fence)));
    }

    /// <summary>
    /// [S-13040] [S-19603] The sizes a fence takes on <paramref name="screen"/>'s grid (<paramref name="box"/>: an icon's box
    /// there): across whole boxes, down its title rows and whole boxes under them, at least one each. What
    /// <see cref="Snap"/> holds a fence to, and what a fit lays one at (<see cref="GridFit.Layout"/>), so the two agree. [S-20210] With a <paramref name="gap"/> between two boxes each further one takes both, the first its box alone.
    /// </summary>
    public static (AxisPitch W, AxisPitch H) Pitches(ScreenMetrics screen, (double W, double H) box, (double W, double H) gap = default)
        => (new AxisPitch(-gap.W, box.W + gap.W), new AxisPitch(TitleHeight(screen) - gap.H, box.H + gap.H));
}
