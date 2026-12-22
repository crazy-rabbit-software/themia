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

    private WidgetTextAsk? _asked;

    private WidgetMenuLines Build(FolderConfig config)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        FolderPropertiesMenu.Lines(lines, config);
        return lines;
    }

    [Theory]
    [InlineData(FolderStyle.List, new[] { "density", "details", "ext" })]
    [InlineData(FolderStyle.Details, new[] { "titles", "details", "columns", "ext" })]
    [InlineData(FolderStyle.Grid, new[] { "itemStyle", "itemSize", "details", "ext" })]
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
            [Str.Folder_ShowExtMenu.Text()] = "ext",
        };

        var lines = Build(new FolderConfig { Style = style }).StyleLines;
        Assert.Equal(expected, lines.Select(l => names[l.Text]));

        // [S-19017] The path and, in the list alone, the date modified are its parts in the Details card at the top; [S-18820] no
        // search box to stand: the head's search icon is the one search.
        Assert.Equal(
            style == FolderStyle.List ? [FolderStr.Folder_Settings_Path.Text(), FolderStr.WidgetsB_Settings_Folder_DateModified.Text()] : [FolderStr.Folder_Settings_Path.Text()],
            lines[expected.IndexOf("details")].Children!.Select(l => l.Text));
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
                "-",
                FolderStr.WidgetsB_Settings_Folder_OpenWith_Label.Text(),
                FolderStr.WidgetsB_Settings_Folder_OpenFolders_Label.Text(),
            ],
            lines.Lines.Select(l => l.IsSeparator ? "-" : l.Text));

        // A Table sorts from its column titles.
        Assert.DoesNotContain(Build(new FolderConfig { Style = FolderStyle.Details }).Lines, l => l.Text == FolderStr.WidgetsB_Settings_Folder_SortBy_Label.Text());
    }

    private static SettingsLine FolderOf(WidgetMenuLines lines) => lines.Lines.First(l => !l.IsSeparator);

    [Fact]
    public void S1337_the_folder_line_shows_its_name_and_offers_browse_and_a_typed_path()
    {
        var folder = FolderOf(Build(new FolderConfig { Path = @"C:\Users\Me\Downloads" }));

        Assert.Equal("Downloads", folder.Value);
        Assert.Equal([Str.WidgetsB_Settings_Folder_Browse.Text(), FolderStr.Folder_Menu_TypePath.Text()], folder.Children!.Select(c => c.Text));
    }

    [Fact]
    public void S1337_a_typed_path_is_refused_with_the_reason_unless_it_is_full_or_empty()
    {
        Assert.Equal(FolderFormatting.PathMessage(FolderPathProblem.NotRooted), FolderPropertiesMenu.PathRefusal(@"Documents\Work"));
        Assert.Equal(FolderFormatting.PathMessage(FolderPathProblem.InvalidCharacters), FolderPropertiesMenu.PathRefusal(@"C:\Work\*"));
        Assert.Null(FolderPropertiesMenu.PathRefusal(@"C:\Work"));
        Assert.Null(FolderPropertiesMenu.PathRefusal("   "));
    }

    [Fact]
    public void S1337_a_typed_path_is_stored_once_and_empty_means_the_user_folder()
    {
        var config = new FolderConfig { Path = @"C:\Old" };
        _asked = Typed.Ask(FolderOf(Build(config)).Children![1]);

        var ask = Assert.IsType<WidgetTextAsk>(_asked);
        Assert.True(ask.AllowEmpty);
        Assert.Equal(@"C:\Old", ask.Initial);

        ask.Done(@"  C:\Work  ");
        Assert.Equal(@"C:\Work", config.Path);
        Assert.Equal(1, _saves);

        _asked = Typed.Ask(FolderOf(Build(config)).Children![1]);
        _asked!.Done(string.Empty);
        Assert.Equal(string.Empty, config.Path);
        Assert.Equal(2, _saves);
    }

    [Fact]
    public void S1337_sort_holds_reverse_under_its_keys_and_a_column_switch_toggles_it()
    {
        var config = new FolderConfig { Style = FolderStyle.List, Descending = false };
        var sort = Build(config).Lines.Single(l => l.Text == FolderStr.WidgetsB_Settings_Folder_SortBy_Label.Text());
        sort.Children![^1].Action!();
        Assert.True(config.Descending);

        var details = new FolderConfig { Style = FolderStyle.Details };
        var had = details.Columns.Contains(FolderColumns.All[0]);
        Build(details).StyleLines.Single(l => l.Text == FolderStr.WidgetsB_Settings_Folder_Columns_Label.Text()).Children![0].Action!();
        Assert.Equal(!had, details.Columns.Contains(FolderColumns.All[0]));
        Assert.Equal(2, _saves);
    }
}
