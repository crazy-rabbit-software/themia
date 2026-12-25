using Themia.Sdk.Bases.Head;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.Drives.Tests;

/// <summary>
/// [S-16650]..[S-16656] The drive lists, one per choice (the PC's drives, the USB sticks, the network drives), each the device
/// list's one shape: its drives filtered and in the user's order, a block between two in its sizing when Transparent; a placed Removable drives
/// widget becoming the USB sticks' list in place.
/// </summary>
public sealed class DrivesTests
{
    private const ulong Gb = 1024UL * 1024 * 1024;

    private static readonly DriveEntry System = new("C:\\", VolumeKind.Fixed, DriveState.Ready, "System", "NTFS", 931 * Gb, 419 * Gb);
    private static readonly DriveEntry Stick = new("E:\\", VolumeKind.Removable, DriveState.Ready, "STICK", "exFAT", 58 * Gb, 31 * Gb);
    private static readonly DriveEntry External = new("G:\\", VolumeKind.Fixed, DriveState.Ready, "Backup", "NTFS", 1863 * Gb, 640 * Gb, Hotplug: true);
    private static readonly DriveEntry Reader = new("F:\\", VolumeKind.Removable, DriveState.NoMedia);
    private static readonly DriveEntry Disc = new("H:\\", VolumeKind.Optical, DriveState.Ready, "HOLIDAY", "UDF", 4 * Gb, 0);
    private static readonly DriveEntry Share = new("Z:\\", VolumeKind.Network, DriveState.Disconnected, Share: @"\\nas\media");
    private static readonly DriveEntry Projects = new("W:\\", VolumeKind.Network, DriveState.Ready, string.Empty, "NTFS", 100 * Gb, 50 * Gb, @"\\server\projects");

    private static readonly DriveEntry[] Walk = [System, Stick, Reader, External, Disc, Share, Projects];

    private static string Roots(IEnumerable<DriveEntry> drives) => string.Join(' ', drives.Select(d => d.Root[..1]));

    [Fact]
    public void S16650_each_list_shows_its_kind_by_letter_an_empty_reader_left_out()
    {
        Assert.Equal("C H", Roots(DrivesRules.Arrange(Walk, DriveListKinds.Drives, new DrivesConfig())));
        Assert.Equal("E G", Roots(DrivesRules.Arrange(Walk, DriveListKinds.UsbSticks, new DrivesConfig { Shows = DrivesShows.UsbSticks })));
        Assert.Equal("W Z", Roots(DrivesRules.Arrange(Walk, DriveListKinds.NetworkDrives, new DrivesConfig { Shows = DrivesShows.NetworkDrives })));
    }

    [Fact]
    public void S16651_S16652_drives_are_hidden_and_put_in_the_users_order()
    {
        var config = new DrivesConfig { Shows = DrivesShows.NetworkDrives, Order = ["Z:\\"] };
        Assert.Equal("Z W", Roots(DrivesRules.Arrange(Walk, DriveListKinds.NetworkDrives, config)));

        config.Hidden = ["z:\\"];
        Assert.Equal("W", Roots(DrivesRules.Arrange(Walk, DriveListKinds.NetworkDrives, config)));
    }

    [Fact]
    public void S16651_S16652_each_preset_hides_and_orders_its_own_drives()
    {
        // The PC's drives: the system drive hidden leaves the disc.
        Assert.Equal("H", Roots(DrivesRules.Arrange(Walk, DriveListKinds.Drives, new DrivesConfig { Hidden = ["C:\\"] })));

        // The USB sticks: the stick hidden leaves the external disk; shown again and put after it, the order holds.
        var sticks = new DrivesConfig { Shows = DrivesShows.UsbSticks, Hidden = ["e:\\"] };
        Assert.Equal("G", Roots(DrivesRules.Arrange(Walk, DriveListKinds.UsbSticks, sticks)));
        sticks.Hidden = [];
        sticks.Order = ["G:\\"];
        Assert.Equal("G E", Roots(DrivesRules.Arrange(Walk, DriveListKinds.UsbSticks, sticks)));

        // A hidden stick that is not plugged in stays hidden when it comes back.
        sticks.Hidden = ["E:\\"];
        Assert.Equal("G", Roots(DrivesRules.Arrange(Walk.Where(d => d != Stick), DriveListKinds.UsbSticks, sticks)));
        Assert.Equal("G", Roots(DrivesRules.Arrange(Walk, DriveListKinds.UsbSticks, sticks)));

        // The network drives: a connected share hidden leaves the disconnected one.
        Assert.Equal("Z", Roots(DrivesRules.Arrange(Walk, DriveListKinds.NetworkDrives, new DrivesConfig { Shows = DrivesShows.NetworkDrives, Hidden = ["W:\\"] })));
    }

