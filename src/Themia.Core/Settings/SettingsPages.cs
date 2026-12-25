using Themia.App.Shell;
using Themia.Core.Localization;

namespace Themia.Core.Settings;

/// <summary>[S-2300] The edit bar's pages, in the bar's order: each is an entry of the bar and the flyout it opens.</summary>
public enum SettingsPageId
{
    General,
    Accounts,
    Display,
    Views,
    Appearance,

    /// <summary>
    /// [S-13700] The desktop's icons the view shown on the bar's display does not place. [S-13701] Its entry stands beside
    /// Add widget, not among the pages' (<see cref="SettingsPages.Entries"/>).
    /// </summary>
    DesktopItems,
}

/// <summary>
/// [S-2301] A section of a page: a heading (none for the page's first, which the entry names) over its
/// lines, which the page parts into cards at their breaks ([S-2304]). <see cref="Key"/> is the path of
/// the line it was built from (a submenu's), so a deep link finds it in every language.
/// </summary>
public sealed record SettingsSection(string Key, string? Heading, IReadOnlyList<SettingsLine> Lines);

/// <summary>[S-2300] A page of the edit bar: its sections, in order.</summary>
public sealed record SettingsPage(SettingsPageId Id, IReadOnlyList<SettingsSection> Sections)
{
    /// <summary>The bar entry's words.</summary>
    public string Name => SettingsPages.Name(Id);

    /// <summary>[S-20128] Its tabs, two or more, each the sections it shows ([S-20645] a section of none stands over them); empty: every section shows.</summary>
    public IReadOnlyList<SettingsTab> Tabs { get; init; } = [];
}

/// <summary>[S-20128] A tab of a page: its words and the keys of the sections that stand open on it.</summary>
public sealed record SettingsTab(string Key, string Title, IReadOnlyList<string> Sections);

/// <summary>
/// [S-2300]..[S-2306] [S-13700] The edit bar's six pages over the settings' lines, after Karpo's edit bar
/// (karpo-app, docs/widgets.md §575): <b>General</b> ([S-2315]), <b>Accounts</b> ([S-2312]), <b>Display</b>
/// (every display a card, [S-2314]), <b>Views</b> (every view a card, [S-2313]) and <b>Appearance</b> ([S-2316]), the
/// pages' entries; and <b>Unplaced icons</b> ([S-13700]), its entry beside Add widget ([S-13701]).
/// The lines stay what they are (<see cref="SettingsMenu"/>, <see cref="DisplayMenu"/>,
/// <see cref="ViewsMenu"/>): a page only groups them, one rule for all ([S-2301]), so every setting
/// has exactly one home ([S-2306]).
/// </summary>
public static class SettingsPages
{
    /// <summary>[S-2300] The pages in the bar's order.</summary>
    public static IReadOnlyList<SettingsPageId> Order { get; } = Enum.GetValues<SettingsPageId>();

    /// <summary>
    /// [S-2320] The pages whose entries stand at the bar's start, in its order: every page but Unplaced icons, whose entry
    /// stands beside Add widget (owner, 2026-11-21: "the selector settings page should be moved next to add widget and
    /// given another icon", [S-13701]).
    /// </summary>
    public static IReadOnlyList<SettingsPageId> Entries { get; } = [.. Order.Where(p => p != SettingsPageId.DesktopItems)];

    /// <summary>[S-2300] A page's entry words.</summary>
    public static string Name(SettingsPageId page) => page switch
    {
        SettingsPageId.General => Str.Common_General.Text(),
        SettingsPageId.Accounts => Str.Shell_Settings_Nav_Accounts.Text(),
        SettingsPageId.Display => Str.BarMenus_Display.Text(),
        SettingsPageId.Views => Str.Shell_ViewBar_Name.Text(),
        SettingsPageId.DesktopItems => Str.Unplaced_Page_Name.Text(),
        SettingsPageId.Appearance => Str.Settings_Section_Appearance.Text(),
        _ => throw new ArgumentOutOfRangeException(nameof(page), page, "not a page"),
    };

