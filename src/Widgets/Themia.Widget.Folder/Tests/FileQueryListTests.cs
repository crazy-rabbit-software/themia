using System.Text.Json;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Core.Files;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Folder.Tests;

/// <summary>[S-20265]..[S-20268] The query of files: its settings, what it waits for, and what it says of a search that found nothing or not all.</summary>
public sealed class FileQueryListTests
{
    private static FileQueryConfig Set => new() { Folders = [@"C:\Work"], Patterns = "*.pptx" };

    private static string? Sentence(FileQueryConfig config) => ((ISetupRule)config).NeedsSetup(default!) ? ((ISetupRule)config).SetupSentence : null;

    private static WidgetMenuLines Lines(FileQueryConfig config)
    {
        var lines = new WidgetMenuLines(() => { });
        new FileQueryModule().MenuLines(lines, config);
        return lines;
    }

    [Fact]
    public void S20265_a_new_one_lists_as_recent_files_do_and_is_experimental()
    {
        var config = new FileQueryConfig();
        var recent = new RecentFilesConfig();
        Assert.Equal((recent.Style, recent.Density, recent.Sort, recent.Descending, recent.Extensions), (config.Style, config.Density, config.Sort, config.Descending, config.Extensions));
        Assert.Equal(recent.Columns, config.Columns);
        Assert.True(config.Subfolders);
        Assert.True(ModuleCatalog.Of(new WidgetId("fileQuery")).Traits.HasFlag(WidgetTraits.Experimental));
        Assert.Equal(["fileQuery"], ModuleCatalog.Widgets.Where(w => w.Traits.HasFlag(WidgetTraits.Experimental)).Select(w => w.Id.Value));
    }

    [Fact]
    public void S20266_it_waits_until_it_has_a_folder_and_a_pattern_and_says_which()
    {
        Assert.Null(Sentence(Set));
        Assert.Equal(FolderStr.FileQuery_Setup.Text(), Sentence(new FileQueryConfig()));
        Assert.Equal(FolderStr.FileQuery_Setup_Folders.Text(), Sentence(new FileQueryConfig { Patterns = "*.pptx" }));
        Assert.Equal(FolderStr.FileQuery_Setup_Files.Text(), Sentence(new FileQueryConfig { Folders = [@"C:\Work"] }));
        Assert.Equal(FolderStr.FileQuery_Setup_Files.Text(), Sentence(new FileQueryConfig { Folders = [@"C:\Work"], Patterns = @"a\b" }));
    }

    [Fact]
    public void S22208_choose_a_folder_leads_to_the_folders_of_a_list_whose_folder_is_gone()
    {
        Assert.Equal(FolderStr.FileQuery_LookIn.Text(), Assert.Single(Lines(Set).Lines, l => l.SetsUp).Text);
        Assert.Equal(FolderStr.FileQuery_Files.Text(), Assert.Single(Lines(new FileQueryConfig { Folders = [@"C:\Work"] }).Lines, l => l.SetsUp).Text);

        var folder = new WidgetMenuLines(() => { });
        new FolderModule().MenuLines(folder, new FolderConfig());
        Assert.Equal(FolderStr.Folder_Label_Label.Text(), Assert.Single(folder.Lines, l => l.SetsUp).Text);
    }

    [Fact]
    public void S20267_its_content_tab_is_where_which_and_how_they_open()
        => Assert.Equal(
            [
                FolderStr.FileQuery_LookIn.Text(), FolderStr.FileQuery_Subfolders.Text(), FolderStr.FileQuery_Files.Text(), FolderStr.WidgetsB_Folder_ShowHiddenItems.Text(),
                FolderStr.WidgetsB_Settings_Folder_SortBy_Label.Text(), FolderStr.WidgetsB_Settings_Folder_Reverse_Label.Text(), Str.Items_OpenWith_Always.Text(),
            ],
            Lines(Set).Lines.Where(l => l is not SettingsSeparator).Select(l => l.Text));

