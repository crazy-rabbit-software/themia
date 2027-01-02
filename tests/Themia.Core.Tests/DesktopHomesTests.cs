using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24950]..[S-24957] One desktop item, one view: where a new one appears, how it moves, what a deleted view leaves, and the old layouts.</summary>
public sealed class DesktopHomesTests
{
    private const string Desk = @"C:\Users\a\Desktop\";
    private static readonly ScreenMetrics Screen = new(1000, 800);
    private static readonly FracRect Here = new(0.3, 0.4, 0.09, 0.125);
    private static readonly FracRect There = new(0.6, 0.15, 0.09, 0.125);

    private readonly AppState _state = new();
    private readonly DesktopReturns _returns = new();
    private DesktopHomes? _homes;
    private List<DesktopItem> _listing = [];
    private List<string> _displays = ["main", "second"];

    private static DesktopItem File(string name) => new(Desk + name, name, DesktopItemKind.File);

    private static WidgetInstance Icon(string name, FracRect rect) => new() { Id = Guid.NewGuid().ToString("n"), Config = new DeskIconFake { Item = Desk + name }, Rect = rect };

    private static WidgetInstance Fence(string id, FenceSource source = FenceSource.Held, FenceRuleSet? rules = null, params string[] items)
        => new() { Id = id, Config = new FenceFake { Source = source, Rules = rules ?? new FenceRuleSet(), Items = [.. items.Select(i => Desk + i)] }, Rect = new FracRect(0.5, 0.1, 0.3, 0.3) };

    private static FenceRuleSet Images => new() { Types = [FenceFileType.Images] };

    /// <summary>Views a, b, c…; the first on the main display, the second on the other.</summary>
    private void Views(params string[] ids)
    {
        foreach (var id in ids)
        {
            var view = ViewState.Create(id, GridGeometry.GridDims(Screen));
            view.Id = id;
            _state.Views.Add(view);
        }

        _state.ActiveViewId = ids[0];
        _state.MonitorViews["main"] = ids[0];
        _state.MonitorViews["second"] = ids[Math.Min(1, ids.Length - 1)];
    }

    private ViewState View(string id) => _state.FindView(id)!;

    /// <summary>A change and what follows it, in the order the host runs them (<c>AppHost.Mutate</c>).</summary>
    private void Do(Action change)
    {
        change();
        _ = DesktopHomes.Follow(_state, _homes, DesktopViews.ForArrivals(_state, _displays).Id);
        foreach (var (layout, keys) in DesktopFences.Collect(_state, _listing, Made))
        {
            _ = DesktopFences.LetGo(layout, [.. keys.Select(k => File(DesktopItemKeys.FallbackName(k)))], null, null, Screen, (90, 100), (item, rect) => Icon(item.Name, rect));
        }

        if (DesktopReconcile.Fill(_state, _listing) is { } plan)
        {
            Apply(plan);
        }

        Assert.False(DesktopHomes.Doubled(_state));
        Assert.All(_state.Views, v => Assert.Equal(v.Widgets.Count(w => w.Config is IDesktopItemConfig { Item.Length: > 0 }), DesktopViews.Shown(v).Count));
        _homes = DesktopHomes.Of(_state);
    }

    private WidgetInstance? Made(string key) => DesktopViews.Take(_state, key) ?? new WidgetInstance { Id = Guid.NewGuid().ToString("n"), Config = new DeskIconFake { Item = key }, Rect = default };

    private void Apply(DesktopPlan plan, params DesktopLandingSpot?[] spots)
        => DesktopReconcile.Apply(_state, plan, Screen, _ => new SizeDip(90, 100), (item, rect) => Icon(item.Name, rect), spots, null,
            DesktopViews.ForArrivals(_state, _displays).Id, key => _homes?.Of(_state, key, _displays), _returns);

