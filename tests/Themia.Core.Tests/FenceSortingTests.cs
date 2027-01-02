using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-25003] [S-25005]..[S-25007] Which fence comes first, what a fence takes when the desktop is read again, and a sort of what is there already.</summary>
public sealed class FenceSortingTests
{
    private const string Desk = @"C:\Users\a\Desktop\";

    private readonly AppState _state = new();

    private static DesktopItem File(string name, long? size = null, int? changed = null)
        => new(Desk + name, name, DesktopItemKind.File) { Facts = new FenceFacts(size, changed, changed, string.Empty) };

    private static WidgetInstance Icon(string name) => new() { Id = "icon-" + name, Config = new DeskIconFake { Item = Desk + name }, Rect = new FracRect(0, 0, 0.05, 0.05) };

    private ViewState View(string id, params WidgetInstance[] widgets)
    {
        var view = ViewState.Create(id);
        view.Id = id;
        view.AddRange(widgets);
        _state.Views.Add(view);
        _state.ActiveViewId = _state.Views[0].Id;
        return view;
    }

    private static WidgetInstance Fence(string id, FenceSource source, FenceRuleSet rules, params string[] items)
        => new() { Id = id, Config = new FenceFake { Name = id, Source = source, Rules = rules, Items = [.. items.Select(i => Desk + i)] }, Rect = new FracRect(0.5, 0.1, 0.3, 0.3) };

    private static FenceRuleSet Images => new() { Types = [FenceFileType.Images] };

    private static FenceRuleSet Of(FenceRuleKind kind, FenceRuleTest test, long amount) => new() { More = [new FenceRule { Kind = kind, Test = test, Amount = amount }] };

    private FenceFake Of(string id) => (FenceFake)DesktopFences.Find(_state, id)!.Value.Fence.Fence;

    private IEnumerable<string> Held(string id) => Of(id).Items.Select(k => k.Replace(Desk, string.Empty, StringComparison.Ordinal));

    private static IEnumerable<string> Titles(ViewState view) => DesktopFences.Sorting(view).Select(f => f.Title);

    [Fact]
    public void S25005_the_first_fence_in_the_users_order_takes_what_several_match()
    {
        var view = View("v",
            Fence("one", FenceSource.Desktop, Images),
            Fence("search", FenceSource.Search, Images),
            Fence("none", FenceSource.Held, new FenceRuleSet()),
            Fence("two", FenceSource.Desktop, Images),
            Fence("three", FenceSource.Desktop, Images),
            Icon("a.png"));
        Assert.Equal(["one", "two", "three"], Titles(view));

        Assert.True(DesktopFences.Reorder(view, 2, 0));
        Assert.Equal(["three", "one", "two"], Titles(view));
        DesktopFences.Collect(_state, [File("a.png")]);
        Assert.Equal(["a.png"], Held("three"));
        Assert.Empty(Held("one"));

        // What it has it keeps, whoever is put first now ([S-25126]).
        Assert.True(DesktopFences.Reorder(view, 0, 2));
        DesktopFences.Collect(_state, [File("a.png")]);
        Assert.Equal(["a.png"], Held("three"));

        // A new one comes last; nothing moves for a place there is not, or the one it has.
        view.Add(Fence("four", FenceSource.Held, Images));
        Assert.Equal(["one", "two", "three", "four"], Titles(view));
        Assert.False(DesktopFences.Reorder(view, 1, 1));
        Assert.False(DesktopFences.Reorder(view, 0, 4));
        Assert.False(DesktopFences.Reorder(view, -1, 0));
    }

    [Fact]
    public void S25005_a_new_file_goes_by_the_same_order_and_its_own_views_fences_come_first()
    {
        var a = View("a", Fence("a1", FenceSource.Held, Images), Fence("a2", FenceSource.Held, Images));
        var b = View("b", Fence("b1", FenceSource.Held, Images));
        Of("b1").Rules.Place = 1;
        DesktopFences.Reorder(a, 1, 0);

        Assert.Equal("a2", DesktopFences.Route(_state, a, File("x.png"))?.Fence);
        Assert.Equal("b1", DesktopFences.Route(_state, b, File("x.png"))?.Fence);
    }

