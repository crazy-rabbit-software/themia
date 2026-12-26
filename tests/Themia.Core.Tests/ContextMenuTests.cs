using Themia.Core.Shell;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>Context menus: the icon row, the shell's menus and click-versus-drag ([S-1740]..[S-1746]).</summary>
public sealed class ContextMenuTests
{
    private static MenuLine Q(QuickCommand quick) => MenuLine.Entry(quick);

    private static MenuLine E => MenuLine.Entry();

    private static MenuLine Sep => MenuLine.Separator;

    // ---- [S-1740] the icon row ---------------------------------------------------------------------

    [Fact]
    public void S1740_quick_commands_go_to_the_row_in_explorer_order()
    {
        // Delete listed first, Cut last: the row still reads Cut, Copy, Delete.
        var split = ContextMenuLayout.Split([Q(QuickCommand.Delete), E, Q(QuickCommand.Copy), E, Q(QuickCommand.Cut)]);

        Assert.Equal([4, 2, 0], split.Row);
        Assert.Equal([1, 3], split.List);
    }

    [Fact]
    public void S1740_a_second_entry_claiming_the_same_command_stays_in_the_list()
    {
        var split = ContextMenuLayout.Split([Q(QuickCommand.Copy), Q(QuickCommand.Delete), Q(QuickCommand.Copy)]);

        Assert.Equal([0, 1], split.Row);
        Assert.Equal([2], split.List);
    }

    [Fact]
    public void S23690_every_bar_has_one_order_delete_before_the_widgets_refresh_and_settings_last()
    {
        QuickCommand[] order =
        [
            QuickCommand.Cut, QuickCommand.Copy, QuickCommand.Paste, QuickCommand.Rename, QuickCommand.Share, QuickCommand.Duplicate,
            QuickCommand.Delete, QuickCommand.Refresh, QuickCommand.Settings,
        ];
        var listed = order.Reverse().ToList();
        var split = ContextMenuLayout.Split([.. listed.Select(Q)]);

        Assert.Equal(order, split.Row.Select(i => listed[i]));
        Assert.Empty(split.List);
    }

    [Fact]
    public void S14772_a_texts_formats_stand_after_paste_in_the_row_marks_before_paragraphs()
    {
        // Listed out of order: the row still reads Cut, Copy, Paste, Bold, Italic, Strikethrough, Code, Heading, the lists, Quote.
        QuickCommand[] listed =
        [
            QuickCommand.Quote, QuickCommand.Checklist, QuickCommand.Bold, QuickCommand.Paste, QuickCommand.Heading, QuickCommand.Cut,
            QuickCommand.NumberedList, QuickCommand.Code, QuickCommand.Copy, QuickCommand.BulletList, QuickCommand.Italic, QuickCommand.Strikethrough,
        ];
        var split = ContextMenuLayout.Split([.. listed.Select(Q)]);

        Assert.Equal(
            [
                QuickCommand.Cut, QuickCommand.Copy, QuickCommand.Paste, QuickCommand.Bold, QuickCommand.Italic, QuickCommand.Strikethrough,
                QuickCommand.Code, QuickCommand.Heading, QuickCommand.BulletList, QuickCommand.NumberedList, QuickCommand.Checklist, QuickCommand.Quote,
            ],
            split.Row.Select(i => listed[i]));
        Assert.Empty(split.List);
    }

    [Fact]
    public void S14772_only_a_text_format_may_say_in_the_row_that_it_is_in_force()
    {
        QuickCommand[] formats =
        [
            QuickCommand.Bold, QuickCommand.Italic, QuickCommand.Strikethrough, QuickCommand.Code, QuickCommand.Heading,
            QuickCommand.BulletList, QuickCommand.NumberedList, QuickCommand.Checklist, QuickCommand.Quote,
        ];

        foreach (var quick in Enum.GetValues<QuickCommand>())
        {
            Assert.Equal(formats.Contains(quick), ContextMenuLayout.IsFormat(quick));
        }
    }

    // ---- [S-23690] a bar in every menu -------------------------------------------------------------

