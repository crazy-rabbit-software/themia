using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-4650] What kind of drive Windows says a letter is (<c>GetDriveTypeW</c>), as a closed set.</summary>
public enum VolumeKind
{
    Unknown = 0,
    Fixed = 1,
    Removable = 2,
    Optical = 3,
    Network = 4,
    RamDisk = 5,
}

/// <summary>
/// [S-15165] The shell's stock icon of a kind of drive (its SIID, the host's): what a drive that is not this PC's (a preview's
/// mapped share, stick or games disk) is drawn with, the same on every PC and every run.
/// </summary>
public enum DriveStockIcon
{
    Fixed = 1,
    Removable = 2,
    Optical = 3,
    Network = 4,
    NetworkDisconnected = 5,
    RamDisk = 6,
}

/// <summary>[S-16650] The kinds of drive the device widgets are of: This PC's groups (a widget of each, and a list of each).</summary>
[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<DriveGroup>))]
public enum DriveGroup
{
    /// <summary>The PC's own disks: a fixed disk inside it, a RAM disk, a disc in its drive.</summary>
    Local = 0,

    /// <summary>What is plugged in: a USB stick or card, an external disk on a bus that comes and goes.</summary>
    External = 1,

    /// <summary>A mapped network drive.</summary>
    Network = 2,
}

/// <summary>[S-4650] Whether a drive can be read right now.</summary>
public enum DriveState
{
    /// <summary>Mounted and answering: its space is known.</summary>
    Ready = 0,

    /// <summary>A reader with nothing in it (an empty card slot, a disc drive with no disc).</summary>
    NoMedia = 1,

    /// <summary>A network drive whose first answer is still out on a worker: neither there nor disconnected yet.</summary>
    Pending = 2,

    /// <summary>A mapped network drive Windows remembers but cannot reach: Explorer's red X.</summary>
    Disconnected = 3,

    /// <summary>A drive a widget names that is not on the machine now.</summary>
    Missing = 4,
}

/// <summary>
/// [S-4650] One drive as the last walk saw it.
/// </summary>
/// <param name="Root">Its root, <c>C:\</c>.</param>
/// <param name="Kind">What Windows says it is.</param>
/// <param name="State">Whether it can be read now.</param>
/// <param name="Label">The volume label ("System"), or empty.</param>
/// <param name="FileSystem">"NTFS", "exFAT", or empty when not known.</param>
/// <param name="Total">Its size in bytes (to this user, quotas included); 0 when not known.</param>
/// <param name="Free">What this user can still write, in bytes.</param>
/// <param name="Share">For a mapped drive, the share it is mapped to (<c>\\server\share</c>); empty otherwise.</param>
/// <param name="Hotplug">An external disk on a bus that comes and goes (USB, SD, FireWire) though Windows calls it fixed.</param>
public sealed record DriveEntry(
    string Root,
    VolumeKind Kind,
    DriveState State,
    string Label = "",
    string FileSystem = "",
    ulong Total = 0,
    ulong Free = 0,
    string Share = "",
    bool Hotplug = false)
{
    public bool Known => State == DriveState.Ready && Total > 0;

    public ulong Used => Total > Free ? Total - Free : 0;

    /// <summary>The share used, 0..1, or null when not known.</summary>
    public double? UsedFraction => Known ? (double)Used / Total : null;

    /// <summary>"C:".</summary>
    public string Letter => DiskRules.Instance(Root);
}

/// <summary>
/// [S-4650]..[S-4656] How a drive is named, described and picked, and which drives are removable:
/// pure, so the rules are tested without a disk or a network (after Karpo's <c>DriveTargets</c> and
/// <c>DriveWatch</c>). Explorer is the reference for every word: a drive is called what This PC
/// calls it, and a mapped share it cannot reach is a "Disconnected network drive".
/// </summary>
public static class DriveRules
{
    /// <summary>
    /// [S-15165] The stock icon a drive of <paramref name="drive"/>'s kind and state is drawn with: Explorer's red X on a mapped
    /// share it cannot reach; none for a drive of no known kind (one that is not there draws no icon, as the shell gives none).
    /// </summary>
    public static DriveStockIcon? StockIcon(DriveEntry drive)
    {
        ArgumentNullException.ThrowIfNull(drive);
        return drive.Kind switch
        {
            VolumeKind.Fixed when drive.Hotplug => DriveStockIcon.Removable,
            VolumeKind.Fixed => DriveStockIcon.Fixed,
            VolumeKind.Removable => DriveStockIcon.Removable,
            VolumeKind.Optical => DriveStockIcon.Optical,
            VolumeKind.Network => drive.State == DriveState.Disconnected ? DriveStockIcon.NetworkDisconnected : DriveStockIcon.Network,
            VolumeKind.RamDisk => DriveStockIcon.RamDisk,
            _ => null,
        };
    }

