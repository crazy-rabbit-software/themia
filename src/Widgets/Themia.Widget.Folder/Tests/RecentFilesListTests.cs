using System.Text.Json;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Folder.Tests;

/// <summary>[S-20252] Recent files are the Folder's list with base settings of their own: its styles, sizes and page, and no setting that needs a folder.</summary>
public sealed class RecentFilesListTests
{
    private static WidgetDescriptor Kind => ModuleCatalog.Of(new WidgetId("recentFiles"));

    [Fact]
    public void S20252_a_new_one_is_a_dense_list_the_last_opened_first_with_its_extensions()
    {
        var config = new RecentFilesConfig();
        Assert.Equal((FolderStyle.List, ItemDensity.Dense, FolderSort.Modified, true, true), (config.Style, config.Density, config.Sort, config.Descending, config.Extensions));
        Assert.True(config.DrawsDate);
        Assert.Equal([FolderColumn.Folder, FolderColumn.Size, FolderColumn.Modified], config.Columns);
        Assert.Empty(config.Repair());
    }

    [Theory]
    [InlineData(FolderStyle.List)]
    [InlineData(FolderStyle.Details)]
    [InlineData(FolderStyle.Grid)]
    public void S20252_it_is_as_large_as_a_folder_of_the_same_settings(FolderStyle style)
    {
        List<FolderColumn> columns = [FolderColumn.Size, FolderColumn.Modified];
        var folder = new FolderConfig { Style = style, Density = ItemDensity.Dense, Columns = columns };
        var recent = new RecentFilesConfig { Style = style, Columns = columns };
        Assert.Equal(FolderLayout.Sizing(folder), FolderLayout.Sizing(recent));
        Assert.Equal(300, Kind.Sizing(new RecentFilesConfig()).Natural.Width);
    }

    [Fact]
    public void S20252_a_stored_one_keeps_its_density_and_takes_the_rest_new()
    {
        var old = JsonSerializer.Deserialize("""{"density":"Regular"}""", FolderJsonContext.Default.RecentFilesConfig)!;
        Assert.Empty(old.Repair());
        Assert.Equal((ItemDensity.Regular, FolderStyle.List, FolderSort.Modified, true), (old.Density, old.Style, old.Sort, old.Descending));
    }

    [Fact]
    public void S20252_a_column_only_a_folder_has_is_dropped_and_said()
    {
        var config = new RecentFilesConfig { Columns = [FolderColumn.Git, FolderColumn.Size, FolderColumn.ItemCount], Density = (ItemDensity)9 };
        Assert.Equal(2, config.Repair().Count);
        Assert.Equal([FolderColumn.Size], config.Columns);
        Assert.Equal(ItemDensity.Dense, config.Density);
    }

    [Theory]
    [InlineData(FolderStyle.List)]
    [InlineData(FolderStyle.Details)]
    [InlineData(FolderStyle.Grid)]
    public void S20252_its_layout_tab_is_the_folders_less_the_path_and_its_content_tab_has_no_count(FolderStyle style)
    {
        static WidgetMenuLines Build(IWidgetModule module, WidgetConfig config)
        {
            var lines = new WidgetMenuLines(() => { });
            module.MenuLines(lines, config);
            return lines;
        }

        // The path is the Folder's only part in the table and the grid, so the card of parts goes with it there.
        var recent = Build(new RecentFilesModule(), new RecentFilesConfig { Style = style });
        var folder = Build(new FolderModule(), new FolderConfig { Style = style });
        var details = Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details);
        Assert.Equal(folder.StyleLines.Select(l => l.Text).Where(t => style == FolderStyle.List || t != details), recent.StyleLines.Select(l => l.Text));
        if (style == FolderStyle.List)
        {
            Assert.Equal([FolderStr.FileList_DateOpened.Text()], recent.StyleLines.Single(l => l.Text == details).Children!.Select(l => l.Text));
        }

        // [S-20218] Sort by stands on Content, as in every list that sorts; a Table sorts from its column titles.
        string[] content = style == FolderStyle.Details
            ? [FolderStr.RecentFiles_Source.Text(), FolderStr.WidgetsB_Settings_Folder_OpenWith_Label.Text()]
            : [FolderStr.RecentFiles_Source.Text(), FolderStr.WidgetsB_Settings_Folder_SortBy_Label.Text(), FolderStr.WidgetsB_Settings_Folder_OpenWith_Label.Text()];
        Assert.Equal(content, recent.Lines.Select(l => l.Text));
    }

    [Fact]
    public void S20252_a_copy_keeps_every_setting()
    {
        var config = new RecentFilesConfig { Style = FolderStyle.Details, Density = ItemDensity.Compact, Sort = FolderSort.Name, Descending = false, ShowExtensions = false, Columns = [FolderColumn.Type], ColumnTitles = false, HiddenParts = [FolderPart.Opened] };
        Assert.Equal(
            JsonSerializer.Serialize(config, FolderJsonContext.Default.RecentFilesConfig),
            JsonSerializer.Serialize((RecentFilesConfig)config.Clone(), FolderJsonContext.Default.RecentFilesConfig));
    }
}