    /// <summary>[S-23690] Regression (owner, 2026-12-25: "all should have a topbar"): one bar command alone was a labelled line, so half the widgets had no bar.</summary>
    [Fact]
    public void S23690_one_bar_command_alone_is_a_bar()
    {
        var split = ContextMenuLayout.Split([E, Q(QuickCommand.Delete)]);

        Assert.Equal([1], split.Row);
        Assert.Equal([0], split.List);
    }

    // ---- [S-23691] the groups under the bar --------------------------------------------------------

    private static MenuLine In(MenuSection section) => MenuLine.Entry(section: section);

    [Fact]
    public void S23691_lines_stand_by_section_whatever_order_they_came_in_a_divider_between_the_blocks()
    {
        var split = ContextMenuLayout.Split(
        [
            In(MenuSection.Themia), In(MenuSection.Remove), In(MenuSection.Copy), Q(QuickCommand.Settings), In(MenuSection.Act),
            In(MenuSection.Arrange), In(MenuSection.Open), In(MenuSection.Act),
        ]);

        const int Bar = MenuSplit.SeparatorIndex;
        Assert.Equal([3], split.Row);
        Assert.Equal([6, 4, 7, 2, Bar, 1, Bar, 5, Bar, 0], split.List);
    }

    [Fact]
    public void S23691_a_line_that_says_no_section_beside_ones_that_do_acts_and_dividers_are_the_rules_own()
    {
        var split = ContextMenuLayout.Split([In(MenuSection.Themia), Sep, E, Sep, In(MenuSection.Open)]);

        Assert.Equal([4, 2, MenuSplit.SeparatorIndex, 0], split.List);
    }

    [Fact]
    public void S1741_a_menu_with_no_quick_commands_is_all_list()
    {
        var split = ContextMenuLayout.Split([E, Sep, E]);

        Assert.Empty(split.Row);
        Assert.Equal([0, MenuSplit.SeparatorIndex, 2], split.List);
    }

    // ---- [S-1742] separators -----------------------------------------------------------------------

    [Fact]
    public void S1742_separators_collapse_leading_trailing_and_doubled()
    {
        var split = ContextMenuLayout.Split([Sep, E, Sep, Sep, E, Sep]);

        Assert.Equal([1, MenuSplit.SeparatorIndex, 4], split.List);
    }

    [Fact]
    public void S1742_a_group_emptied_by_the_row_leaves_no_double_separator()
    {
        // Cut / Copy were a group of their own between two separators; moved to the row, the list
        // must not show two dividers in a row.
        var split = ContextMenuLayout.Split([E, Sep, Q(QuickCommand.Cut), Q(QuickCommand.Copy), Sep, E]);

        Assert.Equal([2, 3], split.Row);
        Assert.Equal([0, MenuSplit.SeparatorIndex, 5], split.List);
    }

    [Fact]
    public void S1742_an_empty_menu_is_empty()
    {
        var split = ContextMenuLayout.Split([]);

        Assert.Empty(split.Row);
        Assert.Empty(split.List);
    }

    // ---- [S-1743] the card's menu ------------------------------------------------------------------

    private static CardMenuFacts Card(
        bool edit = true,
        bool front = true,
        bool back = true,
        int count = 1,
        bool paste = false,
        bool refresh = false, bool rename = false)
        => new(edit, front, back, count, paste, CanRefresh: refresh, CanRename: rename);

    private static List<ShellCommand> Commands(IReadOnlyList<ShellMenuItem> items) => [.. items.Select(i => i.Command)];

    private static readonly ShellCommand[] InUse = [ShellCommand.Rename, ShellCommand.Refresh, ShellCommand.WidgetSettings];

    private static readonly ShellCommand[] InEditMode =
    [
        ShellCommand.Cut, ShellCommand.Copy, ShellCommand.Paste, ShellCommand.Rename, ShellCommand.Delete, ShellCommand.Refresh, ShellCommand.WidgetSettings,
    ];

