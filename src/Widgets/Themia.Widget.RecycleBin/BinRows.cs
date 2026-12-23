using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.RecycleBin;

/// <summary>[S-21693] The bin's items as the shared list item's, Dense: the file's icon, two lines with two ends. Pure.</summary>
public static class BinRows
{
    /// <summary>The most rows a list has: a ranking, not the whole bin, which a click opens.</summary>
    public const int Most = 100;

    /// <summary>The size of the most digits a size is written with: a row's parts stand by it, not by today's.</summary>
    private const long WidestSize = 1023L * 1024 * 1024;

    /// <summary>What a list draws. Two lists are the card's two columns already, each read down; one takes the shared item's own columns.</summary>
    public static ItemShape Shape(bool two)
        => new(Lead: true, Subtitle: true, End: true, Bar: false, Note: false) { Flow = two ? ItemFlow.One : ItemFlow.Across };

    /// <summary>
    /// The card's lists: two (<paramref name="fit"/>, the rows the first begins) as <see cref="BinFacts.Split"/> parts them, or one with
    /// them all, the largest first (null).
    /// </summary>
    public static (IReadOnlyList<Item> Largest, IReadOnlyList<Item> Last) Of(Locale locale, IReadOnlyList<RecycleBinItem> items, int? fit, DateTimeOffset now)
    {
        var (largest, last) = fit is { } rows ? BinFacts.Split(items, rows) : (BinFacts.Largest(items), []);
        return ([.. largest.Take(Most).Select(i => Largest(locale, i, now))], [.. last.Take(Most).Select(i => Last(locale, i, now))]);
    }

    /// <summary>One of the largest: its size, the figure it is there for; under it where it was and when it went.</summary>
    public static Item Largest(Locale locale, RecycleBinItem item, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(item);
        var size = ReadoutRules.Split(BinFacts.Size(locale, item));
        return Row(locale, item, now, size.Value.Length > 0 ? ItemEnd.Reading(size.Value, size.Unit) with { Hold = Formatting.Bytes(locale, WidestSize) } : null, BinFacts.Day(locale, item.DeletedAt, now));
    }

    /// <summary>One of the last deleted: its age; under it where it was and its size.</summary>
    public static Item Last(Locale locale, RecycleBinItem item, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(item);
        return Row(locale, item, now, ItemEnd.Age(locale, item.DeletedAt, now), BinFacts.Size(locale, item));
    }

    private static Item Row(Locale locale, RecycleBinItem item, DateTimeOffset now, ItemEnd? end, string under)
    {
        var facts = ItemFact.Join(item.Folder, BinFacts.Size(locale, item), BinFacts.Day(locale, item.DeletedAt, now))?.Text;
        return new Item(
            item.Id,
            BinFacts.Name(item),
            new ItemLead(item.IsFolder ? Glyphs.Folder : Glyphs.File, Key: item.Id),
            End: end,
            Tooltip: string.Join(Environment.NewLine, new[] { item.Name, facts }.Where(t => !string.IsNullOrEmpty(t))))
        {
            Lines = new ItemLines { Lead = ItemLeadKind.Picture, KeepsLead = true, Second = new ItemLine(ItemFact.Of(item.Folder), ItemFact.Of(under)) },
        };
    }
}