    [Fact]
    public void S20267_a_pattern_that_cannot_match_is_refused_with_its_reason()
    {
        Assert.Null(FileQueryModule.Refusal("*.pptx; report?.docx"));
        Assert.Equal(FolderStr.FileQuery_Files_Empty.Text(), FileQueryModule.Refusal(" ; "));
        Assert.Equal(FolderStr.FileQuery_Files_Invalid.Text(), FileQueryModule.Refusal(@"C:\*.pptx"));
        Assert.Equal(FolderStr.FileQuery_Files_TooMany.Text(), FileQueryModule.Refusal(string.Join(';', Enumerable.Range(0, 21).Select(i => $"{i}.txt"))));
        Assert.Equal(FolderStr.FileQuery_Files_TooLong.Text(), FileQueryModule.Refusal(new string('a', 401)));
    }

    [Fact]
    public void S20267_a_picked_folder_is_taken_once_and_changes_the_one_it_was_picked_for()
    {
        var config = Set;
        FileQueryModule.Take(config, null, @"D:\Decks");
        FileQueryModule.Take(config, null, @"d:\decks");
        FileQueryModule.Take(config, null, "not a full path");
        Assert.Equal([@"C:\Work", @"D:\Decks"], config.Folders);
        FileQueryModule.Take(config, @"C:\Work", @"E:\Work");
        Assert.Equal([@"E:\Work", @"D:\Decks"], config.Folders);
    }

    [Fact]
    public void S20267_a_stored_one_loses_only_the_folders_that_cannot_be_looked_in()
    {
        var config = JsonSerializer.Deserialize("""{"folders":["C:\\Work","c:\\work","notes",null],"patterns":"a|b"}""", FolderJsonContext.Default.FileQueryConfig)!;
        var note = Assert.Single(config.Repair());
        Assert.DoesNotContain("notes", note, StringComparison.Ordinal);
        Assert.Equal([@"C:\Work"], config.Folders);
        Assert.Equal("a|b", config.Patterns);

        var bare = JsonSerializer.Deserialize("""{"folders":null,"patterns":null}""", FolderJsonContext.Default.FileQueryConfig)!;
        bare.Repair();
        Assert.Equal((0, string.Empty), (bare.Folders.Count, bare.Patterns));
        Assert.Null(bare.Query);
    }

    [Fact]
    public void S20267_a_copy_keeps_every_setting_and_shares_no_list()
    {
        var config = new FileQueryConfig { Folders = [@"C:\Work"], Patterns = "*.pdf", Subfolders = false, ShowHidden = true, Style = FolderStyle.Grid };
        var copy = (FileQueryConfig)config.Clone();
        Assert.Equal(
            JsonSerializer.Serialize(config, FolderJsonContext.Default.FileQueryConfig),
            JsonSerializer.Serialize(copy, FolderJsonContext.Default.FileQueryConfig));
        Assert.NotSame(config.Folders, copy.Folders);
    }

    [Fact]
    public void S20265_the_card_opens_the_one_folder_it_looks_in()
    {
        Assert.Equal(CardOpen.Place(@"C:\Work"), FileQueryModule.Opens(Set.Query));
        Assert.Null(FileQueryModule.Opens(null));
        Assert.Null(FileQueryModule.Opens(new FileQueryConfig { Folders = [@"C:\Work", @"D:\Decks"], Patterns = "*" }.Query));
    }

    [Fact]
    public void S20268_a_search_without_a_file_says_whether_it_could_look()
    {
        Assert.Equal(FolderListingStatus.Empty, FileQuerySource.StatusOf(new FileQueryResult([], 3, 1, [@"C:\Archive"], false)));
        Assert.Equal(FolderListingStatus.NotFound, FileQuerySource.StatusOf(new FileQueryResult([], 0, 0, [@"C:\Archive", @"C:\Old"], false)));
        Assert.Equal(FolderListingStatus.AccessDenied, FileQuerySource.StatusOf(new FileQueryResult([], 0, 1, [@"C:\Archive"], false)));
    }

    [Fact]
    public void S24246_a_search_under_way_says_what_it_has_and_how_far_it_is()
    {
        Assert.Equal("1,204 folders searched", FilePhrases.Searched(1204));
        Assert.Equal("1 folder searched", FilePhrases.Searched(1));
        Assert.Equal("42 so far, 1,204 folders searched", FilePhrases.SoFar(42, 1204));
    }
}