    /// <summary>[S-23692] Every widget's bar has the same icons in the same places, whatever it can do; what it cannot is greyed.</summary>
    [Theory]
    [InlineData(false, false, 1)]
    [InlineData(true, false, 1)]
    [InlineData(false, true, 1)]
    [InlineData(true, true, 1)]
    [InlineData(true, true, 3)]
    public void S23692_a_cards_bar_is_the_same_on_every_widget_and_greys_what_it_has_not(bool rename, bool refresh, int count)
    {
        foreach (var edit in new[] { false, true })
        {
            var facts = Card(edit: edit, rename: rename, refresh: refresh, count: count);
            Assert.Equal(edit ? InEditMode : InUse, Row(facts));

            // [S-15833] One widget's each: greyed with several selected.
            var items = ShellMenus.ForCard(facts);
            Assert.Equal(rename && count == 1, items.Single(i => i.Command == ShellCommand.Rename).Enabled);
            Assert.Equal(refresh && count == 1, items.Single(i => i.Command == ShellCommand.Refresh).Enabled);
            Assert.True(items.Single(i => i.Command == ShellCommand.WidgetSettings).Enabled);
        }
    }

    [Fact]
    public void S23692_the_shared_lines_are_the_same_and_last()
    {
        Assert.Equal([ShellCommand.WidgetActions, ShellCommand.ToggleEditMode, ShellCommand.AddWidget, ShellCommand.DesktopMenu], List(Card(edit: false)));
        Assert.Equal([ShellCommand.BringToFront, ShellCommand.SendToBack, ShellCommand.ToggleEditMode, ShellCommand.AddWidget], List(Card(edit: true)));
    }

    [Fact]
    public void S23692_the_desktop_submenu_leaves_out_what_the_card_has_and_windows_classic_menu()
    {
        var facts = new Desktop.DesktopBackgroundFacts(ClipboardHasFiles: true, HasTerminal: true);
        var gone = Desktop.DesktopBackground.Menu(facts).Select(l => l.Command).Except(Desktop.DesktopBackground.OnWidget(facts).Select(l => l.Command));

        Assert.Equal([Desktop.DesktopMenuCommand.EditMode, Desktop.DesktopMenuCommand.AddWidget, Desktop.DesktopMenuCommand.ShowMoreOptions], gone);

        // [S-24160] A widget's menu has no Add icon of its own: it is in here.
        Assert.Contains(Desktop.DesktopMenuCommand.AddIcon, Desktop.DesktopBackground.OnWidget(facts).Select(l => l.Command));
    }

    [Fact]
    public void S1743_paste_is_shown_but_disabled_with_nothing_to_paste()
    {
        Assert.False(ShellMenus.ForCard(Card(paste: false)).Single(i => i.Command == ShellCommand.Paste).Enabled);
        Assert.True(ShellMenus.ForCard(Card(paste: true)).Single(i => i.Command == ShellCommand.Paste).Enabled);
    }

    [Fact]
    public void S1743_layering_is_disabled_where_it_changes_nothing()
    {
        var front = ShellMenus.ForCard(Card(front: false, back: true)).Single(i => i.Command == ShellCommand.BringToFront);
        Assert.False(front.Enabled);

        // [S-1592] A selection always has some order to change among itself.
        var many = ShellMenus.ForCard(Card(front: false, back: false, count: 3));
        Assert.True(many.Single(i => i.Command == ShellCommand.BringToFront).Enabled);
        Assert.True(many.Single(i => i.Command == ShellCommand.SendToBack).Enabled);
    }

    // ---- [S-1758] the card menu outside edit mode -------------------------------------------------

    private static readonly ShellCommand[] Editing =
    [
        ShellCommand.Cut, ShellCommand.Copy, ShellCommand.Paste, ShellCommand.Delete,
        ShellCommand.BringToFront, ShellCommand.SendToBack, ShellCommand.SelectAll,
    ];

    [Fact]
    public void S1758_outside_edit_mode_the_card_menu_has_no_editing_commands()
    {
        // User report 2026-10-17: Cut and Copy on a widget outside edit mode did nothing visible. [S-12950] No Delete either:
        // the widget is held outside edit mode.
        foreach (var paste in new[] { false, true })
        {
            var items = ShellMenus.ForCard(Card(edit: false, paste: paste, count: 3));
            Assert.DoesNotContain(items, i => Editing.Contains(i.Command));
        }
    }

