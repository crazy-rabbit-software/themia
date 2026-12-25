using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Folder.Tests;

/// <summary>[S-6416]..[S-6419] The folder widget's item and background menus, Explorer's commands in Explorer's order. Moved with the widget from Core, unchanged.</summary>
public sealed class FolderMenuTests
{
    private const int CloudOnly = 0x00400000; // FILE_ATTRIBUTE_RECALL_ON_DATA_ACCESS

    private static FolderEntry File(string name, int attributes = 0) => new(name, $@"C:\Root\{name}", false, 10, DateTimeOffset.UnixEpoch, false, attributes);

    private static FolderEntry Dir(string name) => new(name, $@"C:\Root\{name}", true, 0, DateTimeOffset.UnixEpoch, false);

    private static FileCommand[] Commands(IReadOnlyList<FileMenuLine> lines) => [.. lines.Select(l => l.Command)];

    private static QuickCommand[] Row(IReadOnlyList<FileMenuLine> lines)
    {
        var split = ContextMenuLayout.Split([.. lines.Select(l => l.IsSeparator ? MenuLine.Separator : MenuLine.Entry(FileMenu.Quick(l.Command)))]);
        return [.. split.Row.Select(i => FileMenu.Quick(lines[i].Command)!.Value)];
    }

    [Fact]
    public void S6416_one_file_gets_explorers_row_and_list()
    {
        var lines = FolderMenu.Item([File("a.txt")], navigates: true, clipboardHasFiles: true);

        Assert.Equal([QuickCommand.Cut, QuickCommand.Copy, QuickCommand.Rename, QuickCommand.Share, QuickCommand.Delete], Row(lines));
        Assert.Equal(
            [
                FileCommand.Cut, FileCommand.Copy, FileCommand.Rename, FileCommand.Share, FileCommand.Delete,
                FileCommand.Open, FileCommand.OpenWith, FileCommand.OpenFileLocation, FileCommand.CompressToZip,
                FileCommand.CopyAsPath, FileCommand.Properties, FileCommand.Separator, FileCommand.ShowMoreOptions,
            ],
            Commands(lines));
    }

    [Fact]
    public void S6416_one_folder_pastes_into_itself_pins_and_opens_a_new_window_but_has_no_share()
    {
        var lines = FolderMenu.Item([Dir("Docs")], navigates: true, clipboardHasFiles: false);

        Assert.Equal([QuickCommand.Cut, QuickCommand.Copy, QuickCommand.Paste, QuickCommand.Rename, QuickCommand.Delete], Row(lines));
        Assert.False(lines.Single(l => l.Command == FileCommand.Paste).Enabled);
        Assert.DoesNotContain(FileCommand.Share, Commands(lines));
        Assert.DoesNotContain(FileCommand.OpenWith, Commands(lines));
        Assert.Contains(FileCommand.OpenInNewWindow, Commands(lines));
        Assert.Contains(FileCommand.PinToQuickAccess, Commands(lines));
        Assert.Contains(FileCommand.PinToStart, Commands(lines));
    }

    [Fact]
    public void S6416_explorer_mode_has_no_new_window_line_open_already_is_one()
        => Assert.DoesNotContain(FileCommand.OpenInNewWindow, Commands(FolderMenu.Item([Dir("Docs")], navigates: false, clipboardHasFiles: false)));

    [Fact]
    public void S6416_several_items_lose_the_one_item_commands()
    {
        var files = FolderMenu.Item([File("a.txt"), File("b.txt")], true, true);
        Assert.Equal([QuickCommand.Cut, QuickCommand.Copy, QuickCommand.Rename, QuickCommand.Share, QuickCommand.Delete], Row(files));
        Assert.False(files.Single(l => l.Command == FileCommand.Rename).Enabled);
        Assert.DoesNotContain(FileCommand.OpenWith, Commands(files));
        Assert.DoesNotContain(FileCommand.PinToStart, Commands(files));

        var mixed = FolderMenu.Item([File("a.txt"), Dir("Docs")], true, true);
        Assert.Equal([QuickCommand.Cut, QuickCommand.Copy, QuickCommand.Rename, QuickCommand.Delete], Row(mixed));
        Assert.DoesNotContain(FileCommand.PinToQuickAccess, Commands(mixed));

        var folders = FolderMenu.Item([Dir("A"), Dir("B")], true, true);
        Assert.Contains(FileCommand.PinToQuickAccess, Commands(folders));
        Assert.DoesNotContain(FileCommand.Paste, Commands(folders));
    }

