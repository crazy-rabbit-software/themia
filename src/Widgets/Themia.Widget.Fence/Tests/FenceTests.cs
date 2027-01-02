using System.Text.Json;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Storage;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Xunit;
using Themia.Sdk.Bases.Head;

namespace Themia.Widget.Fence.Tests;

/// <summary>[S-10900]..[S-10920] The fence widget's rules, with the real kind registered.</summary>
public sealed class FenceTests
{
    private const string Desk = @"C:\Users\a\Desktop\";

    private static WidgetDescriptor Kind => ModuleCatalog.Of(new WidgetId("fence"));

    [Fact]
    public void S24899_a_fence_that_shows_only_what_matches_says_its_filter()
    {
        (string?, string?) Said(FenceSource source, FenceRuleSet rules) => FenceFilter.Words(source, rules) is var (whole, brief) ? (whole?.Text, brief?.Text) : default;
        var all = new FenceRuleSet { Types = [FenceFileType.Documents, FenceFileType.Images], Extensions = [".psd"], NameContains = "invoice" };

        Assert.Equal((null, null), Said(FenceSource.Held, all));
        Assert.Equal((null, null), Said(FenceSource.Desktop, new FenceRuleSet()));
        Assert.Equal(("Images", null), Said(FenceSource.Desktop, new FenceRuleSet { Types = [FenceFileType.Images] }));
        Assert.Equal(("Images, Documents, .psd, \u201Cinvoice\u201D", "Images +3"), Said(FenceSource.Desktop, all));
        Assert.Equal(("\u201CA rather long name\u2026\u201D", null), Said(FenceSource.Search, new FenceRuleSet { NameContains = "A rather long name to look for" }));

        // All items is the desktop's: a search says its other rules.
        all.Everything = true;
        Assert.Equal((FenceStr.Fence_Rules_Everything.Text(), null), Said(FenceSource.Desktop, all));
        Assert.Equal("Images +3", Said(FenceSource.Search, all).Item2);
    }

    [Fact]
    public void S25008_further_rules_are_said_in_the_title_bar_and_beside_a_held_icon()
    {
        var rules = new FenceRuleSet
        {
            Types = [FenceFileType.Documents],
            Combine = FenceCombine.All,
            More =
            [
                new FenceRule { Kind = FenceRuleKind.Name, Test = FenceRuleTest.Contains, Text = "draft", Not = true },
                FenceRules.New(FenceRuleKind.Name),
                new FenceRule { Kind = FenceRuleKind.Size, Test = FenceRuleTest.Larger, Amount = 10 * 1024 * 1024 },
                new FenceRule { Kind = FenceRuleKind.Target, Test = FenceRuleTest.StartsWith, Text = "steam://" },
                new FenceRule { Kind = FenceRuleKind.Changed, Test = FenceRuleTest.Newer, Amount = 7, Not = true },
            ],
        };

        // The one that says nothing yet is left out.
        string[] said = ["Documents", "Does not contain \u201Cdraft\u201D", "Larger than 10 MB", "Shortcut target: Starts with \u201Csteam://\u201D", "Not: Date modified: Newer than 7 days"];
        var (whole, brief) = FenceFilter.Words(FenceSource.Desktop, rules);
        Assert.Equal(("All of: " + string.Join(", ", said), "All of: Documents +4"), (whole?.Text, brief?.Text));
        Assert.Equal("All of: " + string.Join(", ", said.Take(3)) + " +2", ((IHoldsDesktopItems)new FenceConfig { Source = FenceSource.Desktop, Rules = rules }).Takes);

        // One rule alone is not "all of" anything; a fence that holds what is put in it says nothing.
        rules.More.Clear();
        Assert.Equal("Documents", FenceFilter.Brief(rules));
        Assert.Empty(((IHoldsDesktopItems)new FenceConfig { Rules = rules }).Takes);
        Assert.Null(FenceFilter.Say(FenceRules.New(FenceRuleKind.Target)));
    }

    [Fact]
    public void S25009_further_rules_are_stored_and_read_back_and_an_old_fence_has_none()
    {
        var config = Full();
        config.Rules.More = [new FenceRule { Kind = FenceRuleKind.Changed, Test = FenceRuleTest.Older, Amount = 30, Not = true }];
        (config.Rules.Combine, config.Rules.Place) = (FenceCombine.All, 2);

        var back = Assert.IsType<FenceConfig>(JsonSerializer.Deserialize(JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig), StateJson.WidgetConfig));
        Assert.Empty(back.Repair());
        Assert.Equal(FenceRules.Stamp(config.Rules), FenceRules.Stamp(back.Rules));
        Assert.Equal(FenceRules.Stamp(config.Rules), FenceRules.Stamp(((FenceConfig)config.Clone()).Rules));

