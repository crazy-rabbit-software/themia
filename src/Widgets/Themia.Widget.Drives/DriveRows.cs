using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.Drives;

/// <summary>
/// [S-22160]..[S-22165] What a drive says in a drive list, for each item size, a table's row and an icon's cell, and what stands
/// round the items: the title bar's phrase and the graph's course. Pure.
/// </summary>
public static class DriveRows
{
    /// <summary>[S-22161] A drive is read or written from here on (a tenth of a megabyte a second): Windows never leaves a disk quite alone.</summary>
    public const double BusyFrom = 0.1 * 1024 * 1024;

    /// <summary>[S-22163] A drive's parts, the end before the facts: a table's columns stand in this order until the user moves them.</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Lead, ItemPart.Title, ItemPart.End, ItemPart.Bar, ItemPart.Subtitle];

    /// <summary>[S-22160] The least a column of a Compact list is wide: its icon, a name, what is free and how full it is in every language.</summary>
    public const double CompactColumn = 380;

    /// <summary>
    /// [S-22160] How the items stand: a list with its graph (<paramref name="graph"/>) in one column at every width, as the graph stands under one only
    /// ([S-21605]) and a wider card never loses it; a Compact one without it splits only where each column still says what is free.
    /// </summary>
    public static ItemShape Shape(IReadOnlyCollection<ItemPart> hidden, ItemStyle style, bool graph)
        => DeviceItems.Shape(hidden) with { Flow = graph ? ItemFlow.One : ItemFlow.Across, ColumnLeast = style == ItemStyle.ColumnList ? CompactColumn : ItemLayout.ColumnLeast };

    /// <summary>
    /// [S-22160] [S-22161] <paramref name="drive"/> as an item of a list in <paramref name="style"/>: its picture, its name, how full it is in the load's
    /// colour, what is free of it and, at Regular and in a large cell, what it reads or writes now. A disc is full by nature and never warns. One
    /// without figures says what it is and why, without a bar.
    /// </summary>
    /// <param name="rates">What it reads and writes now; null: not known.</param>
    /// <param name="roomy">Whether it has room for more beside its space (<see cref="Roomy"/>): a Regular item what it does now, a Dense one its bar.</param>
    public static Item Of(Locale locale, DriveEntry drive, ItemStyle style, DiskRates? rates = null, IReadOnlyCollection<ItemPart>? hidden = null, bool roomy = true)
    {
        ArgumentNullException.ThrowIfNull(drive);
        var item = DeviceItems.Drive(locale, drive);
        if (drive.UsedFraction is not { } share)
        {
            var type = ItemFact.Of(TypeOf(locale, drive));
            var away = drive.State is DriveState.Disconnected or DriveState.Missing;
            return DeviceItems.Without(
                item with
                {
                    End = ItemEnd.Text(away ? Strings.Get(locale, Str.Details_Disk_NotConnected) : DriveRules.SpaceLine(locale, drive)),
                    Muted = away,
                    Facts = [.. new[] { type }.OfType<ItemFact>()],
                    Lines = new ItemLines { Lead = ItemLeadKind.Picture, Second = new ItemLine(type) },
                    Cells = Cells(locale, drive, null),
                },
                hidden);
        }

        var disc = drive.Kind == VolumeKind.Optical;
        var size = Formatting.Bytes(locale, drive.Total);

        // Its place is the widest it gets as the drive fills, so no part comes or goes with the figure.
        var fills = Fills(drive);
        var brief = disc
            ? new ItemFact(DrivesStr.Drives_Row_Disc.Format(locale, ("size", size))) { Uncut = true }
            : new ItemFact(Free(locale, drive)) { Uncut = true, Hold = Free(locale, fills) };
        ItemFact[] space = disc ? [brief, new ItemFact(size) { Uncut = true }] : [new ItemFact(DriveRules.SpaceLine(locale, drive)) { Hold = DriveRules.SpaceLine(locale, fills) }, brief];
        var activity = Activity(locale, rates) is { } now ? new ItemFact(now) { Hold = ActivityHeld(locale) } : null;
        var percent = Formatting.Percent(locale, share);

        // Without its bar the figure warns by itself.
        var barless = style == ItemStyle.DenseList && !roomy;
        var worded = Full(locale, percent);
        var widest = Full(locale, Formatting.Percent(locale, 1));
        var lines = style switch
        {
            ItemStyle.ColumnList => new ItemLines { Also = brief },
            ItemStyle.DenseList => new ItemLines { Second = new ItemLine(space) },
            _ => new ItemLines { Third = new ItemLine(space, roomy ? activity : null), Slim = new ItemLines { Lead = ItemLeadKind.Picture, Second = new ItemLine(space) } },
        };
        return DeviceItems.Without(
            item with
            {
                End = style == ItemStyle.List ? ItemEnd.Reading(worded.Value, worded.Unit) with { Hold = widest.Value + ReadoutRules.Behind(widest.Unit) } : barless ? ItemRows.EndOf(item with { Bar = Bar(item.Bar!) }, []) : item.End,
                Bar = barless ? null : Bar(item.Bar!),
                Facts = [.. new[] { brief, activity }.OfType<ItemFact>()],
                Lines = lines with { Lead = ItemLeadKind.Picture },
                Cells = Cells(locale, drive, rates),
            },
            hidden);

        ItemBar Bar(ItemBar bar) => disc ? bar with { Role = ColourRole.Accent } : bar;
    }

