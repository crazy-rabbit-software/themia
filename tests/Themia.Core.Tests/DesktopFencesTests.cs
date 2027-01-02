using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>A fence's config as Core sees it, no module needed.</summary>
internal sealed class FenceFake : WidgetConfig, IHoldsDesktopItems
{
    public List<string> Items { get; set; } = [];

    public FenceRuleSet Rules { get; set; } = new();

    public HeadConfig Head { get; set; } = new() { RollUp = true };

    public int Scroll { get; set; }

    public DesktopSortBy? Sort { get; set; }

    public string Name { get; set; } = string.Empty;

    public FenceSource Source { get; set; }

    public FenceQuery Query { get; set; } = new();

    public DesktopIconLayout IconLayout { get; set; }

    public DesktopIconSize IconSize { get; set; }

    public Themia.Sdk.Items.ItemStyle Style { get; set; } = Themia.Sdk.Items.ItemStyle.Grid;

    public Themia.Sdk.Items.ItemDensity Density { get; set; }

    public string? TabId { get; set; }

    public string? TabColour { get; set; }

    public IReadOnlyList<IHoldsDesktopItems> Tabs { get; set; } = [];

    public int TabAt { get; set; }

    public void SetTabs(IReadOnlyList<IHoldsDesktopItems> others, int at) => (Tabs, TabAt) = (others, at);

    public override WidgetConfig Clone() => new FenceFake { Items = [.. Items], Rules = Rules.Clone(), Head = Head.Clone(), Scroll = Scroll, Sort = Sort, Name = Name, Source = Source, Query = Query.Clone(), IconLayout = IconLayout, IconSize = IconSize, Style = Style, Density = Density, TabId = TabId, TabColour = TabColour, Tabs = [.. Tabs.Select(t => (IHoldsDesktopItems)((FenceFake)t).Clone())], TabAt = TabAt };
}

/// <summary>[S-13000]..[S-13014] The fences' rules: membership, routing, the reconcile, making one, taking it away, load.</summary>
public sealed class DesktopFencesTests
{
    private const string Desk = @"C:\Users\a\Desktop\";

    private static readonly ScreenMetrics Screen = new(1000, 800);

    private static DesktopItem File(string name) => new(Desk + name, name, DesktopItemKind.File);

    private static WidgetInstance Icon(string name, FracRect rect) => new() { Id = Guid.NewGuid().ToString("n"), Config = new DeskIconFake { Item = Desk + name }, Rect = rect };

    private static WidgetInstance Fence(string id, params string[] names)
        => new() { Id = id, Config = new FenceFake { Items = [.. names.Select(n => Desk + n)] }, Rect = new FracRect(0.5, 0.1, 0.3, 0.3) };

    private static FenceFake F(WidgetInstance fence) => (FenceFake)fence.Config;

    private sealed class OtherConfig : WidgetConfig
    {
        public override WidgetConfig Clone() => new OtherConfig();
    }

    private static bool Overlaps(FracRect a, FracRect b)
        => a.X < b.X + b.W - 1e-9 && b.X < a.X + a.W - 1e-9 && a.Y < b.Y + b.H - 1e-9 && b.Y < a.Y + a.H - 1e-9;

    private static WidgetInstance Create(DesktopItem item, FracRect rect) => new() { Id = Guid.NewGuid().ToString("n"), Config = new DeskIconFake { Item = item.Key }, Rect = rect };

    /// <summary>[S-13042] A new icon for a key, as the host makes one for an item put into a fence.</summary>
    private static WidgetInstance Make(string key) => new() { Id = Guid.NewGuid().ToString("n"), Config = new DeskIconFake { Item = key }, Rect = new FracRect(0, 0, 0, 0) };

    /// <summary>[S-13042] The free icons: item widgets no fence holds.</summary>
    private static IEnumerable<string> FreeKeys(ViewState view) => DesktopViews.Free(view).Select(k => k.Replace(Desk, string.Empty, StringComparison.Ordinal)).Order();

