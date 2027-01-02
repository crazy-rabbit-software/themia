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

/// <summary>[S-25050]..[S-25065] Several fences in one frame: whose an icon is through every operation, and what an undo puts back.</summary>
public sealed class FenceTabsTests
{
    private const string Desk = @"C:\Users\a\Desktop\";

    private static readonly ScreenMetrics Screen = new(1000, 800);

    private readonly AppState _state = new();
    private readonly List<string> _all = [];

    public FenceTabsTests()
    {
        _state.Views.Add(ViewState.Create("Home"));
    }

    private ViewState View => _state.Views[0];

    private Arrangement Layout => View.Arrangement;

    private WidgetInstance Fence(string id, params string[] names)
    {
        foreach (var name in names)
        {
            _all.Add(Desk + name);
            View.Add(new WidgetInstance { Id = name, Config = new DesktopItemConfig { Item = Desk + name }, Rect = new FracRect(0, 0, 0.1, 0.1) });
        }

        var fence = new WidgetInstance { Id = id, Config = new FenceConfig { Name = id, Items = [.. names.Select(n => Desk + n)] }, Rect = new FracRect(0.1, 0.1, 0.3, 0.3) };
        View.Add(fence);
        return fence;
    }

    private static IEnumerable<string> Short(IEnumerable<string> keys) => keys.Select(k => k.Replace(Desk, string.Empty, StringComparison.Ordinal));

    private string Tabs(string id) => string.Join(" | ", FenceTabs.Of((IHoldsDesktopItems)Layout.Find(id)!.Config)
        .Select(t => $"{t.Name}{(ReferenceEquals(t, Layout.Find(id)!.Config) ? "*" : string.Empty)}:{string.Join(",", Short(t.Items))}"));

    private string Id(string frame, string name) => DesktopFences.On(Layout).First(on => on.Widget.Id == frame && on.Fence.Name == name).Id;

    private bool Combine(string into, params string[] ids) => DesktopFences.Combine(_state, Layout, into, ids, show: true) > 0;

    private List<DesktopItem> Listing(params string[] more) => [.. _all.Concat(more.Select(n => Desk + n)).Select(k => new DesktopItem(k, Path.GetFileName(k), DesktopItemKind.File))];

    private void Free(string name, double x, double y)
    {
        _all.Add(Desk + name);
        View.Add(new WidgetInstance { Id = name, Config = new DesktopItemConfig { Item = Desk + name }, Rect = new FracRect(x, y, 0.1, 0.1) });
    }

    /// <summary>[S-25005] Tabs stand in the order of the fences as any fence, shown or not: the first that matches takes the item.</summary>
    [Fact]
    public void S25050_a_tab_that_is_not_shown_has_its_turn_among_the_fences_that_sort()
    {
        Fence("A");
        Fence("B");
        Fence("C");
        Combine("A", "B");
        foreach (var on in DesktopFences.On(Layout).Where(on => on.Fence.Name is "A" or "C").ToList())
        {
            on.Fence.Rules.Extensions = [".txt"];
        }

        Assert.Equal("A: | B*:", Tabs("A"));
        Assert.Equal(["A", "C"], DesktopFences.Sorting(View).Select(f => ((FenceConfig)f).Name));
        var item = new DesktopItem(Desk + "n.txt", "n.txt", DesktopItemKind.File);
        Assert.Equal(Id("A", "A"), DesktopFences.Route(View, item));
        Assert.True(DesktopFences.Reorder(View, 1, 0));
        Assert.Equal("C", DesktopFences.Route(View, item));
        Assert.Equal("A: | B*:", Tabs("A"));
    }

    /// <summary>[S-25006] Sort the desktop now on a tab that is not shown: what matches goes into that one, and nothing of the other tabs.</summary>
    [Fact]
    public void S25050_sort_the_desktop_now_fills_a_tab_that_is_not_shown()
    {
        Fence("A", "a.txt");
        Fence("B");
        Combine("A", "B");
        Assert.True(DesktopFences.ShowTab(Layout, Id("A", "A")));
        DesktopFences.On(Layout).First(on => on.Fence.Name == "B").Fence.Rules.Extensions = [".txt"];
        Free("b.txt", 0.8, 0.8);
        Free("c.png", 0.6, 0.8);
        Assert.Equal(1, DesktopFences.SortNow(_state, Layout, Id("A", "B"), Listing()).Sum(f => f.Count));
        Assert.Equal("A*:a.txt | B:b.txt", Tabs("A"));
        Whole();
    }

