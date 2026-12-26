using Themia.App.Shell;
using Themia.Core.Licensing;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-2300]..[S-2306] The edit bar's pages: the settings' lines grouped, every setting at one home.</summary>
public sealed partial class SettingsMenuTests
{
    [Fact]
    public void S2300_the_bar_has_six_pages_in_order_each_with_its_glyph()
    {
        // [S-13700] Unplaced icons has its own entry (owner, 2026-11-19: "own entry in the topbar"); [S-13701] it stands beside
        // Add widget, not among the pages' (owner, 2026-11-21: "the selector settings page should be moved next to add widget").
        Assert.Equal([SettingsPageId.General, SettingsPageId.Accounts, SettingsPageId.Display, SettingsPageId.Views, SettingsPageId.Appearance, SettingsPageId.DesktopItems], SettingsPages.Order);
        Assert.Equal([SettingsPageId.General, SettingsPageId.Accounts, SettingsPageId.Display, SettingsPageId.Views, SettingsPageId.Appearance], SettingsPages.Entries);
        Assert.Equal(Glyphs.Settings, SettingsPages.Glyph(SettingsPageId.General));
        Assert.Equal(6, SettingsPages.Order.Select(SettingsPages.Glyph).Distinct().Count());
        Assert.Equal(6, SettingsPages.Order.Select(SettingsPages.Name).Distinct().Count());
    }

    [Fact]
    public void S13700_unplaced_icons_is_one_live_part_that_sets_nothing()
    {
        var page = SettingsPages.DesktopItems();

        Assert.Equal(SettingsPageId.DesktopItems, page.Id);
        var line = Assert.IsType<SettingsPreview>(Assert.Single(Assert.Single(page.Sections).Lines));
        Assert.Equal(SettingsPages.UnplacedKey, line.Key);
        Assert.Equal(Str.Unplaced_Page_Name.Text(), line.Name);
        Assert.Equal(SettingsRowKind.Preview, SettingsRows.KindOf(line));
        Assert.Null(SettingsPages.Appearance(new FakeHost()).Sections[0].Lines.OfType<SettingsPreview>().Single().Name);
    }

    /// <summary>[S-24374] The General page's tabs, as the Store's build has them, and what stands on each: the language first, Data last.</summary>
    [Fact]
    public void S24374_general_starts_with_the_language_and_ends_with_the_data_and_has_no_format()
    {
        var page = SettingsPages.General(Licensed(LicenseTier.Free, LicenseBasis.StoreFree));
        IEnumerable<SettingsLine> On(string tab) => page.Sections.Where(s => page.Tabs.Single(t => t.Key == tab).Sections.Contains(s.Key)).SelectMany(s => s.Lines);

        Assert.Equal(["General", "Licence", "About"], page.Tabs.Select(t => t.Title));
        Assert.Equal([SettingsMenu.Keys.General, SettingsMenu.Keys.Backup], page.Tabs[0].Sections);
        Assert.Equal("Data", page.Sections.Single(s => s.Key == SettingsMenu.Keys.Backup).Heading);
        Assert.Equal(
            ["language/display", "startup", "gameMode", "backup/local", "backup/export", "backup/import", "backup/reset", "uninstall"],
            On(SettingsMenu.Keys.General).Where(l => l is not SettingsSeparator && !l.Key.EndsWith("/outcome", StringComparison.Ordinal)).Select(l => l.Key));

        // [S-24375] Nothing is folded away but the versions and the data sources, each in its own card of About.
        Assert.Equal(["versions", "about/sources"], page.Sections.SelectMany(s => s.Lines).OfType<SettingsSubmenu>().Select(s => s.Key));
        Assert.All(On(SettingsMenu.Keys.About).OfType<SettingsSubmenu>(), s => Assert.Equal(SettingsRowKind.Expander, SettingsRows.KindOf(s)));
        Assert.DoesNotContain(SettingsPages.Lines(page), l => l.Key.StartsWith(SettingsMenu.Keys.Motion, StringComparison.Ordinal));
    }

