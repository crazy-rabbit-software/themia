namespace Themia.Core.Geometry;

/// <summary>
/// Pure layout maths: snapping, clamping, resize and placement. No UI types and no I/O, so every
/// rule that decides where a widget ends up is testable without a window.
/// </summary>
public static class GridGeometry
{
    /// <summary>[S-08] Minimum on-screen widget size, in device-independent pixels: one grid cell (<see cref="Themia.Sdk.WidgetSizing.Floor"/>).</summary>
    public const double MinWidgetDip = Themia.Sdk.WidgetSizing.Floor;

    /// <summary>
    /// [S-06b] [S-19621] One grid cell, in device-independent pixels, on every screen: the grid's pitch is this constant,
    /// never a screen's size over a count. A layout's extent is whole cells of it (<see cref="ScreenMetrics.Width"/>,
    /// <see cref="Extent"/>); what a widget's items are whole numbers of ([S-12830]).
    /// </summary>
    public const double CellDip = 10;

    /// <summary>
    /// [S-06] [S-11895] The widget grid of a screen, as whole numbers (<see cref="GridSpace"/>): its extent over
    /// <see cref="CellDip"/>, exact since the extent is whole cells ([S-19621]). Every gesture lands on it (there is no way
    /// to switch it off, [S-06]); storage stays the fraction it lands on.
    /// </summary>
    public static GridSpace GridDims(ScreenMetrics screen)
    {
        if (!screen.IsUsable)
        {
            return new GridSpace(1, 1);
        }

        var cols = Math.Max(1, (int)Math.Round(screen.Width / CellDip));
        var rows = Math.Max(1, (int)Math.Round(screen.Height / CellDip));
        return new GridSpace(cols, rows);
    }

    /// <summary>
    /// [S-19621] The whole cells <paramref name="dip"/> DIPs hold, in DIPs: a size floored to a multiple of
    /// <see cref="CellDip"/> (float noise on a line counts as on it), at least one cell. What a screen's extent is made of
    /// (<see cref="ScreenMetrics"/>): 1536 is 1530, 864 is 860. A size that is none (not finite, not positive) is kept,
    /// so the screen stays unusable.
    /// </summary>
    public static double Extent(double dip)
        => double.IsFinite(dip) && dip > 0 ? Math.Max(1, GridSpace.Down(dip / CellDip)) * CellDip : dip;

    /// <summary>
    /// [S-06c] Every this many cells the overlay draws a heavier line, so the fine mesh can be
    /// counted at a glance. Purely visual: snapping stays on every line.
    /// </summary>
    public const int MajorEvery = 5;

    /// <summary>
    /// [S-06c] Whether grid line <paramref name="index"/> (counted from the monitor's top-left edge,
    /// the origin the snap rounds from) is a major line.
    /// </summary>
    public static bool IsMajorLine(int index) => index % MajorEvery == 0;

    /// <summary>
    /// [S-06c] Where to centre an overlay line of <paramref name="widthPx"/> physical pixels so it
    /// covers whole pixels: the grid position <paramref name="dip"/> rounded to a pixel edge (odd
    /// widths) or a pixel centre (even widths), back in DIPs. A non-positive scale counts as 1.
    /// </summary>
    public static double CrispLine(double dip, double scale, int widthPx)
    {
        var s = scale > 0 && double.IsFinite(scale) ? scale : 1;
        var half = (widthPx % 2) / 2.0;
        // [S-11873] Half up, as a card's edge is put on its pixel (DevicePixel), so a line and the edge on it share theirs.
        return (Math.Floor((dip * s) - half + 0.5) + half) / s;
    }

    /// <summary>
    /// [S-06c] The overlay's line widths in physical pixels: the minor line about one DIP (at least a
    /// pixel), the major line half as wide again, but always at least a pixel wider. Twice the width
    /// read as loud at 150 %.
    /// </summary>
    public static (int Minor, int Major) LineWidthsPx(double scale)
    {
        var minor = Math.Max(1, (int)Math.Round(scale > 0 && double.IsFinite(scale) ? scale : 1));
        return (minor, minor + Math.Max(1, minor / 2));
    }

    /// <summary>
    /// [S-08] [S-19621] The floor as a fraction of the given screen: the whole cells that hold <see cref="MinWidgetDip"/>
    /// (one), exactly a line apart on every screen.
    /// </summary>
    public static (double MinW, double MinH) MinFraction(ScreenMetrics screen)
    {
        if (!screen.IsUsable)
        {
            return (0.01, 0.01);
        }

        var grid = GridDims(screen);
        var cells = Math.Max(1, GridSpace.Up(MinWidgetDip / CellDip));
        return (Math.Min(1, grid.X(cells)), Math.Min(1, grid.Y(cells)));
    }

