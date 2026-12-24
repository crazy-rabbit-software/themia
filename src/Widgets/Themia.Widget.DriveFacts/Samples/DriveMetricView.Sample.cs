using Themia.App.Widgets;
using Themia.Core.Widgets;

namespace Themia.Widget.DriveFacts;

/// <summary>[S-11850] The drive facts' sample: the sample PC's drives, its system disk the card's.</summary>
internal sealed partial class DriveMetricView : IWidgetSample
{
    private const ulong Gb = 1024UL * 1024 * 1024;

    private static readonly DriveEntry
        SystemDisk = new("C:\\", VolumeKind.Fixed, DriveState.Ready, "System", "NTFS", 931 * Gb, 419 * Gb),
        DataDisk = new("D:\\", VolumeKind.Fixed, DriveState.Ready, "Data", "NTFS", 1863 * Gb, 1104 * Gb),
        Stick = new("E:\\", VolumeKind.Removable, DriveState.Ready, "STICK", "exFAT", 58 * Gb, 31 * Gb);

    public Task ShowSampleAsync()
    {
        HoldSample(SystemDisk, DataDisk, Stick);
        return Task.CompletedTask;
    }

    /// <summary>Show <paramref name="drives"/> in place of the walk's, the first the card's.</summary>
    internal void HoldSample(params IReadOnlyList<DriveEntry> drives)
    {
        _previewDrives = drives;
        Show();
    }
}
