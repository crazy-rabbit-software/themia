using System.Text.Json;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-20891] [S-20893] [S-20895] [S-20896] A view of real widgets shown on displays of other grids and edited there: what is
/// shown stands on that display's grid and stores nothing; an edit on a finer display lands exactly where it was made, one on a
/// coarser display changes the design box of the edited widget alone; the view stores one arrangement. The sweeps run what the host runs round a change (<see cref="World.Change"/>).
/// </summary>
public sealed partial class ScaledArrangementsTests
{
    internal static readonly WidgetId Clock = new("clock");
    internal static readonly WidgetId Notes = new("notes");
    private static readonly SizeDip IconCell = new(76, 86);

    internal static readonly ScreenMetrics Qhd = Screen(2560, 1440);
    internal static readonly ScreenMetrics Full = Screen(1920, 1080);

    private static readonly (int W, int H)[] Sizes =
        [(2560, 1440), (1920, 1080), (1536, 864), (1366, 768), (3440, 1440), (1080, 1920), (3840, 2160), (1920, 1200), (1280, 800), (2560, 1600)];

    /// <summary>A display of <paramref name="width"/> × <paramref name="height"/> DIPs, a taskbar of 48 at its foot.</summary>
    internal static ScreenMetrics Screen(double width, double height) => new(width, height) { Allowed = new FracRect(0, 0, 1, Math.Floor((height - 48) / 10) * 10 / height) };

    internal static ScreenMetrics Screen((int W, int H) size) => Screen(size.W, size.H);

    /// <summary>One view on one display or several, and what the host does round a change.</summary>
    internal sealed class World
    {
        public World(ViewState view, params ScreenMetrics[] displays)
        {
            State = new AppState { Views = [view], ActiveViewId = view.Id };
            Surfaces = [.. displays.Select((d, i) => new SurfaceMetrics(view.Id, d, 1, Settled: true) { Primary = i == 0 })];
        }

        public AppState State { get; }

        public ViewState View => State.Views[0];

        public List<SurfaceMetrics> Surfaces { get; set; }

        public ScaledArrangements Scaled { get; } = new();

        public Arrangement On(int display) => Scaled.On(View, new ArrangementMetrics(Surfaces[display].Screen, 1, Surfaces[display].Settled));

        public IReadOnlyList<(ViewState View, WrittenBack How)> Change(Action<Arrangement> edit, int display = 0, bool edits = true)
        {
            Scaled.Open(State, Surfaces);
            edit(Scaled.Edit(State, View, Surfaces[display]));
            Settle();
            var written = Scaled.Close(State, Surfaces, edits);
            if (written.Count > 0)
            {
                Settle();
            }

            Scaled.Drop();
            Refresh();
            Assert.Empty(View.CheckInvariants());
            return written;
        }

        public void Settle()
        {
            GridSettle.Apply(State, Surfaces);
            WorkAreaSettle.Apply(State, Surfaces, Scaled.Edited);
            DesktopFences.Lay(View.Arrangement, ArrangementScreens.Of(View.Arrangement, Surfaces).Screen);
        }

        public void Refresh() => Scaled.Refresh(State, Surfaces);
    }

    internal static CellBox Cells(WidgetInstance widget, GridSpace grid)
    {
        var (box, whole) = GridBoxes.Cells(widget.Rect, grid);
        Check.True(whole, $"{widget.Id} is off the cells of {grid}: {widget.Rect}");
        return box;
    }

    internal static Dictionary<string, CellBox> Boxes(Arrangement arrangement) => arrangement.Widgets.ToDictionary(w => w.Id, w => Cells(w, arrangement.Grid), StringComparer.Ordinal);

    internal static WidgetInstance Card(WidgetId kind, string id, GridSpace grid, CellBox box)
    {
        var widget = WidgetInstance.Create(kind, grid.Frac(box));
        widget.Id = id;
        return widget;
    }

    internal static WidgetInstance Icon(string name, GridSpace grid, int x, int y, ScreenMetrics screen)
    {
        var (w, h) = DesktopGrid.IconSize(IconCell, screen);
        var icon = Card(new WidgetId("desktopItem"), "icon-" + name, grid, new CellBox(x, y, grid.Col(w), grid.Row(h)));
        ((IDesktopItemConfig)icon.Config).Item = @"C:\Users\a\Desktop\" + name;
        return icon;
    }