    /// <summary>A read of the desktop: these files are on it now.</summary>
    private void Read(string[] names, (string Old, string New)[]? renames = null, DesktopLandingSpot? spot = null, string? deleted = null)
    {
        _listing = [.. names.Select(File)];
        var plan = DesktopReconcile.Plan(_state, _listing, [.. (renames ?? []).Select(r => (Desk + r.Old, Desk + r.New))], null, _returns);
        _returns.Note(_state, plan, deleted is null ? null : new HashSet<string>([Desk + deleted]));
        Do(() => Apply(plan, spot));
        _returns.Done(plan);
        Assert.Null(DesktopReconcile.Fill(_state, _listing));
    }

    private string? Home(string name)
    {
        var at = _state.Views.Where(v => DesktopViews.ShowsItem(v, Desk + name)).Select(v => v.Id).ToList();
        Assert.True(at.Count <= 1, $"{name} is on {string.Join(", ", at)}");
        return at.FirstOrDefault();
    }

    private WidgetInstance IconOf(string name)
        => Assert.Single(_state.Views.SelectMany(v => v.Arrangement.Widgets), w => w.Config is IDesktopItemConfig c && c.Item == Desk + name);

    private IReadOnlyList<string> Held(string fence)
        => [.. DesktopFences.Find(_state, fence)!.Value.Fence.Fence.Items.Select(k => k.Replace(Desk, string.Empty, StringComparison.Ordinal))];

    // ---- where a new one appears -----------------------------------------------------------------------------------

    [Fact]
    public void S24952_a_new_file_appears_on_the_view_of_the_main_display_alone()
    {
        Views("a", "b", "c");
        _state.MonitorViews["main"] = "c";

        Read(["new.txt"]);
        Assert.Equal("c", Home("new.txt"));

        // While Themia was closed, or read for the first time: the same.
        Read(["new.txt", "closed.txt"]);
        Assert.Equal("c", Home("closed.txt"));
    }

    [Fact]
    public void S24952_with_the_main_display_off_or_without_icons_it_appears_where_icons_are_seen()
    {
        Views("a", "b");

        // Themia is off on the main display: it is none of its displays.
        _displays = ["second"];
        Assert.Equal("b", DesktopViews.ForArrivals(_state, _displays).Id);

        _displays = ["main", "second"];
        DesktopViews.ShowIcons(_state, "main", on: false);
        Assert.Equal("b", DesktopViews.ForArrivals(_state, _displays).Id);

        // Shown nowhere: the main display's all the same, and with no display the active view.
        DesktopViews.ShowIcons(_state, "second", on: false);
        Assert.Equal("a", DesktopViews.ForArrivals(_state, _displays).Id);
        Assert.Equal("a", DesktopViews.ForArrivals(_state, []).Id);
    }

    [Fact]
    public void S24952_a_drop_on_another_display_lands_on_its_view()
    {
        Views("a", "b");
        Read(["photo.jpg"], spot: new DesktopLandingSpot("b", 0.5, 0.5));
        Assert.Equal("b", Home("photo.jpg"));
    }

    [Fact]
    public void S24953_a_fence_whose_rules_name_a_new_file_takes_it_on_any_view_and_one_of_all_files_only_on_its_own()
    {
        Views("a", "b", "c");
        View("b").Add(Fence("pictures", rules: Images));
        View("c").Add(Fence("all", rules: new FenceRuleSet { Everything = true }));

        Read(["a.png", "b.txt"]);
        Assert.Equal(["a.png"], Held("pictures"));
        Assert.Equal("a", Home("b.txt"));
        Assert.Empty(Held("all"));

        // The main display shows that fence's view: everything that comes is its own, its own fence before another view's.
        _state.MonitorViews["main"] = "c";
        Read(["a.png", "b.txt", "c.png"]);
        Assert.Equal(["c.png"], Held("all"));
    }

    // ---- moving ---------------------------------------------------------------------------------------------------