    private static IEnumerable<string> Names(WidgetInstance fence) => F(fence).Items.Select(k => k.Replace(Desk, string.Empty, StringComparison.Ordinal));

    // ---- membership ([S-13001]) -------------------------------------------------------------------------------------

    [Fact]
    public void S13001_a_fences_items_are_shown_on_its_view_and_never_laid_free_there()
    {
        var home = ViewState.Create("Home");
        home.Add(Fence("f", "a.txt"));
        home.Add(Icon("b.txt", new FracRect(0, 0, 0.09, 0.125)));

        Assert.Equal([Desk + "a.txt", Desk + "b.txt"], DesktopViews.Shown(home).Order());
        Assert.Equal([Desk + "b.txt"], DesktopViews.Free(home));
        var state = new AppState { Views = [home], ActiveViewId = home.Id };
        state.Desktop.Known = [Desk + "a.txt", Desk + "b.txt"];
        Assert.Null(DesktopReconcile.Fill(state, [File("a.txt"), File("b.txt")]));
    }

    [Fact]
    public void S13005_items_moved_into_a_fence_leave_the_free_desktop_and_other_fences_of_that_view_only()
    {
        var home = ViewState.Create("Home");
        var work = ViewState.Create("Work");
        var target = Fence("f", "x.txt", "y.txt");
        var other = Fence("g", "b.txt");
        home.AddRange([target, other, Icon("a.txt", new FracRect(0, 0, 0.09, 0.125))]);
        work.Add(Icon("a.txt", new FracRect(0, 0, 0.09, 0.125)));

        var added = DesktopFences.MoveIn(home.Design, "f", [Desk + "a.txt", Desk + "b.txt"], 1, Make);

        Assert.Equal(2, added);
        Assert.Equal(["x.txt", "a.txt", "b.txt", "y.txt"], Names(target));
        Assert.Empty(Names(other));
        Assert.Empty(FreeKeys(home));

        // [S-13042] The free icon is the fence's now (kept, laid on its cell); one with none got one.
        Assert.Equal(2, home.Widgets.Count(w => w.Config is IDesktopItemConfig));

        // Another view keeps its own free icon: a fence lives on one view.
        Assert.Equal(["a.txt"], FreeKeys(work));
    }

    [Fact]
    public void S13005_a_move_inside_a_fence_lands_where_it_was_pointed_at()
    {
        var home = ViewState.Create("Home");
        var fence = Fence("f", "a", "b", "c", "d");
        home.Add(fence);

        // "a" dropped before "d" (index 3 of the order as shown): it goes between c and d.
        Assert.Equal(0, DesktopFences.MoveIn(home.Design, "f", [Desk + "a"], 3, Make));
        Assert.Equal(["b", "c", "a", "d"], Names(fence));

        // To the end, and to the front.
        DesktopFences.MoveIn(home.Design, "f", [Desk + "b"], 99, Make);
        Assert.Equal(["c", "a", "d", "b"], Names(fence));
        DesktopFences.MoveIn(home.Design, "f", [Desk + "d"], -5, Make);
        Assert.Equal(["d", "c", "a", "b"], Names(fence));
    }

    [Fact]
    public void S13005_a_move_into_a_fence_that_is_not_on_the_view_changes_nothing()
    {
        var home = ViewState.Create("Home");
        home.Add(Icon("a.txt", new FracRect(0, 0, 0.09, 0.125)));

        Assert.Equal(0, DesktopFences.MoveIn(home.Design, "nope", [Desk + "a.txt"], 0));
        Assert.Equal(["a.txt"], FreeKeys(home));
    }

    // ---- out of a fence ([S-13006], [S-13009]) ----------------------------------------------------------------------

