using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-13040]..[S-13044] A fence is a region of the desktop icon grid (the owner, 2026-11-19: "the fence should basically just
/// be a helper to align the icon on the underlying engine without this transition in between"): its cells are the grid's,
/// an icon crossing its edge keeps its cell, and the drop cell is one computation for the free desktop and a fence.
/// </summary>
public sealed class FenceGridTests
{
    private const string Desk = @"C:\Users\a\Desktop\";

    /// <summary>A screen whose grid cell is no whole DIP (9.97 × 10.05): what most displays are.</summary>
    private static readonly ScreenMetrics Screen = new(1536, 864);

    private static readonly GridSpace Grid = GridGeometry.GridDims(Screen);

    private static readonly (double W, double H) Box = DesktopGrid.IconSize(new SizeDip(76, 100), Screen);

    private static double Title => FenceCells.TitleHeight(Screen);

    private static WidgetInstance Icon(string name, FracRect rect) => new() { Id = "icon-" + name, Config = new DeskIconFake { Item = Desk + name }, Rect = rect };

    private static FracRect Nowhere => new(0, 0, 0, 0);

    private sealed class OtherConfig : WidgetConfig
    {
        public override WidgetConfig Clone() => new OtherConfig();
    }

    /// <summary>A fence <paramref name="columns"/> boxes wide and <paramref name="rows"/> high under its title bar, its corner on grid line (<paramref name="col"/>, <paramref name="row"/>), holding <paramref name="names"/> with their icons.</summary>
    private static (ViewState View, WidgetInstance Fence, FenceFake Config) Fenced(int col, int row, int columns, int rows, params string[] names)
    {
        var view = ViewState.Create("Home", Grid);
        var config = new FenceFake { Items = [.. names.Select(n => Desk + n)] };
        var fence = new WidgetInstance { Id = "fence", Config = config, Rect = new FracRect(col / (double)Grid.Cols, row / (double)Grid.Rows, columns * Box.W, Title + (rows * Box.H)) };
        view.Add(fence);
        view.AddRange(names.Select(n => Icon(n, Nowhere)));
        return (view, fence, config);
    }

    private static bool OnGrid(double fraction, int lines) => Math.Abs((fraction * lines) - Math.Round(fraction * lines)) < 1e-6;

    private static void AssertGridCell(FracRect rect)
    {
        Assert.True(OnGrid(rect.X, Grid.Cols) && OnGrid(rect.Y, Grid.Rows), $"{rect} is not on the grid's lines");
        Assert.Equal(Box.W, rect.W, 9);
        Assert.Equal(Box.H, rect.H, 9);
    }

    private static WidgetInstance IconOf(ViewState view, string name) => IconOn(view.OnlyLayout(), name);

    private static WidgetInstance IconOn(ViewLayout layout, string name) => layout.Widgets.Single(w => w.Config is IDesktopItemConfig c && c.Item == Desk + name);

    [Fact]
    public void S13040_a_fences_cells_are_desktop_grid_cells()
    {
        var (view, fence, config) = Fenced(30, 8, 3, 2, "a", "b", "c", "d", "e");

        // Off its lines and a box and a half wide: laid, it is whole grid rows and whole boxes.
        fence.Rect = new FracRect(fence.X + 0.0013, fence.Y + 0.0021, 3.4 * Box.W, Title + (1.6 * Box.H));
        Assert.True(DesktopFences.Lay(view.OnlyLayout(), Screen, Box));

        Assert.True(OnGrid(fence.X, Grid.Cols) && OnGrid(fence.Y, Grid.Rows));
        Assert.Equal(FenceGrid.TitleCells, Title * Grid.Rows, 9);
        Assert.Equal(3, fence.W / Box.W, 9);
        Assert.Equal(2, (fence.H - Title) / Box.H, 9);

        // Each icon on a cell of the grid, box against box under the title bar: the cell a free icon would have there.
        for (var i = 0; i < config.Items.Count; i++)
        {
            var rect = IconOf(view, "abcde"[i].ToString()).Rect;
            AssertGridCell(rect);
            Assert.Equal(fence.X + (i % 3 * Box.W), rect.X, 9);
            Assert.Equal(fence.Y + Title + (i / 3 * Box.H), rect.Y, 9);
            var still = BlockGeometry.Move([rect], 0, 0, Screen);
            Assert.Equal(0, still.Dx, 12);
            Assert.Equal(0, still.Dy, 12);
        }

        // Laid already: a second pass changes nothing.
        Assert.False(DesktopFences.Lay(view.OnlyLayout(), Screen, Box));
    }

    [Fact]
    public void S13041_an_icons_cell_is_the_same_before_and_after_crossing_the_fence_edge()
    {
        var (view, fence, config) = Fenced(40, 10, 3, 2);
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        var first = FenceCells.Cell(FenceCells.Of(fence.Rect, config, Screen, Box), 0);

        // A free icon one box left of the fence's first cell, on the same row of the grid.
        var outside = first with { X = first.X - Box.W };
        var icon = Icon("x", outside);
        view.Add(icon);
        var moving = new HashSet<string>([icon.Id], StringComparer.Ordinal);
        Assert.Equal(outside, DesktopFences.DropCell(view.OnlyLayout(), outside, Screen, Box, moving));

        // Moved one box right, the grid's move lands it on the fence's first cell, with the fence's helper or without.
        var plain = new BlockMove([outside], Screen);
        var helped = new BlockMove([outside], Screen, 0, landing => DesktopFences.DropCell(view.OnlyLayout(), landing, Screen, Box, moving));
        plain.Step(Box.W, 0);
        helped.Step(Box.W, 0);
        Assert.Equal(plain.At(outside, plain.Landing).X, helped.At(outside, helped.Landing).X, 1.0 / Screen.Width);
        Assert.Equal(plain.At(outside, plain.Landing).Y, helped.At(outside, helped.Landing).Y, 1.0 / Screen.Height);
        Assert.Equal(first.X, helped.At(outside, helped.Landing).X, 9);
        Assert.Equal(first.Y, helped.At(outside, helped.Landing).Y, 9);

        // Let go: it is the fence's, and laid it stands exactly where it was dropped. No jump.
        icon.Rect = helped.At(outside, helped.Landing);
        var dropped = icon.Rect;
        Assert.Equal(1, DesktopFences.Land(view.OnlyLayout(), [icon.Id], icon.Id, Screen, Box));
        Assert.Equal([Desk + "x"], config.Items);
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        Assert.Equal(dropped.X, icon.Rect.X, 9);
        Assert.Equal(dropped.Y, icon.Rect.Y, 9);

        // Back out over the edge: a free icon again, on the cell it left, still there after the fences are laid.
        icon.Rect = outside;
        Assert.Equal(1, DesktopFences.Land(view.OnlyLayout(), [icon.Id], icon.Id, Screen, Box));
        Assert.Empty(config.Items);
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        Assert.Equal(outside, icon.Rect);
        Assert.Contains(Desk + "x", DesktopViews.Free(view));
    }

    [Fact]
    public void S13041_the_drop_cell_is_one_function_for_the_desktop_and_a_fence()
    {
        var (view, fence, config) = Fenced(40, 10, 3, 2, "a", "b");
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        var layout = FenceCells.Of(fence.Rect, config, Screen, Box);
        var x = Icon("x", Nowhere);
        view.Add(x);
        var moving = new HashSet<string>([x.Id], StringComparer.Ordinal);

        // Away from every fence: the grid's own landing, untouched.
        var away = new FracRect(5 / (double)Grid.Cols, 60 / (double)Grid.Rows, Box.W, Box.H);
        Assert.Equal(away, DesktopFences.DropCell(view.OnlyLayout(), away, Screen, Box, moving));

        // On an item's cell: that cell (the item steps on); past the last item: the next cell it fills, never a gap.
        Assert.Equal(FenceCells.Cell(layout, 1), DesktopFences.DropCell(view.OnlyLayout(), FenceCells.Cell(layout, 1), Screen, Box, moving));
        Assert.Equal(FenceCells.Cell(layout, 2), DesktopFences.DropCell(view.OnlyLayout(), FenceCells.Cell(layout, 4), Screen, Box, moving));

        // Dropped on b's cell it takes b's place; laid, b stands on the next cell.
        x.Rect = DesktopFences.DropCell(view.OnlyLayout(), FenceCells.Cell(layout, 1), Screen, Box, moving);
        DesktopFences.Land(view.OnlyLayout(), [x.Id], x.Id, Screen, Box);
        Assert.Equal([Desk + "a", Desk + "x", Desk + "b"], config.Items);
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        Assert.Equal(FenceCells.Cell(layout, 1), x.Rect);
        Assert.Equal(FenceCells.Cell(layout, 2), IconOf(view, "b").Rect);

        // One of the fence's own moved inside it: counted among the items that stay.
        var a = IconOf(view, "a");
        var own = new HashSet<string>([a.Id], StringComparer.Ordinal);
        a.Rect = DesktopFences.DropCell(view.OnlyLayout(), FenceCells.Cell(layout, 5), Screen, Box, own);
        Assert.Equal(FenceCells.Cell(layout, 2), a.Rect);
        DesktopFences.Land(view.OnlyLayout(), [a.Id], a.Id, Screen, Box);
        Assert.Equal([Desk + "x", Desk + "b", Desk + "a"], config.Items);

        // A fence that moves carries its icons: none of them lands anywhere else.
        Assert.Equal(0, DesktopFences.Land(view.OnlyLayout(), [fence.Id, a.Id, x.Id], fence.Id, Screen, Box));
    }

    /// <summary>A free icon <paramref name="name"/> added to <paramref name="view"/> at <paramref name="rect"/>.</summary>
    private static WidgetInstance Free(ViewState view, string name, FracRect rect)
    {
        var icon = Icon(name, rect);
        view.Add(icon);
        return icon;
    }

    private static FracRect Beside(FracRect cell, int across, int down) => cell with { X = cell.X + (across * Box.W), Y = cell.Y + (down * Box.H) };

    [Fact]
    public void S16461_several_icons_land_in_the_fence_the_pointer_drops_on_even_one_whose_box_is_outside()
    {
        // Owner, 2026-11-23: "when moving multiple desktop icons into a fence it does not always work". The held icon x on the
        // fence's first cell, y one box left of it (the block's shape): y's box is outside the fence, the pointer inside.
        var (view, fence, config) = Fenced(40, 10, 3, 2, "a");
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        var layout = FenceCells.Of(fence.Rect, config, Screen, Box);
        var moving = new HashSet<string>(["icon-x", "icon-y"], StringComparer.Ordinal);
        var x = Free(view, "x", DesktopFences.DropCell(view.OnlyLayout(), FenceCells.Cell(layout, 0), Screen, Box, moving));
        var y = Free(view, "y", Beside(x.Rect, -1, 0));
        Assert.True(DesktopGrid.Free(y.Rect, [fence.Rect]));

        Assert.Equal(2, DesktopFences.Land(view.OnlyLayout(), [x.Id, y.Id], x.Id, Screen, Box));

        // Both are the fence's, the block in reading order from where it was dropped; laid, each on a cell of its own.
        Assert.Equal([Desk + "y", Desk + "x", Desk + "a"], config.Items);
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        Assert.Equal(FenceCells.Cell(layout, 0), y.Rect);
        Assert.Equal(FenceCells.Cell(layout, 1), x.Rect);
        Assert.Equal(FenceCells.Cell(layout, 2), IconOf(view, "a").Rect);
    }

    [Fact]
    public void S16461_an_icon_whose_box_entered_the_fence_first_lands_with_the_pointer_after_it()
    {
        // The case the owner described: y (right of the held x) entered the fence's body before the pointer did; then the
        // pointer came in and x stands on the fence's last column, y past its right edge. Both land in the fence.
        var (view, fence, config) = Fenced(40, 10, 3, 2, "a", "b");
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        var layout = FenceCells.Of(fence.Rect, config, Screen, Box);
        var moving = new HashSet<string>(["icon-x", "icon-y"], StringComparer.Ordinal);
        var x = Free(view, "x", DesktopFences.DropCell(view.OnlyLayout(), FenceCells.Cell(layout, 2), Screen, Box, moving));
        var y = Free(view, "y", Beside(x.Rect, 1, 0));
        Assert.True(DesktopGrid.Free(y.Rect, [fence.Rect]));

        DesktopFences.Land(view.OnlyLayout(), [y.Id, x.Id], x.Id, Screen, Box);

        Assert.Equal([Desk + "a", Desk + "b", Desk + "x", Desk + "y"], config.Items);
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        Assert.Equal(FenceCells.Cell(layout, 2), x.Rect);
        Assert.Equal(FenceCells.Cell(layout, 3), y.Rect);
    }

    [Fact]
    public void S16463_the_pointer_outside_no_icon_lands_in_the_fence_and_none_is_left_under_it()
    {
        // The other way round: the pointer (the held x) below the fence's body, y's box still inside it. None is the fence's;
        // y does not stay hidden under the fence's body either: it steps to the nearest free cell of the free desktop.
        var (view, fence, config) = Fenced(40, 10, 3, 2, "a");
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        var layout = FenceCells.Of(fence.Rect, config, Screen, Box);
        var x = Free(view, "x", Beside(FenceCells.Cell(layout, 3), 0, 1));
        var y = Free(view, "y", FenceCells.Cell(layout, 3));
        var dropped = x.Rect;

        DesktopFences.Land(view.OnlyLayout(), [x.Id, y.Id], x.Id, Screen, Box);

        Assert.Equal([Desk + "a"], config.Items);
        Assert.Equal(dropped, x.Rect);
        Assert.True(DesktopGrid.Free(y.Rect, [fence.Rect]), $"{y.Rect} still on the fence {fence.Rect}");
        Assert.True(DesktopGrid.Free(y.Rect, [x.Rect]), $"{y.Rect} on x {x.Rect}");
        AssertGridCell(y.Rect);
        Assert.Contains(Desk + "y", DesktopViews.Free(view));
    }

    [Fact]
    public void S16462_a_fence_too_small_for_all_takes_them_all_and_scrolls_to_the_rest()
    {
        // A fence of two cells holding one item; three icons moved in by the pointer on its second cell: all three are the
        // fence's (it scrolls by rows to the ones its body does not show), none lost, none left outside.
        var (view, fence, config) = Fenced(40, 10, 2, 1, "a");
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        var layout = FenceCells.Of(fence.Rect, config, Screen, Box);
        var moving = new HashSet<string>(["icon-x", "icon-y", "icon-z"], StringComparer.Ordinal);
        var x = Free(view, "x", DesktopFences.DropCell(view.OnlyLayout(), FenceCells.Cell(layout, 1), Screen, Box, moving));
        var y = Free(view, "y", Beside(x.Rect, 1, 0));
        var z = Free(view, "z", Beside(x.Rect, 2, 0));

        DesktopFences.Land(view.OnlyLayout(), [x.Id, y.Id, z.Id], x.Id, Screen, Box);
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);

        Assert.Equal([Desk + "a", Desk + "x", Desk + "y", Desk + "z"], config.Items);
        Assert.Equal(FenceCells.Cell(layout, 1), x.Rect);
        Assert.Equal(["icon-y", "icon-z"], DesktopFences.Hidden(view.OnlyLayout(), Screen, Box).Order());
        Assert.All(new[] { x, y, z }, icon => Assert.Same(icon, view.OnlyLayout().Find(icon.Id)));
        config.Scroll = 1;
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        Assert.Equal(FenceCells.Cell(layout, 0), y.Rect);
        Assert.Equal(FenceCells.Cell(layout, 1), z.Rect);
    }

    [Fact]
    public void S16461_without_a_held_icon_the_first_in_reading_order_decides()
    {
        // Icons nudged with the keys have no pointer: the block's first icon in reading order says where it lands.
        var (view, fence, config) = Fenced(40, 10, 3, 2);
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        var layout = FenceCells.Of(fence.Rect, config, Screen, Box);
        var x = Free(view, "x", FenceCells.Cell(layout, 2));
        var y = Free(view, "y", Beside(x.Rect, 1, 0));

        DesktopFences.Land(view.OnlyLayout(), [y.Id, x.Id], null, Screen, Box);

        Assert.Equal([Desk + "x", Desk + "y"], config.Items);
    }

    [Fact]
    public void S13043_scroll_and_roll_up_keep_cells_on_the_grid()
    {
        string[] names = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9"];
        var (view, fence, config) = Fenced(40, 10, 3, 2, names);
        config.Scroll = 1;
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        var top = FenceCells.Cell(FenceCells.Of(fence.Rect, config, Screen, Box) with { Scroll = 0 }, 0);

        // Scrolled a row: the first row it shows stands at the body's top; every icon it shows on a grid cell.
        Assert.Equal(top, IconOf(view, "3").Rect);
        foreach (var name in names[3..9])
        {
            AssertGridCell(IconOf(view, name).Rect);
        }

        var hidden = DesktopFences.Hidden(view.OnlyLayout(), Screen, Box);
        Assert.Equal(["icon-0", "icon-1", "icon-2", "icon-9"], hidden.Order());

        // The icons it does not show wait inside it, taking no room of the free desktop.
        Assert.All(hidden, id => Assert.True(view.OnlyLayout().Find(id)!.Rect.X >= fence.X - 1e-9 && view.OnlyLayout().Find(id)!.Rect.Bottom <= fence.Rect.Bottom + 1e-9));

        // Past its last row: shown at the last ([S-19610]: the scroll is the view's, each layout shows it clamped to its own
        // box and no lay writes it).
        config.Scroll = 99;
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        Assert.Equal(99, config.Scroll);
        Assert.Equal(top, IconOf(view, "6").Rect);

        // Rolled up: it stands in its title bar's grid rows alone ([S-13012]: its box stays the open one), no icon shown.
        var open = fence.Rect;
        config.RolledUp = true;
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        Assert.Equal(open, fence.Rect);
        Assert.Equal(FenceGrid.TitleCells, FenceCells.Standing(fence, Grid).H * Grid.Rows, 9);
        Assert.Equal(names.Length, DesktopFences.Hidden(view.OnlyLayout(), Screen, Box).Count);
    }

    [Fact]
    public void S13042_an_item_whose_icon_left_the_view_leaves_its_fence()
    {
        var (view, _, config) = Fenced(40, 10, 3, 2, "a", "b");
        view.Remove(IconOf(view, "a").Id);

        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);

        Assert.Equal([Desk + "b"], config.Items);
    }

    [Fact]
    public void S13042_a_fences_icons_are_painted_right_over_it_in_its_order()
    {
        var (view, fence, _) = Fenced(40, 10, 3, 2, "b", "a");
        var free = Icon("free", Nowhere);
        var clock = new WidgetInstance { Id = "clock", Config = new OtherConfig(), Rect = Nowhere };
        view.Add(free);
        view.OnlyLayout().SendToBack(free.Id);
        view.Add(clock);

        Assert.Equal(["icon-free", "fence", "icon-b", "icon-a", "clock"], DesktopFences.PaintOrder(view.OnlyLayout()).Select(w => w.Id));
    }

    [Fact]
    public void S13009_a_removed_fence_leaves_the_icons_it_showed_where_they_stand()
    {
        var (view, fence, _) = Fenced(40, 10, 3, 1, "a", "b", "c", "d", "e");
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        var shown = IconOf(view, "b").Rect;

        var left = DesktopFences.PutBack(view, fence.Id, _ => Screen, new SizeDip(76, 100));

        // The row it showed stays put, free now; the two it had scrolled away are laid at free spots, none on another.
        Assert.Null(view.Find(fence.Id));
        Assert.Equal(0, left);
        Assert.Equal(shown, IconOf(view, "b").Rect);
        var icons = view.OnlyLayout().Widgets.Where(w => w.Config is IDesktopItemConfig).ToList();
        Assert.Equal(5, icons.Count);
        for (var i = 0; i < icons.Count; i++)
        {
            for (var j = i + 1; j < icons.Count; j++)
            {
                Assert.True(DesktopGrid.Free(icons[i].Rect, [icons[j].Rect]), $"{icons[i].Id} on {icons[j].Id}");
            }
        }
    }

    [Fact]
    public void S19610_a_removed_fence_of_icons_partly_scrolled_away_leaves_each_on_a_free_whole_cell_on_every_layout()
    {
        // Five icons in a fence of 3 x 1 boxes on the first layout and of 2 x 1 on a second, scrolled a row: d and e shown on
        // the first, c and d on the second, the rest away.
        var (view, fence, config) = Fenced(40, 10, 3, 1, "a", "b", "c", "d", "e");
        var screen = new ScreenMetrics(1280, 720);
        var box = DesktopGrid.IconSize(new SizeDip(76, 100), screen);
        var second = new ViewLayout(view);
        second.Bind(GridGeometry.GridDims(screen));
        var narrow = new FracRect(0.3, 0.2, 2 * box.W, FenceCells.TitleHeight(screen) + box.H);
        foreach (var widget in view.Widgets)
        {
            second.Place(new WidgetInstance(widget) { Rect = ReferenceEquals(widget, fence.Widget) ? narrow : Nowhere });
        }

        view.AddLayout(second);
        Assert.Empty(view.CheckInvariants());
        config.Scroll = 1;
        DesktopFences.Lay(view.Layouts[0], Screen, Box);
        DesktopFences.Lay(second, screen, box);
        var (shownHere, shownThere) = (IconOn(view.Layouts[0], "d").Rect, second.Widgets.Single(w => w.Config is IDesktopItemConfig c && c.Item == Desk + "c").Rect);

        Assert.Equal(0, DesktopFences.PutBack(view, fence.Id, l => ReferenceEquals(l, second) ? screen : Screen, new SizeDip(76, 100)));

        Assert.Null(view.Find(fence.Id));
        Assert.Empty(view.CheckInvariants());
        Assert.Equal(shownHere, IconOn(view.Layouts[0], "d").Rect);
        Assert.Equal(shownThere, second.Widgets.Single(w => w.Config is IDesktopItemConfig c && c.Item == Desk + "c").Rect);
        foreach (var layout in view.Layouts)
        {
            var icons = layout.Widgets.Where(w => w.Config is IDesktopItemConfig).ToList();
            Assert.Equal(5, icons.Count);
            Assert.All(icons, icon => Assert.True(LayoutGrids.Cells(icon.Rect, layout.Grid).Whole, $"{icon.Id} is off {layout.Grid}'s cells"));
            for (var i = 0; i < icons.Count; i++)
            {
                for (var j = i + 1; j < icons.Count; j++)
                {
                    Assert.True(DesktopGrid.Free(icons[i].Rect, [icons[j].Rect]), $"{icons[i].Id} on {icons[j].Id} on {layout.Grid}");
                }
            }
        }
    }

    [Fact]
    public void S14501_a_fence_takes_every_cell_its_title_bar_rows_and_its_boxes_from_the_bodys_start()
    {
        // Owner, 2026-11-20: "lets not limit the user in the alignment". A fence of any whole cells: on a display whose cells
        // are no whole DIP (9.974 across, 10.047 down) a resize lands on every cell, its title bar still its three rows and
        // its icons whole boxes from the body's top-left, the sliver a box does not fill at its far edge and foot empty.
        var sizing = WidgetSizing.Range(new SizeDip(152, 128), new SizeDip(228, 228), new SizeDip(456, 456));
        var limits = SizeFit.Limits(sizing, Screen, 1)!;
        var (cols, rows) = GridGeometry.GridDims(Screen);
        var least = (int)Math.Round(limits.Height.Min * rows);
        for (var k = 0; k < 20; k++)
        {
            Assert.Equal((least + k) / (double)rows, limits.Height.Range((least + k) / (double)rows), 9);
        }

        var odd = new FenceGrid.Layout(0, Title, (5.0 / cols) + (2 * Box.W), (3.0 / rows) + Box.H, Box.W, Box.H, 0);
        Assert.Equal((2, 1), (odd.Columns, odd.Rows));
        Assert.Equal((0.0, Title), (odd.Cell(0).X, odd.Cell(0).Y));
    }

    [Fact]
    public void S14263_a_picture_of_a_fence_lays_its_title_bar_and_boxes_in_whole_cells_of_its_card()
    {
        var (title, box) = FenceGrid.OnGrid(new SizeDip(76, 100), ItemGrid.Default());
        Assert.Equal((30.0, 80.0, 100.0), (title, box.Width, box.Height));

        var odd = new ItemGrid(9.974);
        var (oddTitle, oddBox) = FenceGrid.OnGrid(new SizeDip(76, 100), odd);
        Assert.Equal(FenceGrid.TitleCells * odd.Pitch, oddTitle, 9);
        Assert.Equal((8 * odd.Pitch, 11 * odd.Pitch), (oddBox.Width, oddBox.Height));
    }

    [Fact]
    public void S14263_a_body_a_fraction_of_a_pixel_short_of_its_boxes_still_holds_them()
    {
        // Three boxes of 107.2 across: the card put on whole device pixels at 150 % (321.33) still shows three.
        var body = new FenceGrid.Layout(0, 0, 321.33, 200, 107.2, 100, 0);
        Assert.Equal(3, body.Columns);
        Assert.Equal(2, body.Rows);
    }

    [Fact]
    public void S13047_a_fence_and_the_icons_it_holds_never_take_a_move_of_the_desktops_icons_over_as_a_drop_target()
    {
        // A fence holding a folder and an app's shortcut (each takes a drop of files), a free folder beside it, and a card.
        var (view, fence, _) = Fenced(40, 10, 3, 2, "folder", "app");
        DesktopFences.Lay(view.OnlyLayout(), Screen, Box);
        var free = Icon("loose", new FracRect(0.1, 0.1, Box.W, Box.H));
        var card = new WidgetInstance { Id = "card", Config = new OtherConfig(), Rect = new FracRect(0.5, 0.1, 0.1, 0.1) };
        view.Add(free);
        view.Add(card);

        // The fence and every icon it holds stand for the fence; a free icon and a card for none.
        Assert.Same(fence, DesktopFences.FenceAt(view.OnlyLayout(), fence.Id)?.Widget);
        Assert.Same(fence, DesktopFences.FenceAt(view.OnlyLayout(), IconOf(view, "folder").Id)?.Widget);
        Assert.Same(fence, DesktopFences.FenceAt(view.OnlyLayout(), IconOf(view, "app").Id)?.Widget);
        Assert.Null(DesktopFences.FenceAt(view.OnlyLayout(), free.Id));
        Assert.Null(DesktopFences.FenceAt(view.OnlyLayout(), card.Id));

        // The regression: an icon moved over a fenced folder became the shell's drag (another picture under the pointer)
        // halfway into the fence. Now it stays the move there; over a free folder it is handed over as before.
        bool HandsOver(string id) => DesktopDragOut.Starts(heldIsIcon: true, carriesFiles: true, overDesktop: true,
            overDropTarget: DesktopDragOut.DropTarget(takesDrops: true, fenced: DesktopFences.FenceAt(view.OnlyLayout(), id) is not null));
        Assert.False(HandsOver(IconOf(view, "folder").Id));
        Assert.False(HandsOver(IconOf(view, "app").Id));
        Assert.False(HandsOver(fence.Id));
        Assert.True(HandsOver(free.Id));
        Assert.True(HandsOver(card.Id));

        // Off the desktop it is the shell's drag wherever it went; a widget that takes no files is no target.
        Assert.False(DesktopDragOut.DropTarget(takesDrops: false, fenced: false));
        Assert.True(DesktopDragOut.Starts(heldIsIcon: true, carriesFiles: true, overDesktop: false, overDropTarget: false));
    }

    // ---- roll up ([S-13012], [S-19610]) -----------------------------------------------------------------------------

    [Fact]
    public void S13012_rolled_up_a_fence_keeps_its_open_box_and_stands_in_its_title_rows()
    {
        var (view, fence, config) = Fenced(40, 10, 3, 2, "a", "b");
        var layout = view.OnlyLayout();
        DesktopFences.Lay(layout, Screen, Box);
        var open = fence.Rect;

        Assert.True(DesktopFences.RollUp(config, true));
        Assert.False(DesktopFences.RollUp(config, true));
        DesktopFences.Lay(layout, Screen, Box);

        // The layout keeps the open box; what it stands in, is hit by and takes as room is its title rows.
        Assert.Equal(open, fence.Rect);
        var title = open with { H = FenceGrid.TitleCells / (double)Grid.Rows };
        Assert.Equal(title, FenceCells.Standing(fence, Grid));
        Assert.Equal(title, FenceCells.Standing(fence.Rect, config, Screen));
        Assert.Contains(title, DesktopGrid.Occupied(layout));
        Assert.Equal(2, DesktopFences.Hidden(layout, Screen, Box).Count);
        var under = new FracRect(fence.X, title.Bottom, 0.001, 0.001);
        Assert.DoesNotContain(fence.Id, SelectionRules.Lasso(layout, under));
        Assert.Contains(fence.Id, SelectionRules.Lasso(layout, title with { H = title.H / 2 }));

        // A free icon may stand under the title rows: the room under it is free.
        Assert.Equal(new FracRect(fence.X, title.Bottom, Box.W, Box.H), DesktopGrid.NearestFree(Box, fence.X, title.Bottom, DesktopGrid.Occupied(layout, new HashSet<string> { "icon-a", "icon-b" }), Screen));

        // Unrolled: the height it had, its icons on their cells again.
        Assert.True(DesktopFences.RollUp(config, false));
        DesktopFences.Lay(layout, Screen, Box);
        Assert.Equal(open, fence.Rect);
        Assert.Equal(open, FenceCells.Standing(fence, Grid));
        Assert.Empty(DesktopFences.Hidden(layout, Screen, Box));
    }

    [Fact]
    public void S13012_a_move_and_a_resize_of_a_rolled_up_fence_keep_the_height_it_unrolls_to()
    {
        var (view, fence, config) = Fenced(40, 10, 3, 2, "a");
        var layout = view.OnlyLayout();
        DesktopFences.Lay(layout, Screen, Box);
        var open = fence.Rect;
        DesktopFences.RollUp(config, true);

        // Moved by its title bar: the gesture's box is the title rows, three columns right and two rows down.
        var standing = FenceCells.Standing(fence, Grid);
        var moved = standing with { X = Grid.X(Grid.Col(standing.X) + 3), Y = Grid.Y(Grid.Row(standing.Y) + 2) };
        fence.Rect = FenceCells.Landed(fence, moved);
        DesktopFences.Lay(layout, Screen, Box);
        Assert.Equal(open with { X = moved.X, Y = moved.Y }, fence.Rect);
        Assert.Equal(moved, FenceCells.Standing(fence, Grid));

        // Made a box wider by its frame: the width alone; the gesture's limits are its title rows, no taller.
        var limits = FenceCells.Standing(new SizeLimits(new AxisLimits(Box.W, 1, Grid.Cols), new AxisLimits(Title + Box.H, 1, Grid.Rows)), config, Screen)!;
        Assert.Equal((Title, Title), (limits.Height.Min, limits.Height.Max));
        var wider = FenceCells.Standing(fence, Grid) with { W = fence.W + Box.W };
        fence.Rect = FenceCells.Landed(fence, wider);
        DesktopFences.Lay(layout, Screen, Box);
        Assert.Equal(4, fence.W / Box.W, 9);
        Assert.Equal(open.H, fence.H, 9);

        // Unrolled where it now stands, as wide as made, as high as it was.
        DesktopFences.RollUp(config, false);
        DesktopFences.Lay(layout, Screen, Box);
        Assert.Equal(new FracRect(moved.X, moved.Y, 4 * Box.W, open.H), fence.Rect);

        // An open fence lands as the gesture left it.
        var taller = fence.Rect with { H = fence.H + Box.H };
        Assert.Equal(taller, FenceCells.Landed(fence, taller));
    }

    [Fact]
    public void S19610_the_scroll_is_the_views_and_each_layout_shows_it_clamped_to_its_own_box()
    {
        // Ten icons in a fence of 3 x 2 boxes on the first layout (rows 0..3, the last it scrolls to is 2) and of 3 x 3 on a
        // second (the last is 1).
        string[] names = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9"];
        var (view, fence, config) = Fenced(40, 10, 3, 2, names);
        var screen = new ScreenMetrics(1280, 720);
        var box = DesktopGrid.IconSize(new SizeDip(76, 100), screen);
        var second = new ViewLayout(view);
        second.Bind(GridGeometry.GridDims(screen));
        var tall = new FracRect(0.2, 0.1, 3 * box.W, FenceCells.TitleHeight(screen) + (3 * box.H));
        foreach (var widget in view.Widgets)
        {
            second.Place(new WidgetInstance(widget) { Rect = ReferenceEquals(widget, fence.Widget) ? tall : Nowhere });
        }

        view.AddLayout(second);
        Assert.Empty(view.CheckInvariants());
        config.Scroll = 2;

        // The fence of more rows laid first, then the one of fewer: neither writes the scroll, each shows it as it can.
        DesktopFences.Lay(second, screen, box);
        DesktopFences.Lay(view.Layouts[0], Screen, Box);
        Assert.Equal(2, config.Scroll);
        var first = FenceCells.Of(fence.Rect, config, Screen, Box);
        Assert.Equal(FenceCells.Cell(first with { Scroll = 0 }, 0), IconOn(view.Layouts[0], "6").Rect);
        var there = FenceCells.Of(second.Find(fence.Id)!.Rect, config, screen, box).Clamped(names.Length);
        Assert.Equal(1, there.Scroll);
        Assert.Equal(FenceCells.Cell(there with { Scroll = 0 }, 0), second.Widgets.Single(w => w.Config is IDesktopItemConfig c && c.Item == Desk + "3").Rect);
    }

    [Fact]
    public void S19610_rolled_up_is_the_views_on_every_layout_each_keeping_its_own_open_box()
    {
        var (view, fence, config) = Fenced(40, 10, 3, 2, "a");
        var small = new GridSpace(100, 60);
        var second = new ViewLayout(view);
        second.Bind(small);
        foreach (var widget in view.Widgets)
        {
            second.Place(new WidgetInstance(widget) { Rect = small.Frac(new CellBox(10, 10, 20, 20)) });
        }

        view.AddLayout(second);
        Assert.Empty(view.CheckInvariants());
        var (first, there) = (fence.Rect, second.Find(fence.Id)!.Rect);

        DesktopFences.RollUp(config, true);

        // Each layout keeps its box; each stands it in its own grid's title rows.
        Assert.Equal(first, view.Layouts[0].Find(fence.Id)!.Rect);
        Assert.Equal(there, second.Find(fence.Id)!.Rect);
        Assert.Equal(there with { H = FenceGrid.TitleCells / 60.0 }, FenceCells.Standing(second.Find(fence.Id)!, small));
        Assert.Equal(first with { H = FenceGrid.TitleCells / (double)Grid.Rows }, FenceCells.Standing(view.Layouts[0].Find(fence.Id)!, Grid));
    }
}
