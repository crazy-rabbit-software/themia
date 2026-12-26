using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>[S-24394] The display a new view is made on: its grid with the visible part, its widget scale, what is on the desktop, and how the desktop icons of the view the user is on are drawn, which the new one takes ([S-24430]).</summary>
public sealed record NewViewDesk(ScaleScreen On, double Scale, IReadOnlyList<DesktopItem> Items, DesktopLook Look)
{
    /// <summary>What the view is called when no template names it.</summary>
    public string Name { get; init; } = string.Empty;
}

/// <summary>
/// [S-24394]..[S-24397] A new view, whole: a prefilled one's widgets (<see cref="ViewTemplates"/>) or none, and every item of the
/// desktop folder on it (owner, 2026-12-26: "the icons / desktop folder contents should also always be placed on the previews /
/// final added view as well, all of them."). Add-view mode shows the view made here and Add stores that very one, so what was
/// previewed is what is there. Pure.
/// </summary>
public static class NewViews
{
    private const string Scope = "new-view";

    /// <summary>[S-24396] How much smaller the widgets may be made for the icons to find room, tried in turn. No widget goes below its own least size.</summary>
    private static readonly double[] Compacts = [1, 0.85, 0.7, 0.6];

    /// <summary>[S-24397] The cells between the fence that takes the icons and the widgets or the desktop's edge.</summary>
    private const int FenceMargin = 2;

    /// <summary>The view of <paramref name="template"/> (null: an empty one) for <paramref name="desk"/>, every id new.</summary>
    public static ViewState Make(ViewTemplate? template, NewViewDesk desk)
    {
        ArgumentNullException.ThrowIfNull(desk);
        var tried = Tries(template, desk).ToList();
        var items = DesktopItemOrder.Sort(desk.Items);
        foreach (var view in tried)
        {
            if (PlaceFree(view, items, desk))
            {
                return view;
            }
        }

        return PlaceInFence(tried, items, desk);
    }

    /// <summary>The widgets alone, as large as the display wants them, then ever smaller while they stand clear and none is under its least size.</summary>
    private static IEnumerable<ViewState> Tries(ViewTemplate? template, NewViewDesk desk)
    {
        if (template is null)
        {
            var empty = ViewState.Create(desk.Name, desk.On.Grid, desk.On.Area);
            empty.IconLook = desk.Look;
            yield return empty;
            yield break;
        }

        var size = ViewTemplates.Size(template, desk.On, desk.Scale);
        foreach (var compact in Compacts)
        {
            var view = ViewTemplates.View(template, desk.On, size * compact);
            view.IconLook = desk.Look;
            if (compact < 1 && !Stands(view, desk))
            {
                yield break;
            }

            yield return view;
        }
    }

    /// <summary>Whether every widget is drawn in the box it was given (none under its least size) and no two share a cell.</summary>
    private static bool Stands(ViewState view, NewViewDesk desk)
    {
        var widgets = view.Arrangement.Widgets;
        var boxes = widgets.Select(w => Painted(w, desk)).ToList();
        return widgets.Zip(boxes).All(p => p.Second == GridBoxes.Cells(p.First.Rect, desk.On.Grid).Box)
            && !boxes.Where((box, i) => boxes.Skip(i + 1).Any(box.Overlaps)).Any();
    }

    /// <summary>The cells a widget is drawn on: its box fitted to its sizing, as its card is.</summary>
    private static CellBox Painted(WidgetInstance widget, NewViewDesk desk)
    {
        var screen = desk.On.Metrics;
        var scale = WidgetScale.For(widget, desk.Scale);
        var rect = FenceCells.Painted(widget.Rect, SizeFit.Limits(widget, screen, scale), widget.Config, screen, scale);
        var (x, y) = (GridSpace.Down(rect.X * desk.On.Grid.Cols), GridSpace.Down(rect.Y * desk.On.Grid.Rows));
        return new CellBox(x, y, GridSpace.Up(rect.Right * desk.On.Grid.Cols) - x, GridSpace.Up(rect.Bottom * desk.On.Grid.Rows) - y);
    }

