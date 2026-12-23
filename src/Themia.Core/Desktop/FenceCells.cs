using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;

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

    /// <summary>[S-20290] The title bar's height of <paramref name="config"/>'s fence: none while it is hidden.</summary>
    public static double TitleHeight(IHoldsDesktopItems config, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.Head.Place == HeadPlace.Hidden ? 0 : TitleHeight(screen);
    }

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
    /// scroll; a rolled-up fence's body has no height (it shows none). [S-20291] Under the title bar, or over it where that
    /// stands at the foot. [S-20210] On <paramref name="ground"/>, its card unless said.
    /// </summary>
    public static FenceGrid.Layout Of(FracRect fence, IHoldsDesktopItems config, ScreenMetrics screen, WidgetGround ground = WidgetGround.Card)
    {
        ArgumentNullException.ThrowIfNull(config);
        var box = Box(config, screen);
        var gap = Gap(config, screen, ground);
        var form = Form(fence, config, screen);
        var title = form == FenceForm.Titled ? TitleHeight(config, screen) : 0;
        var top = config.Head.Place == HeadPlace.Bottom ? 0 : title;
        return FenceGrid.Body(DesktopLook.Of(config).Kind, fence.X, fence.Y + top, fence.W, !FenceForms.HoldsIcons(form) || RollUps.IsUp(config) ? 0 : Math.Max(0, fence.H - title), box.W, box.H, Math.Max(0, config.Scroll), gap.W, gap.H);
    }

    /// <summary>
    /// [S-20844] How the fence at <paramref name="fence"/> stands on <paramref name="screen"/>: with whole icon boxes
    /// (<see cref="FenceForms.HoldsIcons"/>) or in a form its view draws, its icons then drawn by no surface (its body has no height).
    /// </summary>
    public static FenceForm Form(FracRect fence, IHoldsDesktopItems config, ScreenMetrics screen)
    {
        var (title, box) = InContent(screen, config);
        return screen.IsUsable ? FenceForms.Fit(config, fence.W * screen.Width, fence.H * screen.Height, title, box) : FenceForm.Titled;
    }

    /// <summary>
    /// [S-13019] [S-19345] <paramref name="config"/>'s fence's title bar's height and one icon box (<see cref="Box"/>) in the DIPs of
    /// its card's content on the display <paramref name="screen"/> is its view's metrics on: the arrangement's DIPs, as that
    /// display draws its cells.
    /// </summary>
    public static (double Title, SizeDip Box) InContent(ScreenMetrics screen, IHoldsDesktopItems config)
    {
        var box = Box(config, screen);
        return (TitleHeight(config, screen) * screen.Height, new SizeDip(box.W * screen.Width, box.H * screen.Height));
    }

    /// <summary>[S-20210] The room between two of its boxes (<see cref="Gap"/>) in the same DIPs.</summary>
    public static SizeDip GapInContent(ScreenMetrics screen, IHoldsDesktopItems config, WidgetGround ground)
    {
        var gap = Gap(config, screen, ground);
        return new SizeDip(gap.W * screen.Width, gap.H * screen.Height);
    }

    /// <summary>The box of item <paramref name="index"/> of <paramref name="layout"/>, as a rect of its display.</summary>
    public static FracRect Cell(FenceGrid.Layout layout, int index)
    {
        var (x, y, w, h) = layout.Cell(index);
        return new FracRect(x, y, w, h);
    }

    /// <summary>
    /// [S-13012] [S-20162] How many rows of the widget grid a rolled-up widget's head takes: a fence's title rows, any other
    /// kind's head (<see cref="HeadLayout.Natural"/>) at its content's <paramref name="scale"/>, whole rows as its view lays it.
    /// </summary>
    internal static int HeadRows(WidgetConfig config, double scale)
        => config is IHoldsDesktopItems ? FenceGrid.TitleCells
            : Math.Max(1, GridSpace.Up(HeadLayout.Natural * (double.IsFinite(scale) && scale > 0 ? scale : 1) / GridGeometry.CellDip));

    /// <summary>
    /// [S-13012] [S-19610] [S-20162] The box <paramref name="config"/>'s widget stands in now, from its stored box
    /// <paramref name="stored"/> on a layout of <paramref name="grid"/>: a rolled-up one (<see cref="RollUps.IsUp"/>) its head's rows of its
    /// open box (<see cref="HeadRows"/>, never taller than the box) at the edge its head stands on ([S-20292]: a head at the
    /// bottom keeps the box's bottom edge), every other widget its box. The one rule for
    /// what is painted, hit, joined and counted as taken: a layout keeps the open box rolled up or not, and its config
    /// holds no height (WR-94).
    /// </summary>
    /// <param name="scale">The scale its content is drawn at (<see cref="WidgetScale.For"/>); a fence's is always 1.</param>
    public static FracRect Standing(FracRect stored, WidgetConfig config, GridSpace grid, double scale = 1)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (!RollUps.IsUp(config) || grid.Rows <= 0)
        {
            return stored;
        }

        var head = Math.Min(stored.H, HeadRows(config, scale) / (double)grid.Rows);
        return stored with { Y = AtFoot(config) ? stored.Y + stored.H - head : stored.Y, H = head };
    }

    /// <summary>[S-20292] Whether <paramref name="config"/>'s head stands on its foot edge, which rolling up keeps.</summary>
    internal static bool AtFoot(WidgetConfig config) => config is IHeaded { Head.Place: HeadPlace.Bottom };

    /// <summary>[S-13012] <see cref="Standing(FracRect, WidgetConfig, GridSpace, double)"/> on <paramref name="screen"/>'s grid; the stored box on an unusable one.</summary>
    public static FracRect Standing(FracRect stored, WidgetConfig config, ScreenMetrics screen, double scale = 1)
        => screen.IsUsable ? Standing(stored, config, GridGeometry.GridDims(screen), scale) : stored;

    /// <summary>
    /// [S-13012] Where <paramref name="widget"/> of a layout of <paramref name="grid"/> stands now, at its own scale (a layout
    /// knows no display's: on a display with a widget scale of its own a rolled-up widget that is no fence is drawn at that too).
    /// </summary>
    public static FracRect Standing(WidgetInstance widget, GridSpace grid)
    {
        ArgumentNullException.ThrowIfNull(widget);
        return Standing(widget.Rect, widget.Config, grid, WidgetScale.For(widget, 1));
    }

    /// <summary>
    /// [S-13012] [S-20162] The limits a gesture on <paramref name="config"/>'s card takes on <paramref name="screen"/>: a rolled-up
    /// widget is its head's rows tall, no taller nor shorter (a resize then changes its width alone); every other card its own
    /// <paramref name="limits"/>.
    /// </summary>
    public static SizeLimits? Standing(SizeLimits? limits, WidgetConfig config, ScreenMetrics screen, double scale = 1)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (limits is null || !RollUps.IsUp(config) || !screen.IsUsable)
        {
            return limits;
        }

        var head = HeadRows(config, scale) / (double)GridGeometry.GridDims(screen).Rows;
        return limits with { Height = limits.Height with { Min = head, Max = head } };
    }

    /// <summary>
    /// [S-20510] The box a card at <paramref name="rect"/> is painted in: fitted into its sizing (<see cref="SizeFit.Shown"/>), and a
    /// rolled-up one its head's rows of that. Rolled up its width alone is fitted: fitted to its head's height first, a card
    /// whose head stands at the foot lost the foot it keeps and was drawn at the top of its box, where nothing was hit.
    /// </summary>
    public static FracRect Painted(FracRect rect, SizeLimits? limits, WidgetConfig config, ScreenMetrics screen, double scale = 1)
        => Standing(SizeFit.Shown(rect, limits is not null && RollUps.IsUp(config) ? limits with { Height = limits.Height with { Min = rect.H, Max = rect.H } } : limits, screen),
            config, screen, scale);

    /// <summary>
    /// [S-13012] What a gesture that ended at <paramref name="landed"/> (the box the card stood in, <see cref="Standing(FracRect, WidgetConfig, GridSpace, double)"/>)
    /// stores for <paramref name="widget"/>: a rolled-up one keeps its stored height, the open one it unrolls to (a move or a
    /// resize of its head moves it or makes it wider), over its head where that stands at the foot ([S-20292]); every other
    /// widget the box itself.
    /// </summary>
    public static FracRect Landed(WidgetInstance widget, FracRect landed)
    {
        ArgumentNullException.ThrowIfNull(widget);
        return !RollUps.IsUp(widget.Config) ? landed
            : landed with { Y = AtFoot(widget.Config) ? landed.Y + landed.H - widget.Rect.H : landed.Y, H = widget.Rect.H };
    }

    /// <summary>
    /// [S-20845] A fence's rect as the grid holds it: its corner on the nearest grid lines, its width and height the nearest whole
    /// cells, at least one: its open box, rolled up or not ([S-19610]). A fence takes every size, as any widget; its icon boxes stand
    /// whole in it from its body's start (<see cref="Of(FracRect, IHoldsDesktopItems, ScreenMetrics, WidgetGround)"/>). Unchanged on an unusable screen.
    /// </summary>
    public static FracRect Snap(FracRect fence, ScreenMetrics screen)
    {
        if (!screen.IsUsable || !fence.IsFinite)
        {
            return fence;
        }

        var grid = GridGeometry.GridDims(screen);
        return new FracRect(grid.X(grid.Col(fence.X)), grid.Y(grid.Row(fence.Y)), Math.Max(1, GridSpace.Nearest(fence.W * grid.Cols)) / (double)grid.Cols, Math.Max(1, GridSpace.Nearest(fence.H * grid.Rows)) / (double)grid.Rows);
    }

    /// <summary>
    /// [S-13040] [S-20845] A fence's rect put on whole icon boxes, what a new one is made at: its corner on the nearest grid lines, its
    /// width whole boxes (at least one), its height its title bar's rows and whole boxes under it (at least one). Unchanged on
    /// an unusable screen or box. [S-20210] On <paramref name="ground"/>, its card unless said.
    /// </summary>
    public static FracRect Boxed(FracRect fence, ScreenMetrics screen, IHoldsDesktopItems config, WidgetGround ground = WidgetGround.Card)
    {
        var box = Box(config, screen);
        if (!screen.IsUsable || !fence.IsFinite || !(box.W > 0) || !(box.H > 0))
        {
            return fence;
        }

        var grid = GridGeometry.GridDims(screen);
        var (w, h) = Pitches(screen, config, ground);
        return new FracRect(grid.X(grid.Col(fence.X)), grid.Y(grid.Row(fence.Y)), w.Nearest(fence.W), h.Nearest(fence.H));
    }

    /// <summary>
    /// [S-13040] The sizes <see cref="Boxed"/> puts a new fence at on <paramref name="screen"/>'s grid: across whole boxes, down its
    /// title rows and whole boxes under them, at least one each. [S-20210] With a room between two boxes
    /// on <paramref name="ground"/> (<see cref="Gap"/>) each further one takes both, the first its box alone.
    /// </summary>
    private static (AxisPitch W, AxisPitch H) Pitches(ScreenMetrics screen, IHoldsDesktopItems config, WidgetGround ground = WidgetGround.Card)
    {
        var (box, gap) = (Box(config, screen), Gap(config, screen, ground));
        return (new AxisPitch(-gap.W, box.W + gap.W), new AxisPitch(TitleHeight(config, screen) - gap.H, box.H + gap.H));
    }
}