    /// <summary>
    /// [S-6608] How much of a widget always stays on the allowed area, in DIPs, on each axis, at least: a grab's
    /// worth (32) to see, grab and drag back, kept as the fewest whole cells that hold it ([S-19624],
    /// <see cref="VisibleMinimum"/>). A widget smaller than that (the [S-08] floor is one grid cell) is never cut at
    /// all; one on an allowed area narrower than that keeps what the area can hold.
    /// </summary>
    public const double MinVisibleDip = 32;

    /// <summary>
    /// [S-6609] How close, in DIPs, a dragged edge must come to an allowed-area edge to land on it. Under one grid cell
    /// ([S-06b]), so a widget can still sit one cell in from the edge. The edge is the area's on the grid
    /// ([S-19624], <see cref="ScreenMetrics.GridArea"/>: a taskbar's top, rarely a line, is the last line before it), so
    /// an edge brought there stops on that line instead of going a cell over.
    /// </summary>
    public const double EdgeMagnetDip = 8;

    /// <summary>
    /// [S-09]/[S-6608] Keep a rect reachable: above the [S-08] size floor, never bigger than the
    /// screen's allowed area ([S-841]: the work area), and overlapping that area by at least
    /// <see cref="MinVisibleDip"/> on each axis. Past that it may hang over any edge, a taskbar's as the
    /// monitor's own (owner, 2026-11-21: "the widgets should be able to go over the screen"); the surface
    /// clips it at the work area ([S-851]), so what is over a taskbar is behind it. A rect pushed further
    /// slides back just far enough, keeping its size. Every gesture's rule (a drag, a block's move, a
    /// resize, the arrow keys); a placement lands clear of the taskbars instead (<see cref="Land"/>).
    /// Total: a non-finite or inverted input collapses to a valid rect instead of propagating NaN
    /// into storage.
    /// </summary>
    public static FracRect Clamp(FracRect r, ScreenMetrics screen) => Clamp(r, screen, default);

    /// <summary>
    /// [S-11] [S-855] A rect that is placed (a new widget, a paste, a ready-made group, a hand-off to another display)
    /// kept in reach as <see cref="Clamp(FracRect, ScreenMetrics)"/> does, and wholly clear of every taskbar of the
    /// view's displays (<see cref="Strips"/>): nothing lands hidden behind one. The monitor's own edges are still hung
    /// over to the visible minimum.
    /// </summary>
    public static FracRect Land(FracRect r, ScreenMetrics screen) => Clamp(r, screen, Strips(screen));

    /// <summary>
    /// [S-6608] [S-855] <see cref="Clamp(FracRect, ScreenMetrics)"/> with the sides in <paramref name="held"/> holding
    /// the whole rect inside the allowed area: the visible minimum on every other side.
    /// </summary>
    public static FracRect Clamp(FracRect r, ScreenMetrics screen, EdgeHolds held)
    {
        var (minW, minH) = MinFraction(screen);
        var a = screen.GridArea;

        if (!r.IsFinite)
        {
            return new FracRect(a.X, a.Y, minW, minH);
        }

        var w = Math.Clamp(r.W, minW, Math.Max(minW, a.W));
        var h = Math.Clamp(r.H, minH, Math.Max(minH, a.H));
        var (loX, hiX, loY, hiY) = Reach(screen, w, h, held);

        var x = Between(r.X, loX, hiX);
        var y = Between(r.Y, loY, hiY);

        return new FracRect(x, y, w, h);
    }

    /// <summary>
    /// [S-6608] Where a rect of this size may start on each axis and still be in reach: over any edge of the allowed
    /// area, a taskbar's included, by all but the visible minimum (<see cref="Keep"/>); [S-855] on a side in
    /// <paramref name="held"/> (a placement's, <see cref="Land"/>) wholly inside it.
    /// </summary>
    public static (double LoX, double HiX, double LoY, double HiY) Reach(ScreenMetrics screen, double w, double h, EdgeHolds held = default)
    {
        var a = screen.GridArea;
        var (keepX, keepY) = Keep(screen, w, h);
        return (
            held.Left ? a.X : a.X + keepX - w,
            held.Right ? a.Right - w : a.Right - keepX,
            held.Top ? a.Y : a.Y + keepY - h,
            held.Bottom ? a.Bottom - h : a.Bottom - keepY);
    }

    /// <summary>
    /// [S-6608] [S-19624] The visible minimum on each axis as a fraction of the screen: the fewest whole cells of the grid
    /// that are at least <see cref="MinVisibleDip"/> (4 cells, 40 DIPs, at a pitch of 10), so a rect slid back to it
    /// stands on a line. A screen that cannot be read keeps a hundredth.
    /// </summary>
    public static (double X, double Y) VisibleMinimum(ScreenMetrics screen)
    {
        if (!screen.IsUsable)
        {
            return (0.01, 0.01);
        }

        var (cols, rows) = GridDims(screen);
        return (
            GridSpace.Up(MinVisibleDip * cols / screen.Width) / (double)cols,
            GridSpace.Up(MinVisibleDip * rows / screen.Height) / (double)rows);
    }