    /// <summary>
    /// [S-11026] [S-14604] A drive's facts as a sheet its metrics read (<see cref="MetricRules.Pick"/>): used, free and
    /// capacity while the drive has figures, its file system where Windows names one, and its type ("--" for a drive that is
    /// gone). A drive without figures says why in the note (<see cref="SpaceLine"/>: "Not connected"), each fact it lacks
    /// "--" with that reason under it.
    /// </summary>
    public static DetailSheet Sheet(Locale locale, DriveEntry drive)
    {
        ArgumentNullException.ThrowIfNull(drive);
        var facts = new List<DetailFact>(5);
        if (drive.UsedFraction is not null)
        {
            facts.Add(new(Strings.Get(locale, Str.Details_Drive_Used), Formatting.Bytes(locale, drive.Used), Key: "used", Number: drive.Used));
            facts.Add(new(Strings.Get(locale, Str.Details_Drive_Free), Formatting.Bytes(locale, drive.Free), Key: "free", Number: drive.Free));
            facts.Add(new(Strings.Get(locale, Str.Details_Drive_Capacity), Formatting.Bytes(locale, drive.Total), Key: "capacity", Number: drive.Total));
        }

        if (drive.FileSystem.Length > 0)
        {
            facts.Add(new(Strings.Get(locale, Str.Details_Drive_FileSystem), drive.FileSystem, Key: "fileSystem"));
        }

        // [S-14670] A drive that is gone has no type to say (WR-48: "--", never a made-up "Local Disk"); a drive without
        // figures says why on every fact it cannot give (WR-10).
        facts.Add(drive.State == DriveState.Missing
            ? DetailFact.Unavailable(Strings.Get(locale, Str.Details_Drive_Type)) with { Key = "type" }
            : new(Strings.Get(locale, Str.Details_Drive_Type), Description(locale, drive), Key: "type"));
        return new DetailSheet(null, null, facts, [], Note: drive.UsedFraction is null ? SpaceLine(locale, drive) : null);
    }

    /// <summary>WNetGetConnectionW's ERROR_CONNECTION_UNAVAIL: a connection Windows remembers but has not made.</summary>
    public const uint ConnectionUnavailable = 1201;

    /// <summary>[S-4651] What Explorer calls a drive without a label, by kind.</summary>
    public static string PlainLabel(Locale locale, VolumeKind kind) => Strings.Get(locale, kind switch
    {
        VolumeKind.Removable => Str.WidgetsB_Disk_UsbDrive,
        VolumeKind.Optical => Str.Drives_Label_Cd,
        VolumeKind.Network => Str.Drives_Label_Network,
        VolumeKind.RamDisk => Str.Drives_Label_Ram,
        _ => Str.WidgetsB_Disk_LocalDisk,
    });

    /// <summary>[S-4651] "share (\\server)" for a drive mapped to \\server\share, as Explorer names it; the share itself where it has no server part.</summary>
    public static string ShareLabel(string share)
    {
        var trimmed = (share ?? string.Empty).TrimEnd('\\');
        var cut = trimmed.LastIndexOf('\\');
        return cut > 2 && cut < trimmed.Length - 1 ? $"{trimmed[(cut + 1)..]} ({trimmed[..cut]})" : trimmed;
    }

