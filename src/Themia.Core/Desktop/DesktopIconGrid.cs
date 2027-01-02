using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-25104] Where a view's icons stood before a change of their size or spacing, by widget id, and where that put them: an icon that stands
/// there still goes back to where it was when the size does, however few cells there were in between.
/// </summary>
internal sealed record IconsBefore(IconLaw Law, GridSpace Grid, GridSpace Area, IReadOnlyDictionary<string, CellBox> Was, IReadOnlyDictionary<string, CellBox> Now);

/// <summary>
/// [S-25100]..[S-25107] The icon grid of a view as rules over its arrangement (<see cref="IconCells"/>): its free icons in cells after
/// every change, and laid again when what makes the cells changes. A fence's icons are its own to lay ([S-25108]). Pure.
/// </summary>
public static class DesktopIconGrid
{
    /// <summary>[S-25100] The icon grid of <paramref name="view"/> on or off; [S-25102] switched on, its first column is where the language begins (<paramref name="rightToLeft"/>).</summary>
    public static void Switch(ViewState view, bool on, bool rightToLeft)
    {
        ArgumentNullException.ThrowIfNull(view);
        view.IconGrid = view.IconGrid with { On = on, FromRight = on ? rightToLeft : view.IconsFromRight };
    }

    /// <summary>
    /// [S-25103] Every free icon of <paramref name="layout"/> in a cell of its own on <paramref name="screen"/> (<see cref="IconCells.Keep"/>).
    /// <paramref name="moved"/>: the change under way put it where it is. Returns how many went elsewhere; 0 with the grid off.
    /// </summary>
    public static int Keep(Arrangement layout, ScreenMetrics screen, Func<WidgetInstance, bool> moved)
    {
        var moves = Places(layout, screen, null, moved);
        foreach (var (icon, rect) in moves)
        {
            icon.Rect = rect;
        }

        return moves.Count;
    }

    /// <summary>The icons <see cref="Keep"/> would put elsewhere, and where; nothing is written.</summary>
    public static IReadOnlyList<(WidgetInstance Icon, FracRect Rect)> Strays(Arrangement layout, ScreenMetrics screen)
        => Places(layout, screen, null, static _ => false);

    /// <summary>
    /// [S-25109] The cells the icons among <paramref name="held"/> (widget id to the box a gesture has each in) would take, let go there now, by
    /// widget id: what the drop does. <paramref name="joining"/>: the icons among them that come from another view. Those in <paramref name="fenced"/> land in a fence and take none. Empty with the grid off.
    /// </summary>
    public static IReadOnlyDictionary<string, FracRect> Landing(Arrangement layout, ScreenMetrics screen, IReadOnlyDictionary<string, FracRect> held, IReadOnlySet<string>? fenced = null, IReadOnlyCollection<string>? joining = null)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(held);
        if (IconCells.Of(layout, screen) is not { } cells)
        {
            return new Dictionary<string, FracRect>();
        }