    /// <summary>[S-25108] With the icon grid on, the icons of a removed tab, shown or not, stand in cells of their own.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S25056_the_icons_of_a_removed_tab_stand_in_the_cells_of_the_icon_grid(bool shown)
    {
        View.IconGrid = new IconGrid(true);
        Fence("A", "1");
        Fence("B", "2", "3", "4");
        Combine("A", "B");
        Assert.True(shown || DesktopFences.ShowTab(Layout, Id("A", "A")));
        Assert.Equal(0, DesktopFences.PutBackTab(View, Id("A", "B"), Screen, View.IconLook.Cell));
        var cells = IconCells.Of(Layout, Screen)!.Value;
        var at = new[] { "2", "3", "4" }.Select(n => cells.On(GridBoxes.Cells(Layout.Find(n)!.Rect, GridGeometry.GridDims(Screen)).Box)).ToList();
        Assert.All(at, cell => Assert.NotNull(cell));
        Assert.Equal(3, at.Distinct().Count());
        Whole();
    }

    /// <summary>[S-24994] Copy style gives a frame another's look and leaves it its tabs, and a tab's own colour its own.</summary>
    [Fact]
    public void S25050_a_style_copied_onto_a_frame_leaves_its_tabs()
    {
        Fence("A", "1");
        Fence("B", "2");
        Combine("A", "B");
        var (frame, model) = (Layout.Find("A")!.Widget, Fence("M").Widget);
        (model.TitleFont, model.TitleButtonsOnHover, model.NeverFades) = ("Georgia", true, true);
        var before = Tabs("A");
        frame.CopyLookFrom(model);
        Assert.Equal(("Georgia", true, true), (frame.TitleFont, frame.TitleButtonsOnHover, frame.NeverFades));
        Assert.Equal(before, Tabs("A"));
        Whole();
    }

    /// <summary>[S-24958] Move to view takes an icon out of a tab that is not shown.</summary>
    [Fact]
    public void S25050_an_icon_of_a_tab_that_is_not_shown_moves_to_another_view()
    {
        Fence("A", "1");
        Fence("B", "2", "3");
        Combine("A", "B");
        Assert.True(DesktopFences.ShowTab(Layout, Id("A", "A")));
        _state.Views.Add(ViewState.Create("Work"));
        Assert.Equal(1, DesktopViews.MoveTo(_state, _state.Views[1], [Desk + "2"], Screen));
        Assert.Equal("A*:1 | B:3", Tabs("A"));
        Assert.NotNull(_state.Views[1].Arrangement.Find("2"));
        Assert.Null(Layout.Find("2"));
    }

    /// <summary>Every icon is on the view once, in one fence at most, and no tab carries another.</summary>
    private void Whole()
    {
        Assert.Equal(_all.Order(), View.Widgets.Select(w => w.Config).OfType<IDesktopItemConfig>().Select(DesktopItemKeys.Of).Order());
        var held = DesktopFences.On(Layout).SelectMany(on => on.Fence.Items).ToList();
        Assert.Equal(held.Count, held.Distinct().Count());
        Assert.All(held, key => Assert.Contains(key, _all));
        foreach (var on in DesktopFences.On(Layout))
        {
            Assert.True(on.Shown || (on.Fence.Tabs.Count == 0 && on.Fence.Head.Place == HeadPlace.Top && !on.Fence.Head.RollUp), "a tab that is not shown has nothing of the frame's");
        }

        Assert.Equal(DesktopFences.On(Layout).Count(), DesktopFences.On(Layout).Select(on => on.Key).Distinct().Count());
    }

    [Fact]
    public void S25050_a_fence_without_tabs_is_a_frame_of_one()
    {
        Fence("A", "1");
        var on = Assert.Single(DesktopFences.On(Layout));
        Assert.Equal(("A", "A", true), (on.Id, on.Key, on.Shown));
        Assert.Same(on.Fence, Assert.Single(FenceTabs.Of(on.Fence)));
    }

