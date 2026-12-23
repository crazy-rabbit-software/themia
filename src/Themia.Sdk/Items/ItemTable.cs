using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-16956] One column of a table: its part, where it starts in the row's inner width and how wide it is. [S-16976]
/// <paramref name="Cell"/>: the index of the item's <see cref="Item.Cells"/> it draws (-1: the part's own column).
/// </summary>
public readonly record struct ItemColumn(ItemPart Part, double X, double Width, int Cell = -1)
{
    public double Right => X + Width;
}

/// <summary>
/// [S-16945] [S-16956] [S-16590] A table's columns (owner, 2026-11-23: "there should also be a base style where this data is shown as a
/// table and not the list"; "the current weather forecast row view will be the new table view"): each part shown a column in
/// the parts' order, every row's the same, so a bar starts and ends at the same x on every row ("the temperature bars should
/// be aligned to each other"). The lead its glyph's 16, every text column its widest text, the bar what the row leaves and
/// never under its floor (a share of the row); with no bar the title takes what is left, so the end stands on the row's end.
/// Where the texts do not fit, the widest give way first, each held to one width (cut with its ellipsis), so a short one stays whole. The
/// family's column gap between two columns, the glyph gap after the lead. Pure.
/// </summary>
public static class ItemTable
{
    /// <summary>[S-725] A bar's share of the row and its cap: its floor where it shares the row with texts.</summary>
    public const double BarShare = 0.32, BarMost = 140;

    /// <summary>[S-12403] The bar's floor in a row <paramref name="inner"/> wide: its share, at most <see cref="BarMost"/>.</summary>
    public static double BarFloor(double inner) => Math.Min(BarMost, Math.Floor(Math.Max(0, inner) * BarShare));

    /// <summary>
    /// [S-16956] Lay <paramref name="parts"/> (each with its widest content, the lead and the bar's ignored) across a row
    /// <paramref name="inner"/> wide (inside its side insets). [S-17181] <paramref name="even"/>: every column but the lead's
    /// the same width (owner, 2026-11-23: "the columns in the device view should also all get the same width").
    /// </summary>
    public static IReadOnlyList<ItemColumn> Columns(IReadOnlyList<(ItemPart Part, double Widest)> parts, double inner, double? barFloor = null, bool even = false)
    {
        if (parts is [{ Part: ItemPart.Lead }])
        {
            // [S-20795] The leads alone stand in the middle, a column of marks.
            return [new ItemColumn(ItemPart.Lead, Math.Max(0, Math.Floor((inner - FamilyShape.Icon) / 2)), FamilyShape.Icon)];
        }

        ArgumentNullException.ThrowIfNull(parts);
        inner = double.IsFinite(inner) ? Math.Max(0, inner) : 0;
        if (even)
        {
            return Even(parts, inner);
        }

        var floor = barFloor ?? BarFloor(inner);
        var widths = new double[parts.Count];
        var gaps = 0.0;
        for (var i = 0; i < parts.Count; i++)
        {
            var (part, widest) = parts[i];
            widths[i] = part switch
            {
                ItemPart.Lead => FamilyShape.Icon,
                ItemPart.Bar => 0,
                _ => Math.Ceiling(double.IsFinite(widest) ? Math.Max(0, widest) : 0),
            };
            if (i > 0)
            {
                gaps += parts[i - 1].Part == ItemPart.Lead ? FamilySpace.GlyphGap : FamilySpace.ColumnGap;
            }
        }

        var bar = Index(parts, ItemPart.Bar);
        var rest = inner - gaps - widths.Sum();
        if (bar >= 0)
        {
            widths[bar] = Math.Max(floor, Math.Floor(rest));
            rest = inner - gaps - widths.Sum();
        }
        else if (Index(parts, ItemPart.Title) is var title and >= 0 && rest > 0)
        {
            widths[title] += rest;
            rest = 0;
        }

        // The texts give way where the row cannot hold them, the widest first: every text column is held to one width, the
        // most that lets them all fit, so a short one (a day's name) stays whole while a long one is cut.
        if (rest < 0)
        {
            var texts = Enumerable.Range(0, parts.Count).Where(i => parts[i].Part is ItemPart.Title or ItemPart.Subtitle or ItemPart.Note).ToList();
            var room = texts.Sum(i => widths[i]) + rest;
            var cap = Cap([.. texts.Select(i => widths[i])], Math.Max(0, room));
            foreach (var i in texts)
            {
                widths[i] = Math.Floor(Math.Min(widths[i], cap));
            }
        }

        var columns = new List<ItemColumn>(parts.Count);
        var x = 0.0;
        for (var i = 0; i < parts.Count; i++)
        {
            if (i > 0)
            {
                x += parts[i - 1].Part == ItemPart.Lead ? FamilySpace.GlyphGap : FamilySpace.ColumnGap;
            }

            columns.Add(new ItemColumn(parts[i].Part, x, widths[i]));
            x += widths[i];
        }

        return columns;
    }

