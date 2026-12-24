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

    private static DriveAnswer Of(DriveEntry? drive, params DriveEntry[] drives) => DriveAnswer.Of(Locale.En, OneDriveKinds.Drive, drive, drives);

    private static DriveEntry Used(string root, int percent, VolumeKind kind = VolumeKind.Fixed, DriveState state = DriveState.Ready)
        => new(root, kind, state, "Data", "NTFS", 100 * Gb, (ulong)(100 - percent) * Gb);

    [Fact]
    public void S21450_it_leads_with_what_is_free_and_says_of_how_much()
    {
        var c = Of(System, System);
        Assert.Equal(("System (C:)", "C:"), (c.Title, c.ShortTitle));
        Assert.Equal(("419 GB free", "419 GB", "55%", "of 931 GB", "512 GB used"), (c.Lead, c.Free, c.Share, c.Whole, c.Taken));
        Assert.Equal(["free, 55% used", "45% free", "free"], c.Under);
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
    public void S21451_the_other_fixed_drives_fullest_first_never_itself()
    {
        var c = Of(
            System,
            System,
            Used("D:\\", 41),
            Used("E:\\", 47, VolumeKind.Removable),
            Used("F:\\", 95),
            Used("G:\\", 41),
            Used("Y:\\", 80, state: DriveState.Pending),
            Used("Z:\\", 60, VolumeKind.Network));

        Assert.Equal(["F:", "D:", "G:"], c.Others.Select(o => o.Letter));
        Assert.Equal(("Data (F:)", "5.0 GB", 0.95, (ColourRole?)ColourRole.Critical), (c.Others[0].Name, c.Others[0].Free, c.Others[0].Used, c.Others[0].Warning));
        Assert.Null(c.Others[1].Warning);
        Assert.Empty(Of(System, System).Others);
        Assert.Empty(Of(System with { Root = "c:\\" }, System).Others);
    }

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
            var answer = Of(drive, System, Used("D:\\", 41));
            Assert.Equal((title, "--", "--", (double?)null, (ColourRole?)null), (answer.Title, answer.Lead, answer.Share, answer.Used, answer.Warning));
            Assert.Equal(why, answer.Why);
            Assert.Empty(answer.Others);
        }

        Assert.Equal(["Nothing plugged in"], DriveAnswer.Of(Locale.En, OneDriveKinds.UsbStick, null, [System]).Why);
    }
}