    /// <summary>
    /// [S-22187] Whether the items of a list of <paramref name="drives"/> in <paramref name="style"/>, each <paramref name="width"/> wide, have room for more beside their space
    /// (at Regular what the drives do now, at Dense the bar): only where the longest "419 GB free of 931 GB" stands whole beside it, so a wider item never
    /// says less. One answer for the whole list, by the width alone, whatever the drives do.
    /// </summary>
    public static bool Roomy(Locale locale, IEnumerable<DriveEntry> drives, ItemStyle style, double width, ItemMeasure measure, IReadOnlyCollection<ItemPart>? hidden = null)
    {
        var side = hidden?.Contains(ItemPart.Lead) == true ? 0 : ItemLeads.Side(ItemLeadKind.Picture, ItemDensities.Of(style));
        var beside = style switch
        {
            ItemStyle.List => FamilySpace.S2 + measure.Wide(ActivityHeld(locale), FamilyType.Caption),
            ItemStyle.DenseList when hidden?.Contains(ItemPart.Bar) != true => FamilySpace.ColumnGap + ItemRows.DenseBar(width),
            _ => 0,
        };
        var room = width - ItemLeads.TextStart(side) - FamilySpace.Inset - beside;
        return (drives ?? []).Where(d => d.UsedFraction is not null && d.Kind != VolumeKind.Optical).All(d =>
            measure.Of(new ItemFact(DriveRules.SpaceLine(locale, d)) { Hold = DriveRules.SpaceLine(locale, Fills(d)) }, FamilyType.Caption) <= room);
    }

    /// <summary>[S-22187] The width of one item of a list <paramref name="width"/> wide: its column's, a gap taken off for each two that stand apart.</summary>
    public static double ItemWidth(double width, ItemShape shape)
    {
        var columns = ItemLayout.Columns(width, shape.Flow, shape.ColumnLeast);
        return (width - ((columns - 1) * FamilySpace.ColumnGap)) / columns;
    }

    /// <summary>The free space with the most letters: 888 GB.</summary>
    private const ulong FreeWidest = 888UL << 30;

    /// <summary>The drive with the free space that takes the most room of all it can have.</summary>
    private static DriveEntry Fills(DriveEntry drive) => drive with { Free = Math.Min(drive.Total, FreeWidest) };

    private static string Free(Locale locale, DriveEntry drive) => DrivesStr.Drives_Row_Free.Format(locale, ("space", Formatting.Bytes(locale, drive.Free)));

    /// <summary>"95% full", its figure apart from the rest.</summary>
    private static MeterWord Full(Locale locale, string percent) => MeterWord.In(DrivesStr.Drives_Row_Full.Format(locale, ("percent", percent)), percent);

