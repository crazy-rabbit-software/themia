using System.Text.Json;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-25100]..[S-25109] The icon grid (owner: "a grid that is layed over ontop of our existing grid (same base tiling) and with that it should
/// place and move the icons like windows natively does it"): its cells at every icon size and screen, the order icons fill them, one icon a
/// cell, and the same order through every change of the cells.
/// </summary>
public sealed class IconGridTests
{
    private static readonly ScreenMetrics Screen = Work(1920, 1080);

    private static readonly DesktopIconSize[] Sizes = [DesktopIconSize.Small, DesktopIconSize.Medium, DesktopIconSize.Large];

    private static readonly DesktopIconLayout[] Layouts = [DesktopIconLayout.Below, DesktopIconLayout.Beside, DesktopIconLayout.IconOnly];

    private static readonly IconSpacing[] Spacings = [IconSpacing.Compact, IconSpacing.Normal, IconSpacing.Wide];

    /// <summary>A display of the given DIPs with a taskbar of 48 at its foot.</summary>
    private static ScreenMetrics Work(double width, double height) => new(width, height) { Allowed = new FracRect(0, 0, 1, Math.Floor((height - 48) / 10) * 10 / height) };

    private static IconCells Cells(ScreenMetrics screen, DesktopLook? look = null, IconSpacing spacing = IconSpacing.Normal, bool right = false)
        => IconCells.Of(new IconLaw(look ?? DesktopLook.Default, new IconGrid(true, spacing, right)), screen)!.Value;

    private static ViewState View(bool on = true, ScreenMetrics? screen = null)
    {
        var view = ViewState.Create("Desk", GridGeometry.GridDims(screen ?? Screen));
        view.AlignIcons = on;
        return view;
    }

    private static WidgetInstance Icon(ViewState view, string id, CellBox box)
    {
        var icon = new WidgetInstance { Id = id, Config = new DeskIconFake { Item = @"C:\Desk\" + id }, Rect = view.Design.Grid.Frac(box) };
        view.Add(icon);
        return icon;
    }

    private static WidgetInstance Card(ViewState view, string id, CellBox box)
    {
        var card = new WidgetInstance { Id = id, Config = new FenceFake(), Rect = view.Design.Grid.Frac(box) };
        view.Add(card);
        return card;
    }

    private static CellBox Box(WidgetInstance widget, ViewState view) => GridBoxes.Cells(widget.Rect, view.Design.Grid).Box;

    private static Dictionary<string, CellBox> Boxes(ViewState view) => view.Design.Widgets.ToDictionary(w => w.Id, w => Box(w, view), StringComparer.Ordinal);

    /// <summary>What the host runs after a change of the state, for the icons of one view.</summary>
    private static void Settled(ViewState view, ScreenMetrics? screen = null, params string[] moved)
    {
        _ = DesktopViews.FollowLook(view, new ArrangementMetrics(screen ?? Screen, 1, true));
        _ = DesktopIconGrid.Keep(view.Design, screen ?? Screen, w => moved.Contains(w.Id));
    }

    // ---- [S-25100] the switch ---------------------------------------------------------------------------------------

    [Fact]
    public void S25100_a_view_has_no_icon_grid_until_it_is_switched_on_and_a_file_from_before_has_none()
    {
        var view = View(on: false);
        Assert.Equal(default, ViewState.Create("New").IconGrid);
        Icon(view, "a", new CellBox(13, 17, 8, 10));
        Icon(view, "b", new CellBox(22, 19, 8, 10));
        var before = Boxes(view);
        var json = JsonSerializer.Serialize(View(on: false), StateJson.Options);
        Assert.DoesNotContain("iconSpacing", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("alignIcons", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("iconsFromRight", json, StringComparison.OrdinalIgnoreCase);

        Settled(view);
        Settled(view);
        Assert.Equal(before, Boxes(view));
        Assert.Null(IconCells.Of(view.Design, Screen));
        Assert.Empty(DesktopIconGrid.Landing(view.Design, Screen, new Dictionary<string, FracRect> { ["a"] = new(0.5, 0.5, 0.04, 0.09) }));
        Assert.Null(DesktopIconGrid.Press(view.Design, Screen, ["a"]));
    }

    [Fact]
    public void S25100_the_grid_is_the_views_and_is_stored_and_copied_with_it()
    {
        var view = View(on: false);
        DesktopIconGrid.Switch(view, on: true, rightToLeft: true);
        view.IconSpacing = IconSpacing.Wide;
        var stored = JsonSerializer.Deserialize<ViewState>(JsonSerializer.Serialize(view, StateJson.Options), StateJson.Options)!;
        Assert.Equal(new IconGrid(true, IconSpacing.Wide, true), stored.IconGrid);

        // Off and on again in a left-to-right language: the space is kept, the side is the language's.
        DesktopIconGrid.Switch(stored, on: false, rightToLeft: false);
        Assert.Equal(new IconGrid(false, IconSpacing.Wide, true), stored.IconGrid);
        DesktopIconGrid.Switch(stored, on: true, rightToLeft: false);
        Assert.Equal(new IconGrid(true, IconSpacing.Wide), stored.IconGrid);

        var state = new AppState { Views = [view], ActiveViewId = view.Id };
        view.IconSpacing = (IconSpacing)42;
        Assert.Contains(StateRepair.Repair(state), r => r.Contains("space between its desktop icons", StringComparison.Ordinal));
        Assert.Equal(IconSpacing.Normal, state.Views[0].IconSpacing);
    }

    [Fact]
    public void S25100_the_view_menu_has_align_icons_to_grid_with_a_check_mark_and_the_space_while_it_is_on()
    {
        var off = DesktopBackground.Menu(new DesktopBackgroundFacts(false, false))[0].Children;
        Assert.Equal([DesktopMenuCommand.AutoArrangeIcons, DesktopMenuCommand.AlignIconsToGrid, DesktopMenuCommand.ShowIcons], off.TakeLast(3).Select(c => c.Command));
        Assert.False(off[^2].Checked);
        Assert.Null(off[^2].Chosen);

        var on = DesktopBackground.Menu(new DesktopBackgroundFacts(false, false, Grid: new IconGrid(true, IconSpacing.Wide)))[0].Children;
        Assert.Equal(
            [DesktopMenuCommand.AutoArrangeIcons, DesktopMenuCommand.AlignIconsToGrid, null, DesktopMenuCommand.CompactSpacing, DesktopMenuCommand.NormalSpacing,
             DesktopMenuCommand.WideSpacing, null, DesktopMenuCommand.ShowIcons],
            on.TakeLast(8).Select(c => c.Command));
        Assert.True(on.Single(c => c.Command == DesktopMenuCommand.AlignIconsToGrid).Checked);
        Assert.Equal([DesktopMenuCommand.WideSpacing], on.Where(c => c.Chosen == true && DesktopBackground.SpacingOf(c.Command!.Value) is not null).Select(c => c.Command!.Value));
        Assert.Equal(Spacings, on.Where(c => c.Command is { } command && DesktopBackground.SpacingOf(command) is not null).Select(c => DesktopBackground.SpacingOf(c.Command!.Value)!.Value));
        Assert.Null(DesktopBackground.SpacingOf(DesktopMenuCommand.AlignIconsToGrid));
    }

    // ---- [S-25101] the cells ----------------------------------------------------------------------------------------

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void S25101_every_cell_is_whole_tiles_holds_the_icons_box_and_stands_in_the_work_area_at_every_size_and_space(double scale)
    {
        var screen = Work(Math.Floor(2560 / scale), Math.Floor(1440 / scale));
        var area = ScaleScreen.Of(screen).Area;
        foreach (var look in Layouts.SelectMany(l => Sizes.Select(s => new DesktopLook(s, l))))
        {
            var size = DesktopGrid.IconSize(look.Cell, screen);
            var tiles = GridGeometry.GridDims(screen);
            foreach (var right in new[] { false, true })
            {
                var pitch = Spacings.Select(s => Cells(screen, look, s, right)).ToList();
                foreach (var cells in pitch)
                {
                    Assert.Equal((Math.Round(size.W * tiles.Cols), Math.Round(size.H * tiles.Rows)), (cells.W, cells.H));
                    var all = Enumerable.Range(0, cells.Count).Select(cells.Box).ToList();
                    Assert.All(all, b => Assert.True(b.X >= 1 && b.Y >= 1 && b.X + b.W <= area.Cols && b.Y + b.H <= area.Rows, $"{look} {b}"));
                    Assert.Equal(all.Count, all.Distinct().Count());
                    Assert.All(Enumerable.Range(0, cells.Count), c => Assert.Equal(c, cells.On(cells.Box(c))));
                    Assert.DoesNotContain(all.Skip(1), b => b.Overlaps(all[0]));
                }

                // Compact is the boxes side by side; each step is a whole tile or more wider, both ways.
                Assert.Equal((pitch[0].W, pitch[0].H), (pitch[0].StepX, pitch[0].StepY));
                Assert.Equal((pitch[0].W + 1, pitch[0].H + 1), (pitch[1].StepX, pitch[1].StepY));
                Assert.Equal((pitch[0].W + 3, pitch[0].H + 3), (pitch[2].StepX, pitch[2].StepY));
            }
        }
    }

    [Fact]
    public void S25101_a_screen_too_small_for_one_icon_has_no_cells_and_moves_nothing()
    {
        var tiny = new ScreenMetrics(60, 60);
        Assert.Null(IconCells.Of(new IconLaw(new DesktopLook(DesktopIconSize.Large, DesktopIconLayout.Beside), new IconGrid(true)), tiny));
    }

    // ---- [S-25102] the order ----------------------------------------------------------------------------------------

    [Fact]
    public void S25102_new_icons_fill_down_the_first_column_then_the_next_from_the_side_the_language_begins_at()
    {
        foreach (var right in new[] { false, true })
        {
            var cells = Cells(Screen, right: right);
            var taken = new List<FracRect>();
            var size = DesktopGrid.IconSize(DesktopLook.Default.Cell, Screen);
            var tiles = GridGeometry.GridDims(Screen);
            for (var n = 0; n < cells.Rows + 2; n++)
            {
                var at = DesktopGrid.Arrive(taken, size, null, null, Screen, cells)!.Value;
                Assert.Equal(cells.Box(n), GridBoxes.Cells(at, tiles).Box);
            }

            var (first, second) = (cells.Box(0), cells.Box(cells.Rows));
            Assert.Equal(first.Y, second.Y);
            Assert.Equal(right ? -cells.StepX : cells.StepX, second.X - first.X);

            // One that goes leaves its cell to the next.
            taken.RemoveAt(3);
            Assert.Equal(cells.Box(3), GridBoxes.Cells(DesktopGrid.Arrive(taken, size, null, null, Screen, cells)!.Value, tiles).Box);
        }
    }

    [Fact]
    public void S25102_sort_and_auto_arrange_fill_the_same_cells_in_the_same_order_round_a_widget()
    {
        var cells = Cells(Screen);
        var tiles = GridGeometry.GridDims(Screen);
        var widget = cells.Box(1);
        var spots = DesktopSort.Arrange(4, [tiles.Frac(widget)], DesktopGrid.IconSize(DesktopLook.Default.Cell, Screen), Screen, cells);
        Assert.Equal([cells.Box(0), cells.Box(2), cells.Box(3), cells.Box(4)], spots.Select(s => GridBoxes.Cells(s!.Value, tiles).Box));
    }

    // ---- [S-25103] one icon a cell ----------------------------------------------------------------------------------

    [Fact]
    public void S25103_a_dropped_icon_takes_the_cell_under_it_or_the_nearest_free_one_and_the_one_there_stays()
    {
        var view = View();
        var cells = Cells(Screen);
        var (a, b) = (Icon(view, "a", cells.Box(0)), Icon(view, "b", cells.Box(5)));
        Settled(view);

        var over = cells.Box(cells.Cell(3, 2));
        a.Rect = view.Design.Grid.Frac(over with { X = over.X + 3, Y = over.Y - 2 });
        Settled(view, null, "a");
        Assert.Equal(over, Box(a, view));

        // Onto b's, a little lower: b stays, a goes below it.
        a.Rect = view.Design.Grid.Frac(cells.Box(5) with { Y = cells.Box(5).Y + 2 });
        Settled(view, null, "a");
        Assert.Equal((cells.Box(6), cells.Box(5)), (Box(a, view), Box(b, view)));
    }

    [Fact]
    public void S25103_several_keep_their_arrangement_and_only_the_one_over_a_taken_cell_gives_way()
    {
        var view = View();
        var cells = Cells(Screen);
        var held = new[] { (0, 0), (1, 0), (0, 1), (1, 1) }.Select((c, i) => (At: c, Icon: Icon(view, "h" + i, cells.Box(cells.Cell(c.Item1, c.Item2))))).ToList();
        var stands = Icon(view, "there", cells.Box(cells.Cell(5, 3)));
        foreach (var (_, icon) in held)
        {
            var box = Box(icon, view);
            icon.Rect = view.Design.Grid.Frac(box with { X = box.X + (4 * cells.StepX) + 2, Y = box.Y + (2 * cells.StepY) + 1 });
        }

        Settled(view, null, [.. held.Select(h => h.Icon.Id)]);
        Assert.Equal(cells.Box(cells.Cell(5, 3)), Box(stands, view));
        Assert.All(held.Take(3), h => Assert.Equal(cells.Box(cells.Cell(h.At.Item1 + 4, h.At.Item2 + 2)), Box(h.Icon, view)));
        Assert.NotNull(cells.On(Box(held[3].Icon, view)));
        Assert.Equal(5, Boxes(view).Values.Distinct().Count());
    }

    [Fact]
    public void S25103_a_cell_a_widget_touches_is_taken_but_an_icon_a_widget_is_put_over_stays()
    {
        var view = View();
        var cells = Cells(Screen);
        var a = Icon(view, "a", cells.Box(4));
        Settled(view);

        // The widget covers a corner of the cells 4 and 5.
        var corner = cells.Box(4);
        Card(view, "w", new CellBox(corner.X + corner.W - 2, corner.Y + 2, 20, cells.StepY));
        Settled(view);
        Assert.Equal(cells.Box(4), Box(a, view));

        var b = Icon(view, "b", cells.Box(5));
        Settled(view, null, "b");
        Assert.Equal(cells.Box(6), Box(b, view));
    }

    [Fact]
    public void S25103_keeping_them_twice_is_keeping_them_once_for_any_desktop()
    {
        var random = new Random(25103);
        for (var round = 0; round < 60; round++)
        {
            var view = View();
            view.IconSpacing = Spacings[round % 3];
            view.IconsFromRight = round % 2 == 1;
            var cells = IconCells.Of(view.Design, Screen)!.Value;
            for (var i = 0; i < random.Next(1, 90); i++)
            {
                Icon(view, "i" + i, new CellBox(random.Next(0, 180), random.Next(0, 92), cells.W, cells.H));
            }

            for (var i = 0; i < random.Next(0, 4); i++)
            {
                Card(view, "w" + i, new CellBox(random.Next(0, 150), random.Next(0, 70), 30, 25));
            }

            Settled(view);
            var once = Boxes(view);
            var icons = once.Where(b => b.Key[0] == 'i').Select(b => b.Value).ToList();
            var touched = cells.Touched(once.Where(b => b.Key[0] == 'w').Select(b => b.Value));
            Assert.All(icons, b => Assert.NotNull(cells.On(b)));
            Assert.Equal(icons.Count, icons.Distinct().Count());
            Assert.All(icons, b => Assert.False(touched[cells.On(b)!.Value]));
            Settled(view);
            Assert.Equal(once, Boxes(view));
        }
    }

    // ---- [S-25104] another size or space ----------------------------------------------------------------------------

    [Fact]
    public void S25104_another_size_layout_or_space_keeps_the_order_and_going_back_gives_the_same_places()
    {
        var view = View();
        var cells = Cells(Screen);
        foreach (var at in new[] { 0, 1, 2, 5, 8, 9, 10, 30, 31, 100, cells.Count - 1 })
        {
            Icon(view, "i" + at, cells.Box(at));
        }

        Settled(view);
        var before = Boxes(view);
        var law = view.IconLaw;
        foreach (var look in Layouts.SelectMany(l => Sizes.Select(s => new DesktopLook(s, l))))
        {
            foreach (var spacing in Spacings)
            {
                (view.IconLook, view.IconSpacing) = (look, spacing);
                Settled(view);
                var now = IconCells.Of(view.Design, Screen)!.Value;
                var order = Boxes(view).Select(b => now.On(b.Value)).ToList();
                Assert.DoesNotContain(null, order);
                Assert.Equal(order.Order(), order);
                Assert.Equal(order.Count, order.Distinct().Count());
            }
        }

        view.IconLaw = law;
        Settled(view);
        Assert.Equal(before, Boxes(view));
    }

    [Fact]
    public void S25104_an_icon_moved_in_between_keeps_its_new_place_and_the_others_go_back()
    {
        var view = View();
        var cells = Cells(Screen);
        var icons = new[] { 0, 1, 2, 40 }.Select(c => Icon(view, "i" + c, cells.Box(c))).ToList();
        Settled(view);
        view.IconSize = DesktopIconSize.Large;
        Settled(view);
        var large = IconCells.Of(view.Design, Screen)!.Value;
        icons[1].Rect = view.Design.Grid.Frac(large.Box(large.Cell(7, 3)));
        Settled(view, null, "i1");
        view.IconSize = DesktopIconSize.Medium;
        Settled(view);

        Assert.Equal([cells.Box(0), cells.Box(2), cells.Box(40)], new[] { icons[0], icons[2], icons[3] }.Select(i => Box(i, view)));
        Assert.Equal(cells.Box(cells.Cell(7, 3)), Box(icons[1], view));
    }

    // ---- [S-25105] on and off ---------------------------------------------------------------------------------------

    [Fact]
    public void S25105_on_moves_each_to_its_nearest_cell_and_off_moves_nothing()
    {
        var view = View(on: false);
        var cells = Cells(Screen);
        var near = cells.Box(cells.Cell(4, 4));
        var (a, b) = (Icon(view, "a", near with { X = near.X + 3, Y = near.Y + 4 }), Icon(view, "b", cells.Box(0) with { X = 0, Y = 0 }));
        Settled(view);
        DesktopIconGrid.Switch(view, on: true, rightToLeft: false);
        Settled(view);
        Assert.Equal((near, cells.Box(0)), (Box(a, view), Box(b, view)));

        DesktopIconGrid.Switch(view, on: false, rightToLeft: false);
        Settled(view);
        Assert.Equal((near, cells.Box(0)), (Box(a, view), Box(b, view)));

        // Free again: an icon stays just where it is put.
        a.Rect = view.Design.Grid.Frac(near with { X = near.X + 1 });
        Settled(view, null, "a");
        Assert.Equal(near.X + 1, Box(a, view).X);
    }

    // ---- [S-25107] more icons than cells -----------------------------------------------------------------------------

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S25107_icons_without_a_cell_stand_a_tile_off_the_last_ones_each_in_sight_and_take_a_cell_that_is_free_again(bool right)
    {
        var small = Work(700, 500);
        var view = View(screen: small);
        view.IconsFromRight = right;
        view.IconSize = DesktopIconSize.Large;
        var cells = IconCells.Of(view.Design, small)!.Value;
        var area = ScaleScreen.Of(small).Area;
        for (var i = 0; i < cells.Count + 4; i++)
        {
            Icon(view, $"i{i:00}", cells.Box(Math.Min(i, cells.Count - 1)));
        }

        Settled(view, small);
        var boxes = Boxes(view);
        Assert.Equal(boxes.Count, boxes.Values.Distinct().Count());
        Assert.Equal(cells.Count, boxes.Values.Count(b => cells.On(b) is not null));
        Assert.All(boxes.Values, b => Assert.True(b.X >= 0 && b.Y >= 0 && b.X + b.W <= area.Cols && b.Y + b.H <= area.Rows, b.ToString()));
        Settled(view, small);
        Assert.Equal(boxes, Boxes(view));

        // Two go: two of those without a cell take theirs, no other moves.
        view.Remove("i00");
        view.Remove("i03");
        Settled(view, small);
        var after = Boxes(view);
        Assert.Equal(cells.Count, after.Values.Count(b => cells.On(b) is not null));
        Assert.Contains(cells.Box(0), after.Values);
        Assert.All(boxes.Where(b => cells.On(b.Value) is not null && after.ContainsKey(b.Key)), b => Assert.Equal(b.Value, after[b.Key]));
    }

    // ---- [S-25108] fences -------------------------------------------------------------------------------------------

    [Fact]
    public void S25108_the_icons_a_fence_holds_stand_as_the_fence_lays_them()
    {
        var view = View(on: false);
        var inside = Icon(view, "in", new CellBox(103, 24, 8, 10));
        var fence = Card(view, "fence", new CellBox(100, 20, 40, 30));
        ((FenceFake)fence.Config).Items.Add(@"C:\Desk\in");
        var free = Icon(view, "out", new CellBox(13, 15, 8, 10));
        Settled(view);
        var before = Box(inside, view);

        DesktopIconGrid.Switch(view, on: true, rightToLeft: false);
        Settled(view);
        view.IconSpacing = IconSpacing.Wide;
        Settled(view);
        Assert.Equal((before, new CellBox(100, 20, 40, 30)), (Box(inside, view), Box(fence, view)));
        Assert.NotNull(IconCells.Of(view.Design, Screen)!.Value.On(Box(free, view)));
    }

    // ---- [S-25109] a drag and the keys ------------------------------------------------------------------------------

    [Fact]
    public void S25109_the_outlined_cells_are_the_ones_the_drop_takes()
    {
        var random = new Random(25109);
        for (var round = 0; round < 40; round++)
        {
            var view = View();
            var cells = Cells(Screen);
            foreach (var at in Enumerable.Range(0, 60).OrderBy(_ => random.Next()).Take(25))
            {
                Icon(view, "i" + at, cells.Box(at));
            }

            Card(view, "w", new CellBox(60, 20, 30, 30));
            Settled(view);
            var before = Boxes(view);
            var held = view.Design.Widgets.Where(w => w.Config is DeskIconFake).Take(6).ToList();
            var (dx, dy) = (random.Next(0, 90), random.Next(0, 30));
            var at2 = held.ToDictionary(w => w.Id, w => view.Design.Grid.Frac(Box(w, view) with { X = Math.Min(Box(w, view).X + dx, 180), Y = Math.Min(Box(w, view).Y + dy, 90) }), StringComparer.Ordinal);
            var shown = DesktopIconGrid.Landing(view.Design, Screen, at2);
            Assert.Equal(before, Boxes(view));
            Assert.Equal(held.Select(h => h.Id).Order(StringComparer.Ordinal), shown.Keys.Order(StringComparer.Ordinal));

            foreach (var icon in held)
            {
                icon.Rect = at2[icon.Id];
            }

            Settled(view, null, [.. at2.Keys]);
            Assert.All(held, h => Assert.Equal(GridBoxes.Cells(shown[h.Id], view.Design.Grid).Box, Box(h, view)));
        }
    }

    [Fact]
    public void S25109_icons_from_another_view_are_outlined_too_and_those_a_fence_takes_are_not()
    {
        var view = View();
        var cells = Cells(Screen);
        Icon(view, "a", cells.Box(0));
        Settled(view);
        var tiles = view.Design.Grid;
        var held = new Dictionary<string, FracRect> { ["a"] = tiles.Frac(cells.Box(9)), ["new"] = tiles.Frac(cells.Box(9)), ["clock"] = tiles.Frac(new CellBox(50, 50, 20, 20)) };
        var shown = DesktopIconGrid.Landing(view.Design, Screen, held, joining: ["new"]);
        Assert.Equal(["a", "new"], shown.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(2, shown.Values.Distinct().Count());
        Assert.Equal(["new"], DesktopIconGrid.Landing(view.Design, Screen, held, new HashSet<string> { "a" }, ["new"]).Keys);
    }

    [Fact]
    public void S25109_an_arrow_press_moves_an_icon_by_a_cell_and_a_widget_alone_by_a_tile()
    {
        var view = View();
        var cells = Cells(Screen);
        var icon = Icon(view, "a", cells.Box(0));
        Card(view, "w", new CellBox(60, 20, 30, 30));
        Settled(view);
        Assert.Null(DesktopIconGrid.Press(view.Design, Screen, ["w"]));
        var step = DesktopIconGrid.Press(view.Design, Screen, ["a", "w"]);
        Assert.Equal((cells.StepX, cells.StepY), step);

        var right = KeyboardNudge.Move([icon.Rect], NudgeDirection.Right, NudgeStep.Cell, Screen, step);
        var down = KeyboardNudge.Move(right, NudgeDirection.Down, NudgeStep.Cell, Screen, step);
        Assert.Equal(cells.Box(cells.Cell(1, 1)), GridBoxes.Cells(down[0], view.Design.Grid).Box);
    }

    // ---- where the other ways to move icons meet it ------------------------------------------------------------------

    private static string Key(string name) => @"C:\Desk\" + name;

    private static IEnumerable<WidgetInstance> Loose(ViewState view) => DesktopFences.FreeIcons(view.Design);

    /// <summary>Every free icon in a cell of its own.</summary>
    private static void AssertInCells(ViewState view)
    {
        var cells = IconCells.Of(view.Design, Screen)!.Value;
        var on = Loose(view).Select(w => cells.On(Box(w, view))).ToList();
        Assert.DoesNotContain(null, on);
        Assert.Equal(on.Count, on.Distinct().Count());
    }

    [Fact]
    public void S25108_a_fence_made_from_selected_icons_moves_none_of_the_others_out_of_its_cell()
    {
        var random = new Random(25163);
        foreach (var spacing in Spacings)
        {
            foreach (var size in Sizes)
            {
                for (var round = 0; round < 12; round++)
                {
                    var view = View();
                    (view.IconSpacing, view.IconSize) = (spacing, size);
                    var cells = IconCells.Of(view.Design, Screen)!.Value;
                    var at = Enumerable.Range(0, Math.Min(40, cells.Count)).OrderBy(_ => random.Next()).Take(18).ToList();
                    foreach (var cell in at)
                    {
                        Icon(view, "i" + cell, cells.Box(cell));
                    }

                    Settled(view);
                    AssertInCells(view);
                    List<string> keys = [.. at.Take(2 + (round % 6)).Select(cell => Key("i" + cell))];
                    var others = Boxes(view).Where(b => !keys.Contains(Key(b.Key))).ToDictionary(StringComparer.Ordinal);

                    var config = new FenceFake();
                    var fence = new WidgetInstance { Id = "made", Config = config, Rect = DesktopFences.RoundSelection(view.Design, keys, keys[0], (0.5, 0.5), config, WidgetGround.Card, Screen)!.Value };
                    var ordered = DesktopFences.AsTheyStand(view.Design, keys);
                    view.Add(fence);
                    DesktopFences.MoveIn(view.Design, fence.Id, ordered, 0);
                    DesktopFences.StepAside(view.Design, fence.Id, Screen);
                    DesktopFences.Lay(view.Design, Screen);
                    Settled(view, null, fence.Id);

                    Assert.Equal(keys.Order(StringComparer.Ordinal), config.Items.Order(StringComparer.Ordinal));
                    Assert.Equal(others, Boxes(view).Where(b => others.ContainsKey(b.Key)).ToDictionary(StringComparer.Ordinal));
                    AssertInCells(view);
                }
            }
        }
    }

    [Fact]
    public void S25108_icons_a_fence_sorts_in_leave_their_cells_and_the_rest_stay_in_theirs()
    {
        var view = View();
        var cells = Cells(Screen);
        foreach (var (name, cell) in new[] { ("a.png", 0), ("b.txt", 1), ("c.png", 2), ("d.txt", 3) })
        {
            Icon(view, name, cells.Box(cell));
        }

        var fence = Card(view, "pictures", new CellBox(100, 20, 40, 30));
        ((FenceFake)fence.Config).Rules = new FenceRuleSet { Types = [FenceFileType.Images] };
        Settled(view);
        var before = Boxes(view);
        var state = new AppState { Views = [view], ActiveViewId = view.Id };
        IReadOnlyList<DesktopItem> listing = [.. new[] { "a.png", "b.txt", "c.png", "d.txt" }.Select(n => new DesktopItem(Key(n), n, DesktopItemKind.File))];

        Assert.Equal([(view, 2)], DesktopFences.SortNow(state, view.Arrangement, "pictures", listing, key => DesktopViews.Take(state, key)));
        DesktopFences.Lay(view.Design, Screen);
        Settled(view);

        Assert.Equal(["b.txt", "d.txt"], Loose(view).Select(w => w.Id).Order(StringComparer.Ordinal));
        Assert.All(Loose(view), w => Assert.Equal(before[w.Id], Box(w, view)));

        // A new file takes the first cell they left.
        var spot = DesktopGrid.Arrive(DesktopGrid.Occupied(view.Design), DesktopGrid.IconSize(view.IconLook.Cell, Screen), null, null, Screen, IconCells.Of(view.Design, Screen));
        Assert.Equal(cells.Box(0), GridBoxes.Cells(spot!.Value, view.Design.Grid).Box);
    }

    [Fact]
    public void S25103_icons_moved_to_a_view_with_the_grid_on_stand_in_its_free_cells()
    {
        var (from, to) = (View(on: false), View());
        var cells = Cells(Screen);
        Icon(to, "there", cells.Box(0));
        Settled(to);

        // One over the icon that is there, one beside a cell, and one a fence held.
        Icon(from, "over", cells.Box(0));
        Icon(from, "beside", new CellBox(cells.Box(20).X + 3, cells.Box(20).Y + 2, cells.Box(20).W, cells.Box(20).H));
        Icon(from, "held", new CellBox(103, 24, 8, 10));
        ((FenceFake)Card(from, "fence", new CellBox(100, 20, 40, 30)).Config).Items.Add(Key("held"));
        var state = new AppState { Views = [from, to], ActiveViewId = from.Id };

        Assert.Equal(3, DesktopViews.MoveTo(state, to, [Key("over"), Key("beside"), Key("held")], Screen));
        Settled(to, null, "over", "beside", "held");

        Assert.Empty(Loose(from));
        Assert.Equal(4, Loose(to).Count());
        Assert.Equal(cells.Box(0), Box(to.Design.Find("there")!, to));
        Assert.Equal(20, cells.On(Box(to.Design.Find("beside")!, to)));
        AssertInCells(to);
    }
}