    /// <summary>[S-2300] A page's entry glyph: General the gear.</summary>
    public static string Glyph(SettingsPageId page) => page switch
    {
        SettingsPageId.General => Glyphs.Settings,
        SettingsPageId.Accounts => Glyphs.Contact,
        SettingsPageId.Display => Glyphs.Display,
        SettingsPageId.Views => Glyphs.View,
        SettingsPageId.DesktopItems => Glyphs.UnplacedIcons,
        SettingsPageId.Appearance => Glyphs.Palette,
        _ => throw new ArgumentOutOfRangeException(nameof(page), page, "not a page"),
    };

    /// <summary>
    /// [S-2315] [S-20310] General, in tabs (owner, 2026-12-22, WR-131): <b>General</b> (the app itself, then the desktop's icons and
    /// the formats under their headings), <b>Licence</b> ([S-20670] two in a development build), <b>Data</b> (the settings file, then the
    /// uninstall), <b>Versions</b> and <b>About</b>. Every section stands open on its tab. Motion is the Appearance's ([S-2316]).
    /// </summary>
    public static SettingsPage General(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        // A tab of one subject is that subject's section, its lines the tab's own.
        static (string Key, string Title, IReadOnlyList<SettingsLine> Lines) Of(SettingsSubmenu section, params SettingsLine[] after)
            => (section.Key, section.Text, [.. section.Lines, .. after]);

        return Tabbed(SettingsPageId.General,
        [
            (SettingsMenu.Keys.General, Str.Common_General.Text(),
            [
                .. SettingsMenu.General(host),
                new SettingsHeading(SettingsMenu.Keys.DesktopHeading, Str.SettingsPages_General_Desktop.Text()),
                .. SettingsMenu.Desktop(host),
                SettingsMenu.Formats(host),
            ]),
            .. SettingsMenu.Pro(host).Select(tab => Of(tab)),
            Of(SettingsMenu.Backup(host), new SettingsSeparator(SettingsMenu.Keys.Uninstall + "/-"), SettingsMenu.Uninstall(host)),
            Of(SettingsMenu.Versions(host)),
            Of(SettingsMenu.About(host)),
        ]);
    }

    /// <summary>[S-2312] Accounts: under "Your accounts" every account's card, then under "Add an account" its ways.</summary>
    public static SettingsPage Accounts(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        return new SettingsPage(SettingsPageId.Accounts, Sectioned(SettingsMenu.Accounts(host).Lines, null));
    }

    /// <summary>
    /// [S-2316] [S-20645] Appearance, after Karpo's (karpo-app, docs/widgets.md §592, §613, §671, §682), in tabs (owner,
    /// 2026-12-23, WR-162): the live preview bare over them ([S-2311]); <b>Theme</b> (the style, then theme and colours),
    /// <b>Cards</b> (what they are made of, glass, edge and lift), <b>Items</b> (their background, their surfaces), <b>Text</b>
    /// (font and size, the text levels) and <b>Motion</b> (each moment, smooth graphs).
    /// </summary>
    public static SettingsPage Appearance(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        // The groups by their keys: what is no group (Style) is the first tab's own.
        var groups = SettingsMenu.Appearance(host).Lines;
        SettingsSubmenu Group(string name) => groups.OfType<SettingsSubmenu>().Single(l => l.Key == SettingsMenu.Keys.Appearance + "/" + name);
        var motion = SettingsMenu.Motion(host);
        var tabs = Tabbed(SettingsPageId.Appearance,
        [
            (SettingsMenu.Keys.Appearance, Str.Settings_Theme_Label.Text(), [.. groups.Where(l => l is not SettingsSubmenu), Group("theme")]),
            (Group("cards").Key, Str.SettingsPages_Appearance_TabCards.Text(), Group("cards").Lines),
            (Group("items").Key, Str.SettingsPages_Appearance_TabItems.Text(), [Group("items"), Group("surfaces")]),
            (Group("text").Key, Str.SettingsPages_Appearance_TabText.Text(), Group("text").Lines),
            (motion.Key, motion.Text, motion.Lines),
        ]);

        // [S-20645] The preview is no tab's: it stands over the strip on each.
        return tabs with { Sections = [.. Sectioned([new SettingsPreview(SettingsMenu.Keys.Preview)], null), .. tabs.Sections] };
    }