    [Fact]
    public void S13006_items_taken_out_of_a_fence_arrive_free_at_the_drop_point_on_the_grid()
    {
        var home = ViewState.Create("Home");
        var fence = Fence("f", "a.txt", "b.txt");
        home.Add(fence);

        var left = DesktopFences.TakeOut(home, [Desk + "a.txt"]);
        var unplaced = DesktopFences.LayFree(home.Design, [File("a.txt")], 0.2, 0.5, Screen, (90, 100), Create);

        Assert.Equal([Desk + "a.txt"], left);
        Assert.Empty(unplaced);
        Assert.Equal(["b.txt"], Names(fence));
        var icon = Assert.Single(home.Design.Widgets, w => w.Config is IDesktopItemConfig);

        // [S-11876] Centred on the point on the grid: its box round (200, 400) DIPs.
        Assert.InRange((icon.Rect.X + (icon.Rect.W / 2)) * Screen.Width, 190, 210);
        Assert.InRange((icon.Rect.Y + (icon.Rect.H / 2)) * Screen.Height, 390, 410);
        Assert.False(Overlaps(icon.Rect, fence.Rect));
    }

    [Fact]
    public void S13009_put_back_lays_the_items_at_the_free_spots_nearest_where_the_fence_stood_none_on_another()
    {
        var home = ViewState.Create("Home");
        var fence = Fence("f", "a.txt", "b.txt", "c.txt");
        home.Add(fence);
        var wall = new WidgetInstance { Id = "clock", Config = new OtherConfig(), Rect = new FracRect(0, 0, 0.45, 1) };
        home.Add(wall);
        home.Remove(fence.Id);

        var unplaced = DesktopFences.LayFree(home.Design, [File("a.txt"), File("b.txt"), File("c.txt")], fence.X + 0.045, fence.Y + 0.0625, Screen, (90, 100), Create);

        Assert.Empty(unplaced);
        var icons = home.Design.Widgets.Where(w => w.Config is IDesktopItemConfig).ToList();
        Assert.Equal(3, icons.Count);
        Assert.All(icons, i => Assert.False(Overlaps(i.Rect, wall.Rect)));
        Assert.All(icons, i => Assert.True(i.Rect.X >= 0.45 - 1e-9));
        for (var i = 0; i < icons.Count; i++)
        {
            for (var j = i + 1; j < icons.Count; j++)
            {
                Assert.False(Overlaps(icons[i].Rect, icons[j].Rect));
            }
        }
    }

    // ---- making one ([S-13007], [S-13008]) --------------------------------------------------------------------------

    [Fact]
    public void S13007_a_drawn_rectangle_becomes_whole_grid_cells_at_least_the_kinds_minimum()
    {
        var drawn = new FracRect(0.1234, 0.2345, 0.2001, 0.0101);

        var rect = DesktopFences.FromRect(drawn, new SizeDip(120, 140), Screen)!.Value;

        var (cols, rows) = GridGeometry.GridDims(Screen);
        Assert.Equal(Math.Round(rect.X * cols), rect.X * cols, 6);
        Assert.Equal(Math.Round(rect.Y * rows), rect.Y * rows, 6);
        Assert.Equal(Math.Round(rect.W * cols), rect.W * cols, 6);
        Assert.Equal(Math.Round(rect.H * rows), rect.H * rows, 6);
        Assert.True(rect.X <= drawn.X && rect.Y <= drawn.Y);
        Assert.True(rect.W >= drawn.W && rect.H * Screen.Height >= 140 - 1e-6);
        Assert.Null(DesktopFences.FromRect(drawn, new SizeDip(120, 140), new ScreenMetrics(0, 0)));
    }

    /// <summary>A view of <see cref="Screen"/> with an icon of <see cref="Box"/> at each grid place (its corner in boxes).</summary>
    private static ViewState Desktop(params (string Name, double Col, double Row)[] icons)
    {
        var view = ViewState.Create("Home", GridGeometry.GridDims(Screen));
        foreach (var (name, col, row) in icons)
        {
            view.Add(Icon(name, GridBoxes.OnLines(new FracRect(Edge.X + (col * Box.W), Edge.Y + (row * Box.H), Box.W, Box.H), view.Arrangement.Grid)));
        }

        return view;
    }

