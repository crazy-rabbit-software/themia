using System.Text.Json;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Licensing;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;
using Themia.Widget.DesktopItem;
using Themia.Widget.Fence;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-25075]..[S-25082] A fence that stands on every view: one fence with one set of icons, whatever is done to it and on whichever view.
/// After every step the same is asked: each file of the desktop is in one place, and no icon is lost or there twice.
/// </summary>
public sealed class EveryViewFenceTests
{
    private const string Desk = @"C:\Users\a\Desktop\";
    private static readonly ScreenMetrics Screen = new(1600, 800);
    private static readonly FracRect Left = new(0.05, 0.1, 0.2, 0.5);
    private static readonly FracRect Right = new(0.7, 0.1, 0.2, 0.5);

    private readonly AppState _state = new();
    private readonly LayoutHistory _history;
    private EveryView _marks;
    private DesktopHomes? _homes;
    private List<DesktopItem> _listing = [];

    public EveryViewFenceTests()
    {
        foreach (var id in (string[])["a", "b", "c"])
        {
            var view = ViewState.Create(id, GridGeometry.GridDims(Screen));
            view.Id = id;
            _state.Views.Add(view);
        }

        _state.ActiveViewId = "a";
        _state.MonitorViews["main"] = "a";
        _state.MonitorViews["second"] = "b";
        _marks = EveryView.Of(_state);
        _history = new LayoutHistory(_state);
    }

    private ViewState View(string id) => _state.FindView(id)!;

    private static DesktopItem File(string name) => new(Desk + name, name, DesktopItemKind.File);

    private static WidgetInstance Icon(string key, FracRect rect) => new() { Id = Guid.NewGuid().ToString("n"), Config = new DesktopItemConfig { Item = key }, Rect = rect };

    /// <summary>A change and what follows it, in the order of the host (<c>AppHost.Mutate</c>), then the undo step.</summary>
    private void Do(Action change, bool undo = true)
    {
        var made = EveryView.Of(_state);
        change();
        Settle(made);
        if (undo)
        {
            _history.Commit(_state, UndoAction.Change);
        }
    }

    private void Settle(EveryView? before = null)
    {
        _marks = before ?? _marks;
        _ = EveryView.LetGo(_state, _marks);
        _ = DesktopHomes.Follow(_state, _homes, "a");
        _marks = EveryView.Agree(_state, _marks);
        Collect();
        if (DesktopReconcile.Fill(_state, _listing) is { } plan)
        {
            DesktopReconcile.Apply(_state, plan, Screen, _ => new SizeDip(90, 100), (item, rect) => Icon(item.Key, rect), [], null, "a", key => _homes?.Of(_state, key, ["main", "second"]), new DesktopReturns());
        }

        Lay();
        for (var again = true; again;)
        {
            var placed = new List<(ViewState View, string WidgetId)>();
            _ = EveryView.Follow(_state, _marks, placed);
            Lay();
            placed.ForEach(p => DesktopFences.StepAside(p.View.Arrangement, p.WidgetId, Screen));
            _marks = EveryView.Of(_state);
            again = placed.Count > 0;
            Collect();
        }

        _homes = DesktopHomes.Of(_state);
        Whole();
        Assert.False(EveryView.Follow(_state, _marks));
    }

    private void Collect()
    {
        foreach (var (layout, keys) in DesktopFences.Collect(_state, _listing, key => DesktopViews.Take(_state, key) ?? Icon(key, default)))
        {
            _ = DesktopFences.LetGo(layout, [.. keys.Select(k => _listing.Find(i => i.Key == k) ?? new DesktopItem(k, k, DesktopItemKind.File))], null, null, Screen, (90, 100), (item, rect) => Icon(item.Key, rect));
        }
    }

    private void Lay() => _state.Views.ForEach(v => DesktopFences.Lay(v.Arrangement, Screen));

    private void Undo(bool redo = false)
    {
        Assert.NotNull(redo ? _history.Redo(_state) : _history.Undo(_state));
        Settle();
        _history.Rebase(_state);
    }