    /// <summary>[S-2314] Display: every display's card, then what every display shares.</summary>
    public static SettingsPage Display(IDisplayMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        return new SettingsPage(SettingsPageId.Display, Sectioned(DisplayMenu.Root(host), null));
    }

    /// <summary>[S-2313] Views: every view's card, then Add a view.</summary>
    public static SettingsPage Views(IViewsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        return new SettingsPage(SettingsPageId.Views, Sectioned(ViewsMenu.Root(host), null));
    }

    /// <summary>
    /// [S-13707] Whether <paramref name="page"/>'s flyout is as wide as the bar, as the add page's ([S-11707]), rather than the
    /// pages' 580: the Unplaced icons page, whose icons stand in rows across it as on the desktop (owner, 2026-11-19: "the on
    /// desktop not on home view should be as wide as the edit bar").
    /// </summary>
    public static bool BarWide(SettingsPageId page) => page == SettingsPageId.DesktopItems;

    /// <summary>
    /// [S-13715] Whether <paramref name="page"/>'s flyout stays open under a press outside it (no light dismiss, [S-2327]): the
    /// Unplaced icons page alone (owner, 2026-11-21: "it should not close when i click outside of it, that way it should also be
    /// possible to move desktop icons back to it"), closed by its entry, Escape, Done or another page; while it is open a
    /// selection made on the desktop does not open its own page over it. Every other page closes as before.
    /// </summary>
    public static bool StaysOpen(SettingsPageId? page) => page == SettingsPageId.DesktopItems;

    /// <summary>[S-13700] The Unplaced icons page's one line: the list of the view's unplaced desktop icons.</summary>
    public const string UnplacedKey = "unplaced";

    /// <summary>
    /// [S-13700] Unplaced icons: one live part, the page host's (the list of the desktop's icons the view shown on its
    /// display does not place, its search and its actions, <see cref="Desktop.UnplacedItems"/>), as the Appearance's
    /// preview is ([S-2311]). It sets nothing.
    /// </summary>
    public static SettingsPage DesktopItems()
        => new(SettingsPageId.DesktopItems, Sectioned([new SettingsPreview(UnplacedKey) { Name = Str.Unplaced_Page_Name.Text() }], null));

    /// <summary>
    /// [S-20128] A page of tabs: each tab its lines parted by the one rule (<see cref="Sectioned"/>), so what was a folded
    /// section (<see cref="SettingsMenu"/>'s submenus) stands open on its tab under its words. A tab of no line is left out.
    /// </summary>
    public static SettingsPage Tabbed(SettingsPageId id, IReadOnlyList<(string Key, string Title, IReadOnlyList<SettingsLine> Lines)> tabs)
    {
        ArgumentNullException.ThrowIfNull(tabs);

        var parted = tabs.Select(t => (t.Key, t.Title, Sections: Sectioned(t.Lines, null, t.Key))).Where(t => t.Sections.Count > 0).ToList();
        return new SettingsPage(id, [.. parted.SelectMany(t => t.Sections)])
        {
            Tabs = [.. parted.Select(t => new SettingsTab(t.Key, t.Title, [.. t.Sections.Select(s => s.Key)]))],
        };
    }