    /// <summary>[S-22161] "Reading 3.4 MB/s" or "Writing 3.1 MB/s", the larger of the two; null while the drive rests or its rates are not known.</summary>
    public static string? Activity(Locale locale, DiskRates? rates)
        => rates is not { } now || !(Math.Max(now.Read, now.Write) >= BusyFrom) ? null
            : now.Read >= now.Write ? DrivesStr.Drives_Row_Reading.Format(locale, ("rate", MeterWords.Rate(locale, now.Read)))
            : DrivesStr.Drives_Row_Writing.Format(locale, ("rate", MeterWords.Rate(locale, now.Write)));

    /// <summary>The widest its activity is written, whichever it does: what its place is measured by.</summary>
    public static string ActivityHeld(Locale locale)
    {
        var (reading, writing) = (DrivesStr.Drives_Row_Reading.Format(locale, ("rate", MeterWords.RateHeld(locale))), DrivesStr.Drives_Row_Writing.Format(locale, ("rate", MeterWords.RateHeld(locale))));
        return reading.Length >= writing.Length ? reading : writing;
    }

    /// <summary>[S-22163] A table's columns in the order they matter: Drive, Full with its bar, Free, Size, Read, Write, File system.</summary>
    /// <param name="counted">Windows counts what these drives read and write; it does not for network drives.</param>
    public static IReadOnlyList<ItemField> Fields(Locale locale, bool counted = true)
    {
        ItemField Rate(int cell, Str title) => new(ItemPart.Subtitle, cell, Strings.Get(locale, title), Right: true) { Hold = MeterWords.RateHeld(locale) };
        return
        [
            new(ItemPart.Title, Title: Strings.Get(locale, Str.Details_Disk_Drive)),
            new(ItemPart.End, Title: DrivesStr.Drives_Col_Full.Text(locale), Right: true) { Hold = Formatting.Percent(locale, 1) },
            new(ItemPart.Subtitle, 0, Strings.Get(locale, Str.Details_Drive_Free), Right: true),
            new(ItemPart.Subtitle, 1, DrivesStr.Drives_Col_Size.Text(locale), Right: true),
            .. counted ? [Rate(2, Str.Details_Disk_Read), Rate(3, Str.Details_Disk_Write)] : Array.Empty<ItemField>(),
            new(ItemPart.Subtitle, 4, Strings.Get(locale, Str.Details_Drive_FileSystem)),
        ];
    }

    /// <summary>[S-22162] Past 70 % the fullest first, then the rest by letter; the user's own order is laid over it.</summary>
    public static IReadOnlyList<DriveEntry> FullestFirst(IEnumerable<DriveEntry> drives)
        => [.. (drives ?? []).OrderByDescending(d => Reads(d) is { } percent && percent >= MeterPressures.UsageCaution ? percent : 0).ThenBy(d => d.Root, StringComparer.OrdinalIgnoreCase)];

    /// <summary>[S-22164] The title bar's phrase: how many of the drives shown are 90 % full or more ("1 almost full"), in the colour of what is wrong; none for none.</summary>
    public static ItemFact? Phrase(Locale locale, IEnumerable<DriveEntry> shown)
    {
        var full = AlmostFull(shown);
        return full == 0 ? null : ItemFact.Of(DrivesStr.Drives_Head_AlmostFull.Plural(locale, full), ColourRole.Critical);
    }

    /// <summary>[S-22164] What is left of the phrase in a narrow title bar: "1 full", never the number alone, which reads as one drive.</summary>
    public static ItemFact? PhraseBrief(Locale locale, IEnumerable<DriveEntry> shown)
    {
        var full = AlmostFull(shown);
        return full == 0 ? null : ItemFact.Of(DrivesStr.Drives_Head_Full.Plural(locale, full), ColourRole.Critical);
    }

    private static int AlmostFull(IEnumerable<DriveEntry>? shown) => (shown ?? []).Count(d => Reads(d) >= MeterPressures.UsageCritical);