    /// <summary>
    /// A view made on <paramref name="screen"/>: cards of three kinds laid apart or touching, some rolled up, two fences with
    /// items or none, a few free icons in columns; every box as the host would store it.
    /// </summary>
    private static ViewState Random(Random random, ScreenMetrics screen, bool fences = true, bool icons = true, int more = 0)
    {
        var made = ScaleScreen.Of(screen);
        var grid = made.Grid;
        var view = ViewState.Create("Desk", grid, made.Area);
        var taken = new List<CellBox>();
        CellBox? Room(int w, int h)
        {
            for (var i = 0; i < 40; i++)
            {
                var near = taken.Count > 0 && random.Next(2) == 0 ? taken[random.Next(taken.Count)] : (CellBox?)null;
                var box = near is { } by
                    ? random.Next(2) == 0 ? new CellBox(by.Right, by.Y, w, h) : new CellBox(by.X, by.Bottom, w, h)
                    : new CellBox(random.Next(Math.Max(1, made.Area.Cols - w)), random.Next(Math.Max(1, made.Area.Rows - h)), w, h);
                if (box.Right <= made.Area.Cols && box.Bottom <= made.Area.Rows && !taken.Exists(t => t.Overlaps(box)))
                {
                    taken.Add(box);
                    return box;
                }
            }

            return null;
        }

        for (var i = 0; i < 2 + (more / 3) + random.Next(6); i++)
        {
            var kind = random.Next(3) switch { 0 => Clock, 1 => Notes, _ => new WidgetId("header") };
            if (Room(8 + random.Next(28), 6 + random.Next(24)) is { } box)
            {
                var card = Card(kind, $"card-{i}", grid, box);
                if (kind == Notes && random.Next(3) == 0)
                {
                    RollUps.Roll(((IHeaded)card.Config).Head, true);
                }

                view.Add(card);
            }
        }

        for (var i = 0; fences && i < random.Next(3); i++)
        {
            var fence = WidgetInstance.Create(new WidgetId("fence"), new FracRect(0, 0, 0.1, 0.1));
            fence.Id = $"fence-{i}";
            var asked = new CellBox(0, 0, 20 + random.Next(24), 16 + random.Next(20));

            // Made on whole icon boxes, or of a size the user gave it since.
            var laid = random.Next(2) == 0 ? asked : GridBoxes.Cells(FenceCells.Boxed(grid.Frac(asked), screen, (IHoldsDesktopItems)fence.Config), grid).Box;
            if (Room(laid.W, laid.H) is not { } box)
            {
                continue;
            }

            fence.Rect = grid.Frac(box);
            view.Add(fence);
            for (var k = 0; k < random.Next(5); k++)
            {
                var held = Icon($"held-{i}-{k}", grid, 0, 0, screen);
                view.Add(held);
                ((IHoldsDesktopItems)fence.Config).Items.Add(((IDesktopItemConfig)held.Config).Item);
            }
        }

        var (iconW, iconH) = DesktopGrid.IconSize(IconCell, screen);
        for (var i = 0; icons && i < more + random.Next(8); i++)
        {
            if (Room(grid.Col(iconW), grid.Row(iconH)) is { } box)
            {
                view.Add(Icon($"{i}", grid, box.X, box.Y, screen));
            }
        }

        DesktopFences.Lay(view.Design, screen);
        return view;
    }

    private static bool Held(ViewState view, WidgetInstance widget) => widget.Config is IDesktopItemConfig { Item: var item } && DesktopFences.Held(view).Contains(item);

    [Fact]
    public void S20891_a_view_shown_on_any_other_display_stands_inside_it_on_its_cells_and_stores_nothing()
    {
        var random = new Random(20891);
        for (var run = 0; run < 400; run++)
        {
            var (mw, mh) = Sizes[random.Next(Sizes.Length)];
            var (tw, th) = Sizes[random.Next(Sizes.Length)];
            var world = new World(Random(random, Screen(mw, mh)), Screen(tw, th));
            var before = JsonSerializer.Serialize(world.State, StateJson.AppState);

            var shown = world.On(0);
            var boxes = Boxes(shown);
            var area = ScaleScreen.Of(world.Surfaces[0].Screen).Area;
            foreach (var widget in shown.Widgets.Where(w => !Held(world.View, w)))
            {
                var stands = GridBoxes.Cells(FenceCells.Standing(widget, shown.Grid), shown.Grid).Box;
                Check.True(stands.X >= 0 && stands.Y >= 0 && stands.Right <= area.Cols && stands.Bottom <= area.Rows, $"run {run}: {mw}x{mh} to {tw}x{th}: {widget.Id} at {stands} leaves {area}");
            }

            // What the host runs after any change finds nothing to do there, and nothing is stored.
            Assert.Empty(world.Change(_ => { }));
            Assert.Equal(boxes, Boxes(world.On(0)));
            Assert.Equal(before, JsonSerializer.Serialize(world.State, StateJson.AppState));
        }
    }

    [Fact]
    public void S20895_an_edit_on_a_finer_display_lands_exactly_there_and_moves_nothing_else_there()
    {
        var random = new Random(20895);
        for (var run = 0; run < 600; run++)
        {
            var (made, there) = (Screen(Sizes[random.Next(Sizes.Length)]), Screen(Sizes[random.Next(Sizes.Length)]));
            var world = new World(Random(random, made), there);
            if (Coarser(world) || world.View.Widgets.Count == 0)
            {
                continue;
            }

            Dictionary<string, CellBox> after = [];
            string? edited = null;
            var before = Boxes(world.On(0));
            world.Change(on =>
            {
                edited = Edit(random, on, there, run);
                DesktopFences.Lay(on, there);
                after = Boxes(on);
            });

            var now = Boxes(world.On(0));
            Assert.Equal(after, now);
            Assert.All(now, w => Check.True(!Untouched(w.Key, edited!) || !before.TryGetValue(w.Key, out var was) || was == w.Value, $"run {run}: {w.Key} moved with the edit of {edited}"));
        }
    }

