using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Widget.RecycleBin;

/// <summary>
/// [S-21692] What the card can say of the bin, in words, before anything is drawn. A state word ("Empty", "Counting…") stands where
/// the size would: then <paramref name="Unit"/> and <paramref name="Count"/> are empty and <paramref name="Quiet"/> is set.
/// </summary>
/// <param name="Name">"Recycle Bin".</param>
/// <param name="Short">"Bin", for a card too small for the name.</param>
/// <param name="Value">The size's figure ("1.2").</param>
/// <param name="Unit">Its unit, the space before it included (" GB").</param>
/// <param name="Count">"37 items".</param>
/// <param name="Least">The size's figure in at most two digits, for the least boxes ("1.2", "0.6" for 640 MB), an empty bin's "0"; empty while it is not known.</param>
/// <param name="LeastUnit">Its unit (" GB").</param>
/// <param name="Cause">What the size comes from ("Lisbon offsite is half of it"), else the oldest; empty where the items are not known.</param>
/// <param name="Oldest">"Oldest from Nov 12"; empty where the items are not known.</param>
/// <param name="Rows">How many items there are to list.</param>
public sealed record BinWords(string Name, string Short, string Value, string Unit = "", string Count = "", string Least = "", string LeastUnit = "", string Cause = "", string Oldest = "", int Rows = 0, bool Quiet = false)
{
    /// <summary>The widest these become as the bin fills: a form is chosen by it, so none changes with the figure.</summary>
    public BinWidest Widest { get; init; } = new([], [], string.Empty);
}

/// <summary>[S-21694] The widest figures with their units, whole and for the least boxes, and the widest count; empty for a word in the size's place.</summary>
public sealed record BinWidest(IReadOnlyList<ReadoutText> Sizes, IReadOnlyList<ReadoutText> Leasts, string Count);

/// <summary>
/// [S-21692] [S-21693] The Recycle Bin's facts, pure: how much and how many, what makes it so large, which items are the largest and
/// which were deleted last.
/// </summary>
public static class BinFacts
{
    /// <summary>A megabyte, the widest unit's.</summary>
    private const double Mega = 1024 * 1024;

    /// <summary>The shares of the whole from which one item is "most", "half" and "a third" of it.</summary>
    public const double Most = 0.6, Half = 0.45, Third = 1.0 / 3;

    public static BinWords Words(Locale locale, RecycleBinState? state, IReadOnlyList<RecycleBinItem>? items, DateTimeOffset now)
    {
        var name = RecycleBinStr.WidgetsC_Location_RecycleBin.Text(locale);
        var small = RecycleBinStr.RecycleBin_Short.Text(locale);
        if (state is not { } bin)
        {
            return new BinWords(name, small, RecycleBinStr.RecycleBin_Counting.Text(locale), Quiet: true);
        }

        if (bin.IsEmpty)
        {
            return new BinWords(name, small, RecycleBinStr.RecycleBin_EmptyWord.Text(locale), Least: LocaleFormat.Integer(locale, 0), Quiet: true);
        }

        var size = ReadoutRules.Split(Formatting.Bytes(locale, bin.Bytes));
        var least = Least(locale, bin.Bytes);
        var known = items ?? [];
        var oldest = Oldest(locale, known, now);
        return new BinWords(
            name,
            small,
            size.Value,
            size.Unit,
            RecycleBinStr.RecycleBin_Items.Plural(locale, bin.Items),
            least.Value,
            least.Unit,
            Cause(locale, known, bin.Bytes) ?? oldest,
            oldest,
            known.Count)
        {
            Widest = Widest(locale),
        };
    }

    /// <summary>The widest of each unit: 1023 of it whole; two digits, and one with a decimal, in the least boxes.</summary>
    private static BinWidest Widest(Locale locale)
    {
        long[] units = [1024, 1024 * 1024, 1024L * 1024 * 1024];
        return new BinWidest(
            [.. units.Select(u => ReadoutRules.Split(Formatting.Bytes(locale, 1023 * u)))],
            [.. units.SelectMany(u => new[] { 99 * u, (long)(9.9 * u) }).Select(b => Least(locale, b))],
            RecycleBinStr.RecycleBin_Items.Plural(locale, 9999));
    }

