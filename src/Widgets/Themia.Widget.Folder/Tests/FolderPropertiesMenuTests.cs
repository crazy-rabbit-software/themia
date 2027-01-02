using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.Folder.Tests;

/// <summary>[S-1337] [S-4121] The Folder widget's options on its page: what each kind of list draws on the Layout tab, the folder picked or typed.</summary>
public sealed class FolderPropertiesMenuTests
{
    private int _saves;

    private WidgetMenuLines Build(FolderConfig config)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        FolderPropertiesMenu.Lines(lines, config);
        return lines;
    }

    [Theory]
    [InlineData(FolderStyle.List, new[] { "density", "details", "ext" })]
    [InlineData(FolderStyle.Details, new[] { "titles", "path", "columns", "ext" })]
    [InlineData(FolderStyle.Grid, new[] { "itemStyle", "itemSize", "path", "ext" })]
    public void S11203_S19017_S18820_S19961_each_kind_offers_its_own_lines_then_what_it_draws_and_the_path_always_no_search_box(FolderStyle style, string[] expected)
    {
        var names = new Dictionary<string, string>
        {
            [FolderStr.WidgetsB_Settings_Folder_Columns_Label.Text()] = "columns",
            [Str.Items_ColumnTitles.Text()] = "titles",
            [Str.Items_ItemStyle.Text()] = "itemStyle",
            [Str.Items_ItemSize.Text()] = "itemSize",
            [Str.Kit_Density.Text()] = "density",
            [Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Controls)] = "controls",
            [Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details)] = "details",
            [FolderStr.Folder_Settings_Path.Text()] = "path",
            [Str.Folder_ShowExtMenu.Text()] = "ext",
        };

        var lines = Build(new FolderConfig { Style = style }).StyleLines;
        Assert.Equal(expected, lines.Select(l => names[l.Text]));

        // [S-19017] The path and, in the list alone, the date modified are its parts in the Details card; the path alone is its switch, no card round it. [S-18820] no
        // search box to stand: the head's search icon is the one search.
        if (style == FolderStyle.List)
        {
            Assert.Equal(
                [FolderStr.Folder_Settings_Path.Text(), FolderStr.WidgetsB_Settings_Folder_DateModified.Text()],
                lines[expected.IndexOf("details")].Children!.Select(l => l.Text));
        }
    }

    [Fact]
    public void S19962_an_icon_only_grid_offers_no_extensions_and_a_table_none_of_a_grids_lines()
    {
        var config = new FolderConfig { Style = FolderStyle.Grid };
        Assert.IsType<SettingsChoice>(Build(config).StyleLines[0]).Options.Single(o => o.Text == Str.Items_ItemStyle_IconOnly.Text()).Pick();
        Assert.Equal((DesktopIconLayout.IconOnly, 1), (config.IconLayout, _saves));
        Assert.DoesNotContain(Build(config).StyleLines, l => l.Text == Str.Folder_ShowExtMenu.Text());

        config.Style = FolderStyle.Details;
        Assert.DoesNotContain(Build(config).StyleLines, l => l.Text == Str.Items_ItemStyle.Text() || l.Text == Str.Items_ItemSize.Text());
    }

    [Fact]
    public void S1337_S20218_the_folder_hidden_items_and_the_order_then_opening_behind_a_divider()
    {
        var lines = Build(new FolderConfig());

        Assert.Equal(
            [
                FolderStr.Folder_Label_Label.Text(),
                FolderStr.WidgetsB_Folder_ShowHiddenItems.Text(),
                FolderStr.WidgetsB_Settings_Folder_SortBy_Label.Text(),
                FolderStr.WidgetsB_Settings_Folder_Reverse_Label.Text(),
                "-",
                Str.Items_OpenWith_Always.Text(),
                FolderStr.WidgetsB_Settings_Folder_OpenFolders_Label.Text(),
            ],
            lines.Lines.Select(l => l.IsSeparator ? "-" : l.Text));

        // A Table sorts from its column titles.
        Assert.DoesNotContain(Build(new FolderConfig { Style = FolderStyle.Details }).Lines, l => l.Text == FolderStr.WidgetsB_Settings_Folder_SortBy_Label.Text());
    }

    [Fact]
    public void S24870_date_created_is_a_sort_of_a_folder_and_not_of_the_recent_files()
    {
        static bool Offers(FileListConfig config) => FileListMenu.Sort(new WidgetMenuLines(() => { }), config).OfType<SettingsChoice>().Single().Options.Any(o => o.Text == FolderStr.WidgetsB_Settings_Folder_DateCreated.Text());
        Assert.True(Offers(new FolderConfig()));
        Assert.False(Offers(new RecentFilesConfig()));
    }

    private static SettingsLine FolderOf(WidgetMenuLines lines) => lines.Lines.First(l => !l.IsSeparator);

    [Fact]
    public void S1337_S20374_the_folder_is_one_row_typed_or_browsed_and_empty_is_the_user_folder()
    {
        var config = new FolderConfig { Path = @"C:\Old" };
        var folder = Assert.IsType<SettingsAsk>(FolderOf(Build(config)));
        Assert.NotNull(folder.Browse);
        Assert.Equal(@"C:\Old", folder.Value);

        var ask = Typed.Ask(folder);
        Assert.Equal(FolderFormatting.PathMessage(FolderPathProblem.NotRooted), ask.Refuse(@"Documents\Work"));
        Assert.Equal(FolderFormatting.PathMessage(FolderPathProblem.InvalidCharacters), ask.Refuse(@"C:\Work\*"));
        Assert.Null(ask.Refuse("   "));
        ask.Done(@"  C:\Work  ");
        Assert.Equal((@"C:\Work", 1), (config.Path, _saves));

        // Emptied, it is the user folder, which the empty box says.
        Typed.Ask(FolderOf(Build(config))).Done(string.Empty);
        Assert.Equal((string.Empty, 2), (config.Path, _saves));
        Assert.True(Path.IsPathRooted(Assert.IsType<SettingsAsk>(FolderOf(Build(config))).Placeholder));
    }

    [Fact]
    public void S1337_S20377_reverse_is_a_switch_of_its_own_beside_the_sort_and_a_column_switch_toggles_it()
    {
        var config = new FolderConfig { Style = FolderStyle.List, Descending = false };
        Assert.IsType<SettingsChoice>(Build(config).Lines.Single(l => l.Text == FolderStr.WidgetsB_Settings_Folder_SortBy_Label.Text()));
        Build(config).Lines.Single(l => l.Text == FolderStr.WidgetsB_Settings_Folder_Reverse_Label.Text()).Action!();
        Assert.True(config.Descending);

        var details = new FolderConfig { Style = FolderStyle.Details };
        var had = details.Columns.Contains(FolderColumns.All[0]);
        Build(details).StyleLines.Single(l => l.Text == FolderStr.WidgetsB_Settings_Folder_Columns_Label.Text()).Children![0].Action!();
        Assert.Equal(!had, details.Columns.Contains(FolderColumns.All[0]));
        Assert.Equal(2, _saves);
    }
}
