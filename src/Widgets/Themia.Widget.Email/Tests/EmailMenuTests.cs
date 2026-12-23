using Themia.App.Services.Accounts;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Mail;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Parts;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Email.Tests;

/// <summary>[S-7512] The Mail widget's options on its page ([S-3719]): what each kind of list offers on the Layout tab, and what a line does.</summary>
public sealed class EmailMenuTests
{
    private int _saves;

    private static readonly IReadOnlyList<AccountInfo> Mail =
    [
        new("a", HostProviders.Microsoft, "a@example.com", "Work", null, null, null),
        new("b", HostProviders.Google, "b@example.com", "Home", null, null, null),
    ];

    private WidgetMenuLines Build(EmailConfig config)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        EmailMenu.Lines(lines, config, Mail);
        return lines;
    }

    private static SettingsLine Line(IEnumerable<SettingsLine> lines, string text) => Assert.Single(lines, l => l.Text == text);

    [Fact]
    public void S19992_S19929_the_page_is_the_accounts_and_the_folder_no_rows()
    {
        var lines = Build(new EmailConfig());

        Assert.Equal(
            [Str.WidgetUi_AccountsLabel.Text(), string.Empty, EmailStr.Email_Folder_Label.Text()],
            lines.Lines.Select(l => l.IsSeparator ? string.Empty : l.Text));
        Assert.Equal(EmailFolders.Listable.Select(f => f.Label()), lines.Lines[^1].Children!.Select(c => c.Text));
    }

    private static string[] Shows(EmailConfig config, WidgetMenuLines menu)
        => [.. Line(menu.StyleLines, (config.Style == ItemStyle.Table ? Str.Items_Columns : Str.Items_Parts).Text()).Children!.Select(c => c.Text)];

    [Fact]
    public void S19992_S20116_the_layout_is_the_kinds_own_lines_the_preview_under_the_subject_and_no_details_card()
    {
        string[] all = ["Icon", "From", "Subject", "Preview", "Account", "Date"];
        foreach (var density in Enum.GetValues<ItemDensity>())
        {
            var list = new EmailConfig { Density = density };
            var page = Build(list);
            Assert.Equal([Str.Kit_Density.Text(), Str.Items_Parts.Text()], page.StyleLines.Select(l => l.Text));
            Assert.Equal(all, Shows(list, page));
        }

        var table = new EmailConfig { Style = ItemStyle.Table };
        Assert.Equal([Str.Items_Columns.Text(), Str.Items_ColumnTitles.Text()], Build(table).StyleLines.Select(l => l.Text));
        Assert.Equal(all, Shows(table, Build(table)));

        // It goes where the subject goes: a table's columns, whose order is the user's ([S-20371]).
        var moved = new EmailConfig { Style = ItemStyle.Table, PartOrder = [ItemPart.End, ItemPart.Subtitle] };
        Assert.Equal(["Date", "Subject", "Preview", "Icon", "From", "Account"], Shows(moved, Build(moved)));
    }

    [Fact]
    public void S20117_the_preview_is_not_offered_nor_drawn_where_no_look_draws_it()
    {
        // [S-20535] A Grid's icon cell draws the monogram and the sender alone: no subject's line, so no preview after it.
        var grid = new EmailConfig { Style = ItemStyle.Grid, HiddenDetails = [] };
        Assert.DoesNotContain(Build(grid).StyleLines, l => l.Text == Str.Items_Parts.Text());
        Assert.False(PartRules.Shows(grid, EmailDetail.Preview));

        // Without the subject there is no line it follows; what is stored stays for when there is again.
        var bare = new EmailConfig { HiddenParts = [ItemPart.Subtitle], HiddenDetails = [] };
        Assert.DoesNotContain("Preview", Shows(bare, Build(bare)));
        Assert.False(PartRules.Shows(bare, EmailDetail.Preview));
        bare.HiddenParts = [];
        Assert.True(PartRules.Shows(bare, EmailDetail.Preview));
    }

    [Fact]
    public void S20116_a_press_on_the_previews_box_sets_the_one_stored_value_and_the_parts_move_past_it()
    {
        var config = new EmailConfig { Style = ItemStyle.Table };
        SettingsItem Row(string text) => Assert.IsType<SettingsItem>(Line(Line(Build(config).StyleLines, Str.Items_Columns.Text()).Children!, text));

        // [S-19015] Off on a new card.
        Assert.False(PartRules.Shows(config, EmailDetail.Preview));
        Assert.Null(Row("Preview").Order);
        Row("Preview").Tools.Single().Run!();
        Assert.Equal((0, 1), (config.HiddenDetails.Count, _saves));
        Assert.True(PartRules.Shows(config, EmailDetail.Preview));
        Row("Preview").Tools.Single().Run!();
        Assert.Equal([EmailDetail.Preview], config.HiddenDetails);

        // One row down from the subject is its preview: the move reaches the account.
        var subject = Row("Subject").Order!;
        Assert.Equal((2, 6), (subject.Index, subject.Count));
        subject.Move(subject.Index, subject.Index + 1);
        Assert.Equal([ItemPart.Lead, ItemPart.Title, ItemPart.Note, ItemPart.Subtitle, ItemPart.End], config.PartOrder);
    }

    [Fact]
    public void S19990_S19991_the_kinds_are_list_grid_and_table_and_a_density_is_no_kind()
    {
        Assert.Equal([(int)ItemStyle.List, (int)ItemStyle.Grid, (int)ItemStyle.Table], ((IStyled)new EmailConfig()).Styles.Select(s => s.Value));

        // [S-6004] A stored Dense list or Compact list (they were styles) is a List in a new list's density.
        foreach (var old in new[] { ItemStyle.DenseList, ItemStyle.ColumnList })
        {
            var stored = new EmailConfig { Style = old };
            Assert.NotNull(WidgetStyles.Repair(stored));
            Assert.Equal((ItemStyle.List, ItemDensity.Dense), (stored.Style, stored.Density));
        }

        var config = new EmailConfig { Density = ItemDensity.Compact };
        Assert.Equal(ItemStyle.ColumnList, ((IItemList)config).Arrangement);
        config.Style = ItemStyle.Grid;
        Assert.Equal(ItemStyle.Grid, ((IItemList)config).Arrangement);
    }

    [Fact]
    public void S20535_a_grids_messages_stand_in_the_desktops_icon_cells_at_its_item_style_and_item_size()
    {
        var config = new EmailConfig { Style = ItemStyle.Grid };

        // A new grid: Medium, the name below the icon. The head's 30 over two cells at its least, three by two as a new card.
        Assert.Equal(new ItemIconCell(DesktopIconSize.Medium, DesktopIconLayout.Below), config.Cells().Icon);
        Assert.Equal((new SizeDip(160, 130), new SizeDip(240, 230)), (EmailModule.Sizing(config).Min, EmailModule.Sizing(config).Natural));

        // The Layout tab's two lines are a Grid's, and what they set is what the cells follow.
        var lines = Build(config).StyleLines;
        Assert.Equal([Str.Items_ItemStyle.Text(), Str.Items_ItemSize.Text()], lines.Select(l => l.Text));
        Pick(lines[1], Str.Items_ItemSize_Large.Text());
        Assert.Equal(new ItemIconCell(DesktopIconSize.Large, DesktopIconLayout.Below), config.Cells().Icon);
        Assert.Equal(new SizeDip(390, 330), EmailModule.Sizing(config).Natural);
        Pick(lines[1], Str.Items_ItemSize_Small.Text());
        Pick(lines[0], Str.Items_ItemStyle_IconOnly.Text());
        Assert.Equal((new ItemIconCell(DesktopIconSize.Small, DesktopIconLayout.IconOnly), 3), (config.Cells().Icon, _saves));
        Assert.Equal(new SizeDip(150, 130), EmailModule.Sizing(config).Natural);

        // A List and a Table stand no icon cells and offer neither line.
        foreach (var style in new[] { ItemStyle.List, ItemStyle.Table })
        {
            config.Style = style;
            Assert.Null(config.Cells().Icon);
            Assert.DoesNotContain(Build(config).StyleLines, l => l.Text == Str.Items_ItemStyle.Text() || l.Text == Str.Items_ItemSize.Text());
        }

        var copy = (EmailConfig)new EmailConfig { IconLayout = DesktopIconLayout.Beside, IconSize = DesktopIconSize.Large }.Clone();
        Assert.Equal((DesktopIconLayout.Beside, DesktopIconSize.Large), (copy.IconLayout, copy.IconSize));
    }

    private static void Pick(SettingsLine line, string option) => Assert.Single(Assert.IsType<SettingsChoice>(line).Options, o => o.Text == option).Pick();

    [Fact]
    public void S7512_S20373_with_no_account_chosen_there_is_no_folder_to_pick()
    {
        foreach (var (config, accounts) in new[] { (new EmailConfig(), []), (new EmailConfig { AccountIds = ["gone"] }, Mail) })
        {
            var lines = new WidgetMenuLines(() => { });
            EmailMenu.Lines(lines, config, accounts);
            Assert.Equal([Str.WidgetUi_AccountsLabel.Text()], lines.Lines.Select(l => l.Text));
            Assert.NotEmpty(lines.StyleLines);
        }
    }

    [Fact]
    public void S7512_the_accounts_are_all_of_them_then_each_one()
    {
        var accounts = Line(Build(new EmailConfig()).Lines, Str.WidgetUi_AccountsLabel.Text()).Children!.Where(l => !l.IsSeparator).Select(l => l.Text);

        Assert.Equal([Str.AccountsBlock_All.Text(), "Work", "Home", Str.WidgetsA_Office_ManageAccounts.Text()], accounts);
    }
}
