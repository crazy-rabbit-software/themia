using Themia.App.Services.Accounts;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Contacts.Tests;

/// <summary>[S-7511] The contacts widget's options on its page ([S-3719]).</summary>
public sealed class ContactsMenuTests
{
    private int _saves;

    private WidgetTextAsk? _asked;

    private static readonly IReadOnlyList<AccountInfo> Work = [new("a", HostProviders.Microsoft, "a@example.com", "Work", null, null, null)];

    private WidgetMenuLines Build(ContactsConfig config, IReadOnlyList<AccountInfo>? accounts = null)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        ContactsMenu.Lines(lines, config, accounts ?? Work);
        return lines;
    }

    private static SettingsLine Line(IEnumerable<SettingsLine> lines, string text) => Assert.Single(lines, l => l.Text == text);

    private static SettingsRadio Option(SettingsLine line, string text) => Assert.Single(Assert.IsType<SettingsChoice>(line).Options, o => o.Text == text);

    [Fact]
    public void S16972_S18830_the_page_is_accounts_the_gap_rows_and_people_no_search_box()
    {
        var lines = Build(new ContactsConfig());

        // [S-18830] No search box to stand: the head's search icon is the one search. [S-19914] Nothing of the look either.
        Assert.Equal(
            [Str.WidgetUi_AccountsLabel.Text(), string.Empty, Str.Items_Gap.Text(), Str.Kit_Rows.Text(), ContactsStr.WidgetsA_Contacts_Settings_Count_Label.Text()],
            lines.Lines.Select(l => l.IsSeparator ? string.Empty : l.Text));
        Assert.Equal(["Icon", "Name", "Role", "Email", "Phone"], Line(lines.StyleLines, Str.Items_Parts.Text()).Children!.Select(c => c.Text));
    }

    [Fact]
    public void S19910_the_style_picker_offers_the_kinds_of_list_and_a_density_is_no_style()
    {
        var config = new ContactsConfig();

        Assert.Equal([(int)ItemStyle.List, (int)ItemStyle.Grid, (int)ItemStyle.Table], ((IStyled)config).Styles.Select(s => s.Value));
        Assert.Equal(ItemStyle.List, config.Style);

        // [S-6004] A stored Dense list or Compact list (they were styles) is not a kind: the first, List.
        foreach (var old in new[] { ItemStyle.DenseList, ItemStyle.ColumnList, ItemStyle.RowList })
        {
            var stored = new ContactsConfig { Style = old };
            Assert.NotNull(WidgetStyles.Repair(stored));
            Assert.Equal(ItemStyle.List, stored.Style);
        }
    }

    [Fact]
    public void S19911_a_lists_density_is_its_own_setting_and_draws_that_densitys_rows()
    {
        var config = new ContactsConfig();
        IItemList list = config;
        IListDensity dense = config;

        // A new list is Dense, as the Dense list was its first style.
        Assert.Equal((ItemDensity.Dense, ItemStyle.DenseList), (config.Density, list.Arrangement));
        Assert.True(dense.OffersDensity);
        Assert.False(dense.HeldByStyle);

        config.Density = ItemDensity.Regular;
        Assert.Equal(ItemStyle.List, list.Arrangement);
        config.Density = ItemDensity.Compact;
        Assert.Equal(ItemStyle.ColumnList, list.Arrangement);
        Assert.Equal(ItemStyle.List, config.Style);

        // A Grid and a Table have no density: their own arrangement whatever it is set to.
        foreach (var kind in new[] { ItemStyle.Grid, ItemStyle.Table })
        {
            config.Style = kind;
            Assert.Equal(kind, list.Arrangement);
            Assert.False(dense.OffersDensity);
        }

        var broken = new ContactsConfig { Density = (ItemDensity)9 };
        Assert.Contains(broken.Repair(), r => r.Contains("density", StringComparison.Ordinal));
        Assert.Equal(ItemDensity.Dense, broken.Density);
    }

    [Fact]
    public void S19912_S19913_a_grids_people_stand_in_the_desktops_icon_cells_at_its_item_style_and_icon_size()
    {
        var config = new ContactsConfig { Style = ItemStyle.Grid };

        // A new grid: Medium, the name below the icon. The head's 30 over two cells at its least, three by two as a new card.
        Assert.Equal(new ItemIconCell(DesktopIconSize.Medium, DesktopIconLayout.Below), config.Cells.Icon);
        Assert.Equal((new SizeDip(160, 130), new SizeDip(240, 230)), (ContactsModule.Sizing(config).Min, ContactsModule.Sizing(config).Natural));

        config.IconSize = DesktopIconSize.Large;
        Assert.Equal(new SizeDip(390, 330), ContactsModule.Sizing(config).Natural);
        config.IconSize = DesktopIconSize.Small;
        config.IconLayout = DesktopIconLayout.IconOnly;
        Assert.Equal(new ItemIconCell(DesktopIconSize.Small, DesktopIconLayout.IconOnly), config.Cells.Icon);
        Assert.Equal(new SizeDip(150, 130), ContactsModule.Sizing(config).Natural);

        // A List and a Table are the base's own cells.
        Assert.Null(new ContactsConfig().Cells.Icon);
        Assert.Null(new ContactsConfig { Style = ItemStyle.Table }.Cells.Icon);

        // What this build does not know is a new grid's; a copy carries all of it.
        var broken = new ContactsConfig { IconLayout = (DesktopIconLayout)7, IconSize = (DesktopIconSize)7 };
        Assert.Equal(2, broken.Repair().Count(r => r.Contains("item style", StringComparison.Ordinal) || r.Contains("icon size", StringComparison.Ordinal)));
        Assert.Equal((DesktopIconLayout.Below, DesktopIconSize.Medium), (broken.IconLayout, broken.IconSize));

        var copy = (ContactsConfig)new ContactsConfig { Style = ItemStyle.Grid, Density = ItemDensity.Compact, IconLayout = DesktopIconLayout.Beside, IconSize = DesktopIconSize.Large }.Clone();
        Assert.Equal((ItemStyle.Grid, ItemDensity.Compact, DesktopIconLayout.Beside, DesktopIconSize.Large), (copy.Style, copy.Density, copy.IconLayout, copy.IconSize));
    }

    [Fact]
    public void S19914_under_the_style_picker_stand_the_kinds_own_lines_and_no_other()
    {
        var config = new ContactsConfig();
        Assert.Equal([Str.Kit_Density.Text(), Str.Items_Parts.Text()], Build(config).StyleLines.Select(l => l.Text));

        // The density is picked there, and there alone: no second line among the rows' ([S-3590]).
        Option(Line(Build(config).StyleLines, Str.Kit_Density.Text()), Str.Kit_DensityCompact.Text()).Pick();
        Assert.Equal((ItemDensity.Compact, 1), (config.Density, _saves));
        Assert.DoesNotContain(Build(config).Lines, l => l.Text == Str.Kit_Density.Text());

        config.Style = ItemStyle.Grid;
        var grid = Build(config);
        Assert.Equal([Str.Items_ItemStyle.Text(), Str.Items_IconSize.Text()], grid.StyleLines.Select(l => l.Text));
        Assert.Equal(
            [Str.Items_ItemStyle_Below.Text(), Str.Items_ItemStyle_Beside.Text(), Str.Items_ItemStyle_IconOnly.Text()],
            Assert.IsType<SettingsChoice>(grid.StyleLines[0]).Options.Select(o => o.Text));
        Assert.Equal(
            [Str.Items_IconSize_Small.Text(), Str.Items_IconSize_Medium.Text(), Str.Items_IconSize_Large.Text()],
            Assert.IsType<SettingsChoice>(grid.StyleLines[1]).Options.Select(o => o.Text));
        Option(grid.StyleLines[0], Str.Items_ItemStyle_IconOnly.Text()).Pick();
        Option(grid.StyleLines[1], Str.Items_IconSize_Large.Text()).Pick();
        Assert.Equal((DesktopIconLayout.IconOnly, DesktopIconSize.Large), (config.IconLayout, config.IconSize));
        Assert.Contains(grid.Lines, l => l.Text == Str.Items_Gap.Text());

        // A table's item style is its columns; it has no gap to set.
        config.Style = ItemStyle.Table;
        var table = Build(config);
        Assert.Equal([Str.Items_Columns.Text(), Str.Items_ColumnTitles.Text()], table.StyleLines.Select(l => l.Text));
        Assert.Equal(["Icon", "Name", "Role", "Email", "Phone"], table.StyleLines[0].Children!.Select(c => c.Text));
        Assert.DoesNotContain(table.Lines, l => l.Text == Str.Items_Gap.Text());
    }

    [Fact]
    public void S19915_the_head_runs_edge_to_edge_where_the_people_stand_apart()
    {
        Assert.False(new ContactsConfig().HeadApart);
        Assert.True(new ContactsConfig { Gap = 1 }.HeadApart);
        Assert.True(new ContactsConfig { Gap = 2, Style = ItemStyle.Grid }.HeadApart);

        // A table takes no gap: its head keeps the inset whatever is stored.
        Assert.False(new ContactsConfig { Gap = 1, Style = ItemStyle.Table }.HeadApart);
    }

    [Fact]
    public void S16973_a_contacts_page_is_the_person_its_parts_and_the_accounts()
    {
        var lines = new WidgetMenuLines(() => _saves++);
        var config = new ContactConfig();
        ContactsMenu.Lines(lines, config, Work);

        Assert.Equal(
            [ContactsStr.Contacts_Person.Text(), Str.Items_Parts.Text(), Str.Styles_Label.Text(), string.Empty, Str.WidgetUi_AccountsLabel.Text()],
            lines.Lines.Select(l => l.IsSeparator ? string.Empty : l.Text));
    }

    [Theory]
    [InlineData("4", 5)]
    [InlineData("1001", 1000)]
    public void S7511_the_count_is_held_to_five_and_what_the_box_takes(string typed, int held)
    {
        // [S-2370] A number box: a number outside the range is held to its end, never refused.
        var config = new ContactsConfig();
        _asked = Typed.Ask(Line(Build(config).Lines, ContactsStr.WidgetsA_Contacts_Settings_Count_Label.Text()));

        Assert.NotNull(_asked!.Refuse("many"));
        _asked.Done(typed);
        Assert.Equal(held, config.Count);
    }

    [Fact]
    public void S7511_a_typed_count_is_rounded_to_a_step_of_five()
    {
        var config = new ContactsConfig();
        _asked = Typed.Ask(Line(Build(config).Lines, ContactsStr.WidgetsA_Contacts_Settings_Count_Label.Text()));

        _asked!.Done("42");
        Assert.Equal(40, config.Count);
        Assert.Equal(1, _saves);
    }

    [Fact]
    public void S7511_with_no_contacts_account_the_accounts_line_says_so()
    {
        var accounts = Line(Build(new ContactsConfig(), []).Lines, Str.WidgetUi_AccountsLabel.Text()).Children!;

        Assert.Equal(ContactsStr.WidgetsA_Contacts_NoAccount.Text(), accounts[0].Text);
    }
}