    [Fact]
    public void S25052_fences_join_as_tabs_with_their_icons_and_the_frame_keeps_its_box_and_title_bar()
    {
        var a = Fence("A", "1", "2");
        var b = Fence("B", "3");
        var c = Fence("C");
        ((FenceConfig)a.Config).Head.Place = HeadPlace.Bottom;
        ((FenceConfig)b.Config).Head.Icon = "b";
        ((FenceConfig)b.Config).Rules.Everything = true;
        Assert.True(Combine("A", "B", "C"));
        Assert.Equal("A:1,2 | B*:3 | C:", Tabs("A"));
        Assert.Equal((HeadPlace.Bottom, "b"), (((FenceConfig)Layout.Find("A")!.Config).Head.Place, ((FenceConfig)Layout.Find("A")!.Config).Head.Icon));
        Assert.Null(Layout.Find("B"));
        Assert.Null(Layout.Find("C"));
        Whole();

        // One with tabs joins with all of them.
        Fence("D", "4");
        Assert.True(Combine("D", "A"));
        Assert.Equal("D:4 | A*:1,2 | B:3 | C:", Tabs("D"));
        Assert.True(DesktopFences.On(Layout).First(on => on.Fence.Name == "B").Fence.Rules.Everything);
        Whole();
    }

    [Fact]
    public void S25051_showing_a_tab_keeps_what_each_holds_and_hides_the_others_icons()
    {
        Fence("A", "1", "2");
        Fence("B", "3");
        Combine("A", "B");
        DesktopFences.Lay(Layout, Screen);
        Assert.Equal(["1", "2"], DesktopFences.Hidden(Layout, Screen).Order());

        var (first, second) = (DesktopFences.On(Layout).First().Key, DesktopFences.On(Layout).Last().Key);
        Assert.True(DesktopFences.ShowTab(Layout, Id("A", "A")));
        Assert.False(DesktopFences.ShowTab(Layout, first));
        Assert.Equal("A*:1,2 | B:3", Tabs("A"));
        Assert.Equal((first, second), (DesktopFences.On(Layout).First().Key, DesktopFences.On(Layout).Last().Key));
        DesktopFences.Lay(Layout, Screen);
        Assert.Equal(["3"], DesktopFences.Hidden(Layout, Screen));
        Whole();
    }

    [Fact]
    public void S25053_a_new_tab_stands_after_the_shown_one_and_its_icons_look_as_that_ones()
    {
        var a = Fence("A", "1");
        Fence("B");
        Combine("A", "B");
        DesktopFences.ShowTab(Layout, Id("A", "A"));
        ((FenceConfig)a.Config).IconSize = DesktopIconSize.Large;
        Assert.True(DesktopFences.AddTab(Layout, "A", new FenceConfig { Name = "N" }));
        Assert.Equal("A:1 | N*: | B:", Tabs("A"));
        Assert.Equal(DesktopIconSize.Large, ((FenceConfig)Layout.Find("A")!.Config).IconSize);
        Whole();
    }

    [Fact]
    public void S25054_a_tab_moves_among_the_others_and_the_shown_one_stays()
    {
        Fence("A");
        Fence("B");
        Fence("C");
        Combine("A", "B", "C");
        Assert.True(DesktopFences.MoveTab(Layout, Id("A", "A"), 9));
        Assert.Equal("B*: | C: | A:", Tabs("A"));
        Assert.True(DesktopFences.MoveTab(Layout, "A", 1));
        Assert.Equal("C: | B*: | A:", Tabs("A"));
        Assert.False(DesktopFences.MoveTab(Layout, "A", 1));
    }