    /// <summary>
    /// [S-6608] The overlap, as fractions of the screen, a rect of this size must keep with the
    /// allowed area: the visible minimum (<see cref="VisibleMinimum"/>), but never more than the rect or the area itself. Widgets may
    /// always go over every edge ([S-2330]: no setting keeps them whole on it, a taskbar's included); this is what
    /// stops one being lost off the screen or behind a taskbar.
    /// </summary>
    public static (double X, double Y) Keep(ScreenMetrics screen, double w, double h)
    {
        var a = screen.GridArea;
        var (px, py) = VisibleMinimum(screen);
        return (Math.Max(0, Math.Min(px, Math.Min(w, a.W))), Math.Max(0, Math.Min(py, Math.Min(h, a.H))));
    }

    /// <summary>
    /// [S-855] The sides of the layout that end at a reserved strip: the taskbar, a dock registered as an appbar, on this
    /// display or on another that shows the same view (<see cref="ScreenMetrics.Bars"/>). What lies past one is behind
    /// it there. A gesture may take a widget over it ([S-6608]); a placement lands clear of it (<see cref="Land"/>). An
    /// auto-hidden taskbar reserves nothing, so its edge is the monitor's.
    /// </summary>
    public static EdgeHolds Strips(ScreenMetrics screen) => screen.Bars;

    /// <summary>
    /// [S-855] The sides that end at a strip and that <paramref name="r"/> lies inside of: where it is clear, a refit
    /// keeps it clear; where it reaches past the area's edge (hung over it by the user, [S-6608]), it may stay over. A
    /// non-finite rect holds nowhere.
    /// </summary>
    public static EdgeHolds ClearSides(FracRect r, ScreenMetrics screen)
    {
        var strips = Strips(screen);
        if (!r.IsFinite)
        {
            return default;
        }

        const double eps = Lattice.Epsilon;
        var a = screen.GridArea;
        return new(
            strips.Left && r.X >= a.X - eps,
            strips.Top && r.Y >= a.Y - eps,
            strips.Right && r.Right <= a.Right + eps,
            strips.Bottom && r.Bottom <= a.Bottom + eps);
    }

    /// <summary>
    /// [S-855] [S-19101] <paramref name="own"/> as a view shown on several displays lays out on it: its allowed area the
    /// part every one of <paramref name="showing"/> holds (<see cref="SharedAllowed"/>), its bars every side one of them
    /// has a strip at. The origin stays the display's own: each display begins the one layout at its own visible corner.
    /// </summary>
    public static ScreenMetrics Shared(ScreenMetrics own, IEnumerable<ScreenMetrics> showing)
    {
        ArgumentNullException.ThrowIfNull(showing);
        var all = showing.ToList();
        var bars = all.Aggregate(default(EdgeHolds), (b, s) => new EdgeHolds(b.Left || s.Bars.Left, b.Top || s.Bars.Top, b.Right || s.Bars.Right, b.Bottom || s.Bars.Bottom));
        return own with { Allowed = SharedAllowed(all.Select(s => s.Allowed)), Bars = bars };
    }

    /// <summary>
    /// [S-855] [S-19101] The allowed area of a view shown on several displays: the part of the layout every one of their
    /// allowed areas holds. Each display begins the layout at the corner of its own visible desktop ([S-19100]), so every
    /// area begins at 0, 0 and the shared one is the smallest extent on each axis: a rect inside it is on each display's
    /// visible desktop, whichever edge each one's taskbar is on, and no display keeps a margin for another's taskbar. None
    /// given: the whole screen; areas that share nothing (no real displays do): the first, never an empty area.
    /// </summary>
    public static FracRect SharedAllowed(IEnumerable<FracRect> areas)
    {
        ArgumentNullException.ThrowIfNull(areas);
        FracRect? first = null;
        double left = 0, top = 0, right = 1, bottom = 1;
        foreach (var area in areas)
        {
            if (NormaliseAllowed(area) is not { } a)
            {
                continue;
            }

            first ??= a;
            left = Math.Max(left, a.X);
            top = Math.Max(top, a.Y);
            right = Math.Min(right, a.Right);
            bottom = Math.Min(bottom, a.Bottom);
        }

        if (first is not { } any)
        {
            return FracRect.Full;
        }

        return right > left && bottom > top ? FracRect.FromEdges(left, top, right, bottom) : any;
    }

    /// <summary>A clamp that cannot throw: a range left empty by a rounding error yields its low end.</summary>
    internal static double Between(double value, double lo, double hi)
        => Math.Max(lo, Math.Min(value, Math.Max(lo, hi)));

    /// <summary>
    /// [S-6609] A moved edge on the grid (<paramref name="across"/>: an edge across the width): on an edge of the area on
    /// the grid (<see cref="ScreenMetrics.GridArea"/>, a line) when it is within <see cref="EdgeMagnetDip"/> of it or of the
    /// work area's own edge there (judged on the raw position, before the grid rounds it away), else on the nearest line.
    /// </summary>
    internal static double SnapEdge(double raw, bool across, ScreenMetrics screen)
        => SnapStart(raw, 0, across, screen);