    /// <summary>[S-20311] Every key of the page, a tab's and a section's too, opens the page on the tab it stands on.</summary>
    [Fact]
    public void S20311_every_way_in_opens_the_tab_its_row_stands_on()
    {
        var page = SettingsPages.General(new FakeHost());
        EveryWayIn(page);

        // What asks for a row by name today: the free limit's See plans, the import's question.
        Assert.Equal([SettingsMenu.Keys.Pro], SettingsPages.PathTo(page, SettingsMenu.Keys.Pro));
        Assert.Equal([SettingsMenu.Keys.Backup, SettingsMenu.Keys.BackupImport], SettingsPages.PathTo(page, SettingsMenu.Keys.BackupImport));
    }

    /// <summary>[S-20311] Every key of <paramref name="page"/>, a tab's and a section's too, opens it on the tab it stands on.</summary>
    private static void EveryWayIn(SettingsPage page)
    {
        static NavRow Row(SettingsLine line) => new(line.Key, SettingsRows.KindOf(line), line switch
        {
            SettingsSubmenu submenu => [.. submenu.Lines.Select(Row)],
            SettingsChoice choice => [.. choice.Options.Select(Row)],
            _ => [],
        });
        var drawn = new NavPage([.. page.Sections.Select(s => new NavSection(s.Key, [.. s.Lines.Select(Row)]))], [.. page.Tabs.Select(t => new NavTab(t.Key, t.Sections))]);

        foreach (var tab in page.Tabs)
        {
            var sections = page.Sections.Where(s => tab.Sections.Contains(s.Key)).ToList();
            string[] keys = [tab.Key, .. tab.Sections, .. sections.SelectMany(s => s.Lines).SelectMany(l => l is SettingsSubmenu inner ? [l.Key, .. inner.Lines.Select(i => i.Key)] : new[] { l.Key })];
            foreach (var key in keys)
            {
                var path = SettingsPages.PathTo(page, key);
                Assert.True(path is not null, key);
                var nav = new PageNavigation();
                nav.Enter(drawn, path!);
                Assert.True(tab.Key == nav.ShownTab(drawn)?.Key, $"{key}: on {nav.Tab}, not {tab.Key}");
            }
        }
    }

    /// <summary>[S-20313] No text on the General page only explains: a note says how something stands or went, or is a version's, or what a source's terms ask for ([S-23849]), or the owner's promise about the user's data ([S-24269]).</summary>
    [Fact]
    public void S20313_no_note_of_the_general_page_only_explains()
    {
        var notes = SettingsPages.Lines(SettingsPages.General(new FakeHost())).OfType<SettingsNote>()
            .Where(n => n.Text.Length > 0 && !n.Key.StartsWith("versions/", StringComparison.Ordinal));

        Assert.Equal(["backup/local", "pro/status/detail", "pro/with/status/detail", "about/source/Copernicus (CAMS)/credit"], notes.Select(n => n.Key));
    }

    /// <summary>[S-20640] A version's points and what unfolds past them, and both contents of the Themia Pro tab, stand at their level: no line asks for a step of its own.</summary>
    [Fact]
    public void S20640_the_versions_and_both_pro_contents_take_no_indent_of_their_own()
    {
        var host = new FakeHost();
        var versions = SettingsMenu.Versions(host).Lines.OfType<SettingsSubmenu>().ToList();
        Assert.NotEmpty(versions);
        IReadOnlyList<SettingsLine>[] opened = [.. versions.Select(v => v.Lines), .. versions.SelectMany(v => v.Lines.OfType<SettingsSubmenu>()).Select(m => m.Lines), .. SettingsMenu.Pro(host).Select(s => s.Lines)];
        Assert.All(opened, lines => Assert.All(SettingsRows.Levels(lines, 0, l => l.Inset), level => Assert.Equal(0, level)));
    }