    private static readonly (double W, double H) Box = FenceCells.Box(new FenceFake(), Screen);

    private static readonly (double X, double Y) Edge = (1.0 / GridGeometry.GridDims(Screen).Cols, 1.0 / GridGeometry.GridDims(Screen).Rows);

    /// <summary>The fence the menu makes of <paramref name="names"/>, opened on the first: put on the view and laid, as the host does.</summary>
    private static WidgetInstance MakeOf(ViewState view, params string[] names)
    {
        var keys = names.Select(n => Desk + n).ToList();
        var fence = new WidgetInstance { Id = "made", Config = new FenceFake(), Rect = default };
        fence.Rect = DesktopFences.RoundSelection(view.Arrangement, keys, keys[0], (0.5, 0.5), F(fence), WidgetGround.Card, Screen)!.Value;
        var ordered = DesktopFences.AsTheyStand(view.Arrangement, keys);
        view.Add(fence);
        DesktopFences.MoveIn(view.Arrangement, fence.Id, ordered, 0);
        DesktopFences.StepAside(view.Arrangement, fence.Id, Screen);
        DesktopFences.Lay(view.Arrangement, Screen);
        return view.Arrangement.Find("made")!;
    }

    private static IEnumerable<string> Under(ViewState view, WidgetInstance fence)
        => DesktopFences.FreeIcons(view.Arrangement).Where(w => Lattice.Overlaps(w.Rect, fence.Rect)).Select(w => ((DeskIconFake)w.Config).Item);

    private static int Hidden(WidgetInstance fence) => FenceCells.Of(fence.Rect, F(fence), Screen).MaxScroll(F(fence).Items.Count);

    [Fact]
    public void S24965_a_fence_of_icons_far_apart_stands_by_the_one_clicked_and_covers_none_of_the_others()
    {
        var view = Desktop(("a", 0, 0), ("b", 1, 0), ("c", 2, 0), ("d", 0, 1), ("e", 4, 3), ("far", 9, 5));

        var fence = MakeOf(view, "far", "a");

        Assert.Equal(["a", "far"], Names(fence));
        Assert.Empty(Under(view, fence));
        Assert.Equal(0, Hidden(fence));
        Assert.True(fence.Rect.X > 0.5 && fence.Rect.Y > 0.4, $"{fence.Rect}");
        Assert.Equal(["b", "c", "d", "e"], FreeKeys(view));
    }

    [Fact]
    public void S24965_a_fence_of_a_column_in_a_full_row_of_columns_stands_clear_of_its_neighbours()
    {
        var view = Desktop(("a", 0, 0), ("b", 0, 1), ("c", 0, 2), ("x", 1, 0), ("y", 1, 1), ("z", 1, 2));

        var fence = MakeOf(view, "a", "b", "c");

        Assert.Equal(["a", "b", "c"], Names(fence));
        Assert.Empty(Under(view, fence));
        Assert.Equal(0, Hidden(fence));
    }

    [Fact]
    public void S24965_a_block_of_icons_keeps_its_picture_and_its_place()
    {
        var view = Desktop(("a", 3, 2), ("b", 4, 2), ("c", 3, 3), ("d", 4, 3));
        var was = view.Arrangement.Widgets.ToDictionary(w => ((DeskIconFake)w.Config).Item, w => w.Rect);

        // The desktop's own order runs down the columns.
        var fence = MakeOf(view, "a", "c", "b", "d");

        Assert.Equal(["a", "b", "c", "d"], Names(fence));
        foreach (var icon in view.Arrangement.Widgets.Where(w => w.Config is DeskIconFake))
        {
            var before = was[((DeskIconFake)icon.Config).Item];
            Assert.True(Math.Abs(icon.Rect.X - before.X) < 0.02 && Math.Abs(icon.Rect.Y - before.Y) < 0.03, $"{before} -> {icon.Rect}");
        }
    }