    /// <summary>[S-20795] The least of a text column worth drawing, as a row's name (<see cref="RowNarrow.NameLeast"/>).</summary>
    private const double TextLeast = RowNarrow.NameLeast;

    /// <summary>[S-20795] A short title (a day's name) is whole before a bar or a second text stands beside it.</summary>
    private const double TitleLeast = 5 * FamilySpace.S3;

    /// <summary>
    /// [S-20795] The columns a row <paramref name="inner"/> wide keeps, each at least worth reading: the note leaves first, then the
    /// bar, then the second text, then the end; the lead, or without one the title, is the last. Every row keeps the same.
    /// </summary>
    public static IReadOnlyList<(ItemPart Part, double Widest)> Kept(IReadOnlyList<(ItemPart Part, double Widest)> parts, double inner, bool even = false)
    {
        ArgumentNullException.ThrowIfNull(parts);
        var kept = parts.ToList();
        var lead = parts.Any(p => p.Part == ItemPart.Lead);
        ItemPart[] order = [ItemPart.Note, ItemPart.Bar, ItemPart.Subtitle, ItemPart.End, .. lead ? (ItemPart[])[ItemPart.Title] : []];
        foreach (var part in order)
        {
            if (Holds(kept, inner, even))
            {
                break;
            }

            if (kept.Count > 1)
            {
                kept.RemoveAll(p => p.Part == part);
            }
        }

        return kept;
    }

    /// <summary>
    /// [S-20795] The kept columns laid. Even columns that would lose the end give way to fitted ones while those hold the name and
    /// the end: a device's charge stands beside its name before the columns are alike.
    /// </summary>
    public static IReadOnlyList<ItemColumn> Fit(IReadOnlyList<(ItemPart Part, double Widest)> parts, double inner, bool even = false)
    {
        var kept = Kept(parts, inner, even);
        if (even && !kept.Any(p => p.Part == ItemPart.End) && parts.Any(p => p.Part == ItemPart.End))
        {
            var pair = parts.Where(p => p.Part is ItemPart.Lead or ItemPart.Title or ItemPart.End).ToList();
            if (Holds(pair, inner, even: false))
            {
                return Columns(pair, inner);
            }
        }

        return Columns(kept, inner, even: even);
    }

    private static bool Holds(List<(ItemPart Part, double Widest)> parts, double inner, bool even)
    {
        var gaps = 0.0;
        for (var i = 1; i < parts.Count; i++)
        {
            gaps += parts[i - 1].Part == ItemPart.Lead ? FamilySpace.GlyphGap : FamilySpace.ColumnGap;
        }

        var beside = parts.Any(p => p.Part is ItemPart.Bar or ItemPart.Subtitle or ItemPart.Note);
        double Least((ItemPart Part, double Widest) p) => p.Part switch
        {
            ItemPart.Lead => FamilyShape.Icon,
            ItemPart.Bar => BarFloor(inner),
            ItemPart.Title => Math.Min(beside ? TitleLeast : TextLeast, Math.Ceiling(p.Widest)),
            ItemPart.End => Math.Ceiling(p.Widest),
            _ => Math.Min(TextLeast, Math.Ceiling(p.Widest)),
        };
        var room = inner - gaps + LayoutMath.Tolerance;
        var shared = parts.Where(p => p.Part != ItemPart.Lead).ToList();
        return even && shared.Count > 0
            ? (room - ((parts.Count - shared.Count) * FamilyShape.Icon)) / shared.Count >= shared.Max(Least)
            : parts.Sum(Least) <= room;
    }