    /// <summary>[S-4651] The drive's name as This PC shows it: "System (C:)", "USB Drive (E:)", "media (\\nas) (Z:)".</summary>
    public static string Title(Locale locale, DriveEntry drive)
    {
        ArgumentNullException.ThrowIfNull(drive);
        var name = drive.Label.Trim();

        if (name.Length == 0 && drive.Kind == VolumeKind.Network && drive.Share.Length > 0)
        {
            name = ShareLabel(drive.Share);
        }

        if (name.Length == 0)
        {
            name = PlainLabel(locale, drive.Kind);
        }

        return Strings.Format(locale, Str.WidgetsB_Disk_Title, ("name", name), ("letter", drive.Letter));
    }

    /// <summary>
    /// [S-4652] The kind as Explorer's Type column says it, with the file system after it where known:
    /// "Local Disk · NTFS", "Removable Disk · exFAT", "Network Drive", "Disconnected network drive".
    /// </summary>
    public static string Description(Locale locale, DriveEntry drive)
    {
        ArgumentNullException.ThrowIfNull(drive);

        var type = drive.State == DriveState.Disconnected
            ? Strings.Get(locale, Str.Drives_Type_Disconnected)
            : Strings.Get(locale, drive.Kind switch
            {
                VolumeKind.Removable => Str.Drives_Type_Removable,
                VolumeKind.Optical => Str.Drives_Type_Optical,
                VolumeKind.Network => Str.Drives_Type_Network,
                VolumeKind.RamDisk => Str.Drives_Label_Ram,
                _ => Str.WidgetsB_Disk_LocalDisk,
            });

        return drive.FileSystem.Length > 0 && drive.State == DriveState.Ready ? $"{type} · {drive.FileSystem}" : type;
    }

    /// <summary>
    /// [S-4653] The line under the bar: "419 GB free of 931 GB"; or why there are no figures —
    /// "No disc", "Connecting…", "Disconnected", "Not connected".
    /// </summary>
    public static string SpaceLine(Locale locale, DriveEntry drive)
    {
        ArgumentNullException.ThrowIfNull(drive);

        return drive.State switch
        {
            DriveState.Ready when drive.Total > 0 => Strings.Format(locale, Str.Details_Disk_FreeOf,
                ("free", Formatting.Bytes(locale, drive.Free)),
                ("total", Formatting.Bytes(locale, drive.Total))),
            DriveState.NoMedia => Strings.Get(locale, Str.Drives_NoMedia),
            DriveState.Pending => Strings.Get(locale, Str.Drives_Pending),
            DriveState.Disconnected => Strings.Get(locale, Str.Drives_Disconnected),
            _ => Strings.Get(locale, Str.Details_Disk_NotConnected),
        };
    }

    /// <summary>[S-4653] The bar's colour: a load (caution from 70 %, critical from 90 %), as Explorer turns a nearly full drive red.</summary>
    public static MeterPressure Pressure(DriveEntry drive) =>
        drive?.UsedFraction is { } used ? MeterPressures.For(PressureScale.Usage, used) : MeterPressure.Normal;

    /// <summary>
    /// [S-4653] The bar's or ring's role ([S-6717]): the accent, Caution from 70 %, Critical from 90 %;
    /// only the chart takes it, never the figure.
    /// </summary>
    public static ColourRole Role(DriveEntry drive) => MeterPlan.Role(Pressure(drive), absent: false);

    /// <summary>[S-4657] The kind's glyph: what a drive wears until the shell's picture is in, and always for a share.</summary>
    public static string Glyph(DriveEntry drive) => drive?.Kind switch
    {
        VolumeKind.Network => Glyphs.NetworkDrive,
        VolumeKind.Removable => Glyphs.Usb,
        VolumeKind.Optical => Glyphs.Disc,
        _ => Glyphs.Disk,
    };

    /// <summary>
    /// [S-4654] A network drive's state from what <c>WNetGetConnectionW</c> said of it and whether its
    /// space could be read: a connection Windows remembers but has not made is disconnected, and
    /// <paramref name="space"/> is never asked — reading the share would try to reconnect, which
    /// Explorer leaves to the person opening the drive. Any other is there when its space reads.
    /// </summary>
    public static DriveState NetworkState(uint status, Func<bool> space)
    {
        ArgumentNullException.ThrowIfNull(space);
        return status == ConnectionUnavailable ? DriveState.Disconnected : space() ? DriveState.Ready : DriveState.Disconnected;
    }