    /// <summary>Whether the display is coarser than the view's design on an axis.</summary>
    private static bool Coarser(World world)
    {
        var (there, design) = (ScaleScreen.Of(world.Surfaces[0].Screen), world.View.Design);
        return there.Grid.Cols < design.Grid.Cols || there.Grid.Rows < design.Grid.Rows || there.Area.Cols < design.Area.Cols || there.Area.Rows < design.Area.Rows;
    }

    /// <summary>Whether an edit of <paramref name="edited"/> left widget <paramref name="id"/> alone: every other but the icons an edited fence lays.</summary>
    private static bool Untouched(string id, string edited)
        => id != edited && !(edited.StartsWith("fence", StringComparison.Ordinal) && id.StartsWith("icon-held", StringComparison.Ordinal));

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    [InlineData(25)]
    public void S20900_an_edit_on_a_coarser_display_changes_the_design_box_of_the_edited_widget_alone(int more)
    {
        // Seen: one nudge on 1536 x 864 put the design on that display's grid, an icon from 1,73 to 27,128 on the main display.
        var random = new Random(20900 + more);
        var (near, others) = (new SortedDictionary<int, int>(), new SortedDictionary<int, int>());
        var over = 0;
        for (var run = 0; run < (more == 0 ? 600 : 120); run++)
        {
            var (made, there) = (Screen(Sizes[random.Next(Sizes.Length)]), Screen(Sizes[random.Next(Sizes.Length)]));
            var world = new World(Random(random, made, more: more), there, made);
            if (!Coarser(world) || world.View.Widgets.Count == 0)
            {
                continue;
            }

            for (var step = 0; step < 3; step++)
            {
                var (grid, area, design) = (world.View.Design.Grid, world.View.Design.Area, world.View.Design.Widgets.ToDictionary(w => w.Id, w => w.Rect, StringComparer.Ordinal));
                string? edited = null;
                CellBox? left = null;
                var before = Boxes(world.On(0));
                Dictionary<string, CellBox> after = [];
                world.Change(on =>
                {
                    edited = Edit(random, on, there, (run * 10) + step);
                    left = on.Find(edited) is { } widget ? Cells(widget, on.Grid) : null;
                    after = Boxes(on);
                });

                Assert.Equal((grid, area), (world.View.Design.Grid, world.View.Design.Area));
                foreach (var widget in world.View.Design.Widgets.Where(w => Untouched(w.Id, edited!)))
                {
                    Check.True(widget.Rect == design[widget.Id], $"run {run}.{step}: {widget.Id} moved in the design with the edit of {edited}");
                }

                var now = Boxes(world.On(0));
                foreach (var (id, box) in now.Where(n => Untouched(n.Key, edited!) && !n.Key.StartsWith("icon-held", StringComparison.Ordinal)))
                {
                    others[Off(box, before[id])] = others.GetValueOrDefault(Off(box, before[id])) + 1;
                }


                if (left is { } dropped)
                {
                    var shown = ScaleScreen.Of(there);
                    var missed = ScaledArrangementsDropTests.Missed(now[edited!], ArrangementScale.Reached(dropped, edited!.StartsWith("icon", StringComparison.Ordinal), shown), Boxes(world.View.Design)[edited!], ScaleScreen.Of(made), shown);
                    near[missed] = near.GetValueOrDefault(missed) + 1;
                    var stored = Boxes(world.View.Design);
                    over += stored.Count(w => Untouched(w.Key, edited!) && w.Key.StartsWith("icon", StringComparison.Ordinal) == edited!.StartsWith("icon", StringComparison.Ordinal) && w.Value.Overlaps(stored[edited!]) && !after[w.Key].Overlaps(dropped)) > 0 ? 1 : 0;
                }
            }
        }

        // Where it stands there: the drop or a cell beside it, nearly always; on a desk strewn with icons, dropped anywhere, mostly. What was
        // squeezed by it takes its own size and place again, and what it squeezes now gives way.
        var found = $"dropped: {string.Join(", ", near)}; others: {string.Join(", ", others)}; over another in the design alone: {over}";
        Assert.True(Within(near, 1) >= (more == 0 ? 0.98 : 0.85), found);
        Assert.True(Within(others, 1) >= (more == 25 ? 0.92 : 0.95), found);
        Assert.True(over <= 0.03 * near.Values.Sum(), found);

        static double Within(SortedDictionary<int, int> cells, int most) => cells.Where(c => c.Key <= most).Sum(c => c.Value) / (double)cells.Values.Sum();

        static int Off(CellBox a, CellBox b) => new[] { a.X - b.X, a.Y - b.Y, a.Right - b.Right, a.Bottom - b.Bottom }.Max(Math.Abs);
    }

