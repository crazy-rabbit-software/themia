using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;
using static Themia.Modules.Tests.ScaledArrangementsTests;

namespace Themia.Modules.Tests;

/// <summary>[S-25104]..[S-25106] The icon grid of a view of real widgets through what the host runs round a change, on one display and on displays of other sizes, and through an undo.</summary>
public sealed class IconGridHostTests
{
    private static readonly ScreenMetrics[] Others = [Screen(1920, 1080), Screen(1536, 864), Screen(1280, 800), Screen(3840, 2160), Screen(1080, 1920), Screen(3440, 1440)];

    /// <summary>A change with what the host lays for the icon grid: the looks followed on the design, the icons kept in cells before and after the writing back.</summary>
    private static void Change(World world, Action<Arrangement> edit, int display = 0)
    {
        world.Scaled.Open(world.State, world.Surfaces);
        edit(world.Scaled.Edit(world.State, world.View, world.Surfaces[display]));
        _ = world.Scaled.OnDesign(world.State, world.View, () => DesktopViews.FollowLook(world.View, ArrangementScreens.Of(world.View.Design, world.Surfaces)));
        DesktopFences.Dress(world.View);
        world.Settle();
        Keep(world);
        if (world.Scaled.Close(world.State, world.Surfaces, true).Count > 0)
        {
            world.Settle();
            Keep(world);
        }

        world.Scaled.Drop();
        world.Refresh();
        Assert.Empty(world.View.CheckInvariants());
    }

    private static void Keep(World world)
    {
        var layout = world.View.Arrangement;
        _ = DesktopIconGrid.Keep(layout, ArrangementScreens.Of(layout, world.Surfaces).Screen, w => world.Scaled.Edited(layout, w));
    }

    private static ViewState Desk(ScreenMetrics screen, int icons, bool on = true)
    {
        var tiles = GridGeometry.GridDims(screen);
        var view = ViewState.Create("Desk", tiles);
        view.Add(Card(Clock, "clock", tiles, new CellBox(120, 10, 30, 30)));
        view.Design.MadeOn(tiles, ScaleScreen.Of(screen).Area);
        view.IconGrid = new IconGrid(on);
        var cells = IconCells.Of(new IconLaw(view.IconLook, new IconGrid(true)), screen)!.Value;
        for (var i = 0; i < icons; i++)
        {
            var at = cells.Box(i);
            view.Add(Icon($"{i:00}.txt", tiles, at.X, at.Y, screen));
            view.Design.Widgets[^1].Rect = tiles.Frac(at);
        }

        return view;
    }

    private static IconCells CellsOf(Arrangement layout, ScreenMetrics screen) => IconCells.Of(layout, screen)!.Value;

    private static List<int?> Order(Arrangement layout, ScreenMetrics screen)
        => [.. layout.Widgets.Where(w => w.Id.StartsWith("icon-", StringComparison.Ordinal)).OrderBy(w => w.Id, StringComparer.Ordinal).Select(w => CellsOf(layout, screen).On(Cells(w, layout.Grid)))];

    [Fact]
    public void S25105_switching_on_is_one_step_an_undo_takes_back_with_the_places()
    {
        var view = Desk(Full, 6, on: false);
        var world = new World(view, Full);
        foreach (var (icon, i) in view.Design.Widgets.Where(w => w.Id.StartsWith("icon-", StringComparison.Ordinal)).Select((w, i) => (w, i)))
        {
            var at = Cells(icon, view.Design.Grid);
            icon.Rect = view.Design.Grid.Frac(at with { X = at.X + 2 + i, Y = at.Y + 1 });
        }

        Change(world, _ => { });
        var free = Boxes(view.Design);
        var history = new LayoutHistory(world.State);

        Change(world, _ => DesktopIconGrid.Switch(view, on: true, rightToLeft: false));
        Assert.DoesNotContain(null, Order(view.Design, Full));
        Assert.True(history.Commit(world.State, UndoAction.Move));

        _ = history.Undo(world.State);
        Assert.False(world.View.AlignIcons);
        Assert.Equal(free, Boxes(world.View.Design));
        Change(world, _ => { });
        Assert.Equal(free, Boxes(world.View.Design));

        _ = history.Redo(world.State);
        Assert.True(world.View.AlignIcons);
        Assert.DoesNotContain(null, Order(world.View.Design, Full));
    }

