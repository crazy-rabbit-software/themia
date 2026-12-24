using Themia.App.Services.SystemData;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Readings;
using Themia.Widget.Disk;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-21414] What a disk widget shows of a drive: both directions (<c>disk</c>), its reads or its writes.</summary>
public enum DiskRole
{
    Both,
    Read,
    Write,
}

/// <summary>[S-21415] One drive beside the shown one, with its rates now.</summary>
/// <param name="Name">As Explorer names it, "Data (D:)".</param>
internal readonly record struct DiskOther(string Name, DiskRates Rates);

/// <summary>[S-21414] What the disk widgets read of the hub, before any words: the drive, its rates now, each direction's span.</summary>
/// <param name="Letter">"C:"; null for every drive together.</param>
/// <param name="Label">The drive's label ("System"); every drive together: that.</param>
/// <param name="Now">The rates; null without a reading.</param>
internal sealed record DiskShown(string? Letter, string Label, DiskRates? Now, MeterSpan Read, MeterSpan Write)
{
    /// <summary>The PC's other drives, or each drive where every one is shown together, in Windows' order: they never change places by the second.</summary>
    public IReadOnlyList<DiskOther> Others { get; init; } = [];

    /// <summary>Why there is no reading, where the hub says so; null while the first is still out.</summary>
    public string? Reason { get; init; }
}

/// <summary>
/// [S-21414] [S-21415] A drive's activity as the system meters' facts (<see cref="MeterFacts"/>): the reads and the writes, each with its own
/// rate, average, amount, peak and scale, never their sum; or one of the two, with the other's rate as a row. Pure.
/// </summary>
internal static class DiskCard
{
    /// <summary>[S-21416] The least a graph's top stands for: Windows' own murmur stays a line at the foot (<see cref="DiskRules.ChartFloor"/>).</summary>
    public const double Floor = DiskRules.ChartFloor;

    public static MeterFacts Of(Locale locale, DiskRole role, DiskShown shown, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var facts = role == DiskRole.Both ? Both(locale, shown, now) : One(locale, role, shown, now);
        return facts with { Tooltip = Tooltip(locale, facts.Title, shown) };
    }

    // ---- what is read -------------------------------------------------------------------------------

    /// <summary>
    /// [S-15166] <paramref name="role"/>'s rate in a point of the drive's series, which holds the total and the writes: the reads are the one less
    /// the other, never under 0. A point without its writes is a gap.
    /// </summary>
    public static double RateIn(DiskRole role, SeriesPoint point)
    {
        if (!double.IsFinite(point.First) || !double.IsFinite(point.Second))
        {
            return double.NaN;
        }

        var write = Math.Max(0, point.Second);
        return role == DiskRole.Write ? write : Math.Max(0, point.First - write);
    }

    /// <summary>What the drive is called besides its letter: its label as it is ("System"); every drive together says so.</summary>
    public static string Label(Locale locale, string? letter, DiskSnapshot? snapshot)
        => letter is null ? Strings.Get(locale, Str.WidgetsB_Disk_AllDrives)
            : (snapshot?.Volumes ?? []).Where(v => Same(DiskRules.Instance(v.Root), letter)).Select(v => v.Label.Trim()).FirstOrDefault() ?? string.Empty;

    /// <summary>[S-21415] Every drive Windows lists and the counters read but <paramref name="letter"/>'s, in Windows' order.</summary>
    public static IReadOnlyList<DiskOther> Others(Locale locale, string? letter, DiskSnapshot? snapshot)
        => snapshot?.Activity?.Rates is not { } rates ? []
            : [.. from volume in snapshot.Volumes
                  where !Same(DiskRules.Instance(volume.Root), letter)
                  let read = DiskRules.RatesFor(volume.Root, rates)
                  where read is not null
                  select new DiskOther(DiskRules.Title(locale, volume), read.Value)];

    private static bool Same(string drive, string? letter) => string.Equals(drive, letter, StringComparison.OrdinalIgnoreCase);

    // ---- the names ----------------------------------------------------------------------------------

    /// <summary>[S-21413] "Disk (C:)", "Disk read (C:)": the kind and its drive; every drive together the kind alone.</summary>
    public static string Title(Locale locale, DiskRole role, string? letter) => ReadingTexts.Title(locale, KindName(locale, role), letter);

    /// <summary>[S-21413] The title's shorter wordings: "Read (C:)", "Read"; of both directions "Disk".</summary>
    public static IReadOnlyList<string> ShortTitles(Locale locale, DiskRole role, string? letter)
    {
        var word = role == DiskRole.Both ? KindName(locale, role) : Word(locale, role);
        return letter is null || role == DiskRole.Both ? [word] : [ReadingTexts.Title(locale, word, letter), word];
    }

    private static string KindName(Locale locale, DiskRole role) => (role switch
    {
        DiskRole.Read => DiskStr.WidgetsA_Catalog_DiskRead_Label,
        DiskRole.Write => DiskStr.WidgetsA_Catalog_DiskWrite_Label,
        _ => DiskStr.WidgetsA_Catalog_Disk_Label,
    }).Text(locale);

    private static string Word(Locale locale, DiskRole role) => Strings.Get(locale, role == DiskRole.Read ? Str.Details_Disk_Read : Str.Details_Disk_Write);

    // ---- both directions ----------------------------------------------------------------------------

    private static MeterFacts Both(Locale locale, DiskShown shown, DateTimeOffset now)
    {
        var bare = Named(locale, DiskRole.Both, shown);
        return shown.Now is null ? bare : bare with
        {
            Directions = [Direction(locale, DiskRole.Read, shown, now), Direction(locale, DiskRole.Write, shown, now)],
            OthersTitle = (shown.Letter is null ? DiskStr.Disk_ByDrive : DiskStr.Disk_OtherDrives).Text(locale),
            LegendStart = MeterWords.Legend(locale, shown.Read),
        };
    }