    [Fact]
    public void S24965_icons_of_another_fence_make_one_large_enough_for_them()
    {
        var view = Desktop(("free", 0, 0));
        view.Add(Fence("old", "a", "b", "c"));
        view.AddRange([Icon("a", default), Icon("b", default), Icon("c", default)]);
        DesktopFences.Lay(view.Arrangement, Screen);

        var fence = MakeOf(view, "a", "b");

        Assert.Equal(["a", "b"], Names(fence));
        Assert.Equal(["c"], Names(view.Arrangement.Find("old")!));
        Assert.Equal(0, Hidden(fence));
        Assert.False(Overlaps(fence.Rect, view.Arrangement.Find("old")!.Rect));
    }

    [Fact]
    public void S24965_a_cell_to_spare_keeps_every_icon_in_view_where_a_scaled_view_takes_one_back()
    {
        var view = Desktop(("a", 0, 0), ("b", 1, 0), ("c", 2, 0));
        var keys = new[] { Desk + "a", Desk + "b", Desk + "c" };
        var config = new FenceFake();
        var (cols, rows) = (view.Arrangement.Grid.Cols, view.Arrangement.Grid.Rows);

        var rect = DesktopFences.RoundSelection(view.Arrangement, keys, keys[0], (0.5, 0.5), config, WidgetGround.Card, Screen, spare: 1)!.Value;
        var smaller = rect with { W = rect.W - (1.0 / cols), H = rect.H - (1.0 / rows) };

        Assert.Equal(0, FenceCells.Of(smaller, config, Screen).MaxScroll(3));
    }

    [Fact]
    public void S24965_on_a_full_desktop_the_icons_under_the_fence_take_the_places_left()
    {
        var (across, down) = ((int)((1 - (2 * Edge.X)) / Box.W), (int)((1 - (2 * Edge.Y)) / Box.H));
        var names = Enumerable.Range(0, across * down).Select(i => ($"i{i}", (double)(i % across), (double)(i / across))).ToArray();
        var view = Desktop(names);

        var fence = MakeOf(view, [.. names.Take(across * 2).Select(n => n.Item1)]);

        Assert.Equal(across * 2, F(fence).Items.Count);
        Assert.Empty(Under(view, fence));
        var free = DesktopFences.FreeIcons(view.Arrangement);
        Assert.Equal(names.Length - (across * 2), free.Count);
        Assert.DoesNotContain(free, a => free.Any(b => !ReferenceEquals(a, b) && Overlaps(a.Rect, b.Rect)));
    }

    [Fact]
    public void S24965_no_icon_or_no_screen_makes_no_fence()
    {
        var view = Desktop(("a", 0, 0));
        Assert.Null(DesktopFences.RoundSelection(view.Arrangement, [], null, (0, 0), new FenceFake(), WidgetGround.Card, Screen));
        Assert.Null(DesktopFences.RoundSelection(view.Arrangement, [Desk + "a"], null, (0, 0), new FenceFake(), WidgetGround.Card, default));
    }

    // ---- rules ([S-13004]) ------------------------------------------------------------------------------------------

    [Fact]
    public void S13004_a_new_item_goes_to_the_first_fence_whose_rules_take_it()
    {
        var home = ViewState.Create("Home");
        var work = ViewState.Create("Work");
        var state = new AppState { Views = [home, work], ActiveViewId = home.Id };
        var pictures = Fence("pics");
        F(pictures).Rules.Types.Add(FenceFileType.Images);
        var anything = Fence("any");
        F(anything).Rules.NameContains = "photo";
        home.AddRange([pictures, anything]);

        var plan = DesktopReconcile.Plan(state, [File("holiday photo.jpg"), File("photo list.txt"), File("plain.txt")], []);
        DesktopReconcile.Apply(state, plan, Screen, _ => new SizeDip(90, 100), Create);

        // Home: the picture to the first matching fence, the list to the name rule's, the rest free.
        Assert.Equal(["holiday photo.jpg"], Names(pictures));
        Assert.Equal(["photo list.txt"], Names(anything));
        Assert.Equal(["plain.txt"], FreeKeys(home));

        Assert.Empty(work.Widgets);
    }

