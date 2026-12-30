using Themia.Core.Desktop;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-14320] What Delete does to which selected items, given edit mode ([S-12950]: outside it, icons alone).
/// </summary>
public sealed class DesktopDeleteTests
{
    private const string Desk = @"C:\Users\a\Desktop\";
    private const string ThisPcItem = "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}";

    private static DeskDeleting Card(string id) => new(id, null);

    private static DeskDeleting File(string id, string name) => new(id, DeskIcon.Of(new DeskIconFake { Item = Desk + name, ItemId = id }, _ => false));

    private static DeskDeleting Own(string id) => new(id, DeskIcon.Of(new DeskIconFake { ItemId = id, Target = @"C:\Tools\app.exe" }, _ => true));

    private static DeskDeleting ThisPc(string id) => new(id, DeskIcon.Of(new DeskIconFake { Item = ThisPcItem, ItemId = id }, _ => false));

    [Fact]
    public void S12950_outside_edit_mode_delete_removes_no_card_and_the_icons_go()
    {
        // The owner, 2026-12-25: "the widgets should always be locked when not in edit mode. (except for the icon widgets)".
        var removal = DesktopDelete.Of([File("f", "a.txt"), Card("clock"), Own("app"), ThisPc("pc"), Card("fence")], editMode: false);

        // The file to the shell's delete; This PC is no file and stays; the own icon's widget is removed, the cards stay.
        Assert.Equal([Desk + "a.txt"], removal.Files);
        Assert.Equal(["app"], removal.Widgets);
        Assert.True(DesktopDelete.Of([Card("clock"), Card("fence")], editMode: false).IsEmpty);
    }

    [Fact]
    public void S14320_a_files_delete_never_removes_its_own_widget()
    {
        // A desktop item's widget goes with its file, by the listing.
        var files = DesktopDelete.Of([File("f", "a.txt"), File("g", "b.txt")], editMode: false);
        Assert.Equal([Desk + "a.txt", Desk + "b.txt"], files.Files);
        Assert.Empty(files.Widgets);
    }

    [Fact]
    public void S24802_in_edit_mode_a_desktop_items_file_goes_too_beside_the_cards()
    {
        // The owner, 2026-12-29: "if you delete one it gets deleted from the desktop folder as well".
        var removal = DesktopDelete.Of([File("f", "a.txt"), Card("clock"), Own("app"), ThisPc("pc"), Card("clock")], editMode: true);
        Assert.Equal([Desk + "a.txt"], removal.Files);
        Assert.Equal(["clock", "app"], removal.Widgets);
        Assert.False(removal.WindowsIcons);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S24802_this_pc_and_the_bin_alone_ask_for_windows_own_icon_settings(bool editMode)
    {
        var removal = DesktopDelete.Of([ThisPc("pc"), ThisPc("bin")], editMode);
        Assert.True(removal.WindowsIcons);
        Assert.False(removal.IsEmpty);
        Assert.Empty(removal.Files);
        Assert.Empty(removal.Widgets);
        Assert.True(DesktopDelete.Of([], editMode).IsEmpty);
    }
}