        // As one was stored before it had any.
        var json = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize<WidgetConfig>(Full(), StateJson.WidgetConfig))!.AsObject();
        var stored = json["rules"]!.AsObject();
        Assert.True(stored.Remove("more") && stored.Remove("combine") && stored.Remove("place"));
        var old = Assert.IsType<FenceConfig>(JsonSerializer.Deserialize<WidgetConfig>(json.ToJsonString(), StateJson.WidgetConfig));
        Assert.Empty(old.Repair());
        Assert.Empty(old.Rules.More);
        Assert.Equal(FenceCombine.Any, old.Rules.Combine);
    }

    /// <summary>A desktop of made-up counts that notes what it was asked.</summary>
    private sealed class Desktop(IHoldsDesktopItems? other = null) : IFenceSorting
    {
        public List<string> Asked { get; } = [];

        public (int Matching, int Loose) Now { get; set; } = (7, 3);

        public (int Matching, int Loose) Count(IHoldsDesktopItems fence) => Now;

        public IReadOnlyList<IHoldsDesktopItems> Order(IHoldsDesktopItems fence) => other is null ? [fence] : [other, fence];

        public void Reorder(IHoldsDesktopItems fence, int from, int to) => Asked.Add($"{from}>{to}");

        public void SortNow(IHoldsDesktopItems fence) => Asked.Add("sort");

        public IDisposable Watch(Action read) => new MemoryStream();
    }

    private static WidgetMenuLines Page(FenceConfig fence, IFenceSorting? desktop, Action? saved = null)
    {
        var menu = new WidgetMenuLines(saved ?? (() => { })) { FenceSorting = desktop };
        new FenceModule().MenuLines(menu, fence);
        return menu;
    }

    [Fact]
    public void S25009_a_new_fences_page_shows_one_more_line_and_the_rest_once_it_has_rules()
    {
        string[] further = [FenceStr.Fence_More.Text(), FenceStr.Fence_Matching.Text(), FenceStr.Fence_SortNow.Text(), FenceStr.Fence_Order.Text()];
        string[] Shown(FenceConfig fence, IFenceSorting? desktop) => [.. further.Where(f => Page(fence, desktop).Lines.Any(l => l.Text?.StartsWith(f, StringComparison.Ordinal) == true))];
        var images = new FenceRuleSet { Types = [FenceFileType.Images] };
        var two = new Desktop(new FenceConfig { Rules = images });

        Assert.Equal(further[..1], Shown(new FenceConfig(), two));
        Assert.Equal(further, Shown(new FenceConfig { Rules = images }, two));
        Assert.Equal(further[..3], Shown(new FenceConfig { Rules = images }, new Desktop()));
        Assert.Equal(further[..1], Shown(new FenceConfig { Rules = images }, null));

        // A collecting fence sorts by itself; all items has no further rules; a search looks elsewhere.
        Assert.Equal([further[0], further[1], further[3]], Shown(new FenceConfig { Source = FenceSource.Desktop, Rules = images }, two));
        Assert.Equal(further[1..], Shown(new FenceConfig { Rules = new FenceRuleSet { Everything = true } }, two));
        Assert.Empty(Shown(new FenceConfig { Source = FenceSource.Search, Rules = images }, two));
    }

    [Fact]
    public void S25009_sort_now_asks_the_desktop_once_and_is_off_with_nothing_loose()
    {
        var desktop = new Desktop();
        var fence = new FenceConfig { Rules = new FenceRuleSet { Types = [FenceFileType.Images] } };
        SettingsCommand Line() => Page(fence, desktop).Lines.OfType<SettingsCommand>().Single(l => l.Key == "sortNow");

        Assert.Equal((false, FenceStr.Fence_SortNow.Text() + " (3)"), (Line().Disabled, Line().Text));
        Line().Run();
        Assert.Equal(["sort"], desktop.Asked);
        desktop.Now = (7, 0);
        Assert.True(Line().Disabled);
    }

    [Fact]
    public void S25009_how_rules_count_together_is_asked_from_the_second_on()
    {
        var fence = new FenceConfig { Rules = new FenceRuleSet { More = [FenceRules.New(FenceRuleKind.Size)] } };
        IReadOnlyList<SettingsLine> Inside() => Page(fence, null).Lines.OfType<SettingsSubmenu>().Single(l => l.Text == FenceStr.Fence_More.Text()).Lines;

        Assert.DoesNotContain(Inside(), l => l.Text == FenceStr.Fence_Combine.Text());
        fence.Rules.Types.Add(FenceFileType.Images);
        var asked = Assert.IsType<SettingsChoice>(Inside()[0]);
        asked.Options.Single(o => o.Text == FenceStr.Fence_Combine_All.Text()).Pick();
        Assert.Equal(FenceCombine.All, fence.Rules.Combine);
    }

    [Fact]
    public void S25009_does_not_contain_is_a_condition_and_the_others_are_turned_round()
    {
        var rule = new FenceRule { Kind = FenceRuleKind.Name, Text = "draft" };
        var fence = new FenceConfig { Rules = new FenceRuleSet { More = [rule] } };
        SettingsSubmenu Card() => Page(fence, null).Lines.OfType<SettingsSubmenu>().Single(l => l.Text == FenceStr.Fence_More.Text());
        IReadOnlyList<SettingsLine> Lines() => Card().Lines.OfType<SettingsSubmenu>().Single(l => l.Text == FenceFilter.Say(rule)).Lines;
        void Pick(string condition) => Lines().OfType<SettingsChoice>().First().Options.Single(o => o.Text == condition).Pick();
        bool Turns() => Lines().Any(l => l.Text == FenceStr.Fence_Rule_Reverse.Text());

        Assert.False(Turns());
        Pick(FenceStr.Fence_Test_NotContains.Text());
        Assert.Equal((FenceRuleTest.Contains, true), (rule.Test, rule.Not));
        Assert.Equal("Does not contain \u201Cdraft\u201D", FenceFilter.Say(rule));

        // To another condition: not turned round by the way.
        Pick(FenceStr.Fence_Test_EndsWith.Text());
        Assert.Equal((FenceRuleTest.EndsWith, false), (rule.Test, rule.Not));
        Assert.True(Turns());

        // One that is stays so from condition to condition.
        rule.Not = true;
        Pick(FenceStr.Fence_Test_StartsWith.Text());
        Assert.Equal((FenceRuleTest.StartsWith, true), (rule.Test, rule.Not));
        Pick(FenceStr.Fence_Test_Contains.Text());
        Assert.Equal((FenceRuleTest.Contains, false), (rule.Test, rule.Not));
    }

    [Theory]
    [InlineData(FenceSource.Desktop, true)]
    [InlineData(FenceSource.Held, false)]
    public void S25009_only_a_collecting_fence_says_its_days_are_checked_at_midnight(FenceSource source, bool says)
    {
        var rule = FenceRules.New(FenceRuleKind.Changed);
        var fence = new FenceConfig { Source = source, Rules = new FenceRuleSet { More = [rule] } };
        var card = Page(fence, null).Lines.OfType<SettingsSubmenu>().Single(l => l.Text == FenceStr.Fence_More.Text());
        var lines = card.Lines.OfType<SettingsSubmenu>().Single(l => l.Text == FenceFilter.Say(rule)).Lines;
        Assert.Equal(says, lines.Any(l => l.Text == FenceStr.Fence_Rule_DayNote.Text()));
    }

    private static FenceConfig Full() => new()
    {
        Name = "Work",
        Items = [Desk + "a.txt", Desk + "b.txt"],
        Rules = new FenceRuleSet { Types = [FenceFileType.Images], Extensions = [".psd"], NameContains = "invoice" },
        Head = new HeadConfig { RollUp = true, RolledUp = true, Place = HeadPlace.Bottom },
        Scroll = 2,
        Sort = DesktopSortBy.DateModified,
        Style = ItemStyle.List,
        Density = ItemDensity.Regular,
        IconLayout = DesktopIconLayout.Beside,
        IconSize = DesktopIconSize.Large,
    };

    [Fact]
    public void S10900_a_clone_is_a_fence_of_its_own_with_everything_copied()
    {
        var config = Full();
        var copy = Assert.IsType<FenceConfig>(config.Clone());

        Assert.NotSame(config, copy);
        Assert.NotSame(config.Items, copy.Items);
        Assert.NotSame(config.Rules, copy.Rules);
        Assert.Equal(config.Items, copy.Items);
        Assert.Equal((config.Name, config.Head.RolledUp, config.Scroll, config.Sort, config.Head.RollUp, config.Head.Place), (copy.Name, copy.Head.RolledUp, copy.Scroll, copy.Sort, copy.Head.RollUp, copy.Head.Place));
        Assert.Equal((config.Style, config.Density, config.IconLayout, config.IconSize), (copy.Style, copy.Density, copy.IconLayout, copy.IconSize));
        Assert.Equal(config.Rules.Types, copy.Rules.Types);
        Assert.Equal(config.Rules.Extensions, copy.Rules.Extensions);
        Assert.Equal(config.Rules.NameContains, copy.Rules.NameContains);
    }

    [Fact]
    public void S10916_it_is_stored_and_read_back_whole()
    {
        var json = JsonSerializer.Serialize<WidgetConfig>(Full(), StateJson.WidgetConfig);
        var back = Assert.IsType<FenceConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));

        Assert.Contains("\"dateModified\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"Images\"", json, StringComparison.Ordinal);
        Assert.Equal(Full().Items, back.Items);
        Assert.Equal(DesktopSortBy.DateModified, back.Sort);
        Assert.Equal([FenceFileType.Images], back.Rules.Types);
        Assert.True(back.Head.RolledUp);
        Assert.Equal(2, back.Scroll);

        // A new fence: as placed, never rolling up by itself, no rules.
        var fresh = Assert.IsType<FenceConfig>(JsonSerializer.Deserialize(JsonSerializer.Serialize<WidgetConfig>(new FenceConfig(), StateJson.WidgetConfig), StateJson.WidgetConfig));
        Assert.Null(fresh.Sort);
        Assert.False(fresh.Head.RollUp);
        Assert.False(fresh.Rules.Any);
    }

    [Fact]
    public void S10900_what_a_fence_shows_and_its_query_are_stored_cloned_and_repaired()
    {
        var config = new FenceConfig
        {
            Source = FenceSource.Search,
            Query = new FenceQuery { Folder = @"D:\Photos", Modified = FenceRecency.Week, Max = 120 },
            Rules = new FenceRuleSet { Types = [FenceFileType.Images] },
        };

        var json = JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig);
        Assert.Contains("\"Search\"", json, StringComparison.Ordinal);
        Assert.Contains("\"Week\"", json, StringComparison.Ordinal);
        var back = Assert.IsType<FenceConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        Assert.Equal(FenceSource.Search, back.Source);
        Assert.Equal((@"D:\Photos", FenceRecency.Week, 120), (back.Query.Folder, back.Query.Modified, back.Query.Max));

        var copy = Assert.IsType<FenceConfig>(config.Clone());
        Assert.NotSame(config.Query, copy.Query);
        Assert.Equal((config.Source, config.Query.Folder, config.Query.Modified, config.Query.Max), (copy.Source, copy.Query.Folder, copy.Query.Modified, copy.Query.Max));

        // A new fence holds what is put in it; a hand-edited query is made whole, loudly.
        Assert.Equal(FenceSource.Held, new FenceConfig().Source);
        var edited = new FenceConfig { Source = (FenceSource)9, Query = null! };
        Assert.Equal(2, edited.Repair().Count);
        Assert.Equal(FenceSource.Held, edited.Source);
        Assert.NotNull(edited.Query);
    }

    [Fact]
    public void S10917_repair_makes_a_hand_edited_fence_whole()
    {
        var config = new FenceConfig { Name = "  Wo\nrk  " + new string('x', 200), Items = null!, Rules = null! };

        var repairs = config.Repair();

        Assert.Equal(3, repairs.Count);
        Assert.Empty(config.Items);
        Assert.NotNull(config.Rules);
        Assert.StartsWith("Work", config.Name, StringComparison.Ordinal);
        Assert.Equal(FenceConfig.MaxName, config.Name.Length);
        Assert.Empty(config.Repair());
    }

    [Fact]
    public void S10901_S14501_its_natural_holds_whole_boxes_under_its_title_bar_as_a_picture_lays_them()
    {
        // [S-14500] Its parts at their optimal: a picture lays the title bar and the icon boxes in whole cells of its grid
        // (FenceGrid.OnGrid), so drawn at its least or its natural a fence holds its whole boxes under its title bar. The
        // render of 2026-11-20 drew the least 152 x 128: a body of 98 under a title bar of 30 held no box of 100 at all.
        var cell = DesktopCell.Grid(DesktopIconSize.Medium, DesktopIconLayout.Below);
        var (title, box) = FenceGrid.OnGrid(cell, Themia.Core.Widgets.ItemGrid.Default());
        var open = Kind.SizingOf(new FenceConfig());

        var across = open.Natural.Width / box.Width;
        var down = (open.Natural.Height - title) / box.Height;
        Assert.Equal(Math.Round(across), across, 9);
        Assert.Equal(Math.Round(down), down, 9);
        Assert.True(Math.Round(across) * Math.Round(down) >= 6, $"{across} x {down} boxes hold fewer than six items");
    }

    [Theory]
    [InlineData(ItemStyle.Grid)]
    [InlineData(ItemStyle.List)]
    [InlineData(ItemStyle.RowList)]
    public void S20212_transparent_it_is_sized_for_the_same_boxes_a_block_apart(ItemStyle kind)
    {
        var config = new FenceConfig { Style = kind };
        var block = Themia.Core.Widgets.ItemGrid.Default().Pitch;
        var (card, bare) = (Kind.SizingOf(config), Kind.SizingOn(WidgetGround.Transparent, config));
        var (title, box) = FenceGrid.OnGrid(DesktopLook.Of(config).Cell, Themia.Core.Widgets.ItemGrid.Default());

        // As many boxes as on its card, one block of the grid between two; one across a List, one down a Horizontal list.
        var across = kind == ItemStyle.List ? 1 : (int)Math.Round(card.Natural.Width / box.Width);
        var down = (int)Math.Round((card.Natural.Height - title) / box.Height);
        Assert.Equal(card.Natural.Width + ((across - 1) * block), bare.Natural.Width, 9);
        Assert.Equal(card.Natural.Height + ((down - 1) * block), bare.Natural.Height, 9);
        Assert.True((across * down) > 1);
    }

    [Fact]
    public void S20213_its_items_take_an_item_background_and_an_item_text()
        => Assert.True(Kind.Traits.HasFlag(WidgetTraits.HasItems));

    [Fact]
    public void S19956_its_item_style_and_size_are_its_own_stored_by_name_and_a_new_fences_where_none_is_stored()
    {
        var json = JsonSerializer.Serialize<WidgetConfig>(Full(), StateJson.WidgetConfig).Replace(" ", string.Empty, StringComparison.Ordinal);
        Assert.Contains("\"iconLayout\":\"Beside\"", json, StringComparison.Ordinal);
        Assert.Contains("\"iconSize\":\"Large\"", json, StringComparison.Ordinal);

        var fresh = new FenceConfig();
        Assert.Equal((DesktopIconLayout.Below, DesktopIconSize.Medium), (fresh.IconLayout, fresh.IconSize));

        // A fence stored before it had them: the keys are not there.
        var old = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
        Assert.True(old.Remove("iconLayout") && old.Remove("iconSize"));
        var back = Assert.IsType<FenceConfig>(JsonSerializer.Deserialize(old.ToJsonString(), StateJson.WidgetConfig));
        Assert.Equal((DesktopIconLayout.Below, DesktopIconSize.Medium), (back.IconLayout, back.IconSize));
        Assert.Empty(back.Repair());

        var edited = new FenceConfig { IconLayout = (DesktopIconLayout)9, IconSize = (DesktopIconSize)9 };
        Assert.Equal(2, edited.Repair().Count);
        Assert.Equal((DesktopIconLayout.Below, DesktopIconSize.Medium), (edited.IconLayout, edited.IconSize));
    }

    [Theory]
    [InlineData(DesktopIconSize.Small, DesktopIconLayout.Below)]
    [InlineData(DesktopIconSize.Large, DesktopIconLayout.Below)]
    [InlineData(DesktopIconSize.Medium, DesktopIconLayout.Beside)]
    [InlineData(DesktopIconSize.Medium, DesktopIconLayout.IconOnly)]
    public void S19956_its_sizing_and_the_icons_it_holds_are_of_its_own_cell(DesktopIconSize size, DesktopIconLayout layout)
    {
        var cell = DesktopCell.Grid(size, layout);
        var (title, box) = FenceGrid.OnGrid(cell, Themia.Core.Widgets.ItemGrid.Default());
        var fence = new FenceConfig { IconSize = size, IconLayout = layout };

        var natural = Kind.SizingOf(fence).Natural;
        Assert.Equal((0.0, 0.0), (Math.Round(natural.Width % box.Width, 6), Math.Round((natural.Height - title) % box.Height, 6)));

        // [S-19951] An icon it holds is the same cell; its own config stores nothing of it.
        var icon = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0, 0, 0, 0));
        var config = (IDesktopItemConfig)icon.Config;
        config.Item = Desk + "a.txt";
        var free = JsonSerializer.Serialize(icon.Config, StateJson.WidgetConfig);
        config.HeldLook = DesktopLook.Of(fence);
        Assert.Equal(cell, ModuleCatalog.Of(icon.Config.Kind).SizingOf(icon.Config).Natural);
        Assert.Equal(free, JsonSerializer.Serialize(icon.Config, StateJson.WidgetConfig));
        Assert.Null(((IDesktopItemConfig)icon.Config.Clone()).HeldLook);
    }

    [Theory]
    [InlineData(ItemStyle.Grid, true)]
    [InlineData(ItemStyle.RowList, true)]
    [InlineData(ItemStyle.List, false)]
    public void S19955_its_layout_tab_has_the_lines_of_the_kind_of_list_held(ItemStyle kind, bool icons)
    {
        var saves = 0;
        var config = new FenceConfig { Style = kind };
        var menu = new WidgetMenuLines(() => saves++);
        new FenceModule().MenuLines(menu, config);

        string[] all = [Str.Items_ItemStyle.Text(), Str.Items_ItemSize.Text(), Str.Kit_Density.Text()];
        Assert.Equal(icons ? all[..2] : all[2..], menu.StyleLines.Select(l => l.Text));
        Assert.DoesNotContain(menu.Lines, l => all.Contains(l.Text));
        if (icons)
        {
            Assert.IsType<SettingsChoice>(menu.StyleLines[0]).Options.Single(o => o.Text == Str.Items_ItemStyle_Beside.Text()).Pick();
            Assert.IsType<SettingsChoice>(menu.StyleLines[1]).Options.Single(o => o.Text == Str.Items_ItemSize_Large.Text()).Pick();
            Assert.Equal((DesktopIconLayout.Beside, DesktopIconSize.Large, 2), (config.IconLayout, config.IconSize, saves));
        }
    }

    [Fact]
    public void S19960_its_kinds_are_grid_list_and_horizontal_list_a_grid_where_none_is_stored()
    {
        Assert.Equal(["grid", "list", "rowList"], Themia.Core.Widgets.WidgetStyles.For(new WidgetId("fence")).Select(s => s.Name));
        var json = JsonSerializer.Serialize<WidgetConfig>(new FenceConfig { Style = ItemStyle.List, Density = ItemDensity.Dense }, StateJson.WidgetConfig);
        var back = Assert.IsType<FenceConfig>(JsonSerializer.Deserialize<WidgetConfig>(json, StateJson.WidgetConfig));
        Assert.Equal((ItemStyle.List, ItemDensity.Dense), (back.Style, back.Density));

        // A fence stored before it had kinds.
        var old = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
        Assert.True(old.Remove("style") && old.Remove("density"));
        back = Assert.IsType<FenceConfig>(JsonSerializer.Deserialize<WidgetConfig>(old.ToJsonString(), StateJson.WidgetConfig));
        Assert.Equal((ItemStyle.Grid, ItemDensity.Compact), (back.Style, back.Density));

        var edited = new FenceConfig { Density = (ItemDensity)9 };
        Assert.Single(edited.Repair());
        Assert.Equal(ItemDensity.Compact, edited.Density);
    }

    [Fact]
    public void S19960_a_list_is_as_wide_as_every_list_and_a_new_horizontal_list_one_line_tall()
    {
        var list = Kind.SizingOf(new FenceConfig { Style = ItemStyle.List });
        Assert.Equal(new SizeDip(ItemLayout.NaturalWidth, 30 + (6 * 30)), list.Natural);

        var line = Kind.SizingOf(new FenceConfig { Style = ItemStyle.RowList });
        Assert.Equal(new SizeDip(480, 130), line.Natural);

        // [S-19951] The icon it holds is a row of the list, one line whatever its own name lines are.
        var icon = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0, 0, 0, 0));
        ((IDesktopItemConfig)icon.Config).HeldLook = DesktopLook.Of(new FenceConfig { Style = ItemStyle.List, Density = ItemDensity.Dense });
        Assert.Equal(new SizeDip(ItemLayout.LeastWidth, 40), ModuleCatalog.Of(icon.Config.Kind).SizingOf(icon.Config).Natural);
    }

    [Fact]
    public void S10901_a_fence_grows_as_made_and_rolled_up_is_its_title_bar_alone()
    {
        var open = Kind.SizingOf(new FenceConfig());
        var rolledUp = new FenceConfig { Head = new() { RollUp = true, RolledUp = true } };
        var rolled = Kind.SizingOf(rolledUp);

        Assert.True(open.Natural.Height > FenceGrid.TitleDip + 100);

        // [S-13012] [S-19610] Rolled up its sizing is its open box's (the box its layouts keep): its config holds no height.
        Assert.Equal((open.Min, open.Natural, open.Max), (rolled.Min, rolled.Natural, rolled.Max));

        // What a gesture on it takes is its title bar alone (FenceCells.Standing): no handle makes it taller. [S-13040]
        // Grid-fitted on any display the title bar is exactly its rows.
        foreach (var screen in new[] { new ScreenMetrics(1536, 864), new ScreenMetrics(1920, 1080), new ScreenMetrics(1366, 728), new ScreenMetrics(2560, 1392) })
        {
            var limits = FenceCells.Standing(SizeFit.Limits(rolled, screen, 1), rolledUp, screen)!;
            Assert.True(limits.Height.Fixed);
            Assert.Equal(FenceGrid.TitleCells, limits.Height.Range(0) * GridGeometry.GridDims(screen).Rows, 6);
            Assert.Equal(FenceCells.TitleHeight(screen), limits.Height.Range(0), 9);
            Assert.Equal(SizeFit.Limits(open, screen, 1)!.Width, limits.Width);
            Assert.Equal(SizeFit.Limits(open, screen, 1), FenceCells.Standing(SizeFit.Limits(open, screen, 1), new FenceConfig(), screen));
        }

        Assert.True(Kind.Traits.HasFlag(WidgetTraits.NeverJoins));
        Assert.Equal(Themia.Core.Widgets.AddFolderId.Files, Kind.Add!.Shelf);
    }

    [Fact]
    public void S10918_an_undo_puts_items_back_where_they_stood_free_or_fenced()
    {
        var home = ViewState.Create("Home");
        var state = new AppState { Views = [home], ActiveViewId = home.Id };
        var fence = WidgetInstance.Create(new WidgetId("fence"), new FracRect(0.5, 0.1, 0.3, 0.3));
        var item = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0.01, 0.01, 0.08, 0.125));
        ((IDesktopItemConfig)item.Config).Item = Desk + "a.txt";
        home.AddRange([fence, item]);
        var history = new LayoutHistory(state);
        var screen = new ScreenMetrics(1000, 800);
        var box = DesktopGrid.IconSize(new SizeDip(76, 100), screen);

        // Into the fence: its icon is the fence's, laid on its first cell; one step of the arrangement.
        DesktopFences.MoveIn(home.Design, fence.Id, [Desk + "a.txt"], 0);
        DesktopFences.Lay(home.Design, screen);
        Assert.True(history.Commit(state, UndoAction.Move));
        Assert.Equal(2, home.Widgets.Count);
        var laid = home.Design.Widgets.Single(w => w.Id == item.Id).Rect;
        Assert.NotEqual(new FracRect(0.01, 0.01, 0.08, 0.125), laid);

        // Its undo: the free icon back where it stood and the fence empty again; its redo: in the fence, on its cell.
        Assert.Equal(UndoAction.Move, history.Undo(state));
        Assert.Equal(2, home.Widgets.Count);
        Assert.Empty(((FenceConfig)home.Widgets.Single(w => w.Id == fence.Id).Config).Items);
        Assert.Equal(new FracRect(0.01, 0.01, 0.08, 0.125), home.Design.Widgets.Single(w => w.Id == item.Id).Rect);
        Assert.Equal(UndoAction.Move, history.Redo(state));
        Assert.Equal([Desk + "a.txt"], ((FenceConfig)home.Widgets.Single(w => w.Id == fence.Id).Config).Items);
        Assert.Equal(laid, home.Design.Widgets.Single(w => w.Id == item.Id).Rect);
    }

    [Fact]
    public void S10919_a_removed_fences_undo_brings_it_back_with_its_items_on_their_cells()
    {
        var home = ViewState.Create("Home");
        var state = new AppState { Views = [home], ActiveViewId = home.Id };
        var screen = new ScreenMetrics(1000, 800);
        var box = DesktopGrid.IconSize(new SizeDip(76, 100), screen);
        var fence = WidgetInstance.Create(new WidgetId("fence"), new FracRect(0.5, 0.1, 0.3, 0.3));
        home.Add(fence);
        foreach (var name in new[] { "a.txt", "b.txt" })
        {
            var icon = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0, 0, 0, 0));
            ((IDesktopItemConfig)icon.Config).Item = Desk + name;
            home.Add(icon);
            ((FenceConfig)fence.Config).Items.Add(Desk + name);
        }

        DesktopFences.Lay(home.Design, screen);
        var history = new LayoutHistory(state);
        var cells = home.Design.Widgets.Where(w => w.Config is IDesktopItemConfig).Select(w => w.Rect).ToList();

        // Removed: the icons it showed stay where they stood, free now.
        DesktopFences.PutBack(home, fence.Id, screen, new SizeDip(76, 100));
        Assert.True(history.Commit(state, UndoAction.Delete));
        Assert.Equal(cells, home.Design.Widgets.Where(w => w.Config is IDesktopItemConfig).Select(w => w.Rect));
        Assert.Equal(2, DesktopViews.Free(home).Count);

        Assert.Equal(UndoAction.Delete, history.Undo(state));
        var back = Assert.Single(home.Widgets, w => w.Id == fence.Id);
        Assert.Equal([Desk + "a.txt", Desk + "b.txt"], ((FenceConfig)back.Config).Items);
        Assert.Empty(DesktopViews.Free(home));
    }

    [Fact]
    public void S10912_a_roll_up_is_no_step_and_an_undo_after_it_keeps_it_rolled_up_on_its_open_box()
    {
        var screen = new ScreenMetrics(1000, 800);
        var grid = GridGeometry.GridDims(screen);
        var home = ViewState.Create("Home", grid);
        var state = new AppState { Views = [home], ActiveViewId = home.Id };
        var box = DesktopGrid.IconSize(new SizeDip(76, 100), screen);
        var fence = WidgetInstance.Create(new WidgetId("fence"), grid.Frac(new Themia.Core.Widgets.CellBox(50, 10, 30, 30)));
        home.Add(fence);
        var layout = home.Design;
        var config = (FenceConfig)fence.Config;
        config.Head.RollUp = true;
        DesktopFences.Lay(layout, screen);
        var open = fence.Rect;
        var history = new LayoutHistory(state);

        // Rolled up: no box changed, so no step.
        RollUps.Roll(config.Head, true);
        DesktopFences.Lay(layout, screen);
        Assert.Equal(open, fence.Rect);
        Assert.False(history.Commit(state, UndoAction.Change));

        // Moved by its title rows while rolled up, then undone: back where it was with its open height, still rolled up (a look).
        var standing = FenceCells.Standing(fence, grid);
        fence.Rect = FenceCells.Landed(fence, standing with { X = grid.X(grid.Col(standing.X) + 5) });
        DesktopFences.Lay(layout, screen);
        Assert.Equal(open.H, fence.H, 9);
        Assert.True(history.Commit(state, UndoAction.Move));
        Assert.Equal(UndoAction.Move, history.Undo(state));
        Assert.Equal(open, layout.Find(fence.Id)!.Rect);
        Assert.True(config.Head.RolledUp);

        // Unrolled after the undo: the height it had before it was rolled up.
        RollUps.Roll(config.Head, false);
        DesktopFences.Lay(layout, screen);
        Assert.Equal(open, layout.Find(fence.Id)!.Rect);
    }

    [Fact]
    public void S18810_a_searched_fence_lays_what_it_finds_on_its_first_cells_and_hides_the_rest()
    {
        Assert.Equal([0, 1, 2], DesktopFences.Slots(["a", "b", "c"], null));
        Assert.Equal([-1, 0, -1, 1], DesktopFences.Slots(["a", "b", "c", "d"], key => key is "b" or "d"));

        var home = ViewState.Create("Home");
        var screen = new ScreenMetrics(1000, 800);
        var box = DesktopGrid.IconSize(new SizeDip(76, 100), screen);
        var fence = WidgetInstance.Create(new WidgetId("fence"), new FracRect(0.5, 0.1, 0.3, 0.3));
        home.Add(fence);
        var icons = new List<WidgetInstance>();
        foreach (var name in new[] { "a.txt", "budget.xlsx", "c.txt" })
        {
            var icon = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0, 0, 0, 0));
            ((IDesktopItemConfig)icon.Config).Item = Desk + name;
            home.Add(icon);
            icons.Add(icon);
            ((FenceConfig)fence.Config).Items.Add(Desk + name);
        }

        var layout = home.Design;
        DesktopFences.Lay(layout, screen);
        var first = icons[0].Rect;

        bool Shows(string id, string key) => id != fence.Id || key.EndsWith("budget.xlsx", StringComparison.Ordinal);
        DesktopFences.Lay(layout, screen, Shows);
        Assert.Equal(first, icons[1].Rect);
        var hidden = DesktopFences.Hidden(layout, screen, Shows);
        Assert.Equal(2, hidden.Count);
        Assert.Contains(icons[0].Id, hidden);
        Assert.Contains(icons[2].Id, hidden);
        Assert.Equal([Desk + "a.txt", Desk + "budget.xlsx", Desk + "c.txt"], ((FenceConfig)fence.Config).Items);

        // The search emptied: every item back on its own cell, none hidden.
        DesktopFences.Lay(layout, screen);
        Assert.Equal(first, icons[0].Rect);
        Assert.Empty(DesktopFences.Hidden(layout, screen));
    }

    [Fact]
    public void S20389_a_fence_of_found_files_offers_where_and_how_many_and_no_sort()
    {
        var saves = 0;
        var config = new FenceConfig { Source = FenceSource.Search };
        WidgetMenuLines Page()
        {
            var menu = new WidgetMenuLines(() => saves++);
            new FenceModule().MenuLines(menu, config);
            return menu;
        }

        var folder = Assert.IsType<SettingsAsk>(Page().Lines.Single(l => l.Text == FenceStr.Fence_Query_Folder.Text()));
        Assert.NotNull(folder.Browse);
        Assert.NotNull(folder.Refuse("notes"));
        folder.Done(@"D:\Work");
        Assert.Equal((@"D:\Work", 1), (config.Query.Folder, saves));
        Assert.DoesNotContain(Page().Lines, l => l.Text == FenceStr.Fence_Sort.Text());

        config.Source = FenceSource.Held;
        Assert.Contains(Page().Lines, l => l.Text == FenceStr.Fence_Sort.Text());
    }
}