    /// <summary>
    /// [S-17181] Even columns: the lead its glyph's 16, every other column one share of what the row leaves after the lead and
    /// the gaps (whole DIPs), the last running to the row's end so the end stands on it.
    /// </summary>
    private static IReadOnlyList<ItemColumn> Even(IReadOnlyList<(ItemPart Part, double Widest)> parts, double inner)
    {
        var gaps = 0.0;
        for (var i = 1; i < parts.Count; i++)
        {
            gaps += parts[i - 1].Part == ItemPart.Lead ? FamilySpace.GlyphGap : FamilySpace.ColumnGap;
        }

        var leads = parts.Count(p => p.Part == ItemPart.Lead);
        var shared = parts.Count - leads;
        var each = shared > 0 ? Math.Floor(Math.Max(0, inner - gaps - (leads * FamilyShape.Icon)) / shared) : 0;
        var columns = new List<ItemColumn>(parts.Count);
        var x = 0.0;
        for (var i = 0; i < parts.Count; i++)
        {
            if (i > 0)
            {
                x += parts[i - 1].Part == ItemPart.Lead ? FamilySpace.GlyphGap : FamilySpace.ColumnGap;
            }

            var width = parts[i].Part == ItemPart.Lead ? FamilyShape.Icon : i == parts.Count - 1 ? Math.Max(0, inner - x) : each;
            columns.Add(new ItemColumn(parts[i].Part, x, width));
            x += width;
        }

        return columns;
    }

    /// <summary>
    /// [S-16976] A table of a lead, the title and cells of fixed widths (a folder's details: its size, date and type, each as wide
    /// as its worst-case text): the lead its glyph's 16 where <paramref name="lead"/>, its glyph gap, the title what the row
    /// leaves, then each cell its width, a column's gap before it, the last ending on the row's end (<paramref name="inner"/>,
    /// inside its side insets). A row narrower than its cells gives the title nothing, the cells keep their widths. Pure.
    /// </summary>
    public static IReadOnlyList<ItemColumn> Cells(double inner, bool lead, IReadOnlyList<double> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        inner = double.IsFinite(inner) ? Math.Max(0, inner) : 0;
        var columns = new List<ItemColumn>(cells.Count + 2);
        var x = 0.0;
        if (lead)
        {
            columns.Add(new ItemColumn(ItemPart.Lead, 0, FamilyShape.Icon));
            x = FamilyShape.Icon + FamilySpace.GlyphGap;
        }

        var fixedWidth = cells.Sum(w => (double.IsFinite(w) ? Math.Max(0, w) : 0) + FamilySpace.ColumnGap);
        var title = Math.Max(0, Math.Floor(inner - x - fixedWidth));
        columns.Add(new ItemColumn(ItemPart.Title, x, title));
        x += title;
        for (var i = 0; i < cells.Count; i++)
        {
            x += FamilySpace.ColumnGap;
            var width = double.IsFinite(cells[i]) ? Math.Max(0, cells[i]) : 0;
            columns.Add(new ItemColumn(ItemPart.Note, x, width, i));
            x += width;
        }

        return columns;
    }

    /// <summary>The width every one of <paramref name="widths"/> is held to so that together they take <paramref name="room"/>.</summary>
    private static double Cap(IReadOnlyList<double> widths, double room)
    {
        var sorted = widths.OrderBy(w => w).ToList();
        var left = room;
        for (var i = 0; i < sorted.Count; i++)
        {
            var share = left / (sorted.Count - i);
            if (sorted[i] > share)
            {
                return share;
            }

            left -= sorted[i];
        }

        return double.MaxValue;
    }

    private static int Index(IReadOnlyList<(ItemPart Part, double Widest)> parts, ItemPart part)
    {
        for (var i = 0; i < parts.Count; i++)
        {
            if (parts[i].Part == part)
            {
                return i;
            }
        }

        return -1;
    }
}
