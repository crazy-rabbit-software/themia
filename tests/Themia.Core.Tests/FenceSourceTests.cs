using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-13022] [S-13023] Fences that show items by a rule: collecting the desktop's, or files a search finds.</summary>
public sealed class FenceSourceTests
{
    private const string Desk = @"C:\Users\a\Desktop\";

    private static readonly DateTime Now = new(2026, 11, 19, 12, 0, 0, DateTimeKind.Utc);

    private static DesktopItem File(string name) => new(Desk + name, name, DesktopItemKind.File);

    private static WidgetInstance Icon(string name) => new() { Id = Guid.NewGuid().ToString("n"), Config = new DeskIconFake { Item = Desk + name }, Rect = new FracRect(0, 0, 0.05, 0.05) };

    private static (WidgetInstance Widget, FenceFake Fence) Fence(string id, FenceSource source, params FenceFileType[] types)
    {
        var fence = new FenceFake { Source = source, Rules = new FenceRuleSet { Types = [.. types] } };
        return (new WidgetInstance { Id = id, Config = fence, Rect = new FracRect(0.5, 0.1, 0.3, 0.3) }, fence);
    }

    private static IEnumerable<string> Names(IEnumerable<string> keys) => keys.Select(k => k.Replace(Desk, string.Empty, StringComparison.Ordinal));

    // ---- collecting the desktop's items ([S-13022]) ----------------------------------------------------------------

    [Fact]
    public void S13022_a_collecting_fence_takes_every_listed_item_its_rules_match_and_lets_go_of_what_no_longer_does()
    {
        var view = ViewState.Create("Home");
        var state = new AppState { Views = [view], ActiveViewId = view.Id };
        view.AddRange([Icon("a.png"), Icon("b.txt"), Icon("c.jpg")]);
        var (widget, fence) = Fence("pics", FenceSource.Desktop, FenceFileType.Images);
        view.Add(widget);
        IReadOnlyList<DesktopItem> listing = [File("a.png"), File("b.txt"), File("c.jpg")];

        Assert.Empty(DesktopFences.Collect(state, listing));
        Assert.Equal(["a.png", "c.jpg"], Names(fence.Items));
        Assert.Equal(["b.txt"], Names(DesktopViews.Free(view)));

        // Steady: a second pass changes nothing.
        Assert.Empty(DesktopFences.Collect(state, listing));
        Assert.Equal(["a.png", "c.jpg"], Names(fence.Items));

        // The rules now take documents: the pictures are let go for the free desktop, the text file comes in.
        fence.Rules = new FenceRuleSet { Types = [FenceFileType.Documents] };
        var released = DesktopFences.Collect(state, listing);
        Assert.Equal(["b.txt"], Names(fence.Items));
        var (releasedLayout, keys) = Assert.Single(released);
        Assert.Same(view.Design, releasedLayout);
        Assert.Equal(["a.png", "c.jpg"], Names(keys).Order());
    }

    [Fact]
    public void S24898_a_collecting_fence_lets_go_of_an_own_icon_its_rules_do_not_match()
    {
        var view = ViewState.Create("Home");
        var state = new AppState { Views = [view], ActiveViewId = view.Id };
        var contact = new DeskIconFake { ItemId = "anna", Label = "Anna" };
        var key = DesktopItemKeys.Of(contact);
        var (widget, fence) = Fence("folders", FenceSource.Desktop, FenceFileType.Folders);
        view.AddRange([new WidgetInstance { Id = "contact", Config = contact, Rect = new FracRect(0, 0, 0.05, 0.05) }, widget]);
        DesktopItem Own(string asked) => new(asked, contact.Label, DesktopItemKind.File);

        // Dropped on a fence that shows folders only: it is none.
        fence.Items.Add(key);
        Assert.Equal([key], Assert.Single(DesktopFences.Collect(state, [File("a.png")], own: Own)).Keys);
        Assert.Empty(fence.Items);

        // Its name matches, or the fence takes everything: it stays.
        foreach (var rules in new[] { new FenceRuleSet { NameContains = "ann" }, new FenceRuleSet { Everything = true } })
        {
            fence.Rules = rules;
            fence.Items.Add(key);
            Assert.Empty(DesktopFences.Collect(state, [], own: Own));
            Assert.Equal([key], fence.Items);
            fence.Items.Clear();
        }

        // What is put in by hand holds anything.
        (fence.Source, fence.Rules) = (FenceSource.Held, new FenceRuleSet { Types = [FenceFileType.Folders] });
        fence.Items.Add(key);
        Assert.Empty(DesktopFences.Collect(state, [], own: Own));
        Assert.Equal([key], fence.Items);
    }

