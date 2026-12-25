using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Drive.Tests;

/// <summary>[S-21450]..[S-21452] The drive's answer: what is free, when it warns, the room on the PC's other fixed drives.</summary>
public sealed class DriveAnswerTests
{
    private const ulong Gb = 1024UL * 1024 * 1024;

    private static readonly DriveEntry System = new("C:\\", VolumeKind.Fixed, DriveState.Ready, "System", "NTFS", 931 * Gb, 419 * Gb);

    private static DriveAnswer Of(DriveEntry? drive) => DriveAnswer.Of(Locale.En, OneDriveKinds.Drive, drive);

    private static DriveEntry Used(string root, int percent, VolumeKind kind = VolumeKind.Fixed, DriveState state = DriveState.Ready)
        => new(root, kind, state, "Data", "NTFS", 100 * Gb, (ulong)(100 - percent) * Gb);

    [Fact]
    public void S21450_it_leads_with_what_is_free_and_says_of_how_much()
    {
        var c = Of(System);
        Assert.Equal(("System (C:)", "C:"), (c.Title, c.ShortTitle));
        Assert.Equal(("419 GB free", "419 GB", "45%", "of 931 GB", "512 GB used"), (c.Lead, c.Free, c.Share, c.Whole, c.Taken));
        Assert.Equal(0.55, c.Used);
        Assert.Empty(c.Why);
    }

    [Theory]
    [InlineData(999, "999 GB")]
    [InlineData(1000, "1.0 TB")]
    [InlineData(1023, "1.0 TB")]
    [InlineData(1024, "1.0 TB")]
    [InlineData(1104, "1.1 TB")]
    [InlineData(0, "0 B")]
    public void S21450_a_figure_never_has_four_digits(int gigabytes, string said)
        => Assert.Equal(said, DriveAnswer.Space(Locale.En, (ulong)gigabytes * Gb));

    [Theory]
    [InlineData(69, null)]
    [InlineData(70, ColourRole.Caution)]
    [InlineData(89, ColourRole.Caution)]
    [InlineData(90, ColourRole.Critical)]
    public void S21450_it_warns_by_the_one_pressure_rule_and_has_no_colour_while_there_is_room(int percent, ColourRole? role)
        => Assert.Equal(role, Of(Used("D:\\", percent)).Warning);

    [Fact]
    public void S21452_a_drive_without_figures_says_why_and_no_figure()
    {
        foreach (var (drive, title, why) in new (DriveEntry?, string, string[])[]
        {
            (new("Z:\\", VolumeKind.Network, DriveState.Disconnected, Share: @"\\nas\media"), "media (\\\\nas) (Z:)", ["Disconnected network drive", "Disconnected"]),
            (new("Y:\\", VolumeKind.Network, DriveState.Pending, "Games"), "Games (Y:)", ["Connecting…"]),
            (new("Q:\\", VolumeKind.Unknown, DriveState.Missing), "Q:", ["Not connected"]),
            (null, "Drive", ["Not connected"]),
        })
        {
            var answer = Of(drive);
            Assert.Equal((title, "--", "--", (double?)null, (ColourRole?)null), (answer.Title, answer.Lead, answer.Share, answer.Used, answer.Warning));
            Assert.Equal(why, answer.Why);
        }

        Assert.Equal(["Nothing plugged in"], DriveAnswer.Of(Locale.En, OneDriveKinds.UsbStick, null).Why);
    }
}