    /// <summary>One edit as a gesture leaves it, on whole cells inside the display: a move, a resize, a widget placed, one deleted, a head rolled.</summary>
    private static string Edit(Random random, Arrangement on, ScreenMetrics screen, int serial)
    {
        var area = ScaleScreen.Of(screen).Area;
        var movable = on.Widgets.Where(w => !Held(on.View, w)).ToList();
        var widget = movable.Count > 0 ? movable[random.Next(movable.Count)] : null;
        var act = widget is null ? 2 : random.Next(7);
        if (act == 2)
        {
            var added = Card(Clock, $"new-{serial}", on.Grid, new CellBox(random.Next(area.Cols - 20), random.Next(area.Rows - 12), 20, 12));
            on.View.Add(added);
            return added.Id;
        }

        var stands = GridBoxes.Cells(FenceCells.Standing(widget!, on.Grid), on.Grid).Box;
        var box = Cells(widget!, on.Grid);
        if (act == 3)
        {
            on.View.Remove(widget!.Id);
            return widget.Id;
        }

        if (act == 4 && widget!.Config is IHeaded and not IHoldsDesktopItems)
        {
            RollUps.Roll(((IHeaded)widget.Config).Head, !RollUps.IsUp(widget.Config));
            return widget.Id;
        }

        if (act == 5 && widget!.Config is not IDesktopItemConfig && !RollUps.IsUp(widget.Config) && area.Cols - box.X >= 8 && area.Rows - box.Y >= 6)
        {
            widget.Rect = on.Grid.Frac(box with { W = Math.Clamp(box.W + random.Next(-3, 9), 8, area.Cols - box.X), H = Math.Clamp(box.H + random.Next(-3, 9), 6, area.Rows - box.Y) });
            return widget.Id;
        }

        if (act == 6 && widget!.Config is not IDesktopItemConfig && !RollUps.IsUp(widget.Config))
        {
            // Let go half over an edge, or half behind the taskbar.
            widget.Rect = on.Grid.Frac(random.Next(3) switch
            {
                0 => box with { X = -box.W / 2 },
                1 => box with { X = area.Cols - ((box.W + 1) / 2) },
                _ => box with { Y = area.Rows - ((box.H + 1) / 2) },
            });
            return widget.Id;
        }

        widget!.Rect = on.Grid.Frac(box with { X = random.Next(Math.Max(1, area.Cols - stands.W)), Y = random.Next(Math.Max(1, area.Rows - stands.H)) + box.Y - stands.Y });
        return widget.Id;
    }

    [Theory]
    [InlineData(false, 2, 1)]
    [InlineData(true, 5, 12)]
    public void S20893_an_arrangement_of_a_coarse_display_edited_on_a_finer_one_and_put_back_shows_on_the_coarse_one_as_before(bool icons, int percent, int farthest)
    {
        // [S-20906] Equal neighbours are equal on both, so now and then a line comes back a cell beside where it was, never more. An icon keeps
        // its size on every grid, so what is wedged between icons strewn among the cards may come back farther off, seldom.
        var random = new Random(20893);
        var (runs, off) = (600, new List<int>());
        for (var run = 0; run < runs; run++)
        {
            var view = Random(random, Full, fences: false, icons);
            var world = new World(view, Full);
            if (view.Widgets.Count == 0)
            {
                continue;
            }

            var made = Boxes(world.On(0));
            world.Surfaces = [world.Surfaces[0] with { Screen = Qhd }];
            var moved = view.Design.Widgets[random.Next(view.Design.Widgets.Count)].Id;
            FracRect was = default;
            world.Change(on =>
            {
                was = on.Find(moved)!.Rect;
                on.Find(moved)!.Rect = was with { X = 0 };
            });
            world.Change(on => on.Find(moved)!.Rect = was);
            world.Surfaces = [world.Surfaces[0] with { Screen = Full }];
            world.Refresh();

            var now = Boxes(world.On(0));
            var most = made.Max(pair => Math.Max(
                Math.Max(Math.Abs(now[pair.Key].X - pair.Value.X), Math.Abs(now[pair.Key].Y - pair.Value.Y)),
                Math.Max(Math.Abs(now[pair.Key].Right - pair.Value.Right), Math.Abs(now[pair.Key].Bottom - pair.Value.Bottom))));
            if (most > 0)
            {
                off.Add(most);
            }
        }

        Check.True(off.Count * 100 <= percent * runs && off.All(cells => cells <= farthest), $"{off.Count} of {runs} came back otherwise: {string.Join(", ", off)}");
    }

    [Fact]
    public void S20891_a_display_of_the_designs_grid_shows_the_design_itself_and_displays_of_one_size_share_one()
    {
        var world = new World(Random(new Random(1), Qhd), Qhd, Full, Full);

        Assert.Same(world.View.Design, world.On(0));
        Assert.NotSame(world.View.Design, world.On(1));
        Assert.Same(world.On(1), world.On(2));
        Assert.True(world.Scaled.IsScaled(world.On(1)));
    }

    [Fact]
    public void S20891_a_refresh_follows_the_design_in_place_and_drops_what_no_display_shows()
    {
        var world = new World(Random(new Random(2), Qhd), Qhd, Full);
        var shown = world.On(1);
        var cards = shown.Widgets.ToList();
        var first = world.View.Design.Widgets[0].Id;

        world.Change(on => on.Find(first)!.Rect = on.Find(first)!.Rect with { X = 0, Y = 0 });

        Assert.Same(shown, world.On(1));
        Assert.All(cards, card => Assert.Same(card, shown.Find(card.Id)));
        Assert.Equal((0, 0), (Boxes(shown)[first].X, Boxes(shown)[first].Y));

        world.Surfaces = [world.Surfaces[0]];
        world.Refresh();
        Assert.Empty(world.Scaled.Held);
    }