    [Fact]
    public void S25106_another_display_shows_the_icons_in_its_own_cells_in_the_same_order_and_coming_back_changes_nothing()
    {
        foreach (var other in Others)
        {
            var view = Desk(Qhd, 30);
            var world = new World(view, Qhd);
            Change(world, _ => { });
            var before = Boxes(view.Design);

            world.Surfaces = [new SurfaceMetrics(view.Id, other, 1, Settled: true) { Primary = true }];
            world.Refresh();
            var order = Order(world.On(0), other);
            Assert.DoesNotContain(null, order);
            Assert.Equal(order.Order(), order);
            Assert.Equal(30, order.Distinct().Count());
            Change(world, _ => { });
            Assert.Equal(before, Boxes(view.Design));

            world.Surfaces = [new SurfaceMetrics(view.Id, Qhd, 1, Settled: true) { Primary = true }];
            Change(world, _ => { });
            Assert.Equal(before, Boxes(view.Design));
        }
    }

    [Fact]
    public void S25106_an_icon_moved_on_another_display_lands_in_the_cell_it_was_let_go_over_there()
    {
        foreach (var other in Others)
        {
            var view = Desk(Qhd, 12);
            var world = new World(view, Qhd);
            Change(world, _ => { });
            world.Surfaces = [new SurfaceMetrics(view.Id, other, 1, Settled: true) { Primary = true }];
            world.Refresh();
            var shown = world.On(0);
            var cells = CellsOf(shown, other);
            var target = cells.Box(cells.Cell(4, 3));
            Change(world, a => a.Find("icon-03.txt")!.Rect = a.Grid.Frac(target with { X = target.X + 1, Y = target.Y + 1 }));
            shown = world.On(0);
            Assert.Equal(target, Cells(shown.Find("icon-03.txt")!, shown.Grid));
            Assert.DoesNotContain(null, Order(shown, other));
            Assert.DoesNotContain(null, Order(view.Design, view.Design.Grid == shown.Grid ? other : Qhd));
        }
    }

    [Fact]
    public void S25106_any_icon_let_go_over_any_free_cell_of_another_display_stands_there()
    {
        var random = new Random(25106);
        var (drops, off, moved) = (0, new List<string>(), 0);
        foreach (var other in Others)
        {
            for (var round = 0; round < 12; round++)
            {
                var view = Desk(Qhd, 0);
                var made = CellsOf(view.Design, Qhd);
                var clock = Cells(view.Design.Find("clock")!, view.Design.Grid);
                foreach (var (at, i) in Enumerable.Range(0, made.Count).Where(c => !made.Box(c).Overlaps(clock) && c / made.Rows < 12).OrderBy(_ => random.Next()).Take(14).Select((c, i) => (c, i)))
                {
                    var box = made.Box(at);
                    view.Add(Icon($"{i:00}.txt", view.Design.Grid, box.X, box.Y, Qhd));
                    view.Design.Widgets[^1].Rect = view.Design.Grid.Frac(box);
                }

                var world = new World(view, other);
                Change(world, _ => { });
                for (var drop = 0; drop < 4; drop++)
                {
                    var shown = world.On(0);
                    var cells = CellsOf(shown, other);
                    var before = Boxes(shown);
                    var target = Enumerable.Range(0, cells.Count).Where(c => before.Values.All(b => !b.Overlaps(cells.Box(c)))).OrderBy(_ => random.Next()).First();
                    var id = $"icon-{random.Next(0, 14):00}.txt";
                    var at = cells.Box(target);
                    Change(world, a => a.Find(id)!.Rect = a.Grid.Frac(at with { X = at.X + 1 }));
                    var after = Boxes(world.On(0));
                    drops++;

                    // The upright display has more rows than the view's own screen, so some have none there: the one beside it then.
                    var far = other.Height > Qhd.Height ? 1 : 0;
                    if (Math.Abs(after[id].X - at.X) > far * cells.StepX || Math.Abs(after[id].Y - at.Y) > far * cells.StepY)
                    {
                        off.Add($"{other.Width}x{other.Height} {id}: {target} got {cells.On(after[id])} of {cells.Rows} rows");
                    }

                    moved += after.Count(b => b.Key != id && b.Value != before[b.Key]);
                }
            }
        }

        Assert.True(off.Count == 0, $"{off.Count} of {drops} drops elsewhere: {string.Join("; ", off.Take(12))}");

        // One that is taken out of or put into a run of icons may shift the run there, its share of the room being another: less than one icon a drop.
        Assert.True(moved < drops, $"{moved} others moved in {drops} drops");
    }

    [Fact]
    public void S25104_another_space_set_while_a_smaller_display_shows_the_view_goes_back_to_the_places_it_had()
    {
        var view = Desk(Qhd, 30);
        var world = new World(view, Full);
        Change(world, _ => { });
        var before = Boxes(view.Design);
        Change(world, _ => view.IconSpacing = IconSpacing.Wide);
        Assert.NotEqual(before, Boxes(view.Design));
        Assert.DoesNotContain(null, Order(world.On(0), Full));
        Change(world, _ => view.IconSpacing = IconSpacing.Normal);
        Assert.Equal(before, Boxes(view.Design));
    }
}