    /// <summary>
    /// [S-16650] The kind a drive is a widget of: a removable drive or a hot-plug fixed disk is a USB stick (as Removable
    /// drives had it, [S-4660]), a mapped share a network drive, every other (a fixed disk, a RAM disk, a disc) the PC's own.
    /// </summary>
    public static DriveGroup Group(DriveEntry drive)
    {
        ArgumentNullException.ThrowIfNull(drive);
        return drive.Kind switch
        {
            VolumeKind.Removable => DriveGroup.External,
            VolumeKind.Fixed when drive.Hotplug => DriveGroup.External,
            VolumeKind.Network => DriveGroup.Network,
            _ => DriveGroup.Local,
        };
    }

    /// <summary>
    /// [S-16650] The drives of <paramref name="group"/> in a walk, by letter: an empty reader left out, as Explorer hides
    /// empty drives.
    /// </summary>
    public static IReadOnlyList<DriveEntry> OfGroup(IEnumerable<DriveEntry> drives, DriveGroup group)
        => [.. (drives ?? []).Where(d => d.State != DriveState.NoMedia && Group(d) == group).OrderBy(d => d.Root, StringComparer.OrdinalIgnoreCase)];

    /// <summary>
    /// [S-4660] Whether a drive belongs on the removable devices list: a stick or a card (removable), a
    /// disc in its drive (optical), or an external disk on a bus that comes and goes. An empty reader
    /// is left out, as Explorer hides empty drives by default.
    /// </summary>
    public static bool IsRemovable(DriveEntry drive) =>
        drive is not null
        && drive.State == DriveState.Ready
        && (drive.Kind is VolumeKind.Removable or VolumeKind.Optical || (drive.Kind == VolumeKind.Fixed && drive.Hotplug));

    /// <summary>[S-4660] The removable devices in <paramref name="drives"/>, by letter.</summary>
    public static IReadOnlyList<DriveEntry> Removables(IEnumerable<DriveEntry> drives) =>
        [.. (drives ?? []).Where(IsRemovable).OrderBy(d => d.Root, StringComparer.OrdinalIgnoreCase)];

    /// <summary>
    /// [S-4655] The local volumes of a walk, as the disk meter lists them: the fixed and
    /// removable drives that are there (not an empty reader, a disc, a share or a RAM disk), in walk order.
    /// </summary>
    public static IReadOnlyList<DiskVolume> LocalVolumes(IEnumerable<DriveEntry> drives) =>
        [.. (drives ?? [])
            .Where(d => d.State == DriveState.Ready && d.Kind is VolumeKind.Fixed or VolumeKind.Removable)
            .Select(d => new DiskVolume(d.Root, d.Label, d.Kind == VolumeKind.Removable))];

    /// <summary>
    /// [S-4670] The drive a Drive widget shows: <paramref name="root"/>'s (empty: the system drive,
    /// <paramref name="systemRoot"/>), else a <see cref="DriveState.Missing"/> one at that letter, so
    /// the widget keeps its place and says it is not connected.
    /// </summary>
    public static DriveEntry Pick(IEnumerable<DriveEntry> drives, string? root, string systemRoot)
    {
        var wanted = DiskRules.Root(root) ?? DiskRules.Root(systemRoot) ?? "C:\\";

        foreach (var drive in drives ?? [])
        {
            if (string.Equals(drive.Root, wanted, StringComparison.OrdinalIgnoreCase))
            {
                return drive;
            }
        }

        return new DriveEntry(wanted, VolumeKind.Unknown, DriveState.Missing);
    }

    /// <summary>
    /// [S-4656] Whether two walks show the same thing, so a read that changed nothing redraws nothing.
    /// Free space is compared to the megabyte: a log file growing does not repaint every drive widget.
    /// </summary>
    public static bool SameAs(IReadOnlyList<DriveEntry> a, IReadOnlyList<DriveEntry> b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);

        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            var (x, y) = (a[i], b[i]);
            if (x with { Free = x.Free >> 20 } != y with { Free = y.Free >> 20 })
            {
                return false;
            }
        }

        return true;
    }
}