    [Fact]
    public void S25003_a_day_later_an_item_that_grew_old_leaves_and_another_comes()
    {
        var view = View("v", Fence("old", FenceSource.Desktop, Of(FenceRuleKind.Changed, FenceRuleTest.Older, 7)), Fence("new", FenceSource.Desktop, Of(FenceRuleKind.Changed, FenceRuleTest.Newer, 7)), Icon("a.txt"));
        Assert.True(DesktopFences.AskDays(_state));
        IReadOnlyList<DesktopItem> today = [File("a.txt", changed: 6)], tomorrow = [File("a.txt", changed: 7)];

        DesktopFences.Collect(_state, today);
        Assert.Equal(["a.txt"], Held("new"));
        Assert.False(DesktopFences.WouldCollect(_state, today));
        Assert.True(DesktopFences.WouldCollect(_state, tomorrow));

        DesktopFences.Collect(_state, tomorrow);
        Assert.Equal(["a.txt"], Held("old"));
        Assert.Empty(Held("new"));
        Assert.False(DesktopFences.WouldCollect(_state, tomorrow));

        // Read without its dates for once: it stays.
        IReadOnlyList<DesktopItem> unread = [new(Desk + "a.txt", "a.txt", DesktopItemKind.File)];
        Assert.False(DesktopFences.WouldCollect(_state, unread));
        Assert.Empty(DesktopFences.Collect(_state, unread));
        Assert.Equal(["a.txt"], Held("old"));
        Assert.Single(DesktopViews.Shown(view));
    }

    [Fact]
    public void S25003_only_a_collecting_fence_waits_for_midnight_and_a_search_reads_nothing_of_the_desktop()
    {
        View("v", Fence("held", FenceSource.Held, Of(FenceRuleKind.Changed, FenceRuleTest.Older, 7)), Fence("search", FenceSource.Search, Of(FenceRuleKind.Size, FenceRuleTest.Larger, 7)));
        Assert.True(DesktopFences.AskFacts(_state));
        Assert.False(DesktopFences.AskDays(_state));
        Of("held").Rules = Images;
        Assert.False(DesktopFences.AskFacts(_state));
    }

    [Fact]
    public void S25006_sort_now_takes_the_loose_icons_of_every_view_and_none_another_fence_holds()
    {
        var a = View("a", Fence("pictures", FenceSource.Held, Images, "had.png"), Fence("other", FenceSource.Held, new FenceRuleSet(), "kept.png"), Icon("had.png"), Icon("kept.png"), Icon("one.png"), Icon("note.txt"));
        var b = View("b", Icon("two.png"), Icon("three.jpg"));
        View("c", Icon("four.txt"));
        IReadOnlyList<DesktopItem> listing = [.. new[] { "had.png", "kept.png", "one.png", "note.txt", "two.png", "three.jpg", "four.txt" }.Select(n => File(n))];
        Assert.Equal((5, 3), DesktopFences.Counted(_state, "pictures", listing));

        var came = DesktopFences.SortNow(_state, a.Arrangement, "pictures", listing, key => DesktopViews.Take(_state, key));

        Assert.Equal([(a, 1), (b, 2)], came);
        Assert.Equal("had.png", Held("pictures").First());
        Assert.Equal(["had.png", "one.png", "three.jpg", "two.png"], Held("pictures").Order());
        Assert.Equal(["kept.png"], Held("other"));
        Assert.False(DesktopHomes.Doubled(_state));
        Assert.Equal((5, 0), DesktopFences.Counted(_state, "pictures", listing));

        // Once more: nothing is left to take. Every icon is still somewhere.
        Assert.Empty(DesktopFences.SortNow(_state, a.Arrangement, "pictures", listing));
        Assert.Equal(7, _state.Views.Sum(v => DesktopViews.Shown(v).Count));
    }

    [Fact]
    public void S25006_a_fence_of_all_items_sorts_its_own_view_and_one_that_collects_has_nothing_to_sort()
    {
        var a = View("a", Fence("all", FenceSource.Held, new FenceRuleSet { Everything = true }), Fence("collects", FenceSource.Desktop, Images), Icon("one.png"), Icon("note.txt"));
        View("b", Icon("two.txt"));
        IReadOnlyList<DesktopItem> listing = [File("one.png"), File("note.txt"), File("two.txt")];

        Assert.Empty(DesktopFences.SortNow(_state, a.Arrangement, "collects", listing));
        Assert.Empty(DesktopFences.SortNow(_state, a.Arrangement, "gone", listing));
        Assert.Equal([(a, 2)], DesktopFences.SortNow(_state, a.Arrangement, "all", listing));
        Assert.DoesNotContain("two.txt", Held("all"));
    }

    [Fact]
    public void S25001_what_the_new_rules_take_cannot_be_let_go_free_either()
    {
        var view = View("v", Fence("large", FenceSource.Desktop, Of(FenceRuleKind.Size, FenceRuleTest.Larger, 100)), Icon("big.zip"), Icon("small.zip"));
        IReadOnlyList<DesktopItem> listing = [File("big.zip", 101), File("small.zip", 100)];
        DesktopFences.Collect(_state, listing);

        Assert.Equal(["big.zip"], Held("large"));
        TakenBack? Back(DesktopItem item) => DesktopFences.TakesBack(FenceIndex.Of(view.Arrangement), [], [item.Key], _ => item);
        Assert.Equal("large", Back(listing[0])?.Fence.Widget.Id);
        Assert.Null(Back(listing[1]));
    }
}
