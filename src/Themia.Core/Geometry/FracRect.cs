namespace Themia.Core.Geometry;

/// <summary>
/// A widget rect stored as <b>fractions of its screen</b>: <c>X</c>/<c>W</c> are fractions of
/// screen width, <c>Y</c>/<c>H</c> of screen height. Mirrors Themia [S-01]/[S-02]: geometry is
/// resolution independent, so the same layout renders proportionally on any monitor. There is
/// no stored pixel geometry and no stored grid.
/// <para>
/// [S-840] "The screen" is the <b>whole monitor</b>, taskbar included — never the work area. The
/// work area changes whenever the taskbar is resized, moved or set to auto-hide, and fractions of
/// it would shift and rescale every widget each time.
/// </para>
/// </summary>
public readonly record struct FracRect(double X, double Y, double W, double H)
{
    /// <summary>The whole screen.</summary>
    public static FracRect Full => new(0, 0, 1, 1);

    public double Right => X + W;
    public double Bottom => Y + H;

    public static FracRect FromEdges(double left, double top, double right, double bottom)
        => new(left, top, right - left, bottom - top);

    /// <summary>
    /// [S-10] Convert a widget definition's default size in <b>DIPs</b> into a fraction of the screen
    /// it is dropped on, so a new widget has a consistent physical size on every monitor and
    /// scales per [S-02] thereafter.
    /// </summary>
    public static FracRect FromDips(double x, double y, double wDip, double hDip, ScreenMetrics screen)
        => new(x, y, wDip / screen.Width, hDip / screen.Height);

    public bool IsFinite =>
        double.IsFinite(X) && double.IsFinite(Y) && double.IsFinite(W) && double.IsFinite(H);
}