    [Fact]
    public void S24353_appearance_is_one_page_without_tabs_its_preview_pinned_over_it()
    {
        var page = SettingsPages.Appearance(new FakeHost());

        Assert.Empty(page.Tabs);
        var preview = Assert.IsType<SettingsPreview>(page.Sections[0].Lines[0]);
        Assert.True(preview.Pinned);
        Assert.Equal(SettingsRowKind.Preview, SettingsRows.KindOf(preview));
        Assert.Equal(SettingsMenu.Keys.Appearance + "/style", page.Sections.SelectMany(s => s.Lines).ElementAt(1).Key);

        // One page of its own: More.
        Assert.Equal([SettingsMenu.Keys.MoreLook], page.Sections.SelectMany(s => s.Lines).OfType<SettingsSubmenu>().Select(s => s.Key));
    }

    /// <summary>[S-3534] Every setting of the page and of More has a way in.</summary>
    [Fact]
    public void S3534_every_way_into_appearance_finds_its_row()
    {
        foreach (var page in new[] { SettingsPages.Appearance(new FakeHost()), SettingsPages.Appearance(EveryToken()) })
        {
            foreach (var line in page.Sections.SelectMany(s => s.Lines).SelectMany(l => l is SettingsSubmenu more ? [l, .. more.Lines] : new[] { l }).Where(l => l is not SettingsHeading and not SettingsSeparator))
            {
                Assert.Equal(line.Key, SettingsPages.PathTo(page, line.Key)?[^1]);
            }
        }
    }

    [Fact]
    public void S2312_accounts_is_your_accounts_each_a_card_then_add_an_account_nothing_a_page_of_its_own()
    {
        var page = SettingsPages.Accounts(new FakeHost());
        var lines = page.Sections.SelectMany(s => s.Lines).ToList();

        Assert.Equal([SettingsMenu.Keys.YourAccounts, SettingsMenu.Keys.AddAccount], page.Sections.Select(s => s.Key));
        Assert.Equal([Str.SettingsPages_Accounts_Yours.Text(), Str.SettingsPages_Accounts_Add.Text()], page.Sections.Select(s => s.Heading));
        Assert.All(lines.OfType<SettingsSubmenu>(), s => Assert.Equal(SettingsRowKind.Expander, SettingsRows.KindOf(s)));
        Assert.All(lines.OfType<SettingsSubmenu>(), s => Assert.True(s.Card, s.Key));
    }

    [Fact]
    public void S2300_display_and_views_are_their_cards_under_their_headings()
    {
        var world = new World();
        var display = SettingsPages.Display(world.Display);
        var views = SettingsPages.Views(world.Views);

        Assert.Equal([DisplayMenu.Keys.Heading, DisplayMenu.Keys.All], display.Sections.Select(s => s.Key));
        Assert.Equal([ViewsMenu.Keys.Heading, ViewsMenu.Keys.Add], views.Sections.Select(s => s.Key));
        Assert.All(views.Sections[0].Lines.OfType<SettingsSubmenu>(), i => Assert.NotNull(i.Order));
    }

    [Fact]
    public void S2310_a_thing_is_a_card_that_opens_on_its_section_never_a_section_of_its_own()
    {
        SettingsLine[] lines =
        [
            new SettingsHeading("h", "H"),
            new SettingsSubmenu("t1", "T1", null, [new SettingsNote("t1/x", "x")]) { Card = true, Caption = "under" },
            new SettingsSubmenu("t2", "T2", null, [new SettingsNote("t2/x", "x")]) { Card = true },
            new SettingsSubmenu("s", "S", null, [new SettingsNote("s/x", "x")]),
        ];

        var sections = SettingsPages.Sectioned(lines, null);

        Assert.Equal(["h", "s"], sections.Select(s => s.Key));
        Assert.Equal(["t1", "t2"], sections[0].Lines.Select(l => l.Key));
        Assert.Equal([["t1"], ["t2"]], SettingsRows.Cards(sections[0].Lines).Select(c => c.Select(l => l.Key).ToArray()));
    }

