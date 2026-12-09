using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Drive.Tests;

/// <summary>[S-4671] [S-4672] The drive card on the family's blocks: its Status row, its one face.</summary>
public sealed class DriveTests
{
    private const ulong Gb = 1024UL * 1024 * 1024;


    [Fact]
    public void S4671_a_drive_without_figures_is_one_status_row()
    {

        var ready = new DriveEntry("C:\\", VolumeKind.Fixed, DriveState.Ready, "System", "NTFS", 931 * Gb, 419 * Gb);
        Assert.Null(DriveFace.Status(Locale.En, ready));

        var gone = DriveFace.Status(Locale.En, new DriveEntry("Z:\\", VolumeKind.Network, DriveState.Disconnected, Share: @"\\nas\media"));
        Assert.Equal(new DriveStatus(StatusKind.Problem, "Disconnected network drive"), gone);
        Assert.Equal(new DriveStatus(StatusKind.Empty, "Connecting…"), DriveFace.Status(Locale.En, new DriveEntry("Y:\\", VolumeKind.Network, DriveState.Pending)));
        Assert.Equal(new DriveStatus(StatusKind.Empty, "Not connected"), DriveFace.Status(Locale.En, new DriveEntry("Q:\\", VolumeKind.Unknown, DriveState.Missing)));
        Assert.Equal(new DriveStatus(StatusKind.Empty, "No media"), DriveFace.Status(Locale.En, new DriveEntry("F:\\", VolumeKind.Optical, DriveState.NoMedia)));
    }

    [Fact]
    public void S4672_the_drive_is_one_device_item_tall()
    {
        // [S-16637] [S-17730] The device item itself: one item tall (60, its bar lying under its value), 220..520 wide at least.
        var bar = DriveFace.Sizing();
        Assert.Equal(60, bar.Natural.Height);
        Assert.True(bar.FixedHeight);
        Assert.True(bar.Min.Width >= 220 && bar.Natural.Width >= 300 && bar.Max.Width >= 520);
    }

    [Fact]
    public void S15750_the_space_line_is_held_to_its_widest_forms()
    {
        var templates = DriveFace.SpaceTemplates(Locale.En);
        Assert.Contains("888 GB free of 888 GB", templates);
        Assert.Equal(6, templates.Count);
        Assert.All(templates, t => Assert.DoesNotContain(t, c => char.IsDigit(c) && c != '8'));
    }
}