    /// <summary>Nothing lost, nothing doubled: what every step is asked.</summary>
    private void Whole()
    {
        Assert.All(_state.Views, v => Assert.Empty(v.CheckInvariants()));
        Assert.False(DesktopHomes.Doubled(_state));
        foreach (var item in _listing)
        {
            Assert.Contains(_state.Views, v => DesktopViews.ShowsItem(v, item.Key));
        }

        foreach (var view in _state.Views)
        {
            var keys = view.Widgets.Select(w => w.Config).OfType<IDesktopItemConfig>().Select(DesktopItemKeys.Of).ToList();
            Assert.Equal(keys.Count, keys.Distinct(DesktopItemKeys.Comparer).Count());
            Assert.All(DesktopFences.Held(view), key => Assert.Contains(key, keys));
        }

        foreach (var shared in _state.Views.SelectMany(v => v.Widgets).Where(w => EveryView.IdOf(w.Config) is not null).GroupBy(w => EveryView.IdOf(w.Config)))
        {
            Assert.Equal(_state.Views.Count, shared.Count());
            Assert.All(shared, w => Assert.Equal(TabsOf(shared.First().Config), TabsOf(w.Config)));
        }
    }

    private void Read(params string[] names) => Do(
        () =>
        {
            _listing = [.. names.Select(File)];
            DesktopReconcile.Apply(_state, DesktopReconcile.Plan(_state, _listing, []), Screen, _ => new SizeDip(90, 100), (item, rect) => Icon(item.Key, rect), [], null, "a", null, new DesktopReturns());
        },
        undo: false);

    private void Add(string view, string id, FracRect at, bool everywhere = false, params string[] names)
        => Do(() =>
        {
            View(view).Add(new WidgetInstance { Id = id, Config = new FenceConfig { Name = id, EveryView = everywhere }, Rect = at });
            _ = DesktopFences.MoveIn(View(view).Arrangement, id, [.. names.Select(n => Desk + n)], 0, key => DesktopViews.Take(_state, key));
        });

    private FenceConfig Fence(string view, string name = "work") => Assert.Single(View(view).Widgets.Select(w => w.Config).OfType<FenceConfig>(), f => f.Name == name);

    private WidgetInstance FenceOn(string view, string name = "work") => View(view).Arrangement.Widgets.Single(w => w.Config is FenceConfig f && f.Name == name);

    private string[] Names(string view, string name = "work") => [.. Fence(view, name).Items.Select(k => k.Replace(Desk, string.Empty, StringComparison.Ordinal))];

    /// <summary>The views <paramref name="file"/> is on.</summary>
    private string On(string file) => string.Concat(_state.Views.Where(v => DesktopViews.ShowsItem(v, Desk + file)).Select(v => v.Id));

    private WidgetInstance IconOn(string view, string key) => View(view).Arrangement.Widgets.Single(w => w.Config is IDesktopItemConfig c && DesktopItemKeys.Of(c) == key);

    /// <summary>Files 1 to 3 in the fence "work" on every view, file 4 free on a, 5 free on b.</summary>
    private void Shared()
    {
        Read("1", "2", "3", "4", "5");
        Add("a", "work", Left, false, "1", "2", "3");
        Do(() => _ = DesktopViews.MoveTo(_state, View("b"), [Desk + "5"], Screen));
        Do(() => Fence("a").EveryView = true);
    }

    [Fact]
    public void S25075_switched_on_it_stands_on_every_view_with_its_icons()
    {
        Shared();
        foreach (var view in (string[])["a", "b", "c"])
        {
            Assert.Equal(["1", "2", "3"], Names(view));
            Assert.Equal(FenceOn("a").Rect, FenceOn(view).Rect);
            Assert.Equal(DesktopFences.Members(View("a").Arrangement).Count, DesktopFences.Members(View(view).Arrangement).Count);
            Assert.Equal(IconOn("a", Desk + "2").Rect, IconOn(view, Desk + "2").Rect);
        }

        Assert.Equal(("abc", "a", "b"), (On("1"), On("4"), On("5")));

        // One widget and three icons more to the licence, however many views there are.
        Assert.Equal(new LicenseUsage(1, 3, 5), LicenseUsage.Of(_state));
    }

    [Fact]
    public void S25075_a_fence_stored_before_stands_on_its_view_alone_and_the_switch_is_kept()
    {
        var old = Assert.IsType<FenceConfig>(JsonSerializer.Deserialize("""{"kind":"fence","name":"old"}""", StateJson.WidgetConfig));
        Assert.False(old.EveryView);

        Shared();
        var read = StateDocument.Parse(JsonSerializer.Serialize(_state, StateJson.AppState)).State!;
        Assert.False(DesktopHomes.Doubled(read));
        Assert.Equal(0, DesktopHomes.Follow(read, null, "a"));
        Assert.False(EveryView.Follow(read, EveryView.Of(read)));
        Assert.Equal(3, read.Views.Count(v => v.Widgets.Any(w => EveryView.IdOf(w.Config) is not null)));
    }