    [Fact]
    public void S20891_a_taskbar_that_hides_and_comes_back_moves_nothing_on_a_scaled_display()
    {
        var world = new World(Random(new Random(3), Qhd), Full);
        var before = Boxes(world.On(0));

        world.Surfaces = [world.Surfaces[0] with { Screen = new ScreenMetrics(1920, 1080) }];
        world.Refresh();

        Assert.Equal(before, Boxes(world.On(0)));
    }

    [Fact]
    public void S854_metrics_not_settled_yet_leave_no_narrower_area_behind()
    {
        var view = Random(new Random(3), Qhd);
        var alone = Boxes(new World(view, Full).On(0));
        var world = new World(view, Full);
        world.Surfaces = [world.Surfaces[0] with { Screen = new ScreenMetrics(1920, 1080) { Allowed = new FracRect(0, 0, 0.7, 0.5) }, Settled = false }];
        _ = world.On(0); // ignore: made on the provisional metrics

        world.Surfaces = [world.Surfaces[0] with { Screen = Full, Settled = true }];
        world.Refresh();

        Assert.Equal(alone, Boxes(world.On(0)));
    }

    [Fact]
    public void S20895_an_edit_on_a_display_of_the_designs_grid_is_stored_as_it_is_and_the_other_display_follows()
    {
        var view = ViewState.Create("Desk", ScaleScreen.Of(Qhd).Grid, ScaleScreen.Of(Qhd).Area);
        view.Add(Card(Clock, "a", view.Design.Grid, new CellBox(100, 20, 40, 20)));
        var world = new World(view, Qhd, Full);

        Assert.Empty(world.Change(on => on.Find("a")!.Rect = on.Grid.Frac(new CellBox(216, 20, 40, 20))));

        Assert.Equal(new CellBox(216, 20, 40, 20), Boxes(view.Design)["a"]);
        Assert.Equal(192, Boxes(world.On(1))["a"].Right);
    }

    [Fact]
    public void S20895_an_edit_on_a_coarser_display_keeps_the_finer_grid_and_the_lines_it_left_alone()
    {
        var view = ViewState.Create("Desk", ScaleScreen.Of(Qhd).Grid, ScaleScreen.Of(Qhd).Area);
        view.Add(Card(Clock, "a", view.Design.Grid, new CellBox(11, 13, 41, 21)));
        view.Add(Card(Clock, "b", view.Design.Grid, new CellBox(52, 13, 41, 21)));
        view.Add(Card(Clock, "c", view.Design.Grid, new CellBox(150, 80, 40, 20)));
        var world = new World(view, Full);

        var how = Assert.Single(world.Change(on => on.Find("c")!.Rect = on.Find("c")!.Rect with { X = on.Find("b")!.Rect.Right, Y = on.Find("b")!.Rect.Y })).How;

        Assert.Equal(WrittenBack.OnItsGrid, how);
        Assert.Equal(new GridSpace(256, 144), view.Design.Grid);
        var stored = Boxes(view.Design);
        Assert.Equal((new CellBox(11, 13, 41, 21), new CellBox(52, 13, 41, 21)), (stored["a"], stored["b"]));

        // It meets b in the design too, for it was dropped against it.
        Assert.Equal((93, 13), (stored["c"].X, stored["c"].Y));
    }

    [Fact]
    public void S20895_an_edit_on_a_finer_display_moves_the_design_to_its_grid()
    {
        var view = ViewState.Create("Desk", ScaleScreen.Of(Full).Grid, ScaleScreen.Of(Full).Area);
        view.Add(Card(Clock, "a", view.Design.Grid, new CellBox(10, 10, 40, 20)));
        view.Add(Card(Clock, "b", view.Design.Grid, new CellBox(100, 50, 40, 20)));
        var world = new World(view, Qhd);

        Assert.Equal(WrittenBack.OnThatGrid, Assert.Single(world.Change(on => on.Find("a")!.Rect = on.Grid.Frac(new CellBox(3, 5, 47, 23)))).How);

        Assert.Equal((ScaleScreen.Of(Qhd).Grid, ScaleScreen.Of(Qhd).Area), (view.Design.Grid, view.Design.Area));
        Assert.Equal(new CellBox(3, 5, 47, 23), Boxes(view.Design)["a"]);
        Assert.Same(view.Design, world.On(0));
    }

    [Fact]
    public void S20895_an_empty_view_is_made_on_the_display_its_first_widget_is_placed_on()
    {
        var view = ViewState.Create("Desk");
        var world = new World(view, Full);

        world.Change(on => on.View.Add(Card(Clock, "a", on.Grid, new CellBox(10, 10, 40, 20))));

        Assert.Equal(ScaleScreen.Of(Full).Grid, view.Design.Grid);
        Assert.Equal(new CellBox(10, 10, 40, 20), Boxes(view.Design)["a"]);
    }