    private static MeterDirection Direction(Locale locale, DiskRole role, DiskShown shown, DateTimeOffset now)
    {
        var span = SpanOf(role, shown);
        var rate = Rate(role, shown.Now!.Value);
        var word = Word(locale, role);
        var direction = new MeterDirection(word, (role == DiskRole.Read ? DiskStr.Disk_ReadMark : DiskStr.Disk_WriteMark).Text(locale), rate, MeterWords.RateFigure(locale, rate))
        {
            Contexts = MeterWords.Direction(locale, span, word, MeterWords.Rate(locale, span.Highest), MeterWords.RateHeld(locale)),
            Others = [.. shown.Others.Select(o => MeterRow.Thing(o.Name, MeterWords.Rate(locale, Rate(role, o.Rates))) with { Held = MeterWords.RateHeld(locale) })],
        };
        if (!span.HasReadings)
        {
            return direction;
        }

        return direction with
        {
            Rows =
            [
                MeterRow.Of((role == DiskRole.Read ? DiskStr.Disk_ReadRow : DiskStr.Disk_WrittenRow).Text(locale), MeterWords.Amount(locale, span.Moved)) with { Held = MeterWords.AmountHeld(locale) },
                MeterWords.AverageRow(locale, MeterWords.Rate(locale, span.Average), MeterWords.RateHeld(locale)),
            ],
            Plot = new MeterPlot(span) { Floor = Floor },
            PeakAt = MeterWords.PeakAt(locale, span, now),
        };
    }

    // ---- one direction ------------------------------------------------------------------------------

    private static MeterFacts One(Locale locale, DiskRole role, DiskShown shown, DateTimeOffset now)
    {
        var bare = Named(locale, role, shown);
        if (shown.Now is not { } rates)
        {
            return bare;
        }

        var span = SpanOf(role, shown);
        var rate = Rate(role, rates);
        var facts = bare with { Figure = MeterWords.RateFigure(locale, rate), Bare = false, Contexts = [] };
        if (!span.HasReadings)
        {
            return facts;
        }

        // At rest what was moved stands back: how long it has been still is what the 0 means.
        var amount = new MeterWording(MeterWords.Amount(locale, span.Moved), MeterWords.AmountHeld(locale));
        var moved = new MeterWording(Moved(locale, role, amount.Text), Moved(locale, role, amount.Held));
        var held = MeterWords.RateHeld(locale);
        var peak = MeterWords.Peak(locale, MeterWords.Rate(locale, span.Highest), held);
        var other = role == DiskRole.Read ? DiskRole.Write : DiskRole.Read;
        return facts with
        {
            Contexts = MeterWords.During(locale, span, moved, amount),
            Instead = MeterWords.Quiet(locale, span),
            Asides = MeterWords.During(locale, span, peak),
            Plot = new MeterPlot(span) { Floor = Floor },
            LegendStart = MeterWords.Legend(locale, span),
            LegendEnds = MeterWords.LegendEnds(locale, span, peak, now),
            Rows =
            [
                MeterWords.AverageRow(locale, MeterWords.Rate(locale, span.Average), held),
                MeterRow.Of((other == DiskRole.Read ? DiskStr.Disk_ReadingNow : DiskStr.Disk_WritingNow).Text(locale), MeterWords.Rate(locale, Rate(other, rates)), (other == DiskRole.Read ? DiskStr.Disk_Reading : DiskStr.Disk_Writing).Text(locale)) with { Held = held },
                .. shown.Others.Select(o => MeterRow.Of(
                    (role == DiskRole.Read ? DiskStr.Disk_OtherReading : DiskStr.Disk_OtherWriting).Format(locale, ("drive", o.Name)),
                    MeterWords.Rate(locale, Rate(role, o.Rates)),
                    o.Name) with { Held = held }),
            ],
        };
    }

    // ---- shared -------------------------------------------------------------------------------------

    /// <summary>[S-21417] The card without a rate: its name, "--" and why: the hub's own reason, else that the first reading is still out.</summary>
    private static MeterFacts Named(Locale locale, DiskRole role, DiskShown shown) => new(Title(locale, role, shown.Letter), new MeterWord(MetricRules.Default))
    {
        ShortTitles = ShortTitles(locale, role, shown.Letter),
        Bare = shown.Now is null,
        Contexts = shown.Now is not null ? [] : shown.Reason is { Length: > 0 } reason ? [reason] : [Strings.Get(locale, Str.Readings_Waiting)],
    };

    private static MeterSpan SpanOf(DiskRole role, DiskShown shown) => role == DiskRole.Read ? shown.Read : shown.Write;

    private static double Rate(DiskRole role, DiskRates rates) => role == DiskRole.Read ? rates.Read : rates.Write;

    private static string Moved(Locale locale, DiskRole role, string size) => (role == DiskRole.Read ? DiskStr.Disk_MovedRead : DiskStr.Disk_MovedWritten).Format(locale, ("size", size));

    /// <summary>The name, the drive's own name and both rates, or why there are none.</summary>
    private static string Tooltip(Locale locale, string title, DiskShown shown) => shown.Now is { } rates
        ? ReadingTexts.Values(title, shown.Label, $"{Word(locale, DiskRole.Read)} {MeterWords.Rate(locale, rates.Read)}", $"{Word(locale, DiskRole.Write)} {MeterWords.Rate(locale, rates.Write)}")
        : ReadingTexts.Values(title, shown.Reason ?? Strings.Get(locale, Str.Readings_Waiting));
}