        // An icon that leaves a fence lands free: it is held, whatever fence has it now.
        var free = DesktopFences.FreeIcons(layout).Concat(layout.Widgets.Where(w => w.Config is IDesktopItemConfig && held.ContainsKey(w.Id))).Distinct()
            .Where(w => fenced?.Contains(w.Id) != true).ToList();
        var icons = free.Select(w => (w.Id, At: held.TryGetValue(w.Id, out var rect) ? rect : w.Rect))
            .Concat((joining ?? []).Where(id => held.ContainsKey(id) && layout.Find(id) is null).Select(id => (Id: id, At: held[id]))).ToList();
        var tiles = layout.Grid;
        var kept = cells.Keep(
            [.. icons.Select(w => GridBoxes.Cells(w.At, tiles).Box)],
            i => held.ContainsKey(icons[i].Id),
            cells.Touched(Widgets(layout, w => held.TryGetValue(w.Id, out var rect) ? FenceCells.Landed(w, rect) : null)));
        return Enumerable.Range(0, icons.Count).Where(i => held.ContainsKey(icons[i].Id)).ToDictionary(i => icons[i].Id, i => tiles.Frac(kept[i]), StringComparer.Ordinal);
    }

    /// <summary>[S-25109] The tiles one press of an arrow moves the widgets <paramref name="ids"/> by: a cell of the icon grid where a free icon is among them, else null, one tile.</summary>
    public static (int Across, int Down)? Press(Arrangement layout, ScreenMetrics screen, IReadOnlyCollection<string> ids)
        => IconCells.Of(layout, screen) is { } cells && DesktopFences.FreeIcons(layout).Exists(w => ids.Contains(w.Id)) ? (cells.StepX, cells.StepY) : null;

    private static IReadOnlyList<(WidgetInstance Icon, FracRect Rect)> Places(Arrangement layout, ScreenMetrics screen, IReadOnlyList<WidgetInstance>? icons, Func<WidgetInstance, bool> moved)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(moved);
        if (IconCells.Of(layout, screen) is not { } cells || (icons ?? DesktopFences.FreeIcons(layout)) is not { Count: > 0 } free)
        {
            return [];
        }

        var boxes = free.Select(w => GridBoxes.Cells(w.Rect, layout.Grid).Box).ToList();
        var kept = cells.Keep(boxes, i => moved(free[i]), cells.Touched(Widgets(layout)));
        return [.. Enumerable.Range(0, free.Count).Where(i => kept[i] != boxes[i] || !Lattice.Same(layout.Grid.Frac(kept[i]), free[i].Rect)).Select(i => (free[i], layout.Grid.Frac(kept[i])))];
    }

    /// <summary>What stands on the desktop besides its icons, in tiles: widgets and fences, a rolled-up one its title rows.</summary>
    private static IEnumerable<CellBox> Widgets(Arrangement layout, Func<WidgetInstance, FracRect?>? at = null)
        => layout.Widgets.Where(w => w.Config is not IDesktopItemConfig)
            .Select(w => GridBoxes.Cells(at?.Invoke(w) is { } rect ? FenceCells.Standing(rect, w.Config, layout.Grid) : FenceCells.Standing(w, layout.Grid), layout.Grid).Box);

    /// <summary>
    /// [S-25104] [S-25105] The view's law is another than its free icons were laid by, and one of the two has the grid on. Switched on: each to
    /// its nearest free cell. Another size, layout or spacing: the same order in the new cells (<see cref="IconCells.Flow"/>), and where it goes back,
    /// the same places. Switched off: nothing moves.
    /// </summary>
    internal static void Follow(Arrangement layout, IconLaw was, ScreenMetrics screen)
    {
        var view = layout.View;
        var now = view.IconLaw;
        if (!now.Grid.On || !was.Grid.On || IconCells.Of(was, screen) is not { } from || IconCells.Of(now, screen) is not { } to)
        {
            if (was.Look != now.Look)
            {
                _ = DesktopGrid.Rebox(layout, was.Look.Cell, now.Look.Cell, screen); // ignore: whether an icon moved
            }

            _ = Keep(layout, screen, static _ => false); // ignore: as above
            view.Laid();
            return;
        }

        var tiles = layout.Grid;
        var area = ScaleScreen.Of(screen).Area;
        var free = DesktopFences.FreeIcons(layout);
        var boxes = free.ToDictionary(w => w.Id, w => GridBoxes.Cells(w.Rect, tiles).Box, StringComparer.Ordinal);
        var before = view.Before is { } b && b.Grid == tiles && b.Area == area && IconCells.Of(b.Law, screen) is not null
            && free.Any(w => b.Now.TryGetValue(w.Id, out var put) && put == boxes[w.Id])
            ? b : new IconsBefore(was, tiles, area, boxes, boxes);

        // Those nothing moved since: laid from where they first stood. The rest keep the cell they were given meanwhile.
        var still = free.Where(w => before.Now.TryGetValue(w.Id, out var put) && put == boxes[w.Id]).ToList();
        var touched = to.Touched(Widgets(layout));
        var stood = still.ConvertAll(w => before.Was[w.Id]);
        var laid = before.Law == now ? [.. stood] : to.Flow(IconCells.Of(before.Law, screen)!.Value, stood, touched, (i, cell) => touched[cell] && Under(layout, boxes[still[i].Id]));
        for (var i = 0; i < still.Count; i++)
        {
            still[i].Rect = tiles.Frac(laid[i]);
        }

        var loose = new HashSet<string>(boxes.Keys.Except(still.Select(w => w.Id)), StringComparer.Ordinal);
        foreach (var icon in free.Where(w => loose.Contains(w.Id)))
        {
            var cell = from.Nearest(boxes[icon.Id]);
            icon.Rect = tiles.Frac(to.Box(to.Cell(cell / from.Rows, cell % from.Rows)));
        }

        _ = Keep(layout, screen, w => loose.Contains(w.Id)); // ignore: as above
        view.Laid(before with
        {
            Was = still.Select((w, i) => (w.Id, At: stood[i])).ToDictionary(p => p.Id, p => p.At, StringComparer.Ordinal),
            Now = still.ToDictionary(w => w.Id, w => GridBoxes.Cells(w.Rect, tiles).Box, StringComparer.Ordinal),
        });
    }

    private static bool Under(Arrangement layout, CellBox icon) => Widgets(layout).Any(icon.Overlaps);
}