    /// <summary>
    /// [S-6609] A moved rect's start on the grid: its start edge on the area's start, or its end edge (start +
    /// <paramref name="size"/>) on the area's end, when either is within <see cref="EdgeMagnetDip"/>; else the start
    /// snaps to the grid. The area is the one on the grid (<see cref="ScreenMetrics.GridArea"/>) and the size whole
    /// cells, so every outcome is a line ([S-19624]). [S-19621] An edge is near the area's end when it is near the work
    /// area's own end too (a taskbar's top), which may stand up to a cell past the last line before it: an edge dragged
    /// just past a taskbar lands on that line, as one brought just short of it does.
    /// </summary>
    internal static double SnapStart(double rawStart, double size, bool across, ScreenMetrics screen)
    {
        var (grid, work) = (screen.GridArea, screen.Allowed);
        var (start, end, workStart, workEnd, extent) = across
            ? (grid.X, grid.Right, work.X, work.Right, screen.Width)
            : (grid.Y, grid.Bottom, work.Y, work.Bottom, screen.Height);
        var lines = GridDims(screen).Lines(across);
        var magnet = extent > 0 ? EdgeMagnetDip / extent : 0;
        bool Near(double edge, double line, double own) => Math.Abs(edge - line) <= magnet || Math.Abs(edge - own) <= magnet;

        if (Near(rawStart, start, workStart))
        {
            return start;
        }

        if (Near(rawStart + size, end, workEnd))
        {
            return end - size;
        }

        return GridSpace.Nearest(rawStart * lines) / (double)lines;
    }

    /// <summary>[S-06] Round a rect onto the grid.</summary>
    public static FracRect Snap(FracRect r, ScreenMetrics screen)
    {
        if (!r.IsFinite)
        {
            return r;
        }

        var grid = GridDims(screen);
        var (minW, minH) = MinFraction(screen);

        var w = Math.Max(minW, grid.X(grid.Col(r.W)));
        var h = Math.Max(minH, grid.Y(grid.Row(r.H)));
        var x = grid.X(grid.Col(r.X));
        var y = grid.Y(grid.Row(r.Y));

        return new FracRect(x, y, w, h);
    }

    /// <summary>
    /// [S-06] Every gesture's rect onto the grid, then kept reachable ([S-09]/[S-6608]): the grid with the
    /// allowed area's edges as a magnet ([S-6609]). There is no free path: the grid is always on.
    /// <para>
    /// [S-31a] A resize passes its handle. Then only the edges that handle moves are snapped and
    /// limited; the anchored edges stay exactly where they were. Snapping the whole rect instead
    /// rounded the anchored edge too, and clamping the whole rect pushed the widget about instead
    /// of stopping the moved edge.
    /// </para>
    /// <para>
    /// [S-2445] A resize passes the widget's sizing's <paramref name="limits"/> too: the moved edge
    /// also stops at the sizing's Min and Max and lands on the grid between, a cell at a time ([S-14500]); a fixed
    /// axis does not move.
    /// </para>
    /// </summary>
    public static FracRect Settle(FracRect r, ScreenMetrics screen, ResizeHandle? resizing = null, SizeLimits? limits = null)
    {
        if (!r.IsFinite)
        {
            return Clamp(r, screen);
        }

        var (cols, rows) = GridDims(screen);
        var a = screen.GridArea;

        if (resizing is not { } handle)
        {
            var snapped = Snap(r, screen);
            return Clamp(snapped with
            {
                X = SnapStart(r.X, snapped.W, true, screen),
                Y = SnapStart(r.Y, snapped.H, false, screen),
            }, screen);
        }

        var (minW, minH) = MinFraction(screen);
        var (keepX, keepY) = Keep(screen, double.PositiveInfinity, double.PositiveInfinity);

        // [S-6608] A moved edge may pass every edge of the allowed area, a taskbar's as the monitor's ([S-2330]).
        double left = r.X, top = r.Y, right = r.Right, bottom = r.Bottom;

        // Each moved edge: snapped, then stopped before the widget outgrows the allowed area or
        // leaves less than the visible minimum on it, and the [S-08] floor last so it always wins.
        if (MovesLeft(handle))
        {
            left = SnapEdge(left, true, screen);
            left = limits is null ? left : right - limits.Width.Range(right - left);
            left = Math.Min(Math.Max(left, right - a.W), a.Right - keepX);
            left = Math.Min(left, right - minW);
        }

        if (MovesRight(handle))
        {
            right = SnapEdge(right, true, screen);
            right = limits is null ? right : left + limits.Width.Range(right - left);
            right = Math.Max(Math.Min(right, left + a.W), a.X + keepX);
            right = Math.Max(right, left + minW);
        }

        // [S-19408] A face that keeps its shape (WR-90) resized by its height alone: its width is the one that height takes,
        // its left edge kept, so the card grows and shrinks in its shape.
        if (limits?.Follow is { Keeps: true } kept && !MovesLeft(handle) && !MovesRight(handle) && (MovesTop(handle) || MovesBottom(handle)))
        {
            var wanted = MovesTop(handle) ? bottom - SnapEdge(top, false, screen) : SnapEdge(bottom, false, screen) - top;
            if (double.IsFinite(kept.WidthAt(wanted)))
            {
                right = left + limits.Width.Range(kept.WidthAt(wanted));
                right = Math.Max(Math.Min(right, left + a.W), a.X + keepX);
                right = Math.Max(right, left + minW);
            }
        }

        // [S-17100] The height's limits at the width the moved edges left: a face's height follows its width.
        limits = limits?.At(right - left);

        if (MovesTop(handle))
        {
            top = SnapEdge(top, false, screen);
            top = limits is null ? top : bottom - limits.Height.Range(bottom - top);
            top = Math.Min(Math.Max(top, bottom - a.H), a.Bottom - keepY);
            top = Math.Min(top, bottom - minH);
        }

        if (MovesBottom(handle))
        {
            bottom = SnapEdge(bottom, false, screen);
            bottom = limits is null ? bottom : top + limits.Height.Range(bottom - top);
            bottom = Math.Max(Math.Min(bottom, top + a.H), a.Y + keepY);
            bottom = Math.Max(bottom, top + minH);
        }

        // [S-17100] A face made narrower is no taller than its shape there: its foot comes up with it, its top kept.
        // [S-19408] One that keeps its shape follows its width both ways.
        if (limits?.Follow is { } follows && !MovesTop(handle) && !MovesBottom(handle) && (bottom - top > limits.Height.Max + 1e-9 || (follows.Keeps && bottom - top < limits.Height.Min - 1e-9)))
        {
            bottom = top + limits.Height.Range(bottom - top);
        }

        // Whatever is still out of reach (an anchored edge the taskbar has since grown over far
        // enough to hide the rest) is the ordinary clamp's to fix.
        return Clamp(FracRect.FromEdges(left, top, right, bottom), screen);
    }

