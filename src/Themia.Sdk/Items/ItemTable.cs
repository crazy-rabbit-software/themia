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

    /// <summary>[S-21606] The reading's bar has no room beside it: the figure alone.</summary>
    public bool Barless { get; init; }
}

/// <summary>
/// [S-21606] One thing a table can say of its items: the item's part it comes from (which the user may leave out and move), the item's
/// cell that holds it where it is none of the parts themselves (<see cref="Item.Cells"/>), its column's title where it is not the part's
/// name, and whether it stands at the column's right (a number, a date, a phone number).
/// </summary>
public sealed record ItemField(ItemPart Part, int Cell = -1, string? Title = null, bool Right = false)
{
    /// <summary>
    /// [S-21614] The width it stands from where it may be cut (a mail's subject 120, its first words 160): it takes the spare room before the gaps
    /// share it. 0: whole or not at all. On the name: what it keeps before another column stands beside it, where it is longer; 0: <see cref="ItemTable.NameLeast"/>.
    /// </summary>
    public double Least { get; init; }

    /// <summary>[S-21606] A reading's width without its bar: the figure stands from here, the bar joins it before the next column comes. 0: it has none.</summary>
    public double Bare { get; init; }

    /// <summary>
    /// [S-21614] A wording whose width the column keeps whether or not a value stands in it ("888 MB/s" for a rate that is nothing at rest), so no
    /// column comes and goes with a tick. Empty: as wide as its longest value.
    /// </summary>
    public string Hold { get; init; } = string.Empty;
}

/// <summary>
/// [S-16945] [S-21606] A table's columns (owner, 2026-11-23: "there should also be a base style where this data is shown as a
/// table and not the list"), the same for every row. The name leads, after the lead's 16; every other column stands only where its longest
/// value fits whole beside the ones that matter more; one too wide ends them, for one after it would have to leave again in a wider table; none is cut (unless it states an <see cref="ItemField.Least"/>); the room left is shared evenly between the
/// columns, the last ending on the row's end. Pure.
/// </summary>
public static class ItemTable
{
    /// <summary>[S-21606] What a name longer than it keeps before another column stands beside it, where its field states no <see cref="ItemField.Least"/>.</summary>
    public const double NameLeast = 10 * FamilySpace.S3;

    /// <summary>[S-21606] What it keeps beside a reading alone: a table of readings says them before a whole name.</summary>
    public const double NameLeastByReading = 5 * FamilySpace.S3;

    /// <summary>[S-21614] How many times its least a text that may be cut keeps before the name grows on or another column stands beside it.</summary>
    private const double FairShare = 2;

