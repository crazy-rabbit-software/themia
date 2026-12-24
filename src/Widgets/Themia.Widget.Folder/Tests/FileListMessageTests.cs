using Themia.App.Widgets;
using Themia.Core.Files;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Folder.Tests;

/// <summary>[S-1334] [S-20250] What a file list without a file says: its source's own reason, by one rule for every kind.</summary>
public sealed class FileListMessageTests
{
    /// <summary>The sources only hold their host until they are run, and these are not.</summary>
    private static FileListSource Of(string kind) => kind switch
    {
        "folder" => new FolderSource(null!),
        "recentFiles" => new RecentSource(null!),
        _ => new FileQuerySource(null!),
    };

    [Theory]
    [InlineData("folder", "This folder is empty")]
    [InlineData("recentFiles", "Nothing opened recently")]
    [InlineData("fileQuery", "No file matches")]
    public void S1334_an_empty_list_says_its_sources_own_reason(string kind, string sentence)
    {
        var source = Of(kind);
        Assert.Equal(sentence, source.Message(FolderListingStatus.Empty));

        // The same words where every file is hidden from the list.
        Assert.Equal(sentence, source.Nothing);
    }

    [Theory]
    [InlineData("folder")]
    [InlineData("recentFiles")]
    [InlineData("fileQuery")]
    public void S1334_a_list_that_could_not_be_read_never_says_it_is_empty(string kind)
    {
        var source = Of(kind);
        foreach (var status in new[] { FolderListingStatus.NotFound, FolderListingStatus.AccessDenied, FolderListingStatus.Failed })
        {
            Assert.NotEqual(source.Nothing, source.Message(status));
            Assert.NotEmpty(source.Message(status));
        }

        Assert.Equal(FolderStr.RecentFiles_Unreadable.Text(), Of("recentFiles").Message(FolderListingStatus.Failed));
        Assert.Equal("The search failed", Of("fileQuery").Message(FolderListingStatus.Failed));
        Assert.Equal("Could not read that folder", Of("folder").Message(FolderListingStatus.Failed));
    }

    [Theory]
    [InlineData("folder")]
    [InlineData("recentFiles")]
    [InlineData("fileQuery")]
    public void S22208_every_list_loads_in_the_same_word_and_a_message_is_one_plain_sentence_without_a_full_stop(string kind)
    {
        var source = Of(kind);
        Assert.Equal("Loading", source.Message(FolderListingStatus.Loading));
        foreach (var status in Enum.GetValues<FolderListingStatus>().Where(s => s != FolderListingStatus.Ok))
        {
            var said = source.Message(status);
            Assert.NotEmpty(said);
            Assert.False(said.EndsWith('.'), said);
            Assert.DoesNotContain("themia.log", said, StringComparison.OrdinalIgnoreCase);
        }

        Assert.False(FolderStr.WidgetsB_Folder_NoMatches.Text().EndsWith('.'));
    }
}