    [Fact]
    public void S25076_an_icon_standing_where_it_is_put_steps_aside()
    {
        Read("1", "2");
        Do(() => _ = DesktopViews.MoveTo(_state, View("b"), [Desk + "2"], Screen));
        Do(() => IconOn("b", Desk + "2").Rect = IconOn("b", Desk + "2").Rect with { X = Left.X + 0.02, Y = Left.Y + 0.1 });
        Add("a", "work", Left, true, "1");

        Assert.False(Lattice.Overlaps(IconOn("b", Desk + "2").Rect, FenceOn("b").Rect));
        Assert.Equal("b", On("2"));
    }

    [Fact]
    public void S25077_an_icon_put_in_or_taken_out_on_one_view_is_in_or_out_on_all()
    {
        Shared();
        Do(() => _ = DesktopFences.MoveIn(View("b").Arrangement, FenceOn("b").Id, [Desk + "5"], 1));
        Assert.All(_state.Views, v => Assert.Equal(["1", "5", "2", "3"], Names(v.Id)));
        Assert.Equal("abc", On("5"));

        // Dragged out on c: free there, and nowhere else.
        Do(() => _ = DesktopFences.TakeOut(View("c"), [Desk + "1"]));
        Assert.All(_state.Views, v => Assert.Equal(["5", "2", "3"], Names(v.Id)));
        Assert.Equal("c", On("1"));

        Undo();
        Assert.Equal("abc", On("1"));
        Undo();
        Assert.Equal(("b", "abc"), (On("5"), On("1")));
        Undo(redo: true);
        Undo(redo: true);
        Assert.Equal(("abc", "c"), (On("5"), On("1")));
    }