    [Fact]
    public void S2301_a_heading_or_a_submenu_starts_a_section_and_no_section_is_empty()
    {
        SettingsLine[] lines =
        [
            new SettingsNote("a", "a"),
            new SettingsSeparator("-"),
            new SettingsSubmenu("b", "B", null, [new SettingsNote("b/x", "x")]),
            new SettingsSeparator("-b"),
            new SettingsHeading("c", "C"),
            new SettingsNote("c/x", "x"),
            new SettingsSubmenu("d", "D", null, [new SettingsNote("d/x", "x")]) { Page = true },
        ];

        var sections = SettingsPages.Sectioned(lines, "First");

        Assert.Equal(["page", "b", "c"], sections.Select(s => s.Key));
        Assert.Equal(["First", "B", "C"], sections.Select(s => s.Heading));
        Assert.Equal(["c/x", "d"], sections[2].Lines.Select(l => l.Key));
    }

    /// <summary>[S-20128] A page of tabs: each its lines parted, a folded section open under its words, an empty tab gone; a deep link finds its row.</summary>
    [Fact]
    public void S20128_a_tabs_folded_section_stands_open_on_it_and_no_two_sections_share_a_key()
    {
        static SettingsCommand Line(string key) => new(key, key, null, () => { });
        var page = SettingsPages.Tabbed(SettingsPageId.General,
        [
            ("start", "Start", [Line("a"), new SettingsSubmenu("sec", "Section", null, [Line("sec/b")]), Line("c")]),
            ("empty", "Empty", [new SettingsSeparator("-")]),
            ("rest", "Rest", [Line("d")]),
        ]);

        Assert.Equal(["start", "rest"], page.Tabs.Select(t => t.Key));
        Assert.Equal(["start", "sec", "-sec"], page.Tabs[0].Sections);
        Assert.Equal(["rest"], page.Tabs[1].Sections);
        Assert.Equal(page.Sections.Select(s => s.Key), page.Tabs.SelectMany(t => t.Sections));
        Assert.Equal(page.Sections.Count, page.Sections.Select(s => s.Key).Distinct().Count());
        Assert.Equal("Section", page.Sections[1].Heading);
        Assert.Equal(["sec", "sec/b"], SettingsPages.PathTo(page, "sec/b"));
    }