    [Fact]
    public void S24951_an_icon_that_joins_a_view_leaves_the_one_it_was_on_and_its_fence()
    {
        Views("a", "b");
        Read(["x.txt", "y.txt"]);
        Do(() => View("a").Add(Fence("held", FenceSource.Held, null, "x.txt")));

        // However it came there: another instance, as a paste makes.
        Do(() => View("b").Add(Icon("x.txt", There)));
        Assert.Equal("b", Home("x.txt"));
        Assert.Equal(There, IconOf("x.txt").Rect);
        Assert.Empty(Held("held"));
        Assert.Equal("a", Home("y.txt"));
    }

    [Fact]
    public void S24951_an_icon_taken_for_another_view_is_itself_there()
    {
        Views("a", "b");
        Read(["x.txt"]);
        var (id, config) = (IconOf("x.txt").Id, IconOf("x.txt").Config);
        View("b").Add(Fence("held"));

        Do(() => DesktopFences.MoveIn(View("b").Arrangement, "held", [Desk + "x.txt"], 0, Made));

        Assert.Equal("b", Home("x.txt"));
        Assert.Equal(["x.txt"], Held("held"));
        Assert.Equal(id, IconOf("x.txt").Id);
        Assert.Same(config, IconOf("x.txt").Config);
    }

    [Fact]
    public void S24965_a_fence_of_icons_selected_on_two_displays_holds_them_all_on_its_view_alone()
    {
        Views("a", "b");
        Read(["x.txt", "y.txt", "z.txt"]);
        Do(() => View("b").Add(Icon("z.txt", There)));
        string[] keys = [Desk + "x.txt", Desk + "z.txt"];
        var made = Fence("made");

        made.Rect = DesktopFences.RoundSelection(View("a").Arrangement, keys, keys[0], (0.5, 0.5), (IHoldsDesktopItems)made.Config, WidgetGround.Card, Screen)!.Value;
        Do(() =>
        {
            View("a").Add(made);
            DesktopFences.MoveIn(View("a").Arrangement, "made", DesktopFences.AsTheyStand(View("a").Arrangement, keys), 0, Made);
        });

        Assert.Equal(["x.txt", "z.txt"], Held("made"));
        Assert.Equal("a", Home("z.txt"));
        Assert.Equal("a", Home("y.txt"));
        Assert.DoesNotContain(View("b").Arrangement.Widgets, w => w.Config is DeskIconFake);
    }

    [Fact]
    public void S24951_a_fence_moved_to_another_view_takes_its_icons_with_it()
    {
        Views("a", "b");
        Read(["x.txt", "y.txt", "z.txt"]);
        Do(() => View("a").Add(Fence("held", FenceSource.Held, null, "x.txt", "y.txt")));
        var icon = IconOf("x.txt").Id;

        var plan = PlacementPayload.FromView(View("a").Design, ["held"], PlacementMode.Move)!.Plan(0.1, 0.1, Screen);
        Do(() => _state.ApplyPlacement(plan, "b", v => v.Design));

        Assert.Equal(["x.txt", "y.txt"], Held("held"));
        Assert.Equal(("b", "b", "a"), (Home("x.txt"), Home("y.txt"), Home("z.txt")));
        Assert.Equal(icon, IconOf("x.txt").Id);
    }

    [Fact]
    public void S24955_a_fence_copied_to_another_view_comes_empty_and_the_first_keeps_its_icons()
    {
        Views("a", "b");
        Read(["x.txt"]);
        Do(() => View("a").Add(Fence("held", FenceSource.Held, null, "x.txt")));

        var plan = PlacementPayload.FromView(View("a").Design, ["held"], PlacementMode.Copy)!.Plan(0.1, 0.1, Screen);
        Do(() => _state.ApplyPlacement(plan, "b", v => v.Design));

        Assert.Equal("a", Home("x.txt"));
        Assert.Equal(["x.txt"], Held("held"));
        Assert.Empty(((IHoldsDesktopItems)Assert.Single(View("b").Widgets).Config).Items);
    }