    /// <summary>
    /// [S-840] [S-841] [S-19100] The screen a display lays a view out on: its own bounds in DIPs at
    /// <paramref name="rasterScale"/> (<see cref="DisplayScreen(DeviceRect, double)"/>), the layout begun at the corner
    /// of its visible desktop (<paramref name="workArea"/>, what no taskbar or dock reserves), that desktop the allowed
    /// area, and a bar on every side the work area ends inside the display. Both rects are physical screen pixels. A
    /// work area that does not overlap its display, or a degenerate display, yields the whole screen from the display's
    /// own corner: refusing every placement because Windows reported something odd would be worse than allowing the
    /// taskbar band.
    /// </summary>
    public static ScreenMetrics DisplayScreen(DeviceRect display, DeviceRect workArea, double rasterScale)
    {
        var screen = DisplayScreen(display, rasterScale);
        if (!(display.Width > 0 && display.Height > 0) || Intersect(display, workArea) is not { } inside)
        {
            return screen;
        }

        var scale = double.IsFinite(rasterScale) && rasterScale > 0 ? rasterScale : 1;
        const double eps = 0.5;
        return screen with
        {
            Origin = new DipPoint((inside.X - display.X) / scale, (inside.Y - display.Y) / scale),
            // [S-19621] Of the layout's extent (whole cells): a visible desktop wider than it holds all of it.
            Allowed = new FracRect(0, 0, inside.Width / scale / screen.Width, inside.Height / scale / screen.Height),
            Bars = new EdgeHolds(
                inside.X - display.X > eps,
                inside.Y - display.Y > eps,
                display.Right - inside.Right > eps,
                display.Bottom - inside.Bottom > eps),
        };
    }

    /// <summary>
    /// [S-21] [S-851] The one rectangle a surface's window is cut to: its display's work area, relative
    /// to the window's own corner and never past the window. Both rects are physical screen pixels.
    /// What another program reserved at a screen edge (the taskbar, a dock registered as an appbar) is
    /// outside the work area, so the surface neither paints nor takes input there, whatever its
    /// z-order. A work area that does not overlap the window (Windows mid-change) gives the whole
    /// window, as <see cref="AllowedArea"/> gives the whole screen: the next display pass corrects it.
    /// </summary>
    /// <summary>
    /// [S-852] The window of a display's surface: the display itself, **one pixel short at the foot**, so
    /// it never covers the whole display. A window that does and comes to the front reads as a
    /// full-screen app: Windows' taskbar steps behind it and a dock hides for it (seen 2026-11-14: Karpo
    /// hid its bar whenever a click made the surface the front window; its rule, like the shell's, is
    /// "every edge of the display is inside the window"). The stored fractions still resolve against the
    /// display; the last pixel row is the taskbar's or the display's edge. A display no taller than a
    /// pixel is returned as it is.
    /// </summary>
    public static DeviceRect SurfaceWindow(DeviceRect display)
        => display.Height > 1 ? display with { Height = display.Height - 1 } : display;

