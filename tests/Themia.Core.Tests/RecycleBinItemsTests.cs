using Themia.Core.Desktop;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21690] The bin's items as a widget is handed them, and how often a large bin is listed.</summary>
public sealed class RecycleBinItemsTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(@"C:\Users\a\Downloads\Lisbon offsite.mp4", "Lisbon offsite.mp4", "Downloads")]
    [InlineData(@"D:\Scans.zip", "Scans.zip", "D:")]
    [InlineData(@"\\server\share\Plans\Old.docx", "Old.docx", "Plans")]
    [InlineData(@"C:\Users\a\Pictures\Team\", "Team", "Pictures")]
    public void S21690_an_item_says_its_name_and_the_folder_it_was_in(string path, string name, string folder)
    {
        var shown = new RecycledItem("id", path, At, 640, IsFolder: true).Shown();

        Assert.Equal((name, folder), (shown.Name, shown.Folder));
        Assert.Equal(("id", 640L, At, true), (shown.Id, shown.Size, shown.DeletedAt, shown.IsFolder));
    }

    [Theory]
    [InlineData(10, 1_000)]
    [InlineData(250, 1_000)]
    [InlineData(800, 3_200)]
    [InlineData(60_000, 30_000)]
    public void S21690_the_bin_is_left_alone_for_four_times_what_its_list_took(int tookMs, int pauseMs)
        => Assert.Equal(TimeSpan.FromMilliseconds(pauseMs), RecycleBinPace.Pause(TimeSpan.FromMilliseconds(tookMs)));
}