    [Fact]
    public void S20895_an_edit_on_a_second_display_of_another_size_lands_there_and_the_view_still_stores_one()
    {
        var random = new Random(4);
        var world = new World(Random(random, Qhd), Screen(1366, 768), Full);
        var first = world.View.Design.Widgets[0].Id;

        world.Change(on => on.Find(first)!.Rect = on.Grid.Frac(new CellBox(7, 9, 31, 17)), display: 1);

        Assert.Equal(new CellBox(7, 9, 31, 17), Boxes(world.On(1))[first]);
        Assert.NotNull(JsonSerializer.SerializeToNode(world.State, StateJson.AppState)!["views"]![0]!["arrangement"]!["boxes"]);
    }

    [Fact]
    public void S20895_a_change_that_threw_leaves_nothing_open_and_an_unasked_move_is_named()
    {
        var world = new World(Random(new Random(5), Qhd), Full);
        var stored = Boxes(world.View.Design);
        world.Scaled.Open(world.State, world.Surfaces);
        Assert.NotSame(world.View.Design, world.View.Arrangement);
        world.View.Arrangement.Widgets[0].Rect = new FracRect(0, 0, 0.1, 0.1);
        world.Scaled.Drop();
        world.Refresh();
        Assert.Same(world.View.Design, world.View.Arrangement);
        Assert.Equal(stored, Boxes(world.View.Design));

        var marks = world.Scaled.Marks();
        Assert.Empty(world.Scaled.Moved(marks));
        world.On(0).Widgets[0].Rect = new FracRect(0, 0, 0.1, 0.1);
        Assert.Contains("'Desk' on 192 x 108", Assert.Single(world.Scaled.Moved(marks)), StringComparison.Ordinal);
    }

    [Fact]
    public void S5560_a_stand_in_given_on_a_scaled_display_is_recorded_on_the_design_and_one_the_user_moves_is_his_own()
    {
        var view = ViewState.Create("Home", ScaleScreen.Of(Qhd).Grid, ScaleScreen.Of(Qhd).Area);
        view.Add(Card(Clock, "a", view.Design.Grid, new CellBox(100, 20, 40, 20)));
        var away = ViewState.Create("Away", ScaleScreen.Of(Qhd).Grid);
        away.Add(Icon("x", away.Design.Grid, 5, 5, Qhd));
        var world = new World(view, Full);
        world.State.Views.Add(away);
        world.State.MonitorViews["main"] = view.Id;
        world.State.MonitorViews["gone"] = away.Id;
        var listing = new[] { new DesktopItem(@"C:\Users\a\Desktop\x", "x", DesktopItemKind.File) };
        DesktopDisplayPlan Plan() => DesktopDisplays.Plan(world.State, ["main"], [new DesktopShownView(world.On(0), world.Surfaces[0].Screen)], new DesktopShownView(world.On(0), world.Surfaces[0].Screen), listing, (IconCell.Width, IconCell.Height));

        var plan = Plan();
        Assert.Single(plan.Adds);
        world.Change(on => DesktopDisplays.Apply(world.State, plan, (IconCell.Width, IconCell.Height), (item, rect) =>
        {
            var icon = WidgetInstance.Create(new WidgetId("desktopItem"), rect);
            ((IDesktopItemConfig)icon.Config).Item = item.Key;
            return icon;
        }));

        var record = Assert.Single(world.State.Desktop.Fallbacks!);
        Assert.Equal((view.Design.Grid.Cols, view.Design.Grid.Rows, view.Design.Find(record.Widget)!.Rect), (record.Columns, record.Rows, record.Rect));
        Assert.Single(Plan().Kept);

        // Another widget edited: still a stand-in. The icon moved: the user's own.
        world.Change(on => on.Find("a")!.Rect = on.Grid.Frac(new CellBox(120, 60, 40, 20)));
        Assert.Single(Plan().Kept);
        world.Change(on => on.Find(record.Widget)!.Rect = on.Find(record.Widget)!.Rect with { X = 0.5 });
        Assert.Empty(Plan().Kept);
    }

    [Fact]
    public void S20891_the_ready_made_views_shown_on_common_displays_stand_apart_and_store_nothing()
    {
        var said = new List<string>();
        foreach (var made in AppState.CreateDefault().Views)
        {
            foreach (var (w, h) in Sizes.Append((1024, 600)).Append((640, 480)))
            {
                var world = new World(made, Screen(w, h));
                var before = JsonSerializer.Serialize(world.State, StateJson.AppState);
                var cells = Boxes(world.On(0));
                said.AddRange(from a in cells from b in cells where string.CompareOrdinal(a.Key, b.Key) < 0 && a.Value.Overlaps(b.Value) select $"{made.Name} {w}x{h}: {made.Find(a.Key)!.Kind.Value} {a.Value} over {made.Find(b.Key)!.Kind.Value} {b.Value}");
                var how = world.Change(_ => { });
                if (how.Count > 0 || before != JsonSerializer.Serialize(world.State, StateJson.AppState))
                {
                    said.Add($"{made.Name} {w}x{h}: stored {string.Join(",", how.Select(x => x.How))}; {string.Join("; ", cells.Select(c => (made.Find(c.Key)!.Kind.Value, c.Value, Boxes(world.On(0))[c.Key])).Where(c => c.Item2 != c.Item3))}");
                }
            }
        }

        Assert.True(said.Count == 0, string.Join(" | ", said));
    }