    /// <summary>
    /// [S-840] [S-11892] The screen a display's stored fractions resolve against: the display's own bounds (physical
    /// pixels) in DIPs at <paramref name="rasterScale"/>, never its surface's window, which is a pixel short at the foot
    /// (<see cref="SurfaceWindow"/>). Measured on that window a 1440-pixel display was 1439 DIPs tall at 100 %: its rows'
    /// pitch was 9.993 DIPs, no whole number, so a move put on whole pixels left a block up to half a pixel off the line
    /// and two blocks side by side met a pixel apart (owner, 2026-11-20: "the borders dont nicely connect"). A
    /// non-positive or non-finite scale counts as 1.
    /// </summary>
    public static ScreenMetrics DisplayScreen(DeviceRect display, double rasterScale)
    {
        // [S-19621] The layout's extent the whole cells the display holds; its own size stays the screen's Display.
        var scale = double.IsFinite(rasterScale) && rasterScale > 0 ? rasterScale : 1;
        return new ScreenMetrics(display.Width / scale, display.Height / scale);
    }

    /// <summary>
    /// [S-852] [S-19621] A display's visible desktop (<paramref name="workArea"/>, physical pixels) in the display's own DIPs
    /// at <paramref name="rasterScale"/>, from its corner: where its chrome stands (the edit bar, its flyouts, the view bar,
    /// the notices), the strip past the layout's whole cells included. The whole display where the two do not overlap.
    /// </summary>
    public static DipRect WorkAreaDips(DeviceRect display, DeviceRect workArea, double rasterScale)
    {
        var scale = double.IsFinite(rasterScale) && rasterScale > 0 ? rasterScale : 1;
        var inside = Intersect(display, workArea) ?? display;
        return new DipRect((inside.X - display.X) / scale, (inside.Y - display.Y) / scale, inside.Width / scale, inside.Height / scale);
    }

    /// <summary>
    /// [S-19302] The metrics a view lays out on on a display: <paramref name="display"/>'s (its own size as
    /// <see cref="ScreenMetrics.Shown"/>, its corner, allowed area and bars: fractions and display DIPs, which carry over)
    /// with the layout the screen the view was made on, <paramref name="madeOn"/> (DIPs). Every rule counts in that screen
    /// (its grid, the sizings, the visible minimum), so what it stores holds on every display; the doors paint and read it
    /// on the display, stretched over it. A view with no made-on screen yet (or one that is no size) lays out on the
    /// display as it is.
    /// </summary>
    public static ScreenMetrics ViewScreen(ScreenMetrics display, Themia.Sdk.SizeDip? madeOn)
    {
        if (madeOn is not { } made || !ViewScreens.IsSize(made))
        {
            return display;
        }

        var shown = display.Shown;
        return display with { Width = made.Width, Height = made.Height, Shown = shown };
    }

    public static DeviceRect SurfaceRegion(DeviceRect window, DeviceRect workArea)
    {
        var inside = window.Width > 0 && window.Height > 0 ? Intersect(window, workArea) : null;
        return inside is { } r
            ? new DeviceRect(r.X - window.X, r.Y - window.Y, r.Width, r.Height)
            : new DeviceRect(0, 0, Math.Max(0, window.Width), Math.Max(0, window.Height));
    }

    /// <summary>
    /// An allowed area clipped to the screen, or null for "the whole screen" when it is unusable.
    /// </summary>
    public static FracRect? NormaliseAllowed(FracRect r)
    {
        if (!r.IsFinite)
        {
            return null;
        }

        var left = Math.Clamp(r.X, 0, 1);
        var top = Math.Clamp(r.Y, 0, 1);
        var right = Math.Clamp(r.Right, 0, 1);
        var bottom = Math.Clamp(r.Bottom, 0, 1);

        return right > left && bottom > top ? FracRect.FromEdges(left, top, right, bottom) : null;
    }

    /// <summary>
    /// [S-841] The allowed area in the display's own DIPs (from the display's corner, the layout's origin added), for
    /// chrome that must stay off the taskbar.
    /// </summary>
    public static DipRect AllowedDips(ScreenMetrics screen)
    {
        var a = screen.Allowed;
        var (w, h) = (screen.Shown.Width, screen.Shown.Height);
        return new DipRect(screen.Origin.X + (a.X * w), screen.Origin.Y + (a.Y * h), a.W * w, a.H * h);
    }

    /// <summary>
    /// [S-19102] A point of the display (DIPs from its corner, what a pointer reports on its surface) as a fraction of
    /// the layout: the one way a point becomes a stored place.
    /// </summary>
    public static (double X, double Y) FractionAt(DipPoint point, ScreenMetrics screen)
        => ((point.X - screen.Origin.X) / screen.Shown.Width, (point.Y - screen.Origin.Y) / screen.Shown.Height);