    [Fact]
    public void S20250_a_list_that_is_no_folder_offers_nothing_that_needs_one()
    {
        var found = Commands(FolderMenu.Item([File("a.txt")], navigates: false, clipboardHasFiles: true, FileListUse.Edit));
        Assert.Equal(
            [
                FileCommand.Cut, FileCommand.Copy, FileCommand.Rename, FileCommand.Share, FileCommand.Delete,
                FileCommand.Open, FileCommand.OpenWith, FileCommand.OpenFileLocation,
                FileCommand.CopyAsPath, FileCommand.Properties, FileCommand.Separator, FileCommand.ShowMoreOptions,
            ],
            found);
        Assert.Equal(
            [FileCommand.Refresh, FileCommand.SelectAll],
            Commands(FolderMenu.Background(new FolderBackgroundFacts(HasPath: false, Listed: false, HasItems: true, ClipboardHasFiles: true, CanGoUp: false, Place: false))));
    }

    [Fact]
    public void S20253_a_list_files_are_only_taken_off_never_touches_the_files()
        => Assert.Equal(
            [
                FileCommand.Cut, FileCommand.Copy, FileCommand.Rename, FileCommand.Share, FileCommand.Delete,
                FileCommand.Open, FileCommand.OpenWith, FileCommand.OpenFileLocation, FileCommand.RemoveFromList, FileCommand.CopyAsPath, FileCommand.Properties, FileCommand.Separator, FileCommand.ShowMoreOptions,
            ],
            Commands(FolderMenu.Item([File("a.txt")], navigates: false, clipboardHasFiles: false, FileListUse.Remove)));

    [Fact]
    public void S20253_what_a_list_cannot_do_to_its_files_is_greyed_in_the_bar()
        => Assert.Equal(
            [FileCommand.Cut, FileCommand.Rename, FileCommand.Delete],
            FolderMenu.Item([File("a.txt")], navigates: false, clipboardHasFiles: false, FileListUse.Remove).Where(l => !l.IsSeparator && !l.Enabled).Select(l => l.Command));

    [Theory]
    [InlineData("setup.exe", true)]
    [InlineData("Tool.LNK", true)]
    [InlineData("a.txt", false)]
    public void S6416_pin_to_start_is_for_programs_and_shortcuts(string name, bool pinnable)
        => Assert.Equal(pinnable, FolderMenu.Item([File(name)], true, false).Any(l => l.Command == FileCommand.PinToStart));

    [Fact]
    public void S6416_a_cloud_item_adds_its_pins_before_show_more_options()
    {
        var lines = Commands(FolderMenu.Item([File("a.txt", CloudOnly)], true, false));

        Assert.Equal(
            [FileCommand.Properties, FileCommand.Separator, FileCommand.KeepOnDevice, FileCommand.FreeUpSpace, FileCommand.Separator, FileCommand.ShowMoreOptions],
            lines[^6..]);
    }

    [Fact]
    public void S6416_the_item_menu_is_the_sdks_one_file_menu_rule_the_desktops_too()
    {
        FolderEntry[] selected = [File("a.txt"), Dir("Docs"), File("b.lnk", CloudOnly)];
        FileMenuItem[] same = [new("a.txt", false), new("Docs", true), new("b.lnk", false, Cloud: true)];

        Assert.Equal(
            FileMenu.Item(same, new FileMenuFacts(FileMenuPlace.Folder, Navigates: true, ClipboardHasFiles: true)),
            FolderMenu.Item(selected, navigates: true, clipboardHasFiles: true));
    }

    [Fact]
    public void S6416_open_file_location_is_every_items_in_the_widget_and_a_links_alone_on_the_desktop()
    {
        static bool Has(string name, FileMenuPlace place)
            => FileMenu.Item([new(name, false)], new FileMenuFacts(place, false, false)).Any(l => l.Command == FileCommand.OpenFileLocation);

        Assert.True(Has("a.txt", FileMenuPlace.Folder));
        Assert.True(Has("a.lnk", FileMenuPlace.Folder));
        Assert.False(Has("a.txt", FileMenuPlace.Desktop));
        Assert.True(Has("A.LNK", FileMenuPlace.Desktop));
    }

    [Fact]
    public void S6416_every_line_a_file_menu_holds_has_its_icon_and_words_in_the_one_builder()
    {
        var ran = new List<FileCommand>();
        var target = new Themia.App.Widgets.FileMenuTarget(FileMenuPlace.Folder, ran.Add, _ => [new(null, "child", static () => { })]);
        var lines = FolderMenu.Item([Dir("Docs")], true, true)
            .Concat(FolderMenu.Item([File("a.lnk", CloudOnly)], true, true))
            .Concat(FolderMenu.Background(new FolderBackgroundFacts(true, true, true, true, true)))
            .Where(l => l.Command is not (FileCommand.SelectAll or FileCommand.Up or FileCommand.OpenInExplorer))
            .DistinctBy(l => l.Command)
            .ToList();

        foreach (var line in lines)
        {
            var entry = Themia.App.Widgets.FileMenuEntries.Entry(line, target);
            if (line.IsSeparator)
            {
                Assert.True(entry.IsSeparator);
                continue;
            }

            Assert.False(string.IsNullOrWhiteSpace(entry.Text));
            Assert.NotNull(entry.Glyph);
            Assert.Equal(FileMenu.Quick(line.Command), entry.Quick);
            Assert.Equal(FileMenu.Accelerator(line.Command), entry.Shortcut);
            if (line.Command is FileCommand.OpenWith or FileCommand.New)
            {
                Assert.NotNull(entry.Children);
                Assert.Null(entry.Action);
            }
            else
            {
                entry.Action!();
                Assert.Equal(line.Command, ran[^1]);
            }
        }

        // The widget words its own three background lines; the shared builder refuses them loudly.
        Assert.Throws<ArgumentOutOfRangeException>(() => Themia.App.Widgets.FileMenuEntries.Entry(new FileMenuLine(FileCommand.Up), target));
    }