    [Fact]
    public void S20896_a_taskbar_that_comes_or_goes_on_a_display_of_the_designs_own_grid_stores_nothing_and_brings_the_widgets_in()
    {
        // Seen: a taskbar that arrived moved an icon and a tile in the stored view, with no undo step, and its going left them there.
        var bare = new ScreenMetrics(2560, 1440);
        var random = new Random(20896);
        for (var run = 0; run < 100; run++)
        {
            var world = new World(Random(random, bare), bare);
            var stored = JsonSerializer.Serialize(world.State, StateJson.AppState);
            var design = Boxes(world.On(0));
            Assert.Same(world.View.Design, world.On(0));

            world.Surfaces = [world.Surfaces[0] with { Screen = Qhd }];
            world.Refresh();
            Assert.Empty(world.Change(_ => { }));
            var shown = Boxes(world.On(0));
            Assert.All(world.On(0).Widgets.Where(w => !Held(world.View, w)), w => Check.True(GridBoxes.Cells(FenceCells.Standing(w, world.On(0).Grid), world.On(0).Grid).Box.Bottom <= 139, $"run {run}: {w.Id} is behind the taskbar"));
            Assert.Equal(stored, JsonSerializer.Serialize(world.State, StateJson.AppState));

            // It hides, and comes back: nothing moves ([S-19100]).
            world.Surfaces = [world.Surfaces[0] with { Screen = bare }];
            world.Refresh();
            Assert.Equal(shown, Boxes(world.On(0)));

            // The next start without it: the design again.
            var next = new World(world.View, bare);
            Assert.Same(world.View.Design, next.On(0));
            Assert.Equal(design, Boxes(next.On(0)));
            Assert.Equal(stored, JsonSerializer.Serialize(world.State, StateJson.AppState));
        }
    }

    [Fact]
    public void S20902_a_change_that_moves_no_widget_scales_nothing_again()
    {
        var random = new Random(20902);
        foreach (var screen in new[] { Full, new ScreenMetrics(3840, 2160) })
        {
            var world = new World(Random(random, Qhd), screen);
            _ = world.On(0);
            var solved = world.Scaled.Solved;
            Assert.True(solved > 0);

            var stored = Boxes(world.View.Design);
            for (var i = 0; i < 5; i++)
            {
                world.Change(on => on.View.Name = "Desk " + i);
                world.Refresh();
                _ = world.On(0);
            }

            Assert.Equal(solved, world.Scaled.Solved);
            Assert.Equal(stored, Boxes(world.View.Design));

            // A widget moved is worked out again.
            world.Change(on => on.Widgets[0].Rect = on.Grid.Frac(new CellBox(2, 2, 10, 10)));
            Assert.True(world.Scaled.Solved > solved || ReferenceEquals(world.On(0), world.View.Design)); // or its grid is the design's now
        }
    }

    [Fact]
    public void S20901_a_view_that_states_no_visible_area_states_it_with_the_first_edit_on_a_display_of_its_grid()
    {
        // Seen: a card flush on the main display's taskbar stood four rows over it on 1920 x 1080.
        var view = ViewState.Create("Desk", new GridSpace(256, 144));
        view.Add(Card(Clock, "flush", view.Design.Grid, new CellBox(100, 119, 40, 20)));
        var world = new World(view, Full, Qhd);
        var stored = JsonSerializer.Serialize(world.State, StateJson.AppState);

        // Shown, a change that moves nothing, one of the system's own: nothing.
        world.Change(_ => { });
        world.Change(on => on.View.Name = "Desk", display: 1);
        world.Change(on => on.Find("flush")!.Rect = on.Find("flush")!.Rect with { X = 0 }, display: 1, edits: false);
        world.Change(on => on.Find("flush")!.Rect = on.Grid.Frac(new CellBox(100, 119, 40, 20)), display: 1, edits: false);
        Assert.Equal(stored, JsonSerializer.Serialize(world.State, StateJson.AppState));
        Assert.Same(view.Design, world.On(1));

        // Made on the whole grid, as far as a display of another grid knows.
        Assert.Equal(99, Boxes(world.On(0))["flush"].Bottom);

        world.Change(on => on.Find("flush")!.Rect = on.Find("flush")!.Rect with { X = 0 }, display: 1);
        Assert.Equal(new GridSpace(256, 139), view.Design.KnownArea);
        Assert.Equal(new CellBox(0, 119, 40, 20), Boxes(view.Design)["flush"]);
        Assert.Equal(103, Boxes(world.On(0))["flush"].Bottom);
    }