    [Fact]
    public void S24955_a_duplicated_view_has_the_fences_and_none_of_the_files()
    {
        Views("a", "b");
        Read(["x.txt", "y.png", "z.txt"]);
        Do(() => View("a").AddRange([Fence("held", FenceSource.Held, null, "x.txt"), Fence("pictures", FenceSource.Desktop, Images), new WidgetInstance { Id = "own", Config = new DeskIconFake { Target = "app.exe" }, Rect = There }]));

        ViewState? copy = null;
        Do(() => copy = ViewOps.Duplicate(_state, "a"));

        Assert.Equal(["a", "a", "a"], new[] { "x.txt", "y.png", "z.txt" }.Select(Home));
        Assert.Equal(3, copy!.Widgets.Count);
        Assert.All(copy.Widgets.Select(w => w.Config).OfType<IHoldsDesktopItems>(), f => Assert.Empty(f.Items));
        Assert.Contains(copy.Widgets, w => w.Config is DeskIconFake { Target: "app.exe" });
        Assert.Empty(copy.CheckInvariants());
    }

    // ---- a view that goes -----------------------------------------------------------------------------------------

    [Fact]
    public void S24954_a_deleted_view_s_icons_go_to_the_view_that_takes_its_place_where_they_stood()
    {
        Views("a", "b", "c");
        Read(["x.txt", "y.txt", "z.txt"]);
        Do(() => View("b").AddRange([Icon("x.txt", There), Fence("held", FenceSource.Held, null, "y.txt"), Icon("y.txt", Here)]));
        Assert.Equal(("b", "b", "a"), (Home("x.txt"), Home("y.txt"), Home("z.txt")));
        var id = IconOf("x.txt").Id;

        // The second display goes on with c.
        Do(() =>
        {
            ViewOps.Delete(_state, "b");
            _state.MonitorViews["second"] = "c";
        });

        Assert.Equal(("c", "c", "a"), (Home("x.txt"), Home("y.txt"), Home("z.txt")));
        Assert.Equal(id, IconOf("x.txt").Id);
        Assert.InRange(IconOf("x.txt").Rect.X, There.X - 0.02, There.X + 0.02);
        Assert.InRange(IconOf("x.txt").Rect.Y, There.Y - 0.02, There.Y + 0.02);

        // The last but one: all on the one that is left.
        Do(() =>
        {
            ViewOps.Delete(_state, "c");
            _state.MonitorViews["second"] = "a";
        });
        Assert.Equal(("a", "a", "a"), (Home("x.txt"), Home("y.txt"), Home("z.txt")));
    }

    [Fact]
    public void S24954_a_deleted_view_no_display_shows_gives_its_icons_to_the_main_display_s()
    {
        Views("a", "b", "c");
        Read(["x.txt"]);
        Do(() => View("c").Add(Icon("x.txt", There)));

        Do(() => ViewOps.Delete(_state, "c"));
        Assert.Equal("a", Home("x.txt"));
    }

    [Fact]
    public void S24954_a_fence_there_that_takes_it_comes_before_its_old_spot()
    {
        Views("a", "b", "c");
        View("c").Add(Fence("pictures", rules: Images));
        Read(["x.txt"]);
        Do(() => View("b").Add(Icon("y.png", There)));
        Read(["x.txt", "y.png"]);

        Do(() =>
        {
            ViewOps.Delete(_state, "b");
            _state.MonitorViews["second"] = "c";
        });
        Assert.Equal(["y.png"], Held("pictures"));
    }

    // ---- displays -------------------------------------------------------------------------------------------------

    [Fact]
    public void S24950_no_icon_moves_when_a_display_goes_and_comes_back_or_another_is_the_main_one()
    {
        Views("a", "b");
        Read(["x.txt", "y.txt"]);
        Do(() => View("b").Add(Icon("y.txt", There)));
        (string?, string?, FracRect, FracRect) Places() => (Home("x.txt"), Home("y.txt"), IconOf("x.txt").Rect, IconOf("y.txt").Rect);
        var was = Places();

        foreach (var displays in new List<string>[] { ["main"], [], ["second"], ["second", "main"], ["main", "second"] })
        {
            _displays = displays;
            Do(static () => { });
            Read(["x.txt", "y.txt"]);
            Assert.Equal(was, Places());
        }
    }