    /// <summary>
    /// The size in at most two digits: three ("640 MB") are said in the next unit ("0.6 GB"), and the widest unit has whole ones ("5 MB"), so
    /// the unit stands beside the figure in 40 wide.
    /// </summary>
    private static ReadoutText Least(Locale locale, long bytes)
    {
        var unit = 1024d;
        while (bytes >= unit * 1024)
        {
            unit *= 1024;
        }

        // What rounds to three digits has three.
        var own = bytes < unit ? 1 : unit;
        if (bytes >= own * 99.5)
        {
            var next = own * 1024;
            return new ReadoutText(LocaleFormat.Number(locale, Math.Max(0.1, Math.Round(bytes / next, 1, MidpointRounding.AwayFromZero)), 1), ReadoutRules.Split(Formatting.Bytes(locale, next)).Unit);
        }

        var size = ReadoutRules.Split(Formatting.Bytes(locale, bytes));
        return own == Mega ? size with { Value = LocaleFormat.Integer(locale, (long)Math.Round(bytes / Mega)) } : size;
    }

    /// <summary>"Lisbon offsite is half of it", for the largest item from a third of the whole up; null where none is, or where the bin holds one item.</summary>
    public static string? Cause(Locale locale, IReadOnlyList<RecycleBinItem> items, long total)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count < 2)
        {
            return null;
        }

        // The records and the shell's sum are two readings: a share is never over the whole.
        var whole = Math.Max(total, items.Sum(i => (double)i.Size));
        var largest = Largest(items)[0];
        var share = whole > 0 ? largest.Size / whole : 0;
        RecycleBinStr? said = share >= Most ? RecycleBinStr.RecycleBin_Most
            : share >= Half ? RecycleBinStr.RecycleBin_Half
            : share >= Third ? RecycleBinStr.RecycleBin_Third
            : null;
        return said?.Format(locale, ("name", Name(largest)));
    }

    /// <summary>"Oldest from Nov 12", another year's with its year; empty for no items.</summary>
    public static string Oldest(Locale locale, IReadOnlyList<RecycleBinItem> items, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(items);
        return items.Count == 0 ? string.Empty : RecycleBinStr.RecycleBin_Oldest.Format(locale, ("date", Day(locale, items.Min(i => i.DeletedAt), now)));
    }

    /// <summary>The items, the largest first; alike, the one deleted last, then by name.</summary>
    public static IReadOnlyList<RecycleBinItem> Largest(IReadOnlyList<RecycleBinItem> items)
        => [.. items.OrderByDescending(i => i.Size).ThenByDescending(i => i.DeletedAt).ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase).ThenBy(i => i.Id, StringComparer.Ordinal)];

    /// <summary>The items, the one deleted last first; alike (one delete of several), the larger one, then by name.</summary>
    public static IReadOnlyList<RecycleBinItem> Latest(IReadOnlyList<RecycleBinItem> items)
        => [.. items.OrderByDescending(i => i.DeletedAt).ThenByDescending(i => i.Size).ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase).ThenBy(i => i.Id, StringComparer.Ordinal)];

    /// <summary>
    /// The two lists of a wide card, no item in both: the largest, as many as <paramref name="fit"/> its column and at most half of them
    /// all, and every other one by when it was deleted.
    /// </summary>
    public static (IReadOnlyList<RecycleBinItem> Largest, IReadOnlyList<RecycleBinItem> Last) Split(IReadOnlyList<RecycleBinItem> items, int fit)
    {
        ArgumentNullException.ThrowIfNull(items);
        var ordered = Largest(items);
        var count = Math.Min(Math.Max(1, fit), (items.Count + 1) / 2);
        return ([.. ordered.Take(count)], Latest([.. ordered.Skip(count)]));
    }

    /// <summary>An item's name without its extension, as every file list shows it: a folder's whole, and a name that is nothing but one (".gitignore").</summary>
    public static string Name(RecycleBinItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var bare = item.IsFolder ? item.Name : Path.GetFileNameWithoutExtension(item.Name);
        return bare.Length > 0 ? bare : item.Name;
    }

    /// <summary>An item without a recorded size says none: never "0 B".</summary>
    public static string Size(Locale locale, RecycleBinItem item) => item.Size > 0 ? Formatting.Bytes(locale, item.Size) : string.Empty;

    /// <summary>The day, another year's with its year.</summary>
    public static string Day(Locale locale, DateTimeOffset at, DateTimeOffset now)
    {
        var local = at.ToOffset(now.Offset);
        return LocaleFormat.Date(locale, DateOnly.FromDateTime(local.DateTime), local.Year == now.Year ? DateStyle.MonthDayShort : DateStyle.Medium);
    }
}