    [Fact]
    public void S20901_a_start_before_the_dock_and_the_taskbar_are_up_stores_nothing_and_shows_right_once_they_are()
    {
        // Seen: 252 x 139 visible, learnt as 256 x 144 for good; a card flush on the dock at 212..252 was shown at 209..248.
        var view = ViewState.Create("Desk", new GridSpace(256, 144));
        view.Add(Card(Clock, "flush", view.Design.Grid, new CellBox(212, 100, 40, 39)));
        view.Add(Card(Clock, "a", view.Design.Grid, new CellBox(10, 10, 30, 20)));
        view.Add(Card(Clock, "b", view.Design.Grid, new CellBox(41, 10, 30, 20)));
        var (made, bare) = (Boxes(view.Design), new ScreenMetrics(2560, 1440));
        var docked = bare with { Allowed = new FracRect(0, 0, 252 / 256.0, 139 / 144.0) };
        var world = new World(view, bare);
        var stored = JsonSerializer.Serialize(world.State, StateJson.AppState);

        world.Change(_ => { });
        Assert.Equal(made, Boxes(world.On(0)));
        world.Surfaces = [world.Surfaces[0] with { Screen = docked }];
        world.Refresh();
        world.Change(_ => { });

        Assert.Equal(made, Boxes(world.On(0)));
        Assert.Equal(stored, JsonSerializer.Serialize(world.State, StateJson.AppState));
        world.Change(on => on.Find("a")!.Rect = on.Grid.Frac(new CellBox(10, 60, 30, 20)));
        Assert.Equal(new GridSpace(252, 139), view.Design.KnownArea);
    }

    [Fact]
    public void S20901_a_widget_out_of_reach_behind_the_taskbar_is_shown_slid_in_and_one_hung_over_it_stays()
    {
        var view = ViewState.Create("Desk", new GridSpace(256, 144));
        view.Add(Card(Clock, "hung", view.Design.Grid, new CellBox(10, 122, 40, 20)));
        var world = new World(view, Qhd);
        Assert.Same(view.Design, world.On(0));

        view = ViewState.Create("Desk", new GridSpace(256, 144));
        view.Add(Card(Clock, "lost", view.Design.Grid, new CellBox(10, 138, 40, 6)));
        view.Add(Icon("low", view.Design.Grid, 100, 134, Qhd));
        view.Add(Card(Clock, "a", view.Design.Grid, new CellBox(100, 20, 40, 20)));
        world = new World(view, Qhd);
        var stored = JsonSerializer.Serialize(world.State, StateJson.AppState);
        world.Change(_ => { });
        var shown = Boxes(world.On(0));
        Assert.Equal((135, 130, new CellBox(100, 20, 40, 20)), (shown["lost"].Y, shown["icon-low"].Y, shown["a"]));
        Assert.Equal(stored, JsonSerializer.Serialize(world.State, StateJson.AppState));

        // An edit of another leaves them there; one of them is stored where it is reached.
        world.Change(on => on.Find("a")!.Rect = on.Grid.Frac(new CellBox(30, 30, 40, 20)));
        Assert.Equal((138, 134, new CellBox(30, 30, 40, 20)), (Boxes(view.Design)["lost"].Y, Boxes(view.Design)["icon-low"].Y, Boxes(view.Design)["a"]));
        world.Change(on => on.Find("lost")!.Rect = on.Find("lost")!.Rect with { X = 0.5 });
        Assert.Equal(new CellBox(128, 135, 40, 6), Boxes(view.Design)["lost"]);
    }

    [Fact]
    public void S20900_a_card_pushed_over_the_taskbar_on_a_smaller_display_moves_no_neighbour_of_its_design_box()
    {
        // Seen: on 1366 x 768 a card pushed half over the taskbar; the settle of the main display slid it back in reach with the card that touched it, 32,123 to 32,120.
        var view = ViewState.Create("Desk", ScaleScreen.Of(Qhd).Grid, ScaleScreen.Of(Qhd).Area);
        view.Add(Card(Clock, "beside", view.Design.Grid, new CellBox(32, 123, 12, 7)));
        view.Add(Card(Clock, "a", view.Design.Grid, new CellBox(44, 80, 30, 10)));
        var world = new World(view, Screen(1366, 768), Qhd);
        for (var y = 60; y < 71; y++)
        {
            world.Change(on => on.Find("a")!.Rect = on.Grid.Frac(Boxes(on)["a"] with { X = Boxes(on)["beside"].Right, Y = y }));
            Assert.Equal(new CellBox(32, 123, 12, 7), Boxes(view.Design)["beside"]);
            var stands = Boxes(view.Design)["a"];
            Check.True(stands.Y <= 135, $"dropped at {y}: {stands} is out of reach on the main display");
            Assert.Same(view.Design, world.On(1));
        }
    }

    [Fact]
    public void S20896_a_display_that_settles_after_it_was_first_shown_stores_nothing()
    {
        // Seen: the ready-made Home on 640 x 480 took that display's grid, its meters moved off a taskbar the first metrics did not know.
        var said = new List<string>();
        foreach (var made in AppState.CreateDefault().Views)
        {
            foreach (var (w, h) in Sizes.Append((1024, 600)).Append((640, 480)))
            {
                var settled = Screen(w, h);
                var world = new World(made, settled);
                var before = JsonSerializer.Serialize(world.State, StateJson.AppState);
                world.Surfaces = [world.Surfaces[0] with { Screen = new ScreenMetrics(w, h), Settled = false }];
                _ = world.On(0); // ignore: made on the metrics before the first layout
                world.Surfaces = [world.Surfaces[0] with { Screen = settled, Settled = true }];

                var how = world.Change(_ => { });
                if (how.Count > 0 || before != JsonSerializer.Serialize(world.State, StateJson.AppState))
                {
                    said.Add($"{made.Name} {w}x{h}: {string.Join(",", how.Select(x => x.How))}");
                }
            }
        }

        Assert.True(said.Count == 0, string.Join(" | ", said));
    }
}
