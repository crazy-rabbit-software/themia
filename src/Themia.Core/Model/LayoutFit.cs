using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-19603] [S-19613] A view's layout put on a screen of another size by the fits that exist: what a display of a size the
/// view has no layout for shows (a preview, <see cref="LayoutPreviews"/>), and what a ready-made view is first stored as on
/// the display that first shows it. Each block of touching cards keeps its relative place and is laid on the new grid as
/// one (<see cref="GridFit.Layout"/>: whole cells, each widget held to its kind's sizing there, the edges they shared still
/// shared); a block that stood wholly on its source's screen stands wholly inside the new screen's area on the grid wherever
/// it fits there, one hung over an edge hangs over that edge by as many cells (<see cref="BlockGeometry.Keep"/>); two blocks that would come to overlap where
/// their cards did not are laid as one, so no overlap appears that was not there. The free desktop icons keep their
/// arrangement on the new grid's cells (<see cref="DesktopGrid.Rescale"/>, round the cards as they now stand); a fence is
/// laid at whole icon boxes inside its block's fit, so that rule sees the box it ends with; each fence lays its icons on its own cells (<see cref="DesktopFences.Lay"/>). Pure and deterministic: the same source on the same
/// screen gives the same boxes every time.
/// </summary>
public static class LayoutFit
{
    /// <summary>
    /// [S-19603] Lay <paramref name="target"/> (a layout of <paramref name="source"/>'s view, of the grid of
    /// <paramref name="screen"/>) as <paramref name="source"/> fitted onto that screen: it holds a placement of every widget of
    /// the source, in the source's drawing order (its own placement of a widget where it has one, so a card showing it keeps
    /// it; a new one where not), each at the box the fit gives it. <paramref name="scale"/> is the widget scale of the display
    /// the target is shown on ([S-850]), <paramref name="iconCell"/> the desktop's icon cell in DIPs. A source of the
    /// target's own grid gives its boxes as they are.
    /// </summary>
    public static void Derive(ViewLayout source, ViewLayout target, ScreenMetrics screen, double scale, SizeDip iconCell)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        if (ReferenceEquals(source, target))
        {
            throw new ArgumentException("a layout derived from itself", nameof(target));
        }

        // The target's placements, one per widget of the source, in its order: each one the target already had kept.
        var had = new Dictionary<ViewWidget, WidgetInstance>(ReferenceEqualityComparer.Instance);
        foreach (var w in target.Widgets)
        {
            had[w.Widget] = w;
        }

        var placed = source.Widgets.Select(w => had.TryGetValue(w.Widget, out var kept) ? kept : new WidgetInstance(w.Widget)).ToList();
        target.Hold(placed);

        if (!screen.IsUsable || GridGeometry.GridDims(screen) == source.Grid)
        {
            for (var i = 0; i < placed.Count; i++)
            {
                placed[i].Rect = source.Widgets[i].Rect;
            }

            return;
        }

        var s = double.IsFinite(scale) && scale > 0 ? scale : 1;
        var box = DesktopGrid.IconSize(iconCell, screen);
        var cards = Enumerable.Range(0, placed.Count).Where(i => source.Widgets[i].Config is not IDesktopItemConfig).ToList();
        var laid = Lay([.. cards.Select(i => source.Widgets[i])], source.Grid, screen, s);
        for (var k = 0; k < cards.Count; k++)
        {
            placed[cards[k]].Rect = laid[k];
        }

        // The icons: the free ones keep their arrangement round the cards as they now stand (a fence already its whole icon
        // boxes, the fit's); a fence's are its fence's to lay, from its corner there.
        var free = new HashSet<WidgetInstance>(DesktopFences.FreeIcons(source), ReferenceEqualityComparer.Instance);
        var freeAt = Enumerable.Range(0, placed.Count).Where(i => free.Contains(source.Widgets[i])).ToList();
        var others = cards.Select(i => FenceCells.Standing(placed[i].Rect, placed[i].Config, screen)).ToList();
        var moved = DesktopGrid.Rescale([.. freeAt.Select(i => source.Widgets[i].Rect)], others, DesktopGrid.IconSize(iconCell, LayoutScreens.Own(source)), box, screen);
        for (var k = 0; k < freeAt.Count; k++)
        {
            placed[freeAt[k]].Rect = moved[k];
        }

        for (var i = 0; i < placed.Count; i++)
        {
            if (source.Widgets[i].Config is IDesktopItemConfig && !free.Contains(source.Widgets[i]))
            {
                placed[i].Rect = LayoutGrids.OnLines(new FracRect(source.Widgets[i].Rect.X, source.Widgets[i].Rect.Y, box.W, box.H), target.Grid);
            }
        }