    /// <summary>[S-19102] A box of the display (DIPs from its corner: a rubber band, a drawn rectangle) as a fraction of the layout.</summary>
    public static FracRect FractionOf(DipRect box, ScreenMetrics screen)
    {
        var (w, h) = (screen.Shown.Width, screen.Shown.Height);
        return new((box.X - screen.Origin.X) / w, (box.Y - screen.Origin.Y) / h, box.Width / w, box.Height / h);
    }

    /// <summary>[S-19102] A fraction of the layout as a point of the display, in DIPs from its corner: <see cref="FractionAt"/> the other way.</summary>
    public static DipPoint PointAt(double xFrac, double yFrac, ScreenMetrics screen)
        => new(screen.Origin.X + (xFrac * screen.Shown.Width), screen.Origin.Y + (yFrac * screen.Shown.Height));

    /// <summary>The overlap of two boxes in DIPs, or null when they do not overlap.</summary>
    public static DipRect? Intersect(DipRect a, DipRect b)
        => Intersect(a.X, a.Y, a.Right, a.Bottom, b.X, b.Y, b.Right, b.Bottom) is { } i ? DipRect.FromEdges(i.Left, i.Top, i.Right, i.Bottom) : null;

    /// <summary>The overlap of two boxes in device pixels, or null when they do not overlap.</summary>
    public static DeviceRect? Intersect(DeviceRect a, DeviceRect b)
        => Intersect(a.X, a.Y, a.Right, a.Bottom, b.X, b.Y, b.Right, b.Bottom) is { } i ? DeviceRect.FromEdges(i.Left, i.Top, i.Right, i.Bottom) : null;

    private static (double Left, double Top, double Right, double Bottom)? Intersect(double aL, double aT, double aR, double aB, double bL, double bT, double bR, double bB)
    {
        var left = Math.Max(aL, bL);
        var top = Math.Max(aT, bT);
        var right = Math.Min(aR, bR);
        var bottom = Math.Min(aB, bB);
        return right > left && bottom > top ? (left, top, right, bottom) : null;
    }

    /// <summary>Move a rect by a fractional delta. Size is untouched.</summary>
    public static FracRect Move(FracRect start, double dxFrac, double dyFrac)
        => start with { X = start.X + dxFrac, Y = start.Y + dyFrac };

    /// <summary>
    /// [S-31] Resize by dragging one handle. Every handle anchors the edges it does not move, so a
    /// side handle never shifts the opposite edge or the other axis. Edges that would cross stop at
    /// the [S-08] floor instead of inverting the rect.
    /// </summary>
    public static FracRect Resize(
        FracRect start,
        ResizeHandle handle,
        double dxFrac,
        double dyFrac,
        ScreenMetrics screen)
    {
        var (minW, minH) = MinFraction(screen);

        double left = start.X, top = start.Y, right = start.Right, bottom = start.Bottom;

        if (MovesLeft(handle))
        {
            left = Math.Min(left + dxFrac, right - minW);
        }

        if (MovesRight(handle))
        {
            right = Math.Max(right + dxFrac, left + minW);
        }

        if (MovesTop(handle))
        {
            top = Math.Min(top + dyFrac, bottom - minH);
        }

        if (MovesBottom(handle))
        {
            bottom = Math.Max(bottom + dyFrac, top + minH);
        }

        return FracRect.FromEdges(left, top, right, bottom);
    }

    public static bool MovesLeft(ResizeHandle h)
        => h is ResizeHandle.TopLeft or ResizeHandle.Left or ResizeHandle.BottomLeft;

    public static bool MovesRight(ResizeHandle h)
        => h is ResizeHandle.TopRight or ResizeHandle.Right or ResizeHandle.BottomRight;

    public static bool MovesTop(ResizeHandle h)
        => h is ResizeHandle.TopLeft or ResizeHandle.Top or ResizeHandle.TopRight;

    public static bool MovesBottom(ResizeHandle h)
        => h is ResizeHandle.BottomLeft or ResizeHandle.Bottom or ResizeHandle.BottomRight;

    /// <summary>
    /// [S-11] Placement: centre a default-sized widget on the drop point, then settle it as a drag
    /// does: near the monitor's own edge it may hang over it, but always keeps the visible minimum on the allowed
    /// area ([S-6608]); [S-855] it lands wholly clear of a taskbar (<see cref="Land"/>).
    /// </summary>
    public static FracRect PlaceAt(
        double xFrac,
        double yFrac,
        double defaultWidthDip,
        double defaultHeightDip,
        ScreenMetrics screen)
    {
        var size = FracRect.FromDips(0, 0, defaultWidthDip, defaultHeightDip, screen);
        var raw = new FracRect(xFrac - (size.W / 2), yFrac - (size.H / 2), size.W, size.H);
        return Land(Settle(raw, screen), screen);
    }