    [Fact]
    public void S2302_every_line_kind_is_a_row_kind()
    {
        static void Nothing()
        {
        }

        Assert.Equal(SettingsRowKind.Toggle, SettingsRows.KindOf(new SettingsToggle("t", "T", null, true, _ => { })));
        var number = new SettingsSlider("n", "N", null, 1, 0, 2, 1, v => v.ToString(System.Globalization.CultureInfo.InvariantCulture), _ => { });
        Assert.Equal(SettingsRowKind.Range, SettingsRows.KindOf(number));
        Assert.Equal(SettingsRowKind.Number, SettingsRows.KindOf(number with { Free = true }));
        Assert.Equal(SettingsRowKind.Number, SettingsRows.KindOf(new SettingsDuration("d", "D", null, 25, 1, 180, 5, DurationUnit.Minutes, _ => { })));
        Assert.Equal(SettingsRowKind.Steps, SettingsRows.KindOf(new SettingsSteps("s", "S", null, [], 0)));
        Assert.Equal(SettingsRowKind.Moment, SettingsRows.KindOf(SettingsMoment.Day("m", "M", null, null, _ => { })));
        Assert.Equal(SettingsRowKind.Text, SettingsRows.KindOf(new SettingsField("f", "F", null, string.Empty, _ => { })));
        Assert.Equal(SettingsRowKind.Text, SettingsRows.KindOf(new SettingsAsk("a", "A", null, string.Empty, string.Empty, _ => null, _ => { })));
        Assert.Equal(SettingsRowKind.Action, SettingsRows.KindOf(new SettingsCommand("c", "C", null, Nothing)));
        Assert.Equal(SettingsRowKind.Action, SettingsRows.KindOf(SettingsCommand.Asking("q", "Q", null, new SettingsConfirm("Sure?", "Do", Nothing))));
        Assert.Equal(SettingsRowKind.Item, SettingsRows.KindOf(new SettingsItem("i", "I", null, [])));
        Assert.Equal(SettingsRowKind.Note, SettingsRows.KindOf(new SettingsNote("n", "N")));
        Assert.Equal(SettingsRowKind.Note, SettingsRows.KindOf(new SettingsReading("r", "R", null, "1")));
        Assert.Equal(SettingsRowKind.Choice, SettingsRows.KindOf(new SettingsChoice("ch", "Ch", null, [])));
        Assert.Equal(SettingsRowKind.Lookup, SettingsRows.KindOf(new SettingsChoice("lk", "Lk", null, []) { Filter = "Find" }));
        Assert.Equal(SettingsRowKind.Colour, SettingsRows.KindOf(new SettingsColour("co", "Co", string.Empty, _ => { }, "Default", [])));
        Assert.Equal(SettingsRowKind.Font, SettingsRows.KindOf(new SettingsFont("fo", "Fo", null, string.Empty, _ => { })));
        Assert.Equal(SettingsRowKind.Break, SettingsRows.KindOf(new SettingsSeparator("-")));
    }

    [Fact]
    public void S20120_what_a_row_opens_stands_at_its_name_and_only_a_child_section_steps_in()
    {
        static SettingsToggle Row(string key, bool inset = false) => new(key, key, null, true, _ => { }) { Inset = inset };
        SettingsLine[] rows =
        [
            Row("a"), Row("a/of", inset: true), new SettingsSeparator("-"), Row("b"), new SettingsHeading("p", "P"), Row("c"),
        ];

        // On the page and in a section that is itself a step in: at the opened row's own name, a row's child section one step further.
        foreach (var level in new[] { 0, 1, 2 })
        {
            Assert.Equal(ShellMetrics.Page.WordsAt(level), ShellMetrics.Page.WordsAt(SettingsRows.Opened(level)));
            Assert.Equal([level, level + 1, level, level, level, level], SettingsRows.Levels(rows, level, l => l.Inset));
        }

        // One step a level, from the words of a row on the page.
        Assert.Equal(ShellMetrics.Page.NameAt, ShellMetrics.Page.WordsAt(0));
        Assert.Equal(ShellMetrics.Page.IndentStep, ShellMetrics.Page.WordsAt(2) - ShellMetrics.Page.WordsAt(1));
        Assert.Equal(ShellMetrics.Flyout.Cards - ShellMetrics.Page.EndInset, ShellMetrics.Page.WordsAt(1) + ShellMetrics.Page.WordsRoom(1));
    }

    [Fact]
    public void S2303_a_card_opens_one_level_inside_it_and_never_a_third()
    {
        var flat = new SettingsSubmenu("e", "E", null, [new SettingsNote("e/x", "x")]);
        var deep = new SettingsSubmenu("p", "P", null, [flat]);
        var marked = flat with { Page = true };

        Assert.Equal(SettingsRowKind.Expander, SettingsRows.KindOf(flat));
        Assert.Equal(SettingsRowKind.SubPage, SettingsRows.KindOf(deep));
        Assert.Equal(SettingsRowKind.SubPage, SettingsRows.KindOf(marked));
    }