    [Fact]
    public void S24950_the_same_view_on_two_displays_is_one_view()
    {
        Views("a", "b");
        Read(["x.txt"]);
        Do(() => _state.ShowViewOn("second", "a"));
        Assert.Equal("a", Home("x.txt"));
        Assert.Equal(_state.ViewForMonitor("main"), _state.ViewForMonitor("second"));
    }

    // ---- collecting across views ----------------------------------------------------------------------------------

    [Fact]
    public void S24953_of_two_fences_that_both_want_a_file_the_one_that_has_it_keeps_it()
    {
        Views("a", "b", "c");
        Read(["x.txt"]);
        Do(() => View("b").Add(Fence("second", FenceSource.Desktop, Images)));
        Read(["x.txt", "p.png"]);
        Assert.Equal(["p.png"], Held("second"));

        // Another on a view before it: it takes nothing the first one has, whatever the order of the views.
        Do(() => View("a").Add(Fence("first", FenceSource.Desktop, Images)));
        Do(() => _state.Views.Reverse());
        Do(static () => { });
        Assert.Equal(["p.png"], Held("second"));
        Assert.Empty(Held("first"));

        // It lets go: the other takes it.
        Do(() => ((FenceFake)DesktopFences.Find(_state, "second")!.Value.Fence.Fence).Rules = new FenceRuleSet { Types = [FenceFileType.Folders] });
        Assert.Equal(["p.png"], Held("first"));
        Assert.Equal("a", Home("p.png"));
    }

    [Fact]
    public void S24953_a_collecting_fence_takes_free_icons_from_every_view_and_none_another_fence_holds()
    {
        Views("a", "b", "c");
        Read(["1.png", "2.png", "3.txt"]);
        Do(() => View("a").Add(Fence("held", FenceSource.Held, null, "2.png")));

        Do(() => View("c").Add(Fence("pictures", FenceSource.Desktop, Images)));
        Assert.Equal(["1.png"], Held("pictures"));
        Assert.Equal(["2.png"], Held("held"));
        Assert.Equal(("c", "a", "a"), (Home("1.png"), Home("2.png"), Home("3.txt")));
    }

    [Fact]
    public void S24953_a_collecting_fence_of_all_files_empties_its_own_view_alone()
    {
        Views("a", "b");
        Read(["1.png", "2.txt"]);
        Do(() => View("b").Add(Fence("all", FenceSource.Desktop, new FenceRuleSet { Everything = true })));
        Assert.Empty(Held("all"));
        var stamp = DesktopFences.CollectStamp(_state);

        Do(() => View("b").Add(Icon("2.txt", There)));
        Assert.NotEqual(stamp, DesktopFences.CollectStamp(_state));
        Assert.Equal(["2.txt"], Held("all"));
        Assert.Equal("a", Home("1.png"));
    }

    // ---- a file that is saved ([S-24956]) --------------------------------------------------------------------------

    private void OnBInAFence()
    {
        Views("a", "b");
        Read(["doc.txt", "one.txt", "two.txt"]);
        Do(() => View("b").AddRange([Fence("held", FenceSource.Held, null, "one.txt", "doc.txt", "two.txt"), Icon("one.txt", Here), Icon("doc.txt", Here), Icon("two.txt", Here)]));
    }

    private void StillThere(string id)
    {
        Assert.Equal("b", Home("doc.txt"));
        Assert.Equal(["one.txt", "doc.txt", "two.txt"], Held("held"));
        Assert.Equal(id, IconOf("doc.txt").Id);
    }

    [Fact]
    public void S24956_a_file_gone_in_one_read_and_back_in_the_next_keeps_its_place()
    {
        OnBInAFence();
        var id = IconOf("doc.txt").Id;
        Read(["one.txt", "two.txt"]);
        Assert.Null(Home("doc.txt"));

        Read(["doc.txt", "one.txt", "two.txt"]);
        StillThere(id);
    }