    /// <summary>
    /// [S-21606] The columns of a row <paramref name="inner"/> wide (inside its side insets), in the order of <paramref name="fields"/> as the user has
    /// them, each with its widest value or title.
    /// </summary>
    /// <param name="importance">Where a field stands among them when the room is given out: the least first; the name before all.</param>
    /// <param name="lead">Whether the rows have a lead.</param>
    public static IReadOnlyList<ItemColumn> Choose(IReadOnlyList<(ItemField Field, double Widest)> fields, Func<ItemField, int> importance, double inner, bool lead)
    {
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(importance);
        inner = double.IsFinite(inner) ? Math.Max(0, Math.Floor(inner)) : 0;
        var start = lead ? FamilyShape.Icon + FamilySpace.GlyphGap : 0;
        var room = inner - start;
        if (lead && room < RowNarrow.NameLeast)
        {
            // [S-20795] The leads alone stand in the middle, a column of marks.
            return [new ItemColumn(ItemPart.Lead, Math.Max(0, Math.Floor((inner - FamilyShape.Icon) / 2)), FamilyShape.Icon)];
        }

        var texts = fields.Where(f => f.Field.Part != ItemPart.Lead).Select(f => (f.Field, Widest: Math.Ceiling(double.IsFinite(f.Widest) ? Math.Max(0, f.Widest) : 0))).ToList();
        var name = texts.FindIndex(f => IsName(f.Field));
        var kept = new HashSet<int>();
        var widths = new double[texts.Count];
        var barless = new HashSet<int>();
        var used = 0.0;
        if (name >= 0)
        {
            kept.Add(name);
            widths[name] = Math.Min(room, Math.Min(texts[name].Widest, texts[name].Field.Least is > 0 and var least ? least : NameLeast));
            used = widths[name];
        }

        foreach (var at in Enumerable.Range(0, texts.Count).Where(i => i != name && texts[i].Widest > 0).OrderBy(i => importance(texts[i].Field)))
        {
            var bare = Math.Ceiling(texts[at].Field.Bare) is > 0 and var figure && figure < texts[at].Widest;
            var least = bare ? Math.Ceiling(texts[at].Field.Bare) : texts[at].Field.Least is > 0 and var from ? Math.Min(from, texts[at].Widest) : texts[at].Widest;

            // A text beside it keeps more than its least: it grows before another column comes.
            var grown = kept.Where(i => i != name).Sum(i => Fair(i) - Math.Min(widths[i], Fair(i)));
            var needs = least + grown + (kept.Count > 0 ? FamilySpace.ColumnGap : 0);
            if (name >= 0 && kept.Count == 1 && texts[at].Field.Bare > 0 && used + needs > room && room - needs >= NameLeastByReading)
            {
                used = widths[name] = room - needs;
            }

            if (used + needs > room)
            {
                break;
            }

            foreach (var i in kept.Where(i => i != name))
            {
                widths[i] = Math.Max(widths[i], Fair(i));
            }

            kept.Add(at);
            widths[at] = least;
            used += needs;
            if (!bare)
            {
                continue;
            }

            // The bar comes after its figure and before the next column, which waits for it as for any column that matters more.
            if (used + texts[at].Widest - least > room)
            {
                barless.Add(at);
                break;
            }

            widths[at] = texts[at].Widest;
            used += texts[at].Widest - least;
        }

        if (kept.Count == 0 && texts.Count > 0)
        {
            // No name, and nothing fits whole: what matters most, cut.
            var first = Enumerable.Range(0, texts.Count).MinBy(i => importance(texts[i].Field));
            kept.Add(first);
            widths[first] = used = room;
            if (texts[first].Field.Bare > 0 && room < texts[first].Widest)
            {
                barless.Add(first);
            }
        }

        // The texts first grow to twice their least, then the name to its longest, then the texts to theirs, as they matter, then every gap by the same.
        var spare = room - used;
        foreach (var at in kept.Where(i => i != name && texts[i].Field.Least > 0).OrderBy(i => importance(texts[i].Field)))
        {
            Grow(at, Fair(at) - widths[at]);
        }

        if (name >= 0)
        {
            Grow(name, kept.Count == 1 ? spare : texts[name].Widest - widths[name]);
        }

        foreach (var at in kept.Where(i => i != name && texts[i].Field.Least > 0).OrderBy(i => importance(texts[i].Field)))
        {
            Grow(at, texts[at].Widest - widths[at]);
        }

        // What a text that may be cut keeps beside a column after it; 0 for any other, which stands whole.
        double Fair(int at) => texts[at].Field.Least is > 0 and var least ? Math.Min(FairShare * least, texts[at].Widest) : 0;

        void Grow(int at, double by)
        {
            var grown = Math.Min(spare, Math.Max(0, by));
            widths[at] += grown;
            spare -= grown;
        }

        var columns = new List<ItemColumn>(kept.Count + 1);
        if (lead)
        {
            columns.Add(new ItemColumn(ItemPart.Lead, 0, FamilyShape.Icon));
        }

        var order = Enumerable.Range(0, texts.Count).Where(kept.Contains).ToList();
        var each = order.Count > 1 ? Math.Floor(spare / (order.Count - 1)) : 0;
        var x = start;
        for (var i = 0; i < order.Count; i++)
        {
            var at = order[i];
            if (i > 0)
            {
                x += FamilySpace.ColumnGap + each;
            }

            // What the shares round off goes before the last column, so it ends on the row's end.
            x = i > 0 && i == order.Count - 1 ? inner - widths[at] : x;
            columns.Add(new ItemColumn(texts[at].Field.Part, x, widths[at], texts[at].Field.Cell) { Barless = barless.Contains(at) });
            x += widths[at];
        }

        return columns;
    }

    /// <summary>Whether <paramref name="field"/> is the item's name.</summary>
    public static bool IsName(ItemField field) => field is { Part: ItemPart.Title, Cell: < 0 };

    /// <summary>
    /// [S-21606] What a kind that names no fields of its own can say, in the order it matters: its name, its end with the bar, its subtitle, its note.
    /// </summary>
    public static IReadOnlyList<ItemField> Fields { get; } =
        [new(ItemPart.Title), new(ItemPart.End, Right: true), new(ItemPart.Subtitle), new(ItemPart.Note)];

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
}