    [Fact]
    public void S25055_a_tab_taken_out_is_a_fence_of_its_own_beside_the_frame()
    {
        Fence("A", "1");
        Fence("B", "2", "3");
        Fence("C", "4");
        Combine("A", "B", "C");
        ((FenceConfig)Layout.Find("A")!.Config).Head.Place = HeadPlace.Bottom;
        var box = DesktopFences.Beside(Layout, Layout.Find("A")!, Screen);
        Assert.False(Lattice.Overlaps(box, Layout.Find("A")!.Rect));
        var made = DesktopFences.Separate(Layout, "A", box)!;
        Assert.Equal("A:1 | C*:4", Tabs("A"));
        Assert.Equal("B*:2,3", Tabs(made.Id));
        Assert.Equal(HeadPlace.Bottom, ((FenceConfig)made.Config).Head.Place);
        Assert.Null(((FenceConfig)made.Config).TabId);
        Whole();

        made = DesktopFences.Separate(Layout, Id("A", "A"), box)!;
        Assert.Equal("A*:1", Tabs(made.Id));
        Assert.Equal("C*:4", Tabs("A"));
        Assert.Null(DesktopFences.Separate(Layout, "A", box));
        Whole();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S25056_a_removed_tab_puts_its_icons_on_the_free_desktop(bool shown)
    {
        Fence("A", "1", "2");
        Fence("B", "3", "4");
        Combine("A", "B");
        DesktopFences.Lay(Layout, Screen);
        Assert.Equal(0, DesktopFences.PutBackTab(View, Id("A", shown ? "B" : "A"), Screen, new SizeDip(80, 80)));
        Assert.Equal(shown ? "A*:1,2" : "B*:3,4", Tabs("A"));
        var free = DesktopFences.FreeIcons(Layout);
        Assert.Equal(shown ? ["3", "4"] : ["1", "2"], free.Select(w => w.Id).Order());
        Assert.All(free, w => Assert.False(Lattice.Overlaps(w.Rect, Layout.Find("A")!.Rect)));
        Whole();
    }

    [Fact]
    public void S25056_a_removed_frame_puts_the_icons_of_every_tab_on_the_free_desktop()
    {
        Fence("A", "1", "2");
        Fence("B", "3", "4");
        Combine("A", "B");
        DesktopFences.Lay(Layout, Screen);
        Assert.Equal(0, DesktopFences.PutBack(View, "A", Screen, new SizeDip(80, 80)));
        Assert.Empty(DesktopFences.On(Layout));
        var free = DesktopFences.FreeIcons(Layout);
        Assert.Equal(4, free.Count);
        Assert.DoesNotContain(free, w => free.Any(o => o != w && Lattice.Overlaps(o.Rect, w.Rect)));
        Whole();
    }

    [Fact]
    public void S25058_icons_let_go_on_a_tab_are_that_tabs_at_its_end()
    {
        Fence("A", "1", "2");
        Fence("B", "3");
        Combine("A", "B");
        DesktopFences.Lay(Layout, Screen);
        var tab = Id("A", "A");
        var landed = new Dictionary<string, FracRect> { ["3"] = new FracRect(0.15, 0.1, 0.1, 0.1) };
        var preview = DesktopFences.Preview(FenceIndex.Of(Layout), landed, "3", Screen, (0.1, 0.1), tab: tab)!;
        Assert.True(preview.AtHead);
        Assert.Equal("A", preview.Target!.Value.Fence.Name);
        Layout.Find("3")!.Rect = landed["3"];
        Assert.Equal(1, DesktopFences.Land(Layout, ["3"], "3", Screen, (0.1, 0.1), tab: tab));
        Assert.Equal("A:1,2,3 | B*:", Tabs("A"));
        Whole();
    }

    [Fact]
    public void S25059_a_tab_that_is_not_shown_collects_by_its_rules()
    {
        Fence("A", "a.txt");
        Fence("B");
        Combine("A", "B");
        DesktopFences.ShowTab(Layout, Id("A", "A"));
        var hidden = DesktopFences.On(Layout).Last().Fence;
        (hidden.Source, hidden.Rules.Everything) = (FenceSource.Desktop, true);
        _all.Add(Desk + "b.txt");
        View.Add(new WidgetInstance { Id = "b.txt", Config = new DesktopItemConfig { Item = Desk + "b.txt" }, Rect = new FracRect(0.8, 0.8, 0.1, 0.1) });
        var listing = _all.ConvertAll(k => new DesktopItem(k, Path.GetFileName(k), DesktopItemKind.File));
        Assert.Empty(DesktopFences.Collect(_state, listing));
        Assert.Equal("A*:a.txt | B:b.txt", Tabs("A"));

        // A new one arrives in it, and it takes a free one back.
        Assert.Equal(Id("A", "B"), DesktopFences.Route(View, new DesktopItem(Desk + "c.txt", "c.txt", DesktopItemKind.File)));
        Assert.Equal("B", DesktopFences.TakesBack(FenceIndex.Of(Layout), [], [Desk + "b.txt"], key => listing.Find(i => i.Key == key))!.Fence.Fence.Name);
        Whole();
    }

    [Fact]
    public void S25062_one_undo_step_takes_each_change_back_whole_and_keeps_what_the_fences_were_told_since()
    {
        Fence("A", "1", "2");
        Fence("B", "3");
        Fence("C", "4");
        var apart = LayoutShape.Capture(_state);
        Combine("A", "B", "C");
        var joined = LayoutShape.Capture(_state);
        Assert.False(apart.SameLayout(joined));
        ((FenceConfig)Layout.Find("A")!.Config).Name = "Told";
        ((FenceConfig)Layout.Find("A")!.Config).Head.Icon = "i";

        apart.RestoreInto(_state);
        Assert.Equal(("A*:1,2", "Told*:3", "C*:4"), (Tabs("A"), Tabs("B"), Tabs("C")));
        Assert.Equal(("i", string.Empty), (((FenceConfig)Layout.Find("B")!.Config).Head.Icon, ((FenceConfig)Layout.Find("A")!.Config).Head.Icon));
        Assert.True(apart.SameLayout(LayoutShape.Capture(_state)));
        Whole();
        joined.RestoreInto(_state);
        Assert.Equal("A*:1,2 | Told:3 | C:4", Tabs("A"));
        Assert.True(joined.SameLayout(LayoutShape.Capture(_state)), "which tab is shown is no change of the arrangement");
        Whole();

        DesktopFences.PutBackTab(View, Id("A", "Told"), Screen, new SizeDip(80, 80));
        joined.RestoreInto(_state);
        Assert.Equal("A*:1,2 | Told:3 | C:4", Tabs("A"));
        DesktopFences.PutBack(View, "A", Screen, new SizeDip(80, 80));
        joined.RestoreInto(_state);
        Assert.Equal("A:1,2 | Told*:3 | C:4", Tabs("A"));
        _ = DesktopFences.Separate(Layout, "A", new FracRect(0.6, 0.1, 0.3, 0.3));
        Assert.Equal(2, View.Widgets.Count(w => w.Config is IHoldsDesktopItems));
        joined.RestoreInto(_state);
        Assert.Equal(4, DesktopFences.AllHeld(_state).Count());
        Whole();
    }

    [Fact]
    public void S25063_tabs_of_a_file_are_made_whole_on_load()
    {
        var inner = new FenceConfig { Name = "C", Items = [Desk + "1", Desk + "3"] };
        var a = Fence("A", "1", "2", "3");
        ((FenceConfig)a.Config).Items.RemoveAt(2);
        ((IHoldsDesktopItems)a.Config).SetTabs([new FenceConfig { Name = "B", Tabs = [inner], TabAt = 7 }], 5);
        Assert.NotEmpty(DesktopFences.Repair(_state));
        Assert.Equal("C:1,3 | B: | A*:2", Tabs("A"));
        Assert.Equal(3, FenceTabs.Of((IHoldsDesktopItems)a.Config).Select(t => t.TabId).Distinct().Count());
        Assert.Empty(DesktopFences.Repair(_state));
        Whole();
    }

    [Fact]
    public void S25063_a_frame_is_read_back_as_it_was_written_and_a_fence_from_before_tabs_is_one_without()
    {
        Fence("A", "1");
        Fence("B", "2");
        Combine("A", "B");
        var config = Layout.Find("A")!.Config;
        var json = JsonSerializer.Serialize(config, StateJson.WidgetConfig);
        var back = (FenceConfig)JsonSerializer.Deserialize(json, StateJson.WidgetConfig)!;
        Assert.Equal(FenceTabs.Of((FenceConfig)config).Select(t => (t.Name, t.TabId, string.Join(",", t.Items))), FenceTabs.Of(back).Select(t => (t.Name, t.TabId, string.Join(",", t.Items))));

        var old = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize((WidgetConfig)new FenceConfig { Name = "Old", Items = ["x"] }, StateJson.WidgetConfig))!.AsObject();
        foreach (var name in (string[])["tabs", "tabAt", "tabId", "tabColour"])
        {
            old.Remove(name);
        }

        var read = (FenceConfig)JsonSerializer.Deserialize(old.ToJsonString(), StateJson.WidgetConfig)!;
        Assert.Empty(read.Repair());
        Assert.Equal(["Old"], FenceTabs.Of(read).Select(t => t.Name));
    }