/// <summary>
/// The screen a layout renders on, in device-independent pixels: the layout's extent, which every stored fraction is of
/// ([S-840]), and where on a display it begins ([S-19100]).
/// <para>
/// [S-19621] The extent is always a whole number of grid cells of exactly <see cref="GridGeometry.CellDip"/>: a size given
/// that is none (a display of 1536 DIPs) is the whole cells it holds (1530), so a line of the grid is a whole number of
/// DIPs from the layout's corner on every screen and no rule counts a pitch of its own. What is left over, a strip
/// narrower than a cell at the right and the foot, is past the layout: nothing is placed there (a widget hung over the
/// edge may still reach into it, [S-6608]). The display's own size stays <see cref="Display"/>.
/// </para>
/// </summary>
public readonly record struct ScreenMetrics
{
    private readonly FracRect? _allowed;
    private readonly double _width;
    private readonly double _height;

    /// <summary>A screen of <paramref name="width"/> × <paramref name="height"/> DIPs: its extent the whole cells they hold, the display that size.</summary>
    public ScreenMetrics(double width, double height)
    {
        Width = width;
        Height = height;
        Display = new Themia.Sdk.SizeDip(width, height);
    }

    /// <summary>[S-19621] The layout's extent across, in DIPs: whole cells (<see cref="GridGeometry.Extent"/>).</summary>
    public double Width { get => _width; init => _width = GridGeometry.Extent(value); }

    /// <summary>[S-19621] The layout's extent down, in DIPs: whole cells (<see cref="GridGeometry.Extent"/>).</summary>
    public double Height { get => _height; init => _height = GridGeometry.Extent(value); }

    /// <summary>
    /// [S-19621] The display's own size in DIPs, its strip narrower than a cell included: what covers the display rather
    /// than the layout (the wallpaper under a frosted card, the chrome's margins, a menu's place in physical pixels). The
    /// size the screen was made of unless set.
    /// </summary>
    public Themia.Sdk.SizeDip Display { get; init; }

    public void Deconstruct(out double width, out double height) => (width, height) = (Width, Height);

    /// <summary>
    /// [S-841] The part of the layout <b>new</b> geometry may occupy: the visible desktop of every display showing the
    /// view, as a fraction of the screen's size counted from the layout's corner (<see cref="Origin"/>), so it always
    /// begins at 0, 0. Placement, drag, resize, paste and drop keep at least the visible minimum on it ([S-6608]), so
    /// nothing is lost under the taskbar or past the screen's edge; rendering ignores it. Defaults to the whole screen;
    /// anything unusable (non-finite, empty, wholly off-screen) also means the whole screen rather than a rect nothing
    /// fits in.
    /// </summary>
    public FracRect Allowed
    {
        get => _allowed ?? FracRect.Full;
        init => _allowed = GridGeometry.NormaliseAllowed(value);
    }

    /// <summary>
    /// [S-19624] The allowed area counted in lines of the layout's grid (<see cref="GridGeometry.GridDims"/>): its start
    /// rounded up to a line, its end down. What every rule that stores geometry settles against (placement, landing,
    /// reach and the visible minimum, the settle of a move and of a resize and its magnet, a block's move, the arrow keys,
    /// a refit's clear sides, the work-area settle, the desktop icons), so none of them ever stores an edge between two
    /// lines: a visible desktop that ends 2520.67 DIPs in is 2520 here. Chrome that is no stored geometry (the edit bar,
    /// its flyouts, the notices, the hit region) keeps the true work area, <see cref="Allowed"/>. An area narrower than a
    /// cell on an axis keeps its own edges there.
    /// </summary>
    public FracRect GridArea
    {
        get
        {
            var a = Allowed;
            if (!IsUsable)
            {
                return a;
            }

            var (cols, rows) = GridGeometry.GridDims(this);
            var (left, right) = (GridSpace.Up(a.X * cols), GridSpace.Down(a.Right * cols));
            var (top, bottom) = (GridSpace.Up(a.Y * rows), GridSpace.Down(a.Bottom * rows));
            var (x0, x1) = right > left ? (left / (double)cols, right / (double)cols) : (a.X, a.Right);
            var (y0, y1) = bottom > top ? (top / (double)rows, bottom / (double)rows) : (a.Y, a.Bottom);
            return FracRect.FromEdges(x0, y0, x1, y1);
        }
    }

    /// <summary>
    /// [S-19100] Where the layout's corner (the stored fraction 0, 0) stands on this display, in DIPs from the display's
    /// own corner: the corner of its visible desktop, past a taskbar or a dock at its left or top. On whole device
    /// pixels. The layout is neither scaled nor put on another grid by it: it is the same layout, begun there (owner,
    /// 2026-12-12: "the layout is only for the area that is actually visible on the display", "never stretch the layout
    /// though or change the grid resolution"). The display's own corner where nothing is reserved there.
    /// </summary>
    public DipPoint Origin { get; init; }

    /// <summary>
    /// [S-855] The sides of the layout a reserved strip stands at (a taskbar, a dock registered as an appbar), on this
    /// display or on another showing the view: what is past one is behind it there.
    /// </summary>
    public EdgeHolds Bars { get; init; }

    /// <summary>
    /// [S-19103] The same layout counted from its own corner: for what draws it somewhere of its own (a layer already
    /// standing at <see cref="Origin"/>, a picture of the desktop on a page).
    /// </summary>
    public ScreenMetrics Local() => this with { Origin = default };

    public bool IsUsable => Width > 0 && Height > 0 && double.IsFinite(Width) && double.IsFinite(Height);

    private readonly Themia.Sdk.SizeDip? _shown;

    /// <summary>
    /// The display the layout is painted on, its own size in DIPs: what a card's box, a point of the surface and the
    /// grid's drawn lines are counted in (<see cref="GridGeometry.PaintedCell"/>, <see cref="GridGeometry.FractionAt"/>,
    /// <see cref="GridGeometry.PointAt"/>). <see cref="Width"/> and <see cref="Height"/> are the layout's, which every
    /// rule counts in. The layout's own size unless set.
    /// </summary>
    public Themia.Sdk.SizeDip Shown
    {
        get => _shown ?? new Themia.Sdk.SizeDip(Width, Height);
        init => _shown = new Themia.Sdk.SizeDip(GridGeometry.Extent(value.Width), GridGeometry.Extent(value.Height));
    }

    /// <summary>
    /// [S-19304] The one zoom content is drawn at on this display, the same on both axes: the tighter of the display's two
    /// axes against the layout's (<see cref="Width"/> × <see cref="Height"/>, the screen the view was made on), so nothing
    /// is drawn wider or taller than its shape and nothing needs more room than it had there. 1 where the two are one size.
    /// </summary>
    public double Zoom => Ratios is { } r ? Math.Min(r.Across, r.Down) : 1;

    /// <summary>
    /// [S-19305] How much longer the layout's cells are drawn across than the zoom makes them: the grid is stretched over the
    /// display, the content is not (1 on the axis the zoom is taken from).
    /// </summary>
    public double StretchAcross => Ratios is { } r ? r.Across / Math.Min(r.Across, r.Down) : 1;

    /// <summary>[S-19305] How much longer the layout's cells are drawn down than the zoom makes them (<see cref="StretchAcross"/>).</summary>
    public double StretchDown => Ratios is { } r ? r.Down / Math.Min(r.Across, r.Down) : 1;

    /// <summary>The display's size over the layout's on each axis; null where either is no size.</summary>
    private (double Across, double Down)? Ratios
        => IsUsable && Shown is { Width: > 0, Height: > 0 } shown && double.IsFinite(shown.Width) && double.IsFinite(shown.Height)
            ? (shown.Width / Width, shown.Height / Height)
            : null;

    /// <summary>
    /// [S-19302] The display as a layout of its own: its own size, grid and no zoom, the same corner, allowed area and bars.
    /// For what pictures widgets on the display's own grid rather than a view's (the widget gallery, a page's preview).
    /// </summary>
    public ScreenMetrics DisplayLayout()
        => new(Shown.Width, Shown.Height) { Allowed = Allowed, Origin = Origin, Bars = Bars, Display = Display };
}

/// <summary>
/// [S-855] Which sides of the allowed area hold a rect wholly inside them: a taskbar's side, where a placement lands
/// (<see cref="GridGeometry.Land"/>) or a change of the work area would newly hide it (<see cref="GridGeometry.ClearSides"/>);
/// a side that does not lets the rect hang over it to the visible minimum ([S-6608]).
/// </summary>
public readonly record struct EdgeHolds(bool Left, bool Top, bool Right, bool Bottom)
{
    /// <summary>No side holds: every edge is the monitor's own.</summary>
    public bool None => !Left && !Top && !Right && !Bottom;
}

/// <summary>
/// [S-31] The eight resize handles. A corner drags one edge on each axis; a side handle drags
/// only its own edge.
/// </summary>
public enum ResizeHandle
{
    TopLeft,
    Top,
    TopRight,
    Left,
    Right,
    BottomLeft,
    Bottom,
    BottomRight,
}