    /// <summary>
    /// [S-24395] Every item on the free desktop round <paramref name="view"/>'s widgets, but those a fence of its own takes by its
    /// rules; false, and nothing placed, where they do not all find room.
    /// </summary>
    private static bool PlaceFree(ViewState view, IReadOnlyList<DesktopItem> items, NewViewDesk desk)
    {
        var routed = items.Select(item => (Item: item, Fence: DesktopFences.Route(view, item))).ToList();
        var size = IconBox(desk);
        var room = Taken(view, desk, 0);
        if (Spots(room, size, routed.Count(r => r.Fence is null)) is not { } spots)
        {
            return false;
        }

        var next = 0;
        foreach (var (item, fence) in routed)
        {
            if (fence is not null && view.Arrangement.Find(fence) is { Config: IHoldsDesktopItems held } widget)
            {
                held.Items.Add(item.Key);
                AddIcon(view, item, widget.Rect);
            }
            else
            {
                AddIcon(view, item, desk.On.Grid.Frac(spots[next++]));
            }
        }

        LayFences(view, desk);
        return true;
    }

    /// <summary>
    /// [S-24397] More items than the free desktop holds: all of them in one fence, which scrolls, drawn as the desktop's icons are;
    /// beside the widgets as large as they can be with room for a dozen of them, else in the largest room there is.
    /// </summary>
    private static ViewState PlaceInFence(List<ViewState> tried, IReadOnlyList<DesktopItem> items, NewViewDesk desk)
    {
        if (ModuleCatalog.Widgets.FirstOrDefault(d => typeof(IHoldsDesktopItems).IsAssignableFrom(d.ConfigType)) is not { } kind)
        {
            Log.Warn(Scope, $"no fence in this build: {items.Count} desktop item(s) found no room on the new view");
            return tried[0];
        }

        var fence = WidgetInstance.Create(kind.Id, new FracRect(0, 0, 1, 1));
        var held = (IHoldsDesktopItems)fence.Config;
        (held.Name, held.IconSize, held.IconLayout) = (Str.Shell_View_DefaultName.Text(), desk.Look.Size, desk.Look.Layout);

        var screen = desk.On.Metrics;
        var grid = desk.On.Grid;
        var (boxW, boxH) = FenceCells.Box(held, screen);
        var gap = FenceCells.Gap(held, screen, FenceCells.GroundOf(fence));
        var cell = (W: GridSpace.Nearest(boxW * grid.Cols), H: GridSpace.Nearest(boxH * grid.Rows));
        var apart = (W: GridSpace.Nearest(gap.W * grid.Cols), H: GridSpace.Nearest(gap.H * grid.Rows));
        var title = GridSpace.Nearest(FenceCells.TitleHeight(held, screen) * grid.Rows);

        var best = (View: tried[0], Box: new CellBox(0, 0, 0, 0), Shown: 0);
        foreach (var view in tried)
        {
            var (box, shown) = LargestFence(Taken(view, desk, FenceMargin), cell, apart, title, items.Count);
            if (shown > best.Shown)
            {
                best = (view, box, shown);
            }

            if (best.Shown >= Math.Min(12, items.Count))
            {
                break;
            }
        }

        if (best.Shown == 0)
        {
            // A desktop too small for a fence beside anything: over all of it.
            best.Box = new CellBox(0, 0, desk.On.Area.Cols, desk.On.Area.Rows);
        }

        fence.Rect = grid.Frac(best.Box);
        best.View.Add(fence);
        foreach (var item in items)
        {
            held.Items.Add(item.Key);
            AddIcon(best.View, item, fence.Rect);
        }

        LayFences(best.View, desk);
        return best.View;
    }

    /// <summary>Every icon a fence of <paramref name="view"/> holds in the fence's own look ([S-19951]) and on its cell there.</summary>
    private static void LayFences(ViewState view, NewViewDesk desk)
    {
        // ignore: whether either changed anything; the view is new.
        _ = DesktopFences.Dress(view);
        _ = DesktopFences.Lay(view.Arrangement, desk.On.Metrics);
    }

    private static void AddIcon(ViewState view, DesktopItem item, FracRect rect)
    {
        if (ModuleCatalog.Widgets.FirstOrDefault(d => typeof(IDesktopItemConfig).IsAssignableFrom(d.ConfigType)) is not { } kind)
        {
            Log.Warn(Scope, "no desktop icons in this build: a new view has none");
            return;
        }

        var icon = WidgetInstance.Create(kind.Id, rect);
        ((IDesktopItemConfig)icon.Config).Item = item.Key;
        view.Add(icon);
    }

    /// <summary>A free icon's box in whole cells ([S-11875]).</summary>
    private static (int W, int H) IconBox(NewViewDesk desk)
    {
        var (w, h) = DesktopGrid.IconSize(desk.Look.Cell, desk.On.Metrics);
        return (Math.Max(1, GridSpace.Nearest(w * desk.On.Grid.Cols)), Math.Max(1, GridSpace.Nearest(h * desk.On.Grid.Rows)));
    }