    [Fact]
    public void S25065_a_frame_counts_to_the_licence_as_the_fences_in_it()
    {
        Fence("A");
        Fence("B", "1");
        Assert.Equal(2, LicenseUsage.Of(_state).Widgets);
        Combine("A", "B");
        Assert.Equal(2, LicenseUsage.Of(_state).Widgets);
    }

    [Fact]
    public void S25064_a_fence_taken_to_another_view_takes_the_icons_of_all_its_tabs()
    {
        Fence("A", "1");
        Fence("B", "2");
        Combine("A", "B");
        var carried = DesktopFences.Carried(_state, View, Layout.Find("A")!.Widget);
        Assert.Equal(["1", "2"], carried.Select(w => w.Id).Order());
    }

    [Fact]
    public void S25061_a_copied_fence_holds_the_copies_of_all_its_tabs()
    {
        var own = new DesktopItemConfig { ItemId = "own" };
        var made = new DesktopItemConfig { ItemId = "copy" };
        var fence = new FenceConfig { Items = [Desk + "1"], Tabs = [new FenceConfig { Items = [DesktopItemKeys.Of(own), Desk + "2"] }] };
        var copy = (FenceConfig)fence.Clone();
        DesktopFences.Rekey([(fence, copy), (own, made)]);
        Assert.Equal([DesktopItemKeys.Of(made)], DesktopFences.AllOf(copy));
    }