    /// <summary>
    /// [S-2301] The one rule that makes a page of lines: a heading line starts a section under its
    /// words; a submenu that is not a page of its own is a section of its own (its words the heading, its
    /// lines the section's); every other line joins the section it follows, the first one headed
    /// <paramref name="first"/> (none: the entry names it) and keyed <paramref name="key"/>. No section is empty.
    /// </summary>
    public static IReadOnlyList<SettingsSection> Sectioned(IReadOnlyList<SettingsLine> lines, string? first, string key = "page")
    {
        ArgumentNullException.ThrowIfNull(lines);

        var sections = new List<SettingsSection>();
        string? heading = first;
        var loose = new List<SettingsLine>();

        void Close()
        {
            if (loose.Any(l => l is not SettingsSeparator))
            {
                sections.Add(new SettingsSection(key, heading, loose));
            }

            loose = [];
        }

        foreach (var line in lines)
        {
            switch (line)
            {
                case SettingsHeading head:
                    Close();
                    (key, heading) = (head.Key, head.Text);
                    break;
                case SettingsSubmenu { Page: false, Card: false } submenu:
                    Close();
                    sections.Add(new SettingsSection(submenu.Key, submenu.Text, Opened(submenu)));
                    (key, heading) = ("-" + submenu.Key, null);
                    break;
                default:
                    loose.Add(line);
                    break;
            }
        }

        Close();
        return sections;
    }

    /// <summary>[S-20646] A greyed section standing open: its lines greyed as it is, each saying its own reason or the section's.</summary>
    private static IReadOnlyList<SettingsLine> Opened(SettingsSubmenu section)
        => section.Disabled ? [.. section.Lines.Select(l => l with { Disabled = true, Why = l.Why ?? section.Why })] : section.Lines;

    /// <summary>
    /// [S-2306] [S-3534] Where the line at <paramref name="key"/> stands on <paramref name="page"/>: its
    /// section's key, then the keys of the rows down to it (an expander, a sub-page, a choice and the
    /// line itself); [S-20311] a tab's key its first section; null where the page has no such line.
    /// </summary>
    public static IReadOnlyList<string>? PathTo(SettingsPage page, string key)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(key);

        foreach (var section in page.Sections)
        {
            if (section.Key == key)
            {
                return [section.Key];
            }

            if (Walk(section.Lines, key) is { } path)
            {
                return [section.Key, .. path];
            }
        }

        return page.Tabs.FirstOrDefault(t => t.Key == key) is { } tab ? [tab.Sections[0]] : null;
    }

    /// <summary>[S-2306] The line along <paramref name="path"/> (a section's key, then the rows' keys); null where it is not there.</summary>
    public static SettingsLine? Find(SettingsPage page, IReadOnlyList<string> path)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(path);

        return path.Count < 2 || page.Sections.FirstOrDefault(s => s.Key == path[0]) is not { } section
            ? null
            : SettingsMenu.Find(section.Lines, [.. path.Skip(1)]);
    }

    /// <summary>[S-2306] Every line of a page, depth first (the options of a choice and the lines of a submenu after it).</summary>
    public static IEnumerable<SettingsLine> Lines(SettingsPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return page.Sections.SelectMany(s => Flatten(s.Lines));
    }

    private static IEnumerable<SettingsLine> Flatten(IReadOnlyList<SettingsLine> lines)
    {
        foreach (var line in lines)
        {
            yield return line;
            var below = line switch
            {
                SettingsSubmenu submenu => submenu.Lines,
                SettingsChoice choice => choice.Options,
                _ => (IReadOnlyList<SettingsLine>)[],
            };

            foreach (var inner in Flatten(below))
            {
                yield return inner;
            }
        }
    }

    private static List<string>? Walk(IReadOnlyList<SettingsLine> lines, string key)
    {
        foreach (var line in lines)
        {
            if (line.Key == key)
            {
                return [line.Key];
            }

            var below = line switch
            {
                SettingsSubmenu submenu => submenu.Lines,
                SettingsChoice choice => choice.Options,
                _ => null,
            };

            if (below is not null && Walk(below, key) is { } rest)
            {
                return [line.Key, .. rest];
            }
        }

        return null;
    }
}