    [Fact]
    public void S6416_nothing_selected_is_no_item_menu()
        => Assert.Empty(FolderMenu.Item([], true, true));

    [Fact]
    public void S6418_the_background_menu_has_no_view_or_sort_and_greys_what_cannot_run()
    {
        var lines = FolderMenu.Background(new FolderBackgroundFacts(HasPath: true, Listed: true, HasItems: false, ClipboardHasFiles: false, CanGoUp: false));

        Assert.Equal(
            [
                FileCommand.Paste, FileCommand.Refresh, FileCommand.SelectAll, FileCommand.Separator,
                FileCommand.New, FileCommand.Separator, FileCommand.OpenInExplorer, FileCommand.CopyAsPath,
                FileCommand.Properties, FileCommand.Separator, FileCommand.ShowMoreOptions,
            ],
            Commands(lines));
        Assert.False(lines[0].Enabled);
        Assert.False(lines[2].Enabled);

        // The bar ([S-1741]), greyed Paste included.
        Assert.Equal([QuickCommand.Paste, QuickCommand.Refresh], Row(lines));
    }

    [Fact]
    public void S6418_up_appears_where_there_is_somewhere_to_go()
        => Assert.Contains(FileCommand.Up, Commands(FolderMenu.Background(new FolderBackgroundFacts(true, true, true, true, CanGoUp: true))));

    [Fact]
    public void S6417_every_key_a_menu_shows_is_one_the_widget_answers()
    {
        // The virtual key of each chord key a folder menu uses; the lease must turn each chord into a key.
        int Vk(ChordKey key) => key switch
        {
            ChordKey.Enter => 0x0D,
            ChordKey.Delete => 0x2E,
            ChordKey.F2 => 0x71,
            ChordKey.F10 => 0x79,
            >= ChordKey.A and <= ChordKey.Z => 0x41 + (key - ChordKey.A),
            _ => throw new InvalidOperationException($"no virtual key for {key} in this test"),
        };

        foreach (var command in Enum.GetValues<FileCommand>())
        {
            if (FileMenu.Accelerator(command) is not { } chord)
            {
                continue;
            }

            var m = chord.Modifiers;
            Assert.NotNull(WidgetKeys.FromVirtualKey(Vk(chord.Key), m.HasFlag(ChordModifiers.Shift), m.HasFlag(ChordModifiers.Ctrl), m.HasFlag(ChordModifiers.Alt)));
        }
    }

    [Fact]
    public void S6417_the_keys_are_explorers()
    {
        Assert.Equal(KeyChord.Plain(ChordKey.Enter), FileMenu.Accelerator(FileCommand.Open));
        Assert.Equal(KeyChord.CtrlShift(ChordKey.C), FileMenu.Accelerator(FileCommand.CopyAsPath));
        Assert.Equal(KeyChord.Alt(ChordKey.Enter), FileMenu.Accelerator(FileCommand.Properties));
        Assert.Equal(KeyChord.Shift(ChordKey.F10), FileMenu.Accelerator(FileCommand.ShowMoreOptions));
        Assert.Equal(KeyChord.Plain(ChordKey.Delete), FileMenu.Accelerator(FileCommand.Delete));
        Assert.Null(FileMenu.Accelerator(FileCommand.Share));
        Assert.Equal(WidgetKey.CopyAsPath, WidgetKeys.FromVirtualKey(0x43, shift: true, ctrl: true, alt: false));
        Assert.Equal(WidgetKey.Properties, WidgetKeys.FromVirtualKey(0x0D, shift: false, ctrl: false, alt: true));
        Assert.Null(WidgetKeys.FromVirtualKey(0x0D, shift: true, ctrl: false, alt: true));
    }

    [Fact]
    public void S6419_zip_names_follow_explorer()
    {
        Assert.Equal("report.zip", FileMenu.ZipName("report.docx", false, []));
        Assert.Equal("my.data.zip", FileMenu.ZipName("my.data.csv", false, []));
        Assert.Equal("Docs.v2.zip", FileMenu.ZipName("Docs.v2", true, []));
        Assert.Equal(".gitignore.zip", FileMenu.ZipName(".gitignore", false, []));
        Assert.Equal("report (2).zip", FileMenu.ZipName("report.docx", false, ["Report.zip", "report.docx"]));
    }
}
