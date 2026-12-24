using Themia.Core.Localization;
using Themia.Core.Widgets;

namespace Themia.Widget.DriveFacts;

/// <summary>
/// Debug renders only: a system disk (the sample, <see cref="ShowSampleAsync"/>), one filling up and one nearly full, a stick without a name,
/// a mapped share, one Windows cannot reach, a disc drive without a disc, a drive that is gone, and the moment before the first walk.
/// </summary>
internal sealed partial class DriveMetricView
{
    protected override IReadOnlyList<string> OwnPreviewStates { get; } = ["sample", "local", "filling", "full", "stick", "network", "disconnected", "nomedia", "missing", "waiting"];

    protected override Task ShowOwnPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "sample" or "local":
                return ShowSampleAsync();
            case "waiting":
                Present(DriveFactRules.Waiting(Strings.Current, Kind, "C:"));
                return Task.CompletedTask;
        }

        DriveEntry drive = state switch
        {
            "filling" => SystemDisk with { Free = 205 * Gb },
            "full" => SystemDisk with { Free = 38 * Gb },
            "stick" => Stick with { Label = string.Empty },
            "network" => new("Z:\\", VolumeKind.Network, DriveState.Ready, string.Empty, "NTFS", 3726 * Gb, 1201 * Gb, @"\\nas\media"),
            "disconnected" => new("Z:\\", VolumeKind.Network, DriveState.Disconnected, Share: @"\\nas\media"),
            "nomedia" => new("F:\\", VolumeKind.Optical, DriveState.NoMedia),
            _ => new("Q:\\", VolumeKind.Unknown, DriveState.Missing),
        };
        HoldSample([drive, .. new[] { SystemDisk, DataDisk }.Where(d => d.Root != drive.Root)]);
        return Task.CompletedTask;
    }
}