    [Fact]
    public void S1758_in_edit_mode_the_card_menu_keeps_its_editing_commands()
    {
        var items = ShellMenus.ForCard(Card(edit: true));
        Assert.Contains(items, i => i.Command == ShellCommand.Cut);
        Assert.Contains(items, i => i.Command == ShellCommand.Delete);
        Assert.Contains(items, i => i.Command == ShellCommand.BringToFront);
    }

    // ---- the menu as laid -----------------------------------------------------------------------

    private static List<ShellCommand> Row(CardMenuFacts facts)
    {
        var items = ShellMenus.ForCard(facts);
        return [.. ContextMenuLayout.Split([.. items.Select(i => i.Line)]).Row.Select(i => items[i].Command)];
    }

    private static List<ShellCommand> List(CardMenuFacts facts)
    {
        var items = ShellMenus.ForCard(facts);
        return [.. ContextMenuLayout.Split([.. items.Select(i => i.Line)]).List.Where(i => i >= 0).Select(i => items[i].Command)];
    }

    // ---- [S-1744] empty surface --------------------------------------------------------------------

    [Fact]
    public void S1744_empty_surface_has_a_menu_only_in_edit_mode_and_not_while_placing()
    {
        Assert.Empty(ShellMenus.ForSurface(new(EditMode: false, Placing: false, CanPaste: true, HasWidgets: true)));
        Assert.Empty(ShellMenus.ForSurface(new(EditMode: true, Placing: true, CanPaste: true, HasWidgets: true)));
        Assert.NotEmpty(ShellMenus.ForSurface(new(EditMode: true, Placing: false, CanPaste: false, HasWidgets: false)));
    }

    [Fact]
    public void S1744_empty_surface_offers_add_select_all_then_the_bars_menus_and_done_under_paste_and_settings()
    {
        var items = ShellMenus.ForSurface(new(EditMode: true, Placing: false, CanPaste: false, HasWidgets: false));
        var split = ContextMenuLayout.Split([.. items.Select(i => i.Line)]);

        // [S-23690] Paste and Settings are the bar's, as on a widget's menu.
        Assert.Equal([ShellCommand.Paste, ShellCommand.Settings], split.Row.Select(i => items[i].Command));
        Assert.Equal(
            [
                ShellCommand.AddWidget, ShellCommand.AddIcon, ShellCommand.SelectAll,
                ShellCommand.Display, ShellCommand.View, ShellCommand.ToggleEditMode,
            ],
            split.List.Where(i => i >= 0).Select(i => items[i].Command));
        Assert.Equal(2, items.Count(i => i.IsSeparator));

        Assert.False(items.Single(i => i.Command == ShellCommand.Paste).Enabled);
        Assert.False(items.Single(i => i.Command == ShellCommand.SelectAll).Enabled);
    }

    [Fact]
    public void S3590_the_surface_menu_is_an_action_menu_it_holds_no_setting()
    {
        var on = ShellMenus.ForSurface(new(EditMode: true, Placing: false, CanPaste: true, HasWidgets: true));

        // A setting is a switch or a tick: the surface menu has neither (Snap is the bar's alone, [S-3516]).
        Assert.All(on, i => Assert.Null(i.Checked));
        Assert.True(on.Single(i => i.Command == ShellCommand.Paste).Enabled);
        Assert.True(on.Single(i => i.Command == ShellCommand.SelectAll).Enabled);
    }

    // ---- [S-1745] click versus drag versus select ---------------------------------------------------

