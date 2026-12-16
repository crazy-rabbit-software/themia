using System.Globalization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Geometry;

/// <summary>
/// [S-11892] [S-19624] Every card on its display's grid lines (owner, 2026-11-20: "there is a problem with the layouting in
/// this configuraiton. the borders dont nicely connect."; 2026-12-16: "sometimes the grid or the widgets slightly move a
/// few pixels and are not aligned with the grid anymore … it should not happen"): a stored box off the lines is put on
/// them, every edge on its nearest line. No rule stores a box between lines ([S-19624]), so a box off them is never a
/// place anyone chose: a layout made on another display's grid, a hand edit, or what a rule stored before 2026-12-16 (the
/// magnet flush on a dock's edge, a slide to 32 DIPs).
/// <para>
/// One translation of every equal edge: edges that are one value (a join, an alignment) go to one line together, so
/// nothing joined is parted. The size is kept at least the card's least (its kind's minimum, one cell at the least): an
/// end that its nearest line would bring under it goes on the first line past it. A card that stays (a fence, laid by its
/// own rule) holds every edge it shares. There is no exemption for an edge flush on the work area (its edges on the grid
/// are lines, [S-19624]) or for one far off its line. Idempotent: a card on its lines never moves, so a card on the grid
/// stays when a dock or taskbar hides or returns. Pure: the host runs it in every mutation on settled metrics ([S-854]),
/// before the work-area settle keeps everything in reach ([S-855]), and logs each card it put on the lines.
/// </para>
/// </summary>
public static class GridSettle
{
    /// <summary>[S-11893] Edges closer than this (a fraction of the screen) are one edge; an edge this near its line is on it: the lattice's.</summary>
    private const double Same = Lattice.Epsilon;

    /// <summary>
    /// [S-11892] [S-19624] <paramref name="rects"/> (one view's cards, in its order) with every edge off <paramref name="screen"/>'s
    /// grid lines put on the nearest: the same list when every edge is on one. A rect <paramref name="stays"/> says stays where
    /// it is (a fence, laid by its own rule) and holds the edges it shares. <paramref name="least"/> is each rect's least
    /// size (fractions of the screen; one cell where none is given or it is less). A non-finite rect stays.
    /// </summary>
    public static IReadOnlyList<FracRect> Settle(IReadOnlyList<FracRect> rects, IReadOnlyList<bool> stays, ScreenMetrics screen, IReadOnlyList<(double W, double H)>? least = null)
    {
        ArgumentNullException.ThrowIfNull(rects);
        ArgumentNullException.ThrowIfNull(stays);
        if (stays.Count != rects.Count || (least is not null && least.Count != rects.Count))
        {
            throw new ArgumentException("one stays and one least per rect", nameof(stays));
        }

        if (!screen.IsUsable || rects.Count == 0)
        {
            return rects;
        }

        var (cols, rows) = GridGeometry.GridDims(screen);
        var fixedAt = Enumerable.Range(0, rects.Count).Select(i => stays[i] || !rects[i].IsFinite).ToArray();
        var xs = Axis([.. rects.Select(r => (r.X, r.Right))], fixedAt, cols, [.. Enumerable.Range(0, rects.Count).Select(i => least?[i].W ?? 0)]);
        var ys = Axis([.. rects.Select(r => (r.Y, r.Bottom))], fixedAt, rows, [.. Enumerable.Range(0, rects.Count).Select(i => least?[i].H ?? 0)]);
        if (xs is null && ys is null)
        {
            return rects;
        }

        var settled = rects.ToArray();
        for (var i = 0; i < settled.Length; i++)
        {
            if (xs?[i] is var (left, right))
            {
                settled[i] = settled[i] with { X = left, W = right - left };
            }

            if (ys?[i] is var (top, bottom))
            {
                settled[i] = settled[i] with { Y = top, H = bottom - top };
            }
        }

        return settled;
    }

    /// <summary>
    /// [S-11892] [S-19624] Settle every view a settled surface shows (on the first surface's grid, the area every display
    /// showing it holds, as <see cref="WorkAreaSettle.LayoutsShown"/>): its cards, each kept at least its kind's minimum there, a
    /// fence staying where its rule lays it, the desktop's icons left to their own rule (<c>DesktopGrid.Settle</c>, which puts
    /// an icon off the grid on its nearest cell, [S-11887]). One note a card put on the lines, as the load's repairs are.
    /// </summary>
    public static List<string> Apply(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(state);
        var notes = new List<string>();
        foreach (var (layout, screen, cards, settled) in Pending(state, surfaces))
        {
            for (var i = 0; i < cards.Count; i++)
            {
                if (settled[i] == cards[i].Rect)
                {
                    continue;
                }

                notes.Add($"widget '{cards[i].Id}' in view '{layout.View.Name}' put on its display's grid lines: {Dips(cards[i].Rect, screen)} -> {Dips(settled[i], screen)} DIPs");
                cards[i].Rect = settled[i];
            }
        }

        return notes;
    }

