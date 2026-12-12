using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Folder.Tests;

/// <summary>[S-1337] [S-4121] The Folder widget's options on its page: what each style draws under Style, the folder picked or typed.</summary>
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
    [InlineData(FolderStyle.List, new[] { "details", "controls", "density", "ext", "sort" })]
    [InlineData(FolderStyle.Details, new[] { "details", "controls", "columns", "titles", "ext" })]
    [InlineData(FolderStyle.Grid, new[] { "details", "controls", "ext", "sort" })]
    [InlineData(FolderStyle.Icons, new[] { "details", "controls", "sort" })]
    public void S11203_S19017_each_style_offers_only_what_it_draws_under_style_and_the_search_box_and_path_always(FolderStyle style, string[] expected)
    {
        var names = new Dictionary<string, string>
        {
            [FolderStr.WidgetsB_Settings_Folder_Columns_Label.Text()] = "columns",
            [FolderStr.Folder_Settings_ColumnTitles.Text()] = "titles",
            [Str.Kit_Density.Text()] = "density",
            [Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Controls)] = "controls",
            [Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details)] = "details",
            [Str.Folder_ShowExtMenu.Text()] = "ext",
            [FolderStr.WidgetsB_Settings_Folder_SortBy_Label.Text()] = "sort",
        };

        var lines = Build(new FolderConfig { Style = style }).StyleLines;
        Assert.Equal(expected, lines.Select(l => names[l.Text]));

        // [S-19017] The path and, in the list alone, the date modified are its parts in the Details card at the top; [S-19003] the
        // standing search box in the Controls card after it.
        Assert.Equal(
            style == FolderStyle.List ? [FolderStr.Folder_Settings_Path.Text(), FolderStr.WidgetsB_Settings_Folder_DateModified.Text()] : [FolderStr.Folder_Settings_Path.Text()],
            lines[0].Children!.Select(l => l.Text));
        Assert.Equal([FolderStr.Folder_Settings_SearchBox.Text()], lines[1].Children!.Select(l => l.Text));
    }

    [Fact]
    public void S1337_appearance_then_the_folder_and_hidden_items_then_opening_each_behind_a_divider()
    {
        var lines = Build(new FolderConfig());

        Assert.Equal(
            [
                "-",
                FolderStr.Folder_Label_Label.Text(),
                FolderStr.WidgetsB_Folder_ShowHiddenItems.Text(),
                "-",
                FolderStr.WidgetsB_Settings_Folder_OpenWith_Label.Text(),
                FolderStr.WidgetsB_Settings_Folder_OpenFolders_Label.Text(),
            ],
            lines.Lines.Select(l => l.IsSeparator ? "-" : l.Text));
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
        var sort = Build(config).StyleLines.Single(l => l.Text == FolderStr.WidgetsB_Settings_Folder_SortBy_Label.Text());
        sort.Children![^1].Action!();
        Assert.True(config.Descending);

        var details = new FolderConfig { Style = FolderStyle.Details };
        var had = details.Columns.Contains(FolderColumns.All[0]);
        Build(details).StyleLines.Single(l => l.Text == FolderStr.WidgetsB_Settings_Folder_Columns_Label.Text()).Children![0].Action!();
        Assert.Equal(!had, details.Columns.Contains(FolderColumns.All[0]));
        Assert.Equal(2, _saves);
    }
}