    [Fact]
    public void S24956_a_save_that_renames_the_old_file_away_and_the_new_one_in_keeps_its_place()
    {
        // Word: doc -> ~old, ~new -> doc, ~old deleted; read whole, and read between any two of them.
        OnBInAFence();
        var id = IconOf("doc.txt").Id;
        Read(["doc.txt", "one.txt", "two.txt"], [("doc.txt", "~old.tmp"), ("~new.tmp", "doc.txt")]);
        StillThere(id);

        for (var round = 0; round < 2; round++)
        {
            Read(["~old.tmp", "one.txt", "two.txt"], [("doc.txt", "~old.tmp")]);
            Read(["doc.txt", "~old.tmp", "one.txt", "two.txt"], [("~new.tmp", "doc.txt")]);
            StillThere(id);
            Assert.Equal("a", Home("~old.tmp"));
            Read(["doc.txt", "one.txt", "two.txt"]);
            StillThere(id);
        }
    }

    [Fact]
    public void S24956_a_new_file_seen_before_it_takes_the_name_gives_its_icon_up()
    {
        OnBInAFence();
        var id = IconOf("doc.txt").Id;
        Read(["doc.txt", "new.tmp", "one.txt", "two.txt"]);
        Assert.Equal("a", Home("new.tmp"));
        Read(["new.tmp", "one.txt", "two.txt"]);
        Read(["doc.txt", "one.txt", "two.txt"], [("new.tmp", "doc.txt")]);
        StillThere(id);
        Assert.Null(Home("new.tmp"));
    }

    [Fact]
    public void S24956_a_plain_rename_keeps_the_place_and_back_again()
    {
        OnBInAFence();
        var id = IconOf("doc.txt").Id;
        Read(["letter.txt", "one.txt", "two.txt"], [("doc.txt", "letter.txt")]);
        Assert.Equal(["one.txt", "letter.txt", "two.txt"], Held("held"));
        Read(["doc.txt", "one.txt", "two.txt"], [("letter.txt", "doc.txt")]);
        StillThere(id);
    }

    [Fact]
    public void S24956_what_comes_after_the_user_went_on_or_after_a_delete_here_is_new()
    {
        OnBInAFence();
        Read(["one.txt", "two.txt"]);
        _returns.Clear();
        Read(["doc.txt", "one.txt", "two.txt"]);
        Assert.Equal("a", Home("doc.txt"));

        Read(["doc.txt", "two.txt"], deleted: "one.txt");
        Read(["doc.txt", "one.txt", "two.txt"]);
        Assert.Equal("a", Home("one.txt"));
    }

    // ---- the layouts of before ([S-24957]) -------------------------------------------------------------------------

    [Fact]
    public void S24957_an_icon_on_every_view_stays_in_its_fence_else_on_the_main_display_s_view()
    {
        Views("a", "b", "c");
        foreach (var id in new[] { "a", "b", "c" })
        {
            View(id).AddRange([Icon("free.txt", Here), Icon("fenced.txt", There), Icon("both.txt", There)]);
        }

        View("c").Add(Fence("c", FenceSource.Held, null, "fenced.txt", "both.txt"));
        View("b").Add(Fence("b", FenceSource.Held, null, "both.txt"));
        _listing = [File("free.txt"), File("fenced.txt"), File("both.txt")];
        _state.Desktop.Known = [.. _listing.Select(i => i.Key)];
        _state.MonitorViews["main"] = "b";
        Assert.True(DesktopHomes.Doubled(_state));

        Do(static () => { });

        Assert.Equal(("b", "c", "b"), (Home("free.txt"), Home("fenced.txt"), Home("both.txt")));
        Assert.Equal(["fenced.txt"], Held("c"));
        Assert.Equal(["both.txt"], Held("b"));

        // Once: what it left is a layout like any other.
        Assert.Equal(0, DesktopHomes.Follow(_state, null, "a"));
    }
}