    [Fact]
    public void S13005_a_drop_on_a_fence_lands_there_whatever_its_rules_say()
    {
        var home = ViewState.Create("Home");
        var state = new AppState { Views = [home], ActiveViewId = home.Id };
        var target = Fence("target");
        var images = Fence("images");
        F(images).Rules.Types.Add(FenceFileType.Images);
        home.AddRange([images, target]);
        var plan = DesktopReconcile.Plan(state, [File("x.png")], []);

        DesktopReconcile.Apply(state, plan, Screen, _ => new SizeDip(90, 100), Create, [new DesktopLandingSpot(home.Id, null, null, Fence: "target")], _ => Screen);

        Assert.Equal(["x.png"], Names(target));
        Assert.Empty(Names(images));
        Assert.Empty(FreeKeys(home));
    }

    [Fact]
    public void S13004_a_drop_at_a_point_of_the_free_desktop_stays_free_there()
    {
        var home = ViewState.Create("Home");
        var state = new AppState { Views = [home], ActiveViewId = home.Id };
        var images = Fence("images");
        F(images).Rules.Types.Add(FenceFileType.Images);
        home.Add(images);

        DesktopReconcile.Apply(state, DesktopReconcile.Plan(state, [File("x.png")], []), Screen, _ => new SizeDip(90, 100), Create, [new DesktopLandingSpot(home.Id, 0.2, 0.5)], _ => Screen);

        Assert.Equal(["x.png"], FreeKeys(home));
        Assert.Empty(Names(images));
    }

    // ---- the reconcile ([S-13003]) ----------------------------------------------------------------------------------

    [Fact]
    public void S13003_a_rename_in_explorer_keeps_the_item_in_its_place_in_the_fence()
    {
        var home = ViewState.Create("Home");
        var state = new AppState { Views = [home], ActiveViewId = home.Id };
        var fence = Fence("f", "a.txt", "b.txt", "c.txt");
        home.Add(fence);
        state.Desktop.Known = [Desk + "a.txt", Desk + "b.txt", Desk + "c.txt"];

        var plan = DesktopReconcile.Plan(state, [File("a.txt"), File("B2.txt"), File("c.txt")], [(Desk + "b.txt", Desk + "B2.txt")]);
        Assert.True(plan.Changes(state));
        DesktopReconcile.Apply(state, plan, Screen, _ => new SizeDip(90, 100), Create);

        Assert.Equal(["a.txt", "B2.txt", "c.txt"], Names(fence));
        Assert.Empty(FreeKeys(home));
    }

    [Fact]
    public void S13003_an_item_deleted_in_explorer_leaves_its_fence_and_one_being_put_back_stays()
    {
        var home = ViewState.Create("Home");
        var state = new AppState { Views = [home], ActiveViewId = home.Id };
        var fence = Fence("f", "a.txt", "gone.txt", "back.txt");
        home.Add(fence);
        state.Desktop.Known = [Desk + "a.txt", Desk + "gone.txt", Desk + "back.txt"];
        var expected = new HashSet<string>([Desk + "back.txt"], DesktopItemKeys.Comparer);

        var plan = DesktopReconcile.Plan(state, [File("a.txt")], [], expected);
        DesktopReconcile.Apply(state, plan, Screen, _ => new SizeDip(90, 100), Create);

        Assert.Equal(["a.txt", "back.txt"], Names(fence));
        Assert.False(DesktopReconcile.Plan(state, [File("a.txt"), File("back.txt")], []).Changes(state));
    }