    [Fact]
    public void S1745_a_press_is_classified_by_mode_button_ctrl_and_handle()
    {
        Assert.Equal(CardPress.None, CardGestures.Press(editMode: false, leftButton: true, ctrl: false, onHandle: false));
        Assert.Equal(CardPress.None, CardGestures.Press(editMode: true, leftButton: false, ctrl: false, onHandle: false));
        Assert.Equal(CardPress.ToggleSelect, CardGestures.Press(editMode: true, leftButton: true, ctrl: true, onHandle: true));
        Assert.Equal(CardPress.Resize, CardGestures.Press(editMode: true, leftButton: true, ctrl: false, onHandle: true));
        Assert.Equal(CardPress.Move, CardGestures.Press(editMode: true, leftButton: true, ctrl: false, onHandle: false));
    }

    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(2.9, -2.9, false)]
    [InlineData(3, 0, true)]
    [InlineData(0, -3, true)]
    [InlineData(double.NaN, 0, true)]
    public void S1745_travel_past_three_dips_on_either_axis_is_a_drag(double dx, double dy, bool travelled)
        => Assert.Equal(travelled, CardGestures.Travelled(dx, dy));

    /// <summary>
    /// [S-23970] Regression (owner, 2026-12-25: "edit mode in context menu should also get an icon"): the line was a toggle, whose
    /// slot shows its check or nothing, so its pencil was never drawn. No menu builds it with a state.
    /// </summary>
    [Fact]
    public void S23970_edit_mode_is_a_command_under_its_pencil_in_every_menu()
    {
        var lines = RepoFiles.CSharp(RepoFiles.Src).SelectMany(File.ReadLines).Where(l => l.Contains("Glyphs.Edit, Str.Shell_Menu_EditMode.Text()", StringComparison.Ordinal)).ToList();

        Assert.Equal(3, lines.Count);
        Assert.All(lines, l => Assert.DoesNotContain("Checked", l, StringComparison.Ordinal));
    }

    /// <summary>[S-24340] In edit mode the same line of the desktop's and of a widget's menu reads Done, under the check of the bar's button.</summary>
    [Fact]
    public void S24340_in_edit_mode_the_line_that_leaves_it_is_done_under_a_check()
    {
        var lines = RepoFiles.CSharp(RepoFiles.Src).SelectMany(File.ReadLines)
            .Where(l => l.Contains("ShellCommand.ToggleEditMode", StringComparison.Ordinal) && l.Contains("new(Glyphs.Done, Str.Common_Done.Text()", StringComparison.Ordinal)).ToList();

        Assert.Equal(2, lines.Count);
        Assert.All(lines, l => Assert.DoesNotContain("Checked", l, StringComparison.Ordinal));
    }

    // ---- [S-12952] one leading column ------------------------------------------------------------------

    [Fact]
    public void S12952_a_toggle_shows_its_mark_in_the_icon_slot_and_nothing_while_off()
    {
        Assert.Equal(Themia.App.Shell.Glyphs.Done, MenuMarks.Slot(true, choice: false, Themia.App.Shell.Glyphs.Edit));
        Assert.Null(MenuMarks.Slot(false, choice: false, Themia.App.Shell.Glyphs.Edit));
        Assert.Equal(Themia.App.Shell.Glyphs.RadioBullet, MenuMarks.Slot(true, choice: true, null));
        Assert.Null(MenuMarks.Slot(false, choice: true, null));
        Assert.Equal(Themia.App.Shell.Glyphs.Edit, MenuMarks.Slot(null, choice: false, Themia.App.Shell.Glyphs.Edit));
    }

    /// <summary>
    /// [S-12952] Regression (owner, 2026-11-17: "there is one column too much on the left side in the context menu"):
    /// a toggle or radio flyout item makes WinUI reserve a check column beside the icons. No shipped menu builds one, the
    /// view bar's select menu included (its shown view's dot stands in its mark's slot).
    /// </summary>
    [Fact]
    public void S12952_no_menu_builds_a_toggle_or_radio_item_that_adds_a_second_leading_column()
    {
        string[] allowed = [];
        var offenders = RepoFiles.CSharp(RepoFiles.Src)
            .Where(f => File.ReadLines(f).Any(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)
                && System.Text.RegularExpressions.Regex.IsMatch(line, @"\b(ToggleMenuFlyoutItem|RadioMenuFlyoutItem|AppBarToggleButton)\b")))
            .Select(f => Path.GetRelativePath(RepoFiles.Root, f).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Equal(allowed, offenders);
    }
}
