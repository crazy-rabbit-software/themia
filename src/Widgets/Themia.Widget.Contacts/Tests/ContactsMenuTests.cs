using System.Reflection;
using Themia.App.Services.Accounts;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Contacts.Tests;

/// <summary>[S-7511] The contacts widget's options on its page ([S-3719]).</summary>
public sealed class ContactsMenuTests
{
    private int _saves;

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
    public void S16972_S19929_the_page_is_the_accounts_no_rows_no_people()
    {
        var lines = Build(new ContactsConfig());

        // [S-19929] No Rows and no People: the card decides how many are seen (WR-124). [S-18830] No search box either.
        Assert.Equal([Str.WidgetUi_AccountsLabel.Text()], lines.Lines.Select(l => l.IsSeparator ? string.Empty : l.Text));
        Assert.Equal(["Icon", "Name", "Role", "Email", "Phone"], Line(lines.StyleLines, Str.Items_Parts.Text()).Children!.Select(c => c.Text));
    }

    [Fact]
    public void S19910_the_kinds_of_list_and_a_density_is_no_kind()
    {
        var config = new ContactsConfig();

        Assert.Equal([(int)ItemStyle.List, (int)ItemStyle.RowList, (int)ItemStyle.Grid, (int)ItemStyle.Table], ((IStyled)config).Styles.Select(s => s.Value));
        Assert.Equal(ItemStyle.List, config.Style);

        // [S-6004] A stored Dense list or Compact list (they were styles) is not a kind: the first, List.
        foreach (var old in new[] { ItemStyle.DenseList, ItemStyle.ColumnList })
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

        config.Density = ItemDensity.Regular;
        Assert.Equal(ItemStyle.List, list.Arrangement);
        config.Density = ItemDensity.Compact;
        Assert.Equal(ItemStyle.ColumnList, list.Arrangement);
        Assert.Equal(ItemStyle.List, config.Style);

        // The other kinds have no density: their own arrangement whatever it is set to.
        foreach (var kind in new[] { ItemStyle.RowList, ItemStyle.Grid, ItemStyle.Table })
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
    public void S19912_S19913_a_grids_people_stand_in_the_desktops_icon_cells_at_its_item_style_and_item_size()
    {
        var config = new ContactsConfig { Style = ItemStyle.Grid };

        // A new grid: Medium, the name below the icon. The head's 30 over two cells at its least, three by two as a new card.
        Assert.Equal(new ItemIconCell(DesktopIconSize.Medium, DesktopIconLayout.Below), config.Cells().Icon);
        Assert.Equal(new SizeDip(240, 230), ContactsModule.Sizing(config).Natural);

        config.IconSize = DesktopIconSize.Large;
        Assert.Equal(new SizeDip(390, 330), ContactsModule.Sizing(config).Natural);
        config.IconSize = DesktopIconSize.Small;
        config.IconLayout = DesktopIconLayout.IconOnly;
        Assert.Equal(new ItemIconCell(DesktopIconSize.Small, DesktopIconLayout.IconOnly), config.Cells().Icon);
        Assert.Equal(new SizeDip(150, 130), ContactsModule.Sizing(config).Natural);

        // A Horizontal list's people stand in the same cells.
        Assert.Equal(new ContactsConfig { Style = ItemStyle.Grid }.Cells(), new ContactsConfig { Style = ItemStyle.RowList }.Cells());

        // A List and a Table are the base's own cells.
        Assert.Null(new ContactsConfig().Cells().Icon);
        Assert.Null(new ContactsConfig { Style = ItemStyle.Table }.Cells().Icon);

        // What this build does not know is a new grid's; a copy carries all of it.
        var broken = new ContactsConfig { IconLayout = (DesktopIconLayout)7, IconSize = (DesktopIconSize)7 };
        Assert.Equal(2, broken.Repair().Count(r => r.Contains("item style", StringComparison.Ordinal) || r.Contains("item size", StringComparison.Ordinal)));
        Assert.Equal((DesktopIconLayout.Below, DesktopIconSize.Medium), (broken.IconLayout, broken.IconSize));

        var copy = (ContactsConfig)new ContactsConfig { Style = ItemStyle.Grid, Density = ItemDensity.Compact, IconLayout = DesktopIconLayout.Beside, IconSize = DesktopIconSize.Large }.Clone();
        Assert.Equal((ItemStyle.Grid, ItemDensity.Compact, DesktopIconLayout.Beside, DesktopIconSize.Large), (copy.Style, copy.Density, copy.IconLayout, copy.IconSize));
    }

    [Fact]
    public void S19914_the_layout_is_the_kinds_own_lines_and_no_other()
    {
        var config = new ContactsConfig();
        Assert.Equal([Str.Kit_Density.Text(), Str.Items_Parts.Text()], Build(config).StyleLines.Select(l => l.Text));

        // The density is picked there, and there alone: no second line among the rows' ([S-3590]).
        Option(Line(Build(config).StyleLines, Str.Kit_Density.Text()), Str.Kit_DensityCompact.Text()).Pick();
        Assert.Equal((ItemDensity.Compact, 1), (config.Density, _saves));
        Assert.DoesNotContain(Build(config).Lines, l => l.Text == Str.Kit_Density.Text());

        config.Style = ItemStyle.Grid;
        var grid = Build(config);
        Assert.Equal([Str.Items_ItemStyle.Text(), Str.Items_ItemSize.Text()], grid.StyleLines.Select(l => l.Text));
        Assert.Equal(
            [Str.Items_ItemStyle_Below.Text(), Str.Items_ItemStyle_Beside.Text(), Str.Items_ItemStyle_IconOnly.Text()],
            Assert.IsType<SettingsChoice>(grid.StyleLines[0]).Options.Select(o => o.Text));
        Assert.Equal(
            [Str.Items_ItemSize_Small.Text(), Str.Items_ItemSize_Medium.Text(), Str.Items_ItemSize_Large.Text()],
            Assert.IsType<SettingsChoice>(grid.StyleLines[1]).Options.Select(o => o.Text));
        Option(grid.StyleLines[0], Str.Items_ItemStyle_IconOnly.Text()).Pick();
        Option(grid.StyleLines[1], Str.Items_ItemSize_Large.Text()).Pick();
        Assert.Equal((DesktopIconLayout.IconOnly, DesktopIconSize.Large), (config.IconLayout, config.IconSize));

        config.Style = ItemStyle.RowList;
        Assert.Equal([Str.Items_ItemStyle.Text(), Str.Items_ItemSize.Text()], Build(config).StyleLines.Select(l => l.Text));

        // A table's item style is its columns.
        config.Style = ItemStyle.Table;
        var table = Build(config);
        Assert.Equal([Str.Items_Columns.Text(), Str.Items_ColumnTitles.Text()], table.StyleLines.Select(l => l.Text));
        Assert.Equal(["Icon", "Name", "Role", "Email", "Phone"], table.StyleLines[0].Children!.Select(c => c.Text));
    }

    [Fact]
    public void S16973_a_contacts_page_is_the_accounts_and_the_person()
    {
        var lines = new WidgetMenuLines(() => _saves++);
        var config = new ContactConfig();
        ContactsMenu.Lines(lines, config, Work);

        Assert.Equal(
            [Str.WidgetUi_AccountsLabel.Text(), string.Empty, Str.Contacts_Person.Text()],
            lines.Lines.Select(l => l.IsSeparator ? string.Empty : l.Text));
    }

    [Fact]
    public void S20521_a_contact_with_no_one_picked_waits_to_be_set_up_and_says_what_is_missing()
    {
        // WR-44, WR-47: the set-up message in place of the face, single items too.
        var config = new ContactConfig();
        ISetupRule rule = config;
        Assert.True(rule.NeedsSetup(HostFeatures.Contacts));
        Assert.False(rule.SetsUpInPlace);
        Assert.Equal(ContactsStr.Contacts_Setup_Person.Text(), rule.SetupSentence);

        // Someone picked: only an account can still be missing.
        config.Person = "1";
        Assert.False(rule.NeedsSetup(HostFeatures.Contacts));
        Assert.True(rule.NeedsSetup(FeatureSet.None));
        Assert.Equal(ContactsStr.Contacts_Setup_Sentence.Text(), rule.SetupSentence);

        // The list keeps its own line under its head ([S-15785]).
        Assert.True(((ISetupRule)new ContactsConfig()).SetsUpInPlace);
        Assert.False(((ISetupRule)new ContactsConfig()).NeedsSetup(HostFeatures.Contacts));
    }

    [Fact]
    public void S20521_set_up_opens_the_contacts_person_or_the_accounts_while_none_brings_people()
    {
        string SetsUp(ContactConfig config, IReadOnlyList<AccountInfo> accounts)
        {
            var lines = new WidgetMenuLines(() => { });
            ContactsMenu.Lines(lines, config, accounts);
            return string.Join('|', lines.Lines.Where(l => l.SetsUp).Select(l => l.Text));
        }

        Assert.Equal(Str.Contacts_Person.Text(), SetsUp(new ContactConfig(), Work));
        Assert.Equal(Str.WidgetUi_AccountsLabel.Text(), SetsUp(new ContactConfig(), []));
    }

    [Fact]
    public async Task S20385_the_person_is_looked_up_by_name_among_the_people_read_last()
    {
        var before = ContactsSeen.Last;
        try
        {
            ContactsSeen.Last = [new Contact { Id = "1", Name = "Ada Byron" }, new Contact { Id = "2", Name = "Grace Hopper" }];
            var config = new ContactConfig();
            SettingsSearch Person()
            {
                var lines = new WidgetMenuLines(() => _saves++);
                ContactsMenu.Lines(lines, config, Work);
                return Assert.IsType<SettingsSearch>(Line(lines.Lines, Str.Contacts_Person.Text()));
            }

            Assert.Equal([ContactsStr.Contacts_Pick.Text(), "Ada Byron", "Grace Hopper"], (await Person().Find(string.Empty, default)).Lines.Select(l => l.Text));
            (await Person().Find("hop", default)).Lines[1].Action!();
            Assert.Equal(("2", 1), (config.Person, _saves));
            Assert.Equal("Grace Hopper", Person().Value);

            // Someone the contacts no longer hold is said so.
            config.Person = "gone";
            Assert.Equal(ContactsStr.WidgetsA_Contacts_None.Text(), Person().Value);
        }
        finally
        {
            ContactsSeen.Last = before;
        }
    }

    [Fact]
    public void S20385_S20373_with_no_account_there_is_no_person_to_pick()
    {
        var lines = new WidgetMenuLines(() => { });
        ContactsMenu.Lines(lines, new ContactConfig(), []);
        Assert.DoesNotContain(lines.Lines, l => l.Text == Str.Contacts_Person.Text());
        Assert.Equal(Str.WidgetUi_AccountsLabel.Text(), Assert.Single(lines.Lines).Text);
    }

    [Fact]
    public void S7511_with_no_contacts_account_the_accounts_line_says_so()
    {
        var accounts = Assert.IsType<SettingsLink>(Line(Build(new ContactsConfig(), []).Lines, Str.WidgetUi_AccountsLabel.Text()));

        Assert.Equal("No account signed in for Contacts", accounts.Caption);
    }

    [Fact]
    public void S24165_a_persons_menu_puts_them_on_the_desktop_where_they_can_be_found_again()
    {
        var host = DeskHost.Create(out var shown);
        var ada = new Contact { Id = "c-1", AccountId = "a", Name = "Ada Byron", Email = "ada@example.com" };
        Assert.Single(ContactMenu.Of(ada, host), l => l.Text == Str.Desktop_Thing_Show.Text()).Invoke();
        Assert.Equal([(DeskThingKind.Contact, "c-1", "a", "Ada Byron")], shown.Select(t => (t.Kind, t.Id!, t.Which!, t.Name!)));

        Assert.DoesNotContain(ContactMenu.Of(ada with { AccountId = string.Empty }, host), l => l.Text == Str.Desktop_Thing_Show.Text());
    }
}

/// <summary>A host that writes down what is shown on the desktop.</summary>
public class DeskHost : DispatchProxy
{
    private List<DeskThing> _shown = [];

    internal static IWidgetHost Create(out List<DeskThing> shown)
    {
        shown = [];
        var host = Create<IWidgetHost, DeskHost>();
        ((DeskHost)(object)host)._shown = shown;
        return host;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        switch (targetMethod?.Name)
        {
            case "get_DesktopItems":
                var items = Create<IDesktopItems, DeskHost>();
                ((DeskHost)(object)items)._shown = _shown;
                return items;
            case nameof(IDesktopItems.ShowThing):
                _shown.Add((DeskThing)args![0]!);
                return true;
            default:
                throw new NotSupportedException($"the menu asked for {targetMethod?.Name}");
        }
    }
}