    /// <summary>
    /// [S-22188] What the rolled-up bar says beside its title, longest first, and the same at the widest it can become: the trouble in its colour ("2 almost full",
    /// "2 full"), and where there is none the first drive that has a figure ("C: 419 GB free", "C: 55%"; a disc its size). Nothing for a list without one.
    /// </summary>
    /// <param name="shown">The drives shown, in the list's order.</param>
    public static (IReadOnlyList<IReadOnlyList<MeterRun>> Words, IReadOnlyList<IReadOnlyList<MeterRun>> Held) Rolled(Locale locale, IReadOnlyList<DriveEntry> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        if (Phrase(locale, shown) is { } trouble)
        {
            MeterRun[][] words = [.. new[] { trouble, PhraseBrief(locale, shown)! }.Select(w => new[] { new MeterRun(w.Text, MeterStep.CaptionStrong, ColourRole.Critical) })];
            return (words, words);
        }

        if ((shown.FirstOrDefault(d => Reads(d) is not null) ?? shown.FirstOrDefault(d => d.UsedFraction is not null)) is not { } drive)
        {
            return ([], []);
        }

        MeterRun[] Said(string figure) => [new(drive.Letter + " ", MeterStep.Caption, ColourRole.TextSecondary), new(figure, MeterStep.CaptionStrong, ColourRole.TextPrimary)];
        return drive.Kind == VolumeKind.Optical
            ? ([Said(Formatting.Bytes(locale, drive.Total))], [])
            : ([Said(Free(locale, drive)), Said(Formatting.Percent(locale, drive.UsedFraction!.Value))], [Said(Free(locale, Fills(drive))), Said(Formatting.Percent(locale, 1))]);
    }

    /// <summary>
    /// [S-22165] The last minute of all drives shown together: each point their reads and writes summed, <c>Second</c> the writes' part. A drive
    /// that came later is shorter and counts from where it starts.
    /// </summary>
    public static SeriesPoint[] Course(IReadOnlyList<SeriesPoint[]> drives)
    {
        ArgumentNullException.ThrowIfNull(drives);
        var sum = new SeriesPoint[drives.Select(d => d.Length).DefaultIfEmpty(0).Max()];
        Array.Fill(sum, new SeriesPoint(0, 0));
        foreach (var points in drives)
        {
            var late = sum.Length - points.Length;
            for (var i = 0; i < points.Length; i++)
            {
                var (at, point) = (sum[late + i], points[i]);
                sum[late + i] = new SeriesPoint(at.First + Known(point.First), at.Second + Known(point.Second));
            }
        }

        return sum;

        static double Known(double value) => double.IsFinite(value) ? value : 0;
    }

    /// <summary>The whole percent a drive reads; null for a disc and for one without figures: neither ever warns.</summary>
    private static double? Reads(DriveEntry drive)
        => drive.Kind != VolumeKind.Optical && drive.UsedFraction is { } share ? Math.Round(MeterPressures.AsRead(share) * 100) : null;

    /// <summary>What it is, without the reason it is not there: "Network Drive"; nothing for a drive of no known kind.</summary>
    private static string? TypeOf(Locale locale, DriveEntry drive)
        => drive.Kind == VolumeKind.Unknown ? null : DriveRules.Description(locale, drive.State == DriveState.Disconnected ? drive with { State = DriveState.Pending } : drive);

    /// <summary>[S-22163] A rate at rest is an empty place: its column keeps its width (<see cref="ItemField.Hold"/>), so nothing shifts.</summary>
    private static IReadOnlyList<ItemCell> Cells(Locale locale, DriveEntry drive, DiskRates? rates) =>
    [
        new(drive.Known && drive.Kind != VolumeKind.Optical ? Formatting.Bytes(locale, drive.Free) : string.Empty, End: true),
        new(drive.Known ? Formatting.Bytes(locale, drive.Total) : string.Empty, End: true),
        new(Moving(locale, rates?.Read), End: true),
        new(Moving(locale, rates?.Write), End: true),
        new(drive.State == DriveState.Ready ? drive.FileSystem : string.Empty),
    ];

    private static string Moving(Locale locale, double? rate) => rate >= MeterWords.AtRest ? MeterWords.Rate(locale, rate.Value) : string.Empty;
}