    [Fact]
    public void S25077_into_another_fence_and_back_it_is_in_one_place()
    {
        Shared();
        Add("a", "other", Right);
        Do(() => _ = DesktopFences.MoveIn(View("a").Arrangement, "other", [Desk + "2"], 0));
        Assert.Equal(("a", "2"), (On("2"), Assert.Single(Names("a", "other"))));
        Assert.Equal(["1", "3"], Names("b"));

        // From another view's fence too, as the icon it is.
        Do(() => _ = DesktopFences.MoveIn(View("c").Arrangement, FenceOn("c").Id, [Desk + "2"], 0, key => DesktopViews.Take(_state, key)));
        Assert.Equal(("abc", 0), (On("2"), Names("a", "other").Length));
        Assert.Equal(["2", "1", "3"], Names("a"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S25077_dragged_from_one_display_to_the_other_it_lands_where_it_is_let_go(bool intoTheFence)
    {
        // What a drag to another display does (AppHost.MoveDeskDrag): off the one view, on the other.
        Shared();
        var moved = IconOn("a", Desk + "1");
        Do(() =>
        {
            _ = DesktopFences.Carried(_state, View("a"), moved.Widget);
            View("a").Remove(moved.Id);
            var icon = new WidgetInstance(moved.Widget) { Rect = new FracRect(0.5, 0.5, moved.Rect.W, moved.Rect.H) };
            View("b").Add(icon);
            if (intoTheFence)
            {
                _ = DesktopFences.MoveIn(View("b").Arrangement, FenceOn("b").Id, [Desk + "1"], 1);
            }
        });

        Assert.Equal(intoTheFence ? "abc" : "b", On("1"));
        Assert.All(_state.Views, v => Assert.Equal(intoTheFence ? ["2", "1", "3"] : ["2", "3"], Names(v.Id)));
    }

    [Fact]
    public void S25077_icons_changed_on_two_views_in_one_change_are_both_kept()
    {
        Shared();
        Do(() =>
        {
            _ = DesktopFences.MoveIn(View("a").Arrangement, FenceOn("a").Id, [Desk + "4"], 0);
            _ = DesktopFences.MoveIn(View("b").Arrangement, FenceOn("b").Id, [Desk + "5"], 0);
            _ = DesktopFences.TakeOut(View("c"), [Desk + "3"]);
        });
        Assert.All(_state.Views, v => Assert.Equal(["1", "2", "4", "5"], Names(v.Id).Order()));
        Assert.Equal("c", On("3"));
    }

    [Fact]
    public void S25077_an_own_icon_is_one_icon_on_every_view_with_its_settings()
    {
        Shared();
        var own = new DesktopItemConfig { Target = "https://a.example/", Label = "A" };
        Do(() =>
        {
            View("a").Add(new WidgetInstance { Id = "own", Config = own, Rect = new FracRect(0.5, 0.5, 0.05, 0.1) });
            _ = DesktopFences.MoveIn(View("a").Arrangement, FenceOn("a").Id, [DesktopItemKeys.Of(own)], 0);
        });
        Assert.All(_state.Views, v => Assert.Equal("A", ((DesktopItemConfig)IconOn(v.Id, DesktopItemKeys.Of(own)).Config).Label));

        Do(() => ((DesktopItemConfig)IconOn("b", DesktopItemKeys.Of(own)).Config).Label = "B");
        Assert.All(_state.Views, v => Assert.Equal("B", ((DesktopItemConfig)IconOn(v.Id, DesktopItemKeys.Of(own)).Config).Label));

        // Deleted on one view it is gone from all, and undone it is back.
        Do(() => View("c").Remove(IconOn("c", DesktopItemKeys.Of(own)).Id));
        Assert.DoesNotContain(_state.Views.SelectMany(v => v.Widgets), w => w.Config is DesktopItemConfig { Item.Length: 0 });
        Undo();
        Assert.Equal(3, _state.Views.Count(v => v.Widgets.Any(w => w.Config is DesktopItemConfig { Label: "B" })));

        // Dragged out on b it stands there alone.
        Do(() => _ = DesktopFences.TakeOut(View("b"), [DesktopItemKeys.Of(own)]));
        Assert.Equal("b", Assert.Single(_state.Views, v => v.Widgets.Any(w => w.Config is DesktopItemConfig { Item.Length: 0 })).Id);
    }

    [Fact]
    public void S25078_switched_off_it_stays_with_its_icons_where_that_was_done()
    {
        Shared();
        Do(() => Fence("b").EveryView = false);
        Assert.Equal(("b", "b", "a"), (On("1"), On("3"), On("4")));
        Assert.Single(_state.Views, v => v.Widgets.Any(w => w.Config is FenceConfig));
        Undo();
        Assert.Equal("abc", On("1"));
        Undo();
        Assert.Equal("a", On("1"));
    }

    [Fact]
    public void S25078_undone_it_is_back_on_the_others_as_it_is_set_now_not_as_it_was_when_it_went()
    {
        Shared();
        Do(() => Fence("c").EveryView = false);

        // Settings are content, no undo step: what was told to the one that stayed is not taken back.
        Do(() => (Fence("c").Head.Title, Fence("c").Rules.Extensions) = ("New", [".log"]), undo: false);
        Undo();
        Assert.All(_state.Views, v => Assert.Equal(("New", ".log"), (Fence(v.Id).Head.Title, Assert.Single(Fence(v.Id).Rules.Extensions))));
        Assert.All(_state.Views, v => Assert.Equal(["1", "2", "3"], Names(v.Id)));
    }

    [Fact]
    public void S25078_removed_on_one_view_its_icons_stay_there_and_undo_brings_all_back()
    {
        Shared();
        Do(() => _ = DesktopFences.PutBack(View("b"), FenceOn("b").Id, Screen, new SizeDip(90, 100)));
        Assert.DoesNotContain(_state.Views.SelectMany(v => v.Widgets), w => w.Config is FenceConfig);
        Assert.Equal(("b", "b", "b"), (On("1"), On("2"), On("3")));
        Undo();
        Assert.All(_state.Views, v => Assert.Equal(["1", "2", "3"], Names(v.Id)));
    }

    [Fact]
    public void S25079_it_collects_from_every_view_it_stands_on_and_lets_go_on_one()
    {
        Read("1.png", "2.txt", "3.txt");
        Do(() => _ = DesktopViews.MoveTo(_state, View("c"), [Desk + "3.txt"], Screen));
        Add("a", "work", Left);
        Do(() => (Fence("a").EveryView, Fence("a").Source, Fence("a").Rules.Everything) = (true, FenceSource.Desktop, true));
        Assert.All(_state.Views, v => Assert.Equal(["1.png", "2.txt", "3.txt"], Names(v.Id).Order()));

        // Its rules changed on b: what they do not match is free on one view, one icon each.
        Do(() => (Fence("b").Rules.Everything, Fence("b").Rules.Types) = (false, [FenceFileType.Images]));
        Assert.All(_state.Views, v => Assert.Equal(["1.png"], Names(v.Id)));
        Assert.Single(On("2.txt"));
        Assert.Single(On("3.txt"));

        // A new one goes in, on all.
        Read("1.png", "2.txt", "3.txt", "4.png");
        Assert.Equal("abc", On("4.png"));
    }

    [Fact]
    public void S25080_a_new_view_has_it_and_a_deleted_one_takes_nothing_with_it()
    {
        Shared();
        Do(() => _state.Views.Add(new ViewState { Id = "d", Name = "d" }));
        Assert.Equal("abcd", On("1"));
        Do(() => Assert.NotNull(ViewOps.Duplicate(_state, "a")));
        Assert.Equal(5, _state.Views.Count(v => DesktopViews.ShowsItem(v, Desk + "1")));
        Do(() => Assert.True(ViewOps.Delete(_state, "a")));
        Assert.Equal(4, _state.Views.Count(v => DesktopViews.ShowsItem(v, Desk + "1")));
        Assert.Single(_state.Views, v => DesktopViews.ShowsItem(v, Desk + "4"));
        Undo();
        Assert.Equal("a", On("4"));
    }

    [Fact]
    public void S25080_a_view_arranged_on_another_screen_has_it_at_the_same_part_of_the_room()
    {
        Shared();
        Do(() =>
        {
            var tall = ViewState.Create("tall", new GridSpace(128, 160));
            tall.Id = "tall";
            _state.Views.Add(tall);
        });
        Assert.Equal(["1", "2", "3"], Names("tall"));
        Assert.Equal("abctall", On("1"));
    }

    [Fact]
    public void S25081_moved_on_one_view_it_moves_on_all_and_moved_to_another_view_it_is_still_one()
    {
        Shared();
        Do(() => FenceOn("b").Rect = Right);
        Assert.All(_state.Views, v => Assert.Equal(FenceOn("b").Rect, FenceOn(v.Id).Rect));
        Assert.Equal("abc", On("1"));

        // Dragged from the display that shows a to the one that shows b (WidgetTransfer): one fence, where it was let go.
        var fence = FenceOn("a");
        Do(() =>
        {
            var plan = new PastePlan([new WidgetInstance { Id = fence.Id, Config = fence.Config.Clone(), Rect = Left }], [fence.Id], [fence.Id]);
            _state.ApplyPlacement(plan, "b", v => v.Arrangement);
        });
        Assert.All(_state.Views, v => Assert.Equal(["1", "2", "3"], Names(v.Id)));
        Assert.Equal(FenceOn("b").Rect, FenceOn("c").Rect);
        Assert.Equal("abc", On("2"));
        Undo();
        Assert.Equal("abc", On("2"));
    }

    [Fact]
    public void S25081_an_icon_moved_out_in_edit_mode_is_free_on_the_other_view()
    {
        Shared();
        var icon = IconOn("a", Desk + "2");
        Do(() =>
        {
            var plan = new PastePlan([new WidgetInstance { Id = icon.Id, Config = icon.Config.Clone(), Rect = icon.Rect with { X = 0.5 } }], [icon.Id], [icon.Id]);
            _state.ApplyPlacement(plan, "b", v => v.Arrangement);
        });
        Assert.Equal("b", On("2"));
        Assert.Equal(["1", "3"], Names("c"));
    }

    [Fact]
    public void S25082_find_icon_and_move_to_view_know_it_as_one_icon()
    {
        Shared();
        var found = DesktopFind.All(_state, config => config.Item[Desk.Length..], ["b"]);
        Assert.Equal(["1", "2", "3", "4", "5"], found.Select(f => f.Name));
        Assert.Equal(["b", "b", "b", "a", "b"], found.Select(f => f.View.Id));

        // It is on the view already; the free one goes.
        Do(() => Assert.Equal(1, DesktopViews.MoveTo(_state, View("c"), [Desk + "1", Desk + "4"], Screen)));
        Assert.Equal(("abc", "c"), (On("1"), On("4")));
    }

    [Fact]
    public void S25077_a_file_renamed_or_gone_is_so_on_every_view()
    {
        Shared();
        Do(() =>
        {
            _listing = [File("1"), File("zwei"), File("4"), File("5")];
            var plan = DesktopReconcile.Plan(_state, _listing, [(Desk + "2", Desk + "zwei")], null, null);
            DesktopReconcile.Apply(_state, plan, Screen, _ => new SizeDip(90, 100), (item, rect) => Icon(item.Key, rect), [], null, "a", null, new DesktopReturns());
        });
        Assert.All(_state.Views, v => Assert.Equal(["1", "zwei"], Names(v.Id)));
        Assert.Equal(string.Empty, On("3"));
    }

    /// <summary>A frame's tabs in order, the shown one starred, with their files.</summary>
    private static string TabsOf(WidgetConfig config) => string.Join(" | ", FenceTabs.Of((FenceConfig)config)
        .Select(t => $"{t.Name}{(ReferenceEquals(t, config) ? "*" : string.Empty)}:{string.Join(",", t.Items.Select(k => k.Replace(Desk, string.Empty, StringComparison.Ordinal)))}"));

    private string TabsOn(string view, string id) => View(view).Widgets.Single(w => w.Id == id) is { } widget ? TabsOf(widget.Config) : string.Empty;

    private string Tab(string view, string name) => DesktopFences.On(View(view).Arrangement).Single(on => on.Fence.Name == name).Id;

    private string WorkOn(string view) => View(view).Widgets.Single(w => w.Config is FenceConfig f && FenceTabs.Of(f).Any(t => t.Name == "work")).Id;

    [Fact]
    public void S25064_a_frame_on_every_view_has_its_tabs_and_their_icons_on_each()
    {
        Shared();
        Add("b", "play", Right, false, "5");
        Do(() => Assert.Equal(1, DesktopFences.Combine(_state, View("b").Arrangement, WorkOn("b"), ["play"], show: true)));
        foreach (var view in (string[])["a", "b", "c"])
        {
            Assert.Equal("work:1,2,3 | play*:5", TabsOn(view, WorkOn(view)));
        }

        Assert.Equal(("abc", "abc"), (On("5"), On("1")));
        Undo();
        Assert.Equal(("work*:1,2,3", "play*:5", "b"), (TabsOn("b", WorkOn("b")), TabsOn("b", "play"), On("5")));
        Undo(redo: true);

        // An icon from a tab to another on one view, and another tab shown on one: so on each.
        Do(() => DesktopFences.MoveIn(View("c").Arrangement, Tab("c", "work"), [Desk + "5"], 0));
        Do(() => DesktopFences.ShowTab(View("a").Arrangement, Tab("a", "work")), undo: false);
        Assert.All((string[])["a", "b", "c"], view => Assert.Equal("work*:5,1,2,3 | play:", TabsOn(view, WorkOn(view))));
    }

    [Fact]
    public void S25064_a_tab_taken_out_or_removed_on_one_view_stays_there_with_its_icons()
    {
        Shared();
        Add("b", "play", Right, false, "5");
        Do(() => DesktopFences.Combine(_state, View("b").Arrangement, WorkOn("b"), ["play"], show: true));
        Do(() => Assert.NotNull(DesktopFences.Separate(View("c").Arrangement, Tab("c", "play"), Right)));
        Assert.Equal(("c", "abc"), (On("5"), On("1")));
        Assert.All((string[])["a", "b", "c"], view => Assert.Equal("work*:1,2,3", TabsOn(view, WorkOn(view))));
        Undo();
        Assert.Equal("abc", On("5"));

        Do(() => DesktopFences.PutBackTab(View("a"), Tab("a", "work"), Screen, new SizeDip(90, 100)));
        Assert.Equal(("abc", "a", "a"), (On("5"), On("1"), On("3")));
        Undo();
        Assert.Equal(("abc", "abc"), (On("5"), On("1")));
    }

    [Fact]
    public void S25064_a_fence_on_every_view_that_joins_another_is_on_that_ones_view()
    {
        Shared();
        Add("b", "play", Right, false, "5");
        Do(() => DesktopFences.Combine(_state, View("b").Arrangement, "play", [WorkOn("b")], show: false));
        Assert.Equal("play*:5 | work:1,2,3", TabsOn("b", "play"));
        Assert.Equal(("b", "b"), (On("1"), On("5")));
        Undo();
        Assert.Equal(("abc", "b"), (On("1"), On("5")));
    }
}