    [Fact]
    public void S21752_the_reconcile_never_throws_an_own_icon_out_of_its_fence()
    {
        var home = ViewState.Create("Home");
        var state = new AppState { Views = [home], ActiveViewId = home.Id };
        var fence = Fence("f", "a.txt", "gone.txt");
        var own = new DeskIconFake { Target = "https://example.com" };
        F(fence).Items.Insert(1, DesktopItemKeys.Of(own));
        home.Add(fence);
        home.Add(new WidgetInstance { Id = "own", Config = own, Rect = new FracRect(0, 0, 0.05, 0.1) });
        state.Desktop.Known = [Desk + "a.txt", Desk + "gone.txt"];

        var plan = DesktopReconcile.Plan(state, [File("a.txt")], []);
        DesktopReconcile.Apply(state, plan, Screen, _ => new SizeDip(90, 100), Create);

        Assert.Equal([Desk + "a.txt", DesktopItemKeys.Of(own)], F(fence).Items);
        Assert.Same(own, home.Find("own")!.Config);
        Assert.False(DesktopReconcile.Plan(state, [File("a.txt")], []).Changes(state));
    }

    [Fact]
    public void S21753_an_own_icon_let_go_of_moves_out_and_is_never_made_anew()
    {
        var home = ViewState.Create("Home");
        var fence = Fence("f");
        var own = new DeskIconFake { Target = "https://example.com" };
        F(fence).Items.Add(DesktopItemKeys.Of(own));
        home.Add(fence);
        home.Add(new WidgetInstance { Id = "own", Config = own, Rect = fence.Rect with { W = 0.05, H = 0.1 } });

        DesktopFences.LetGo(home.Design, [new DesktopItem(DesktopItemKeys.Of(own), "web", DesktopItemKind.File)], null, null, Screen, (90, 100), Create);

        Assert.Empty(F(fence).Items);
        Assert.Same(own, Assert.Single(home.Design.Widgets, w => w.Config is IDesktopItemConfig).Config);
        Assert.False(Overlaps(home.Design.Find("own")!.Rect, fence.Rect));
    }

    // ---- load ([S-13002]) -------------------------------------------------------------------------------------------

    [Fact]
    public void S13002_S13044_load_drops_bad_and_repeated_items_the_first_fence_wins_and_a_held_item_gets_its_icon()
    {
        var home = ViewState.Create("Home");
        var work = ViewState.Create("Work");
        var state = new AppState { Views = [home, work], ActiveViewId = home.Id };
        var first = Fence("f", "a.txt", "a.txt", "b.txt");
        F(first).Items.Add("   ");
        F(first).Items.Add("bad\u0001key");
        var second = Fence("g", "A.TXT", "c.txt");
        F(second).Sort = (DesktopSortBy)77;
        F(second).Rules.Extensions = ["PDF", "*.docx", "bad.ext", "pdf"];
        home.AddRange([first, second, Icon("c.txt", new FracRect(0, 0, 0.09, 0.125)), Icon("d.txt", new FracRect(0.2, 0, 0.09, 0.125))]);

        // Another view may hold the same item in a fence of its own.
        var elsewhere = Fence("h", "a.txt");
        work.Add(elsewhere);

        var repairs = DesktopFences.Repair(state);

        Assert.NotEmpty(repairs);
        Assert.Equal(["a.txt", "b.txt"], Names(first));
        Assert.Equal(["c.txt"], Names(second));
        Assert.Equal(["d.txt"], FreeKeys(home));

        Assert.Equal(["a.txt"], Names(elsewhere));
        Assert.Null(F(second).Sort);
        Assert.Equal([".pdf", ".docx"], F(second).Rules.Extensions);

        // Whole now: a second pass says nothing.
        Assert.Empty(DesktopFences.Repair(state));
    }
}
