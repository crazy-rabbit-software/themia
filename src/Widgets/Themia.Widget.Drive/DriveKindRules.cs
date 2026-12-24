using Themia.Core.Widgets;

namespace Themia.Widget.Drive;

/// <summary>[S-4670] [S-16646] Which drive a one-drive widget shows, by its kind. Pure.</summary>
public static class DriveKindRules
{
    /// <summary>
    /// [S-4670] [S-16646] The drive a widget of <paramref name="group"/> shows: any drive (null: the one named, else the
    /// system drive, [S-4670]); a kind's the one named while it is there, else that one not connected (it keeps its place);
    /// with none named, the first of its kind there by letter; null where there is none.
    /// </summary>
    public static DriveEntry? Pick(DriveGroup? group, IReadOnlyList<DriveEntry> drives, string? chosen, string systemRoot)
    {
        ArgumentNullException.ThrowIfNull(drives);
        if (group is not { } kind)
        {
            return DriveRules.Pick(drives, chosen, systemRoot);
        }

        if (DiskRules.Root(chosen) is { } root)
        {
            return DriveRules.Pick(drives, root, systemRoot);
        }

        return DriveRules.OfGroup(drives, kind).FirstOrDefault();
    }
}
