using Themia.App.Services.Files;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-25001] [S-25002] What the host reads of the desktop's files for the fences' rules, from files of its own in the temporary folder.</summary>
public sealed class FenceFactsReaderTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("themia-facts-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string At(string name) => Path.Combine(_folder, name);

    private DesktopItem Item(string name, DesktopItemKind kind = DesktopItemKind.File) => new(At(name), name, kind);

    [Fact]
    public void S25001_a_file_has_its_size_and_days_and_a_folder_no_size()
    {
        File.WriteAllBytes(At("a.zip"), new byte[1234]);
        File.SetCreationTimeUtc(At("a.zip"), DateTime.UtcNow.AddDays(-40));
        File.SetLastWriteTimeUtc(At("a.zip"), DateTime.UtcNow.AddDays(-3));
        Directory.CreateDirectory(At("folder"));

        var read = new FenceFactsReader().Read([Item("a.zip"), Item("folder", DesktopItemKind.Folder)]);

        Assert.Equal(new FenceFacts(1234, 40, 3, string.Empty), read[0].Facts);
        Assert.Equal(new FenceFacts(FenceFacts.None, 0, 0, string.Empty), read[1].Facts);
    }

    [Fact]
    public void S25002_a_shortcut_says_where_it_points_and_says_the_new_place_once_it_is_another()
    {
        var reader = new FenceFactsReader();
        File.WriteAllText(At("site.url"), "[InternetShortcut]\r\nURL=https://example.com/one\r\n");
        string? Target() => reader.Read([Item("site.url", DesktopItemKind.Shortcut)])[0].Facts?.Target;

        Assert.Equal("https://example.com/one", Target());
        Assert.Equal("https://example.com/one", Target());

        File.WriteAllText(At("site.url"), "[InternetShortcut]\r\nURL=https://example.com/another\r\n");
        Assert.Equal("https://example.com/another", Target());
    }

    [Fact]
    public void S25001_what_is_gone_damaged_or_on_the_network_stays_unknown_and_nothing_throws()
    {
        File.WriteAllBytes(At("broken.lnk"), [1, 2, 3]);
        var read = new FenceFactsReader().Read(
        [
            Item("gone.txt"),
            new DesktopItem(@"\\nowhere.invalid\share\a.txt", "a.txt", DesktopItemKind.File),
            new DesktopItem("::{645FF040-5081-101B-9F08-00AA002F954E}", "Recycle Bin", DesktopItemKind.ShellItem),
            Item("broken.lnk", DesktopItemKind.Shortcut),
        ]);

        Assert.All(read.Take(3), item => Assert.Null(item.Facts));
        Assert.Equal(string.Empty, read[3].Facts?.Target);
    }
}