    /// <summary>Two thousand changes one after another, each taken back now and then: an icon is never lost and never in two places.</summary>
    [Fact]
    public void S25052_no_order_of_changes_loses_an_icon_or_has_it_twice()
    {
        var random = new Random(25052);
        for (var i = 0; i < 4; i++)
        {
            Fence($"F{i}", [.. Enumerable.Range(0, 3).Select(n => $"{i}{n}")]);
        }

        for (var step = 0; step < 2000; step++)
        {
            var fences = DesktopFences.On(Layout).ToList();
            var before = LayoutShape.Capture(_state);
            FenceOn Any() => fences[random.Next(fences.Count)];
            switch (fences.Count == 0 ? 8 : random.Next(9))
            {
                case 0:
                    DesktopFences.Combine(_state, Layout, Any().Widget.Id, [Any().Widget.Id, Any().Widget.Id], random.Next(2) == 0, random.Next(4));
                    break;
                case 1:
                    DesktopFences.ShowTab(Layout, Any().Key);
                    break;
                case 2:
                    DesktopFences.MoveTab(Layout, Any().Id, random.Next(4));
                    break;
                case 3:
                    _ = DesktopFences.Separate(Layout, Any().Id, new FracRect(0.5, 0.5, 0.3, 0.3));
                    break;
                case 4:
                    DesktopFences.PutBackTab(View, Any().Id, Screen, new SizeDip(80, 80));
                    break;
                case 5 when fences.Count > 3:
                    DesktopFences.PutBack(View, Any().Widget.Id, Screen, new SizeDip(80, 80));
                    break;
                case 6:
                    DesktopFences.MoveIn(Layout, Any().Id, [_all[random.Next(_all.Count)], _all[random.Next(_all.Count)]], random.Next(5));
                    break;
                case 7:
                    DesktopFences.TakeOut(View, [_all[random.Next(_all.Count)]]);
                    break;
                default:
                    View.Add(new WidgetInstance { Id = $"N{step}", Config = new FenceConfig { Name = $"N{step}" }, Rect = new FracRect(0.2, 0.2, 0.3, 0.3) });
                    break;
            }

            DesktopFences.Lay(Layout, Screen);
            Whole();
            if (random.Next(3) == 0)
            {
                before.RestoreInto(_state);
                Assert.True(before.SameLayout(LayoutShape.Capture(_state)), $"step {step}");
                Whole();
            }
        }
    }
}