    [Fact]
    public void S2304_each_row_is_a_card_with_its_notes_a_choices_options_and_a_lists_things_share_one()
    {
        static void Nothing()
        {
        }

        SettingsLine[] lines =
        [
            new SettingsSeparator("-0"),
            new SettingsToggle("a", "a", null, true, _ => { }),
            new SettingsNote("a/why", "why"),
            new SettingsCommand("b", "b", null, Nothing),
            new SettingsRadio("r1", "1", true, Nothing),
            new SettingsRadio("r2", "2", false, Nothing),
            new SettingsItem("i1", "1", null, []),
            new SettingsItem("i2", "2", null, []),
            new SettingsSeparator("-1"),
            new SettingsHeading("h", "H"),
            new SettingsCommand("c", "c", null, Nothing),
            new SettingsCommand("d", "d", null, Nothing),
            new SettingsSeparator("-2"),
        ];

        var cards = SettingsRows.Cards(lines);

        Assert.Equal([["a", "a/why"], ["b"], ["r1", "r2"], ["i1", "i2"], ["h", "c", "d"]], cards.Select(c => c.Select(l => l.Key).ToArray()));
    }

    [Fact]
    public void S2306_every_setting_of_the_menus_has_exactly_one_page()
    {
        var world = new World();
        SettingsPage[] pages =
        [
            SettingsPages.General(world.Settings), SettingsPages.Accounts(world.Settings), SettingsPages.Display(world.Display),
            SettingsPages.Views(world.Views), SettingsPages.Appearance(world.Settings),
        ];

        // Every section builder's lines, and Display ▾'s and View ▾'s: each on one page, and once on it.
        IEnumerable<SettingsLine> Builders()
        {
            var host = world.Settings;
            SettingsLine[] roots =
            [
                .. SettingsMenu.General(host), SettingsMenu.Appearance(host), SettingsMenu.Accounts(host),
                SettingsMenu.Motion(host), SettingsMenu.Data(host), .. SettingsMenu.Pro(host), SettingsMenu.About(host),
            ];
            return roots.SelectMany(r => r is SettingsSubmenu s && !s.Page ? s.Lines : [r]).SelectMany(l => l is SettingsSubmenu { Card: true } c ? c.Lines : [l]);
        }

        var settingKinds = new[] { typeof(SettingsToggle), typeof(SettingsChoice), typeof(SettingsSlider), typeof(SettingsColour), typeof(SettingsFill), typeof(SettingsFont), typeof(SettingsAsk), typeof(SettingsIcon), typeof(SettingsItem) };
        static IEnumerable<SettingsLine> Opened(IEnumerable<SettingsLine> lines) => lines.SelectMany(l => l is SettingsSubmenu { Card: true } c ? c.Lines : [l]);
        var everyKey = Builders().Concat(Opened(DisplayMenu.Root(world.Display))).Concat(Opened(ViewsMenu.Root(world.Views)))
            .Where(l => settingKinds.Contains(l.GetType())).Select(l => l.Key).ToList();

        Assert.NotEmpty(everyKey);
        foreach (var key in everyKey)
        {
            var homes = pages.Where(p => SettingsPages.Lines(p).Count(l => l.Key == key && settingKinds.Contains(l.GetType())) > 0).ToList();
            Assert.True(homes.Count == 1, $"{key}: on {homes.Count} pages");
            Assert.Equal(1, SettingsPages.Lines(homes[0]).Count(l => l.Key == key));
        }
    }

    [Fact]
    public void S2306_a_deep_link_finds_its_row_by_its_key_through_its_section()
    {
        var page = SettingsPages.General(new FakeHost());
        const string export = SettingsMenu.Keys.BackupExport;

        var path = SettingsPages.PathTo(page, export);

        Assert.Equal([SettingsMenu.Keys.Backup, export], path);
        Assert.Equal(export, SettingsPages.Find(page, path!)!.Key);

        // [S-24375] A version stands in the versions' card, on About.
        var version = SettingsMenu.Keys.Versions + "/1.0.0";
        Assert.Equal([SettingsMenu.Keys.About, SettingsMenu.Keys.Versions, version], SettingsPages.PathTo(page, version));
        Assert.Null(SettingsPages.PathTo(page, "nowhere"));
    }
}
