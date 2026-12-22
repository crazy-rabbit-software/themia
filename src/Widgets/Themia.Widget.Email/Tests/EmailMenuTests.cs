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
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Email.Tests;

/// <summary>[S-7512] The Mail widget's options on its page ([S-3719]): what each style offers under Style, and what a line does.</summary>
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
    public void S19992_S19929_the_page_is_the_gap_then_the_accounts_and_the_folder_no_rows()
    {
        var lines = Build(new EmailConfig());

        Assert.Equal(
            [Str.Items_Gap.Text(), string.Empty, Str.WidgetUi_AccountsLabel.Text(), EmailStr.Email_Folder_Label.Text()],
            lines.Lines.Select(l => l.IsSeparator ? string.Empty : l.Text));
        Assert.Equal(EmailFolders.Listable.Select(f => f.Label()), lines.Lines[^1].Children!.Select(c => c.Text));

        // A table has no gap to set.
        Assert.Equal(
            [Str.WidgetUi_AccountsLabel.Text(), EmailStr.Email_Folder_Label.Text()],
            Build(new EmailConfig { Style = ItemStyle.Table }).Lines.Select(l => l.IsSeparator ? string.Empty : l.Text));
    }

    [Fact]
    public void S19992_the_layout_is_the_kinds_own_lines_then_the_preview_its_detail()
    {
        var details = Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details);
        var list = Build(new EmailConfig()).StyleLines;
        Assert.Equal([Str.Kit_Density.Text(), Str.Items_Parts.Text(), details], list.Select(l => l.Text));
        Assert.Equal(["Icon", "From", "Subject", "Account", "Date"], list[1].Children!.Select(c => c.Text));

        // [S-19015] The preview is its detail, off on a new card.
        var preview = Assert.Single(list[2].Children!);
        Assert.Equal(("Preview", false), (preview.Text, preview.Checked));

        // [S-19990] A Grid is of words, no icon cells: what an item shows, no item style or size.
        Assert.Equal([Str.Items_Parts.Text(), details], Build(new EmailConfig { Style = ItemStyle.Grid }).StyleLines.Select(l => l.Text));
        Assert.Equal([Str.Items_Columns.Text(), Str.Items_ColumnTitles.Text(), details], Build(new EmailConfig { Style = ItemStyle.Table }).StyleLines.Select(l => l.Text));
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
        Assert.Equal((ItemStyle.Grid, ItemCells.Base), (((IItemList)config).Arrangement, config.Cells()));
    }

    [Fact]
    public void S7512_the_accounts_are_every_mail_account_then_each_one()
    {
        var accounts = Line(Build(new EmailConfig()).Lines, Str.WidgetUi_AccountsLabel.Text()).Children!.Where(l => !l.IsSeparator).Select(l => l.Text);

        Assert.Equal([EmailStr.WidgetsB_Settings_Email_Every_Label.Text(), "Work", "Home", Str.WidgetsA_Office_ManageAccounts.Text()], accounts);
    }
}
