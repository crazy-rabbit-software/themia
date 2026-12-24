using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>Debug renders only: a system disk (the sample, <see cref="ShowSampleAsync"/>), one on a PC with no other drive, one filling, a nearly full one, one with 9 GB left (the narrowest figure), a USB stick, a mapped share connected, one with a long name, disconnected and still answering, and the moment before the first walk.</summary>
internal sealed partial class DriveView : IWidgetPreviewState
{
    private const string Share = @"\\nas\media";
    private const string Photographs = @"\\archive-server\photographs and recordings";
    private const string Projects = @"\\server\projects";

    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "alone", "filling", "full", "least", "usb", "network", "long", "disconnected", "pending", "missing", "waiting"];

    public Task ShowPreviewStateAsync(string state)
    {
        if (state == "sample")
        {
            return ShowSampleAsync();
        }

        if (state == "waiting")
        {
            _held = [];
            Show();
            return Task.CompletedTask;
        }

        HoldSample(state switch
        {
            "alone" => new DriveEntry("C:\\", VolumeKind.Fixed, DriveState.Ready, "System", "NTFS", 931 * Gb, 419 * Gb),
            "filling" => new DriveEntry("C:\\", VolumeKind.Fixed, DriveState.Ready, "System", "NTFS", 931 * Gb, 214 * Gb),
            "full" => new DriveEntry("B:\\", VolumeKind.Fixed, DriveState.Ready, "Backup", "NTFS", 1863 * Gb, 92 * Gb),
            "least" => new DriveEntry("C:\\", VolumeKind.Fixed, DriveState.Ready, "System", "NTFS", 931 * Gb, 9 * Gb),
            "usb" => new DriveEntry("E:\\", VolumeKind.Removable, DriveState.Ready, "STICK", "exFAT", 58 * Gb, 31 * Gb),
            "network" => new DriveEntry("Z:\\", VolumeKind.Network, DriveState.Ready, string.Empty, "NTFS", 3726 * Gb, 1201 * Gb, Share),
            "long" => new DriveEntry("P:\\", VolumeKind.Network, DriveState.Ready, string.Empty, "NTFS", 3726 * Gb, 1201 * Gb, Photographs),
            "disconnected" => new DriveEntry("Z:\\", VolumeKind.Network, DriveState.Disconnected, Share: Share),
            "pending" => new DriveEntry("Y:\\", VolumeKind.Network, DriveState.Pending, Share: Projects),
            _ => new DriveEntry("Q:\\", VolumeKind.Unknown, DriveState.Missing),
        }, state == "alone" ? [] : Others);
        return Task.CompletedTask;
    }
}
