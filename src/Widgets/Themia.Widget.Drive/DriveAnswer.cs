using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Widget.Drive;

/// <summary>[S-21451] Another drive's room: its name, its letter for a narrow row, the share used and what is free.</summary>
public sealed record OtherDrive(string Name, string Letter, double Used, string Free, ColourRole? Warning);

/// <summary>
/// [S-21450] One drive's answer to "is it getting full?": what is free, of how much, what is used, and the free room of the PC's other fixed
/// drives. A drive without figures says why (<see cref="Why"/>) and nothing else. Pure.
/// </summary>
public sealed record DriveAnswer
{
    /// <summary>Its name as Explorer says it, letter included: "System (C:)".</summary>
    public required string Title { get; init; }

    /// <summary>The name where that has no room: "C:".</summary>
    public required string ShortTitle { get; init; }

    /// <summary>The used share as it reads, 0..1 in whole percents; null without figures.</summary>
    public double? Used { get; init; }

    /// <summary>The used share: "55%"; "--" without figures.</summary>
    public string Share { get; init; } = "--";

    /// <summary>What is free and its unit: "419 GB"; empty without figures.</summary>
    public string Free { get; init; } = string.Empty;

    /// <summary>"419 GB free".</summary>
    public string Lead { get; init; } = "--";

    /// <summary>Under the short lead "419 GB": "free, 55% used", the same as what is free "45% free" (a share there always says whose it is), "free".</summary>
    public IReadOnlyList<string> Under { get; init; } = [];

    /// <summary>"of 931 GB".</summary>
    public string Whole { get; init; } = string.Empty;

    /// <summary>"512 GB used".</summary>
    public string Taken { get; init; } = string.Empty;

    /// <summary>Why there are no figures, the longest wording first; empty with figures.</summary>
    public IReadOnlyList<string> Why { get; init; } = [];

    /// <summary>
    /// [S-21450] The colour of the leading figure and of the track's filled part: Caution and Critical from the one pressure rule
    /// (<see cref="DriveRules.Pressure"/>); null while there is room: the figure in the text's own colour, the track in the accent.
    /// </summary>
    public ColourRole? Warning { get; init; }

    /// <summary>[S-21451] The other fixed drives, the fullest first; none on a PC with one drive, or for a drive without figures.</summary>
    public IReadOnlyList<OtherDrive> Others { get; init; } = [];

    /// <summary>[S-21450] Before the host's first walk: the drive the widget names by its letter (none named: the widget's own name), and that it is read.</summary>
    public static DriveAnswer Reading(Locale locale, OneDriveKind kind, string root)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var name = DiskRules.Root(root) is { } named ? named[..2] : kind.Label.Text(locale);
        return new() { Title = name, ShortTitle = name, Why = [Strings.Get(locale, Str.Common_Loading)] };
    }

    /// <summary>The answer for <paramref name="drive"/>; null: none of the widget's kind is there.</summary>
    /// <param name="drives">Every drive of the host's walk.</param>
    public static DriveAnswer Of(Locale locale, OneDriveKind kind, DriveEntry? drive, IReadOnlyList<DriveEntry> drives)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(drives);
        if (drive is null)
        {
            var name = kind.Label.Text(locale);
            return new() { Title = name, ShortTitle = name, Why = [kind.Nothing(locale)] };
        }

        // A drive that is not there has no name Windows could tell: its letter is what is known of it.
        var title = drive.State == DriveState.Missing ? drive.Letter : DriveRules.Title(locale, drive);
        if (drive.UsedFraction is not { } used)
        {
            var why = DriveRules.SpaceLine(locale, drive);
            return new()
            {
                Title = title,
                ShortTitle = drive.Letter,
                Why = drive.State == DriveState.Disconnected ? [DriveRules.Description(locale, drive), why] : [why],
            };
        }

        var share = MeterPressures.AsRead(used);
        var percent = LocaleFormat.Percent(locale, share * 100);
        var free = Space(locale, drive.Free);
        return new()
        {
            Title = title,
            ShortTitle = drive.Letter,
            Used = share,
            Share = percent,
            Free = free,
            Lead = DriveStr.Drive_Lead_Free.Format(locale, ("space", free)),
            Under = [DriveStr.Drive_Under_FreeUsed.Format(locale, ("percent", percent)), DriveStr.Drive_Under_Free.Format(locale, ("percent", LocaleFormat.Percent(locale, (1 - share) * 100))), DriveStr.Drive_Under_FreeAlone.Text(locale)],
            Whole = DriveStr.Drive_Context_Of.Format(locale, ("space", Space(locale, drive.Total))),
            Taken = DriveStr.Drive_Context_Used.Format(locale, ("space", Space(locale, drive.Used))),
            Warning = WarningOf(drive),
            Others = OthersOf(locale, drive, drives),
        };
    }

    /// <summary>
    /// [S-21451] The fixed drives of the walk that can be read, without <paramref name="drive"/> itself, the fullest first (alike: by letter). A
    /// stick, a card, a disc and a network share come and go or are not this PC's room.
    /// </summary>
    private static IReadOnlyList<OtherDrive> OthersOf(Locale locale, DriveEntry drive, IReadOnlyList<DriveEntry> drives) =>
    [
        .. drives
            .Where(d => d is { Kind: VolumeKind.Fixed, Known: true } && !string.Equals(d.Root, drive.Root, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(d => d.UsedFraction)
            .ThenBy(d => d.Root, StringComparer.OrdinalIgnoreCase)
            .Select(d => new OtherDrive(DriveRules.Title(locale, d), d.Letter, MeterPressures.AsRead(d.UsedFraction ?? 0), Space(locale, d.Free), WarningOf(d))),
    ];

    private static ColourRole? WarningOf(DriveEntry drive) => DriveRules.Pressure(drive) == MeterPressure.Normal ? null : DriveRules.Role(drive);

    /// <summary>
    /// [S-21450] A drive's room as it is said: from 1000 of a unit in the next one ("1.0 TB", never "1000 GB"), so a figure never has four digits.
    /// </summary>
    public static string Space(Locale locale, ulong bytes)
    {
        const double Step = 1024;
        var unit = 1.0;
        while (bytes / unit >= Step)
        {
            unit *= Step;
        }

        return Formatting.Bytes(locale, Math.Round(bytes / unit) >= 1000 ? unit * Step : bytes);
    }
}