    [Fact]
    public void S19972_a_new_card_stands_a_line_of_cells_a_list_three_drives_and_transparent_a_block_between()
    {
        var kind = ModuleCatalog.Of(new WidgetId("drives"));
        foreach (var shows in Enum.GetValues<DrivesShows>())
        {
            Assert.Equal((300.0, HeadLayout.NaturalBand + ItemSize.Optimal(70, ItemGrid.Default())), (kind.SizingOf(new DrivesConfig { Shows = shows }).Natural.Width, kind.SizingOf(new DrivesConfig { Shows = shows }).Natural.Height));
            Assert.Equal(HeadLayout.NaturalBand + 180, kind.SizingOf(new DrivesConfig { Shows = shows, Style = ItemStyle.List }).Natural.Height);
        }

        Assert.Equal(HeadLayout.NaturalBand + 200, kind.SizingOn(WidgetGround.Transparent, new DrivesConfig { Style = ItemStyle.List }).Natural.Height);

        // [S-19900] [S-19940] A Grid and a Horizontal list are sized by the desktop icon cells the view draws.
        foreach (var style in new[] { ItemStyle.Grid, ItemStyle.RowList })
        {
            var natural = kind.SizingOf(new DrivesConfig { Style = style }).Natural;
            Assert.Equal((240.0, HeadLayout.NaturalBand + 100), (natural.Width, natural.Height));
        }
    }

    [Fact]
    public void S16655_its_config_is_repaired_and_copied_whole_as_its_own_kind()
    {
        var config = new DrivesConfig { Shows = DrivesShows.UsbSticks, Hidden = ["E:\\", "nonsense", "e:"], Order = ["Z:\\"], Density = (ItemDensity)9, IconLayout = DesktopIconLayout.Beside, IconSize = DesktopIconSize.Large, Style = ItemStyle.Grid, ColumnTitles = false };
        Assert.Equal(3, config.Repair().Count);
        Assert.Equal(["E:\\"], config.Hidden);
        Assert.Equal(ItemDensity.Regular, config.Density);
        config.Density = ItemDensity.Compact;

        var copy = Assert.IsType<DrivesConfig>(config.Clone());
        Assert.Equal(DrivesShows.UsbSticks, copy.Shows);
        Assert.Equal(config.Hidden, copy.Hidden);
        Assert.Equal(config.Order, copy.Order);
        Assert.Equal((config.Style, config.Density, config.IconLayout, config.IconSize, config.ColumnTitles), (copy.Style, copy.Density, copy.IconLayout, copy.IconSize, copy.ColumnTitles));
        Assert.Equal(ItemCells.Icons(DesktopIconSize.Large, DesktopIconLayout.Beside, value: true), copy.Cells());
        Assert.NotSame(config.Hidden, copy.Hidden);
    }

    [Fact]
    public void S16656_a_placed_removable_drives_widget_becomes_the_usb_sticks_list_in_place()
    {
        var config = Assert.IsType<DrivesConfig>(ConfigJson.Read("RemovableDrives", """{ "kind": "removableDrives" }"""));

        Assert.Equal(DrivesShows.UsbSticks, config.Shows);
        Assert.Equal("E G", Roots(DrivesRules.Arrange(Walk, DriveListKinds.UsbSticks, config)));
    }

    [Fact]
    public void S16650_S22160_a_shown_drive_is_an_item_of_the_shared_list()
    {
        var items = DrivesRules.Arrange(Walk, DriveListKinds.NetworkDrives, new DrivesConfig { Shows = DrivesShows.NetworkDrives }).Select(d => DriveRows.Of(Locale.En, d, ItemStyle.List)).ToList();
        Assert.Equal(["projects (\\\\server) (W:)", "media (\\\\nas) (Z:)"], items.Select(i => i.Title));
        Assert.Null(items[^1].Bar);
    }
}