    /// <summary>[S-11892] Whether <see cref="Apply"/> would put anything on the lines.</summary>
    public static bool Waits(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(state);
        return Pending(state, surfaces).Any(p => !p.Settled.SequenceEqual(p.Cards.Select(w => w.Rect)));
    }

    /// <summary>Each shown layout's cards (no desktop icon) and where <see cref="Settle"/> puts them.</summary>
    private static IEnumerable<(ViewLayout Layout, ScreenMetrics Screen, List<WidgetInstance> Cards, IReadOnlyList<FracRect> Settled)> Pending(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        foreach (var (layout, screen) in WorkAreaSettle.LayoutsShown(state, surfaces))
        {
            var scale = surfaces.First(s => string.Equals(s.ViewId, layout.View.Id, StringComparison.Ordinal)).DisplayScale;
            var cards = layout.Widgets.Where(w => w.Config is not IDesktopItemConfig).ToList();
            var rects = cards.Select(w => w.Rect).ToList();
            yield return (layout, screen, cards, Settle(rects, [.. cards.Select(w => w.Config is IHoldsDesktopItems)], screen, [.. cards.Select(w => Least(w, screen, scale))]));
        }
    }

    /// <summary>
    /// [S-19624] The least size a card is put on the lines at: its kind's minimum on <paramref name="screen"/> at its content
    /// scale (whole cells, <see cref="SizeFit.Limits(WidgetInstance, ScreenMetrics, double)"/>); a kind no module declares
    /// (a stand-in, a test's) the [S-08] floor.
    /// </summary>
    private static (double W, double H) Least(WidgetInstance widget, ScreenMetrics screen, double displayScale)
        => ModuleCatalog.TryOf(widget.Config, out var kind) && SizeFit.Limits(kind.Sizing(widget.Config), screen, WidgetScale.For(widget, displayScale)) is { } limits
            ? (limits.Width.Min, limits.Height.Min)
            : GridGeometry.MinFraction(screen);

    /// <summary>
    /// One axis: the (start, end) each span that moves lands at (null for one that stays), or null when nothing on this
    /// axis moves. Every edge of a span that does not stay goes to its nearest line, its end past its start by at least
    /// the span's least (one cell at the least); a span that stays holds every edge it shares, and the spans that share
    /// an edge with one held hold theirs in turn.
    /// </summary>
    private static (double Start, double End)?[]? Axis((double Start, double End)[] spans, bool[] fixedAt, int lines, double[] least)
    {
        var n = spans.Length;
        var value = new double[2 * n];
        var to = new double[2 * n];
        for (var i = 0; i < n; i++)
        {
            (value[2 * i], value[(2 * i) + 1]) = spans[i];
            var start = Line(spans[i].Start);
            var cells = Math.Max(1, GridSpace.Up(least[i] * lines));
            var end = Math.Max(Line(spans[i].End), start + cells);
            (to[2 * i], to[(2 * i) + 1]) = (Math.Abs(value[2 * i] - (start / (double)lines)) <= Same ? value[2 * i] : start / (double)lines,
                Math.Abs(value[(2 * i) + 1] - (end / (double)lines)) <= Same ? value[(2 * i) + 1] : end / (double)lines);
        }

        bool Moves(int edge) => to[edge] != value[edge];
        var moving = new bool[n];
        for (var i = 0; i < n; i++)
        {
            moving[i] = !fixedAt[i] && (Moves(2 * i) || Moves((2 * i) + 1));
        }

        if (!moving.Contains(true))
        {
            return null;
        }

        // A span that stays holds every edge it shares: the span on the other side of it stays too, and so on.
        for (var changed = true; changed;)
        {
            changed = false;
            for (var k = 0; k < 2 * n; k++)
            {
                if (moving[k / 2])
                {
                    continue;
                }

                for (var j = 0; j < 2 * n; j++)
                {
                    if (moving[j / 2] && Moves(j) && Math.Abs(value[j] - value[k]) <= Same)
                    {
                        moving[j / 2] = false;
                        changed = true;
                    }
                }
            }
        }

        if (!moving.Contains(true))
        {
            return null;
        }

        return [.. Enumerable.Range(0, n).Select(i => moving[i] ? ((double Start, double End)?)(to[2 * i], to[(2 * i) + 1]) : null)];

        // The line nearest an edge (a non-finite one is fixed: its span cannot be finite and moving).
        int Line(double v) => double.IsFinite(v) ? GridSpace.Nearest(v * lines) : 0;
    }

    private static string Dips(FracRect r, ScreenMetrics screen)
        => string.Create(CultureInfo.InvariantCulture, $"{r.X * screen.Width:0.##},{r.Y * screen.Height:0.##} {r.W * screen.Width:0.##}x{r.H * screen.Height:0.##}");
}