    [Fact]
    public void S13022_the_first_fence_of_the_view_keeps_an_item_and_an_unlisted_one_is_left_for_the_reconcile()
    {
        var view = ViewState.Create("Home");
        var state = new AppState { Views = [view], ActiveViewId = view.Id };
        var (heldWidget, held) = Fence("held", FenceSource.Held);
        held.Items.Add(Desk + "a.png");
        held.Items.Add(Desk + "gone.png");
        var (collectWidget, collect) = Fence("collect", FenceSource.Desktop, FenceFileType.Images);
        view.AddRange([heldWidget, collectWidget]);

        DesktopFences.Collect(state, [File("a.png"), File("d.png")], key => new WidgetInstance { Id = Guid.NewGuid().ToString("n"), Config = new DeskIconFake { Item = key }, Rect = new FracRect(0, 0, 0, 0) });

        Assert.Equal(["a.png", "gone.png"], Names(held.Items));
        Assert.Equal(["d.png"], Names(collect.Items));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S25126_an_item_put_into_another_fence_stays_there_whichever_fence_comes_first(bool collectsFirst)
    {
        var view = ViewState.Create("Home");
        var state = new AppState { Views = [view], ActiveViewId = view.Id };
        var (collectWidget, collect) = Fence("collect", FenceSource.Desktop, FenceFileType.Images);
        var (otherWidget, other) = Fence("other", FenceSource.Held);
        view.AddRange(collectsFirst ? [collectWidget, otherWidget] : [otherWidget, collectWidget]);
        view.AddRange([Icon("a.png"), Icon("b.png")]);
        IReadOnlyList<DesktopItem> listing = [File("a.png"), File("b.png")];
        DesktopFences.Collect(state, listing);

        DesktopFences.MoveIn(view.Design, "other", [Desk + "a.png"], 0);
        DesktopFences.Collect(state, listing);

        Assert.Equal(["a.png"], Names(other.Items));
        Assert.Equal(["b.png"], Names(collect.Items));

        // Taken back: put into the collecting fence again, or free (its fence gone), it is that one's.
        other.Items.Clear();
        DesktopFences.Collect(state, listing);
        Assert.Equal(["a.png", "b.png"], Names(collect.Items).Order());
    }

    [Fact]
    public void S13022_what_a_later_fence_lets_go_an_earlier_one_takes_in_the_same_pass()
    {
        var view = ViewState.Create("Home");
        var state = new AppState { Views = [view], ActiveViewId = view.Id };
        var (firstWidget, first) = Fence("first", FenceSource.Desktop, FenceFileType.Images);
        var (laterWidget, later) = Fence("later", FenceSource.Desktop, FenceFileType.Documents);
        later.Items.Add(Desk + "a.png");
        view.AddRange([firstWidget, laterWidget, Icon("a.png")]);

        Assert.Empty(DesktopFences.Collect(state, [File("a.png")]));
        Assert.Equal(["a.png"], Names(first.Items));
        Assert.Empty(later.Items);
    }

    // ---- what can't be free ([S-25127]) ----------------------------------------------------------------------------

    [Fact]
    public void S25127_an_item_is_taken_back_exactly_where_the_next_collect_would_take_it()
    {
        // Every kind of fence against every kind of item: the answer before the drop is what collecting does after it.
        IReadOnlyList<DesktopItem> listing = [File("a.png"), File("b.txt"), new(Desk + "Folder", "Folder", DesktopItemKind.Folder), new(Desk + "App.lnk", "App", DesktopItemKind.Shortcut)];
        foreach (var source in Enum.GetValues<FenceSource>())
        {
            foreach (var types in new FenceFileType[][] { [], [FenceFileType.Images], [FenceFileType.Folders, FenceFileType.Shortcuts] })
            {
                foreach (var item in listing)
                {
                    var view = ViewState.Create("Home");
                    var state = new AppState { Views = [view], ActiveViewId = view.Id };
                    var (widget, fence) = Fence("fence", source, types);
                    view.AddRange([widget, new WidgetInstance { Id = "icon", Config = new DeskIconFake { Item = item.Key }, Rect = new FracRect(0, 0, 0.05, 0.05) }]);

                    var said = DesktopFences.TakesBack(FenceIndex.Of(view.Design), [], [item.Key], key => listing.FirstOrDefault(i => i.Key == key));
                    DesktopFences.Collect(state, listing);

                    Assert.True(fence.Items.Contains(item.Key) == said is not null, $"{source} [{string.Join(",", types)}] {item.Name}: said {said is not null}");
                }
            }
        }
    }

    [Fact]
    public void S25127_one_held_item_among_several_is_enough_and_its_own_fence_is_named()
    {
        var view = ViewState.Create("Home");
        var (firstWidget, _) = Fence("first", FenceSource.Desktop, FenceFileType.Images);
        var (ownWidget, own) = Fence("own", FenceSource.Desktop, FenceFileType.Images);
        own.Items.Add(Desk + "a.png");
        view.AddRange([firstWidget, ownWidget, Icon("a.png"), Icon("b.txt")]);
        IReadOnlyList<DesktopItem> listing = [File("a.png"), File("b.txt"), File("c.png")];
        DesktopItem? Listed(string key) => listing.FirstOrDefault(i => i.Key == key);
        var fences = FenceIndex.Of(view.Design);

        Assert.Equal("own", DesktopFences.TakesBack(fences, [], [Desk + "b.txt", Desk + "a.png"], Listed)?.Fence.Widget.Id);
        Assert.Equal("first", DesktopFences.TakesBack(fences, [], [Desk + "c.png"], Listed)?.Fence.Widget.Id);
        Assert.Null(DesktopFences.TakesBack(fences, [], [Desk + "b.txt"], Listed));
    }

    [Fact]
    public void S24960_an_item_is_taken_back_from_another_view_exactly_where_the_next_collect_would_take_it()
    {
        IReadOnlyList<DesktopItem> listing = [File("a.png"), File("b.txt")];
        foreach (var source in Enum.GetValues<FenceSource>())
        {
            foreach (var rules in new FenceRuleSet[] { new(), new() { Types = [FenceFileType.Images] }, new() { Everything = true } })
            {
                foreach (var item in listing)
                {
                    // The fence had it; it stands free on the other view now.
                    var (home, work) = (ViewState.Create("Home"), ViewState.Create("Work"));
                    var state = new AppState { Views = [home, work], ActiveViewId = home.Id };
                    var (widget, fence) = Fence("fence", source);
                    fence.Rules = rules;
                    home.Add(widget);
                    work.Add(new WidgetInstance { Id = "icon", Config = new DeskIconFake { Item = item.Key }, Rect = new FracRect(0, 0, 0.05, 0.05) });

                    var said = DesktopFences.TakesBack(FenceIndex.Of(work.Design), DesktopFences.Elsewhere(state, work), [item.Key], key => listing.FirstOrDefault(i => i.Key == key));
                    DesktopFences.Collect(state, listing, key => new WidgetInstance { Id = "taken", Config = new DeskIconFake { Item = key } });

                    Assert.True(fence.Items.Contains(item.Key) == said is not null, $"{source} everything {rules.Everything} {item.Name}: said {said is not null}");
                }
            }
        }
    }

    [Fact]
    public void S24960_of_two_fences_elsewhere_the_one_that_has_it_is_named()
    {
        var (home, work) = (ViewState.Create("Home"), ViewState.Create("Work"));
        var state = new AppState { Views = [home, work], ActiveViewId = home.Id };
        var (first, _) = Fence("first", FenceSource.Desktop, FenceFileType.Images);
        var (second, has) = Fence("second", FenceSource.Desktop, FenceFileType.Images);
        has.Items.Add(Desk + "a.png");
        home.AddRange([first, second]);

        Assert.Equal("second", DesktopFences.TakesBack(FenceIndex.Of(work.Design), DesktopFences.Elsewhere(state, work), [Desk + "a.png"], _ => File("a.png"))?.Fence.Widget.Id);
        Assert.Empty(DesktopFences.Elsewhere(new AppState { Views = [work] }, work));
    }

    [Fact]
    public void S25127_an_own_icon_and_a_file_windows_does_not_list_may_go_free()
    {
        var view = ViewState.Create("Home");
        var (widget, fence) = Fence("all", FenceSource.Desktop);
        fence.Rules = new FenceRuleSet { Everything = true };
        view.Add(widget);

        Assert.Null(DesktopFences.TakesBack(FenceIndex.Of(view.Design), [], [DesktopItemKeys.Of(new DeskIconFake { ItemId = "anna" }), Desk + "hidden.png"], _ => null));
    }

    [Fact]
    public void S13023_a_search_fence_holds_no_desktop_item_and_new_items_never_route_to_it()
    {
        var view = ViewState.Create("Home");
        var state = new AppState { Views = [view], ActiveViewId = view.Id };
        var (widget, fence) = Fence("search", FenceSource.Search, FenceFileType.Images);
        fence.Items.Add(Desk + "a.png");
        view.Add(widget);

        var released = DesktopFences.Collect(state, [File("a.png")]);

        Assert.Empty(fence.Items);
        Assert.Equal(["a.png"], Names(Assert.Single(released).Keys));
        Assert.Null(DesktopFences.Route(view, File("b.png")));
        Assert.Equal(0, DesktopFences.MoveIn(view.Design, "search", [Desk + "a.png"], 0));
    }

    // ---- the search's query ([S-13023]) ----------------------------------------------------------------------------

    [Fact]
    public void S13023_the_query_is_any_kind_or_the_name_then_the_recency()
    {
        var rules = new FenceRuleSet { Types = [FenceFileType.Shortcuts, FenceFileType.Folders], Extensions = [".dwg"], NameContains = "ra\"te" };
        var query = new FenceQuery { Folder = @"D:\Projects", Modified = FenceRecency.Week };

        var aqs = FenceSearch.Aqs(rules, query, Now);
        Assert.Equal("(ext:.lnk OR ext:.url OR kind:folder OR ext:.dwg OR System.FileName:~~\"rate\") System.DateModified:>=2026-11-12", aqs);

        // One kind alone needs no brackets; no rule searches nothing.
        Assert.Equal("ext:.dwg", FenceSearch.Aqs(new FenceRuleSet { Extensions = [".dwg"] }, new FenceQuery(), Now));
        Assert.Equal(string.Empty, FenceSearch.Aqs(new FenceRuleSet(), query, Now));
    }

    [Fact]
    public void S13023_what_the_index_answers_is_checked_newest_first_once_each_and_cut_at_the_count()
    {
        var rules = new FenceRuleSet { Types = [FenceFileType.Images] };
        var query = new FenceQuery { Modified = FenceRecency.Month, Max = 2 };
        FoundFile[] found =
        [
            new(@"C:\p\old.png", "old.png", false, Now.AddMonths(-2)),
            new(@"C:\p\a.png", "a.png", false, Now.AddDays(-3)),
            new(@"C:\p\A.PNG", "A.PNG", false, Now.AddDays(-3)),
            new(@"C:\p\b.jpg", "b.jpg", false, Now.AddDays(-1)),
            new(@"C:\p\c.webp", "c.webp", false, Now.AddDays(-9)),
            new(@"C:\p\notes.txt", "notes.txt", false, Now),
            new(@"C:\p\pics.png", "pics.png", true, Now),
            new(@"C:\p\undated.png", "undated.png", false, null),
        ];

        var shown = FenceSearch.Shown(rules, query, found, Now);

        Assert.Equal(["b.jpg", "a.png"], shown.Select(f => f.Name));
        Assert.True(FenceSearch.Matches(rules, new FenceQuery(), found[^1], Now));
    }

    [Fact]
    public void S13023_a_stored_query_is_made_whole()
    {
        var query = new FenceQuery { Folder = "relative\\dir", Modified = (FenceRecency)42, Max = 9000 };

        Assert.Equal(3, FenceSearch.Repair(query).Count);
        Assert.Equal(string.Empty, query.Folder);
        Assert.Equal(FenceRecency.Any, query.Modified);
        Assert.Equal(FenceSearch.MostResults, query.Max);

        var good = new FenceQuery { Folder = @"C:\Users\a\Pictures", Max = 10 };
        Assert.Empty(FenceSearch.Repair(good));
        Assert.Empty(FenceSearch.Repair(new FenceQuery { Folder = @"D:\" }));
    }
}