    /// <summary>The visible desktop's cells a widget of <paramref name="view"/> is drawn on, <paramref name="margin"/> cells round each and along the edges with them.</summary>
    private static bool[,] Taken(ViewState view, NewViewDesk desk, int margin)
    {
        var area = desk.On.Area;
        var taken = new bool[area.Cols, area.Rows];
        void Take(CellBox box)
        {
            for (var x = Math.Max(0, box.X); x < Math.Min(area.Cols, box.Right); x++)
            {
                for (var y = Math.Max(0, box.Y); y < Math.Min(area.Rows, box.Bottom); y++)
                {
                    taken[x, y] = true;
                }
            }
        }

        // [S-11888] A rule's placement keeps clear of the desktop's edge.
        var edge = Math.Max(DesktopGrid.EdgeInset, margin);
        Take(new CellBox(0, 0, area.Cols, edge));
        Take(new CellBox(0, area.Rows - edge, area.Cols, edge));
        Take(new CellBox(0, 0, edge, area.Rows));
        Take(new CellBox(area.Cols - edge, 0, edge, area.Rows));
        foreach (var widget in view.Arrangement.Widgets)
        {
            var box = Painted(widget, desk);
            Take(new CellBox(box.X - margin, box.Y - margin, box.W + (2 * margin), box.H + (2 * margin)));
        }

        return taken;
    }

    /// <summary>
    /// [S-24395] <paramref name="count"/> free places for a box of <paramref name="size"/>, as Windows fills a desktop: down the first
    /// column, then the next. All in line with each other, a place a widget reaches left out; where those are too few, each at
    /// the first cells it fits. Null when the desktop does not hold them all.
    /// </summary>
    private static List<CellBox>? Spots(bool[,] taken, (int W, int H) size, int count)
    {
        var edge = DesktopGrid.EdgeInset;
        return Fill(size.W, size.H) ?? Fill(1, 1);

        List<CellBox>? Fill(int stepX, int stepY)
        {
            var room = (bool[,])taken.Clone();
            var spots = new List<CellBox>(count);
            for (var x = edge; x + size.W <= room.GetLength(0) && spots.Count < count; x += stepX)
            {
                for (var y = edge; y + size.H <= room.GetLength(1) && spots.Count < count; y += stepY)
                {
                    var box = new CellBox(x, y, size.W, size.H);
                    if (Take(room, box))
                    {
                        spots.Add(box);
                    }
                }
            }

            return spots.Count == count ? spots : null;
        }
    }

    /// <summary>Take <paramref name="box"/>'s cells where all of them are free; whether they were.</summary>
    private static bool Take(bool[,] room, CellBox box)
    {
        for (var x = box.X; x < box.Right; x++)
        {
            for (var y = box.Y; y < box.Bottom; y++)
            {
                if (room[x, y])
                {
                    return false;
                }
            }
        }

        for (var x = box.X; x < box.Right; x++)
        {
            for (var y = box.Y; y < box.Bottom; y++)
            {
                room[x, y] = true;
            }
        }

        return true;
    }

    /// <summary>[S-24397] The free box whose whole icon boxes under a title show the most of <paramref name="count"/> items, the first of equals, cut to those boxes; none shown: no room.</summary>
    private static (CellBox Box, int Shown) LargestFence(bool[,] taken, (int W, int H) cell, (int W, int H) apart, int title, int count)
    {
        var (cols, rows) = (taken.GetLength(0), taken.GetLength(1));
        var best = (Box: new CellBox(0, 0, 0, 0), Shown: 0);

        // Every free box by its foot: how far up each column is free, the least of a run its height.
        var up = new int[cols];
        for (var y = 0; y < rows; y++)
        {
            for (var x = 0; x < cols; x++)
            {
                up[x] = taken[x, y] ? 0 : up[x] + 1;
            }

            for (var left = 0; left < cols; left++)
            {
                var height = int.MaxValue;
                for (var right = left; right < cols && up[right] > 0; right++)
                {
                    height = Math.Min(height, up[right]);
                    var across = Fits(right - left + 1, cell.W, apart.W);
                    var down = Fits(height - title, cell.H, apart.H);
                    if (Math.Min(count, across * down) > best.Shown)
                    {
                        // No taller than the items need.
                        down = Math.Min(down, ((count - 1) / across) + 1);
                        best = (new CellBox(left, y + 1 - height, (across * (cell.W + apart.W)) - apart.W, title + (down * (cell.H + apart.H)) - apart.H), Math.Min(count, across * down));
                    }
                }
            }
        }

        return best;
    }

    private static int Fits(int room, int box, int apart) => room < box ? 0 : (room + apart) / (box + apart);
}
