using System.Text.Json;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Folder.Tests;

/// <summary>[S-24891] [S-24892] The apps of this PC: the Folder's list over them, with none of a file's settings or commands.</summary>
public sealed class AppsTests
{
    private const string Calculator = @"shell:AppsFolder\Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", Paint = @"C:\Start\Paint.NET.lnk";

    private static FolderEntry App(string name, string target) => new(name, target, false, 0, default, false);

    [Fact]
    public void S24891_a_new_one_is_a_grid_by_name_that_one_click_opens()
    {
        var config = new AppsConfig();
        Assert.Equal((FolderStyle.Grid, FolderSort.Name, false, ItemClickMode.Single), (config.Style, config.Sort, config.Descending, config.ClickMode));
        Assert.Equal([FolderColumn.Folder], config.Columns);
        Assert.Empty(config.Repair());
    }

    [Theory]
    [InlineData(FolderStyle.List)]
    [InlineData(FolderStyle.Details)]
    [InlineData(FolderStyle.Grid)]
    public void S24891_no_style_has_a_date_a_size_an_order_or_an_extension(FolderStyle style)
    {
        var config = new AppsConfig { Style = style };
        Assert.False(config.DrawsDate);

        // "Paint.NET" is a name: nothing is taken off it.
        Assert.True(config.Extensions);
        Assert.False(config.Offers(FolderSetting.Extensions));
        Assert.False(config.Offers(FolderSetting.Sort));
        Assert.Equal([FolderColumn.Folder], config.OfferedColumns);
    }

    [Fact]
    public void S24891_an_app_is_opened_found_pinned_and_hidden_and_its_shortcut_is_never_changed()
    {
        static List<FileCommand> Commands(string target) => [.. FolderMenu.Item([App("Paint.NET", target)], navigates: false, clipboardHasFiles: true, new AppsConfig().Use).Where(l => !l.IsSeparator).Select(l => l.Command)];
        FileCommand[] never = [FileCommand.Cut, FileCommand.Copy, FileCommand.Rename, FileCommand.Delete, FileCommand.Share, FileCommand.Paste, FileCommand.OpenWith];

        var desktop = Commands(Paint);
        Assert.Contains(FileCommand.Open, desktop);
        Assert.Contains(FileCommand.OpenFileLocation, desktop);
        Assert.Contains(FileCommand.ShowMoreOptions, desktop);
        Assert.Contains(FileCommand.RemoveFromList, desktop);
        Assert.Empty(desktop.Intersect(never));

        // One from the Store has no file whose place, properties or menu of Explorer's there are.
        var store = Commands(Calculator);
        Assert.Contains(FileCommand.Open, store);
        Assert.Contains(FileCommand.RemoveFromList, store);
        Assert.Empty(store.Intersect([.. never, FileCommand.OpenFileLocation, FileCommand.Properties, FileCommand.ShowMoreOptions]));
    }

    /// <summary>[S-24891] By the extension of its name every app was the same blank page, "Paint.NET" a file of the type ".net".</summary>
    [Fact]
    public void S24891_every_app_has_an_icon_of_its_own()
    {
        Assert.Equal(Paint, FolderFormatting.IconKey(App("Paint.NET", Paint)));
        Assert.Equal(Calculator, FolderFormatting.IconKey(App("Calculator", Calculator)));
        Assert.Equal(".txt", FolderFormatting.IconKey(App("a.txt", @"C:\a.txt")));
    }

    [Fact]
    public void S24892_the_hidden_are_kept_copied_repaired_and_each_brought_back_from_the_page()
    {
        var config = new AppsConfig { Hidden = [new(Paint, "Paint.NET"), new(Calculator, "Calculator")] };
        var read = JsonSerializer.Deserialize(JsonSerializer.Serialize(config, FolderJsonContext.Default.AppsConfig), FolderJsonContext.Default.AppsConfig)!;
        Assert.Equal(config.Hidden, read.Hidden);
        Assert.Equal(config.Hidden, ((AppsConfig)config.Clone()).Hidden);

        read.Hidden.AddRange([new(Paint.ToUpperInvariant(), "again"), new(string.Empty, "nothing")]);
        Assert.Contains("2 of its hidden apps", Assert.Single(read.Repair()), StringComparison.Ordinal);
        Assert.Equal(config.Hidden, read.Hidden);

        var menu = new WidgetMenuLines(() => { });
        new AppsModule().MenuLines(menu, config);
        var hidden = menu.Lines.OfType<SettingsSubmenu>().Single(l => l.Text == FolderStr.Apps_Hidden.Text());
        Assert.Equal(["Calculator", "Paint.NET"], hidden.Lines.Select(l => l.Text));
        Assert.Single(((SettingsItem)hidden.Lines[0]).Tools).Run!();
        Assert.Equal(["Paint.NET"], config.Hidden.Select(a => a.Name));

        // No line for what is not there.
        config.Hidden.Clear();
        var none = new WidgetMenuLines(() => { });
        new AppsModule().MenuLines(none, config);
        Assert.DoesNotContain(none.Lines, l => l.Text == FolderStr.Apps_Hidden.Text());
    }
}