    /// <summary>
    /// [S-11873] The whole DIP a cell's edge is put on: half up (never to even), so moving every edge of a
    /// block by the same whole DIPs moves every rounded edge by the same whole DIPs.
    /// </summary>
    public static double WholeDip(double dip) => Math.Floor(dip + 0.5);

    /// <summary>
    /// [S-11873] The device pixel a whole DIP <paramref name="wholeDip"/> lands on at <paramref name="scale"/>,
    /// half up, in DIPs. Rounding to even put 4.5 px on 4 and 7.5 px on 8, so two cards moved by the same
    /// 3 px came out 2 and 4 px further on: a block moved freely changed its spacing.
    /// </summary>
    public static double DevicePixel(double wholeDip, double scale) => Math.Floor((wholeDip * scale) + 0.5) / scale;

    /// <summary>
    /// [S-04] [S-11894] Resolve a stored fraction to its <b>cell</b> as painted: DIPs, every edge on a whole device pixel. The widget gap is deliberately
    /// not applied here, and neither is the allowed area: [S-840] a fraction resolves against the
    /// whole monitor's size, so a taskbar change never rescales a widget already placed; [S-19100] it is counted from
    /// the layout's corner on the display (<see cref="ScreenMetrics.Origin"/>, on whole device pixels), so the layout
    /// stands on the visible desktop, the same on every display.
    /// <para>
    /// The gap is padding <i>inside</i> the cell, never part of the geometry. Folding it in here
    /// made the stored rect mean something different at every gap setting: the widget's size and
    /// position changed when the gap slider moved, the edit outline traced the shrunken box instead
    /// of the cell, and a placement ghost showed a rect the widget would not actually occupy.
    /// Keeping the cell gap-free means changing the gap changes only how much of the cell is
    /// painted.
    /// </para>
    /// <para>
    /// Edges are rounded to a shared whole-pixel boundary, so adjacent cells meet exactly.
    /// </para>
    /// <para>
    /// [S-11872] With the display's <paramref name="rasterScale"/> each edge is then put on a whole
    /// device pixel. A card edge between two device pixels (an odd DIP at 150 %, most at 125 %) was
    /// drawn half by each of two neighbours: their translucent fills, half covering one row each, let
    /// the wallpaper through there, a light line across joined cards even with no border drawn; a layout
    /// that rounds offset and size apart could open or overlap a pixel. Every edge is rounded from the
    /// same whole DIP, so a side two cards share is the same device pixel in both.
    /// </para>
    /// </summary>
    public static DipRect PaintedCell(FracRect r, ScreenMetrics screen, double rasterScale)
    {
        var left = PixelAt(r.X, true, screen, rasterScale);
        var top = PixelAt(r.Y, false, screen, rasterScale);
        var right = PixelAt(r.Right, true, screen, rasterScale);
        var bottom = PixelAt(r.Bottom, false, screen, rasterScale);

        // [S-19100] Rounded in the layout, then moved to its corner: the same pixels between two cards on every display.
        return new DipRect(screen.Origin.X + left, screen.Origin.Y + top, Math.Max(1, right - left), Math.Max(1, bottom - top));
    }

    /// <summary>
    /// [S-19622] The one function from a place of the grid to the device pixel it is painted on: a fraction
    /// <paramref name="at"/> of the layout (a grid line's, <see cref="GridSpace.X"/>; anything between two mid-glide) on one
    /// axis (<paramref name="across"/>: the width), as DIPs from the layout's corner on the whole device pixel at
    /// <paramref name="rasterScale"/>: the whole DIP first ([S-11873], half up), then its pixel. A line is
    /// <see cref="CellDip"/> × its index from the corner, a whole DIP on every screen ([S-19621]); on a display a view made
    /// on another size is stretched over ([S-19305]) a cell is drawn that much longer. A card's edges
    /// (<see cref="PaintedCell"/>), the snap grid, the local grid and its lit box (<see cref="LocalGrid"/>), the selection's
    /// frame and the gallery's layer all stand on it, so a card's edge and the line it stands on are one pixel. A
    /// non-positive or non-finite scale counts as 1.
    /// </summary>
    public static double PixelAt(double at, bool across, ScreenMetrics screen, double rasterScale)
    {
        var scale = double.IsFinite(rasterScale) && rasterScale > 0 ? rasterScale : 1;
        var drawn = across ? screen.Shown.Width : screen.Shown.Height;
        return DevicePixel(WholeDip(at * drawn), scale);
    }

    /// <summary>[S-19622] Where grid line <paramref name="line"/> of <paramref name="screen"/> is painted (<see cref="PixelAt"/>).</summary>
    public static double LinePixel(int line, bool across, ScreenMetrics screen, double rasterScale)
    {
        var grid = GridDims(screen);
        return PixelAt(across ? grid.X(line) : grid.Y(line), across, screen, rasterScale);
    }
}