        DesktopFences.Lay(target, screen);
    }

    /// <summary>
    /// [S-19613] Bind <paramref name="design"/> (a design, its view's only layout) to the grid of <paramref name="screen"/>, the
    /// display that first shows it on settled metrics: its boxes the fit's (<see cref="Derive"/>; a design of that grid keeps
    /// them as they are), the layout of that grid from now on. Its placements stay the same objects.
    /// </summary>
    public static void Bind(ViewLayout design, ScreenMetrics screen, double scale, SizeDip iconCell)
    {
        ArgumentNullException.ThrowIfNull(design);
        if (design.Bound)
        {
            throw new InvalidOperationException("only a design is bound to a screen's grid");
        }

        var grid = GridGeometry.GridDims(screen);
        if (!LayoutGrids.IsSane(grid))
        {
            throw new ArgumentOutOfRangeException(nameof(screen), grid, "a screen of no or of an absurd grid");
        }

        var scratch = new ViewLayout(design.View);
        scratch.KeyFrom(grid, bound: true);
        Derive(design, scratch, screen, scale, iconCell);
        var boxes = new Dictionary<ViewWidget, FracRect>(ReferenceEqualityComparer.Instance);
        foreach (var w in scratch.Widgets)
        {
            boxes[w.Widget] = w.Rect;
        }

        foreach (var placed in design.Widgets)
        {
            placed.Rect = boxes[placed.Widget];
        }

        design.KeyFrom(grid, bound: true);
    }

    /// <summary>
    /// [S-19603] The cards' rects on <paramref name="screen"/>'s grid: each block of touching cards laid by
    /// <see cref="GridFit.Layout"/> at its relative place, then kept on the screen (<see cref="Keep"/>); two blocks that
    /// would come to overlap where their cards did not are one block, laid again, until none does (the block's fit keeps
    /// the order of every edge, so it opens no overlap). A fence is laid at whole icon boxes of its own ([S-19950],
    /// <see cref="FenceCells.Box"/>, <see cref="FenceCells.Pitches"/>) inside its block's fit, so the box the edges are settled and the
    /// overlaps judged with is the box it ends with (before 2026-12-16 it was put on whole boxes after the fit, which grew or
    /// shrank it over a neighbour). <paramref name="from"/> is the source's grid: its whole screen is the area a block stood on.
    /// </summary>
    internal static FracRect[] Lay(IReadOnlyList<WidgetInstance> cards, GridSpace from, ScreenMetrics screen, double scale)
    {
        var rects = cards.Select(w => w.Rect).ToList();
        var limits = cards.Select(w => SizeFit.Limits(w, screen, WidgetScale.For(w, scale))).ToList();
        var pitches = cards.Select(w =>
        {
            if (w.Config is not IHoldsDesktopItems fence)
            {
                return default((AxisPitch?, AxisPitch?));
            }

            var (across, down) = FenceCells.Pitches(screen, FenceCells.Box(fence, screen), FenceCells.Gap(fence, screen, FenceCells.GroundOf(w)));
            return (across, down);
        }).ToList();
        var blocks = Lattice.Touching(rects);
        var laid = rects.ToArray();
        while (true)
        {
            foreach (var block in blocks)
            {
                var boxes = GridFit.Layout([.. block.Select(i => rects[i])], [.. block.Select(i => limits[i])], screen, pitches: [.. block.Select(i => pitches[i])]);
                var delta = Keep(boxes, Hung([.. block.Select(i => rects[i])], from), screen);
                for (var k = 0; k < block.Count; k++)
                {
                    laid[block[k]] = BlockGeometry.Apply(boxes[k], delta, screen);
                }
            }

            if (NewOverlap(blocks, rects, laid) is not { } pair)
            {
                return laid;
            }

            blocks[pair.A].AddRange(blocks[pair.B]);
            blocks[pair.A].Sort();
            blocks.RemoveAt(pair.B);
        }
    }

    /// <summary>
    /// [S-19603] How many whole cells a block hung over each edge of its source's screen (<paramref name="from"/>'s grid,
    /// the whole screen: 0 where it stood inside).
    /// </summary>
    private static (int Left, int Top, int Right, int Bottom) Hung(IReadOnlyList<FracRect> source, GridSpace from)
    {
        var box = BlockGeometry.Bounds(source);
        int Over(double frac, int lines) => Math.Max(0, (int)Math.Round(frac * lines));
        return (Over(-box.X, from.Cols), Over(-box.Y, from.Rows), Over(box.Right - 1, from.Cols), Over(box.Bottom - 1, from.Rows));
    }

    /// <summary>
    /// [S-19603] Where a laid block goes on <paramref name="screen"/>: a side it did not hang over in the source holds it
    /// wholly inside the area on the grid (<see cref="BlockGeometry.Keep"/>: back by whole cells, the shortest way; larger
    /// than the area, at its left or top); a side it hung over it hangs over by the same cells, never more.
    /// </summary>
    private static BlockGeometry.Delta Keep(IReadOnlyList<FracRect> boxes, (int Left, int Top, int Right, int Bottom) hung, ScreenMetrics screen)
    {
        var held = new EdgeHolds(hung.Left == 0 && hung.Right == 0, hung.Top == 0 && hung.Bottom == 0, hung.Left == 0 && hung.Right == 0, hung.Top == 0 && hung.Bottom == 0);
        var delta = BlockGeometry.Keep(boxes, held, screen);
        var box = BlockGeometry.Bounds(boxes);
        var area = screen.GridArea;
        var (cols, rows) = GridGeometry.GridDims(screen);
        var dx = hung.Left > 0 ? area.X - (hung.Left / (double)cols) - box.X
            : hung.Right > 0 ? area.Right + (hung.Right / (double)cols) - box.Right
            : delta.Dx;
        var dy = hung.Top > 0 ? area.Y - (hung.Top / (double)rows) - box.Y
            : hung.Bottom > 0 ? area.Bottom + (hung.Bottom / (double)rows) - box.Bottom
            : delta.Dy;
        return new BlockGeometry.Delta(dx, dy);
    }

    /// <summary>Two blocks (their indexes, the first lower) whose laid cards overlap where they did not before; null for none.</summary>
    private static (int A, int B)? NewOverlap(List<List<int>> blocks, IReadOnlyList<FracRect> before, IReadOnlyList<FracRect> after)
    {
        for (var a = 0; a < blocks.Count; a++)
        {
            for (var b = a + 1; b < blocks.Count; b++)
            {
                if (blocks[a].Exists(i => blocks[b].Exists(j => Lattice.Overlaps(after[i], after[j]) && !Lattice.Overlaps(before[i], before[j]))))
                {
                    return (a, b);
                }
            }
        }

        return null;
    }
}
