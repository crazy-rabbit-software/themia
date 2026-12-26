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
    /// [S-21614] The width it stands from where it may be cut (a mail's subject 96, its first words 160): it takes the spare room before the gaps
    /// share it. 0: whole or not at all. On the name: what it keeps before another column stands beside it; 0: <see cref="ItemTable.NameLeast"/>.
    /// </summary>
    public double Least { get; init; }

    /// <summary>[S-21606] A reading's width without its bar: the figure stands from here, the bar joins it before the next column comes. 0: it has none.</summary>
    public double Bare { get; init; }

    /// <summary>
    /// [S-24470] The widest wording it ever has, whatever stands in it now ("888 MB/s", "100%"): what its column is as wide as. Every column but the
    /// name and one that may be cut (<see cref="Least"/>) says one, so no column comes, goes or grows with what the rows say.
    /// </summary>
    public string Hold { get; init; } = string.Empty;

    /// <summary>[S-24470] Every other wording that can stand in it, in Caption: a state's words, or what stands where a reading has no figure ("Not connected").</summary>
    public IReadOnlyList<string> Others { get; init; } = [];
}

/// <summary>
/// [S-16945] [S-21606] A table's columns (owner, 2026-11-23: "there should also be a base style where this data is shown as a
/// table and not the list"), the same for every row. The name leads, after the lead's 16; every other column stands only where its widest
/// wording fits whole beside the ones that matter more; one too wide ends them, for one after it would have to leave again in a wider table; none is cut
/// (unless it states an <see cref="ItemField.Least"/>).
/// [S-24470] They follow from the width, the parts the user shows, the words of the language and the type alone, never from the rows: nothing here is
/// told of an item (owner, 2026-12-26: "for the same widths it should not change the amount or size of the columns based on the contents"). Pure.
/// </summary>
public static class ItemTable
{
    /// <summary>[S-21606] What the name keeps before another column stands beside it, where its field states no <see cref="ItemField.Least"/>.</summary>
    public const double NameLeast = 10 * FamilySpace.S3;

    /// <summary>[S-21606] What it keeps beside a reading alone: a table of readings says them before a whole name.</summary>
    public const double NameLeastByReading = 5 * FamilySpace.S3;

    /// <summary>[S-21614] How many times its least a text that may be cut keeps before the name grows on or another column stands beside it.</summary>
    private const double FairShare = 2;

    /// <summary>
    /// [S-24470] The columns of a table's row <paramref name="inner"/> wide: each of <paramref name="fields"/> whose part is shown, as wide as its widest
    /// wording (<see cref="ItemField.Hold"/>, a reading's bar with it) and its title.
    /// </summary>
    /// <param name="fields">What the kind's table can say, in the order it matters (<see cref="Fields"/> for none of its own).</param>
    /// <param name="parts">The parts shown, in the user's order: the columns stand in it.</param>
    /// <param name="title">A part's name, over a column whose field has no title of its own; null: the table has no titles.</param>
    /// <param name="lead">Whether its items have a glyph or a picture of 16 before the name.</param>
    public static IReadOnlyList<ItemColumn> Columns(IReadOnlyList<ItemField> fields, IReadOnlyList<ItemPart> parts, double inner, ItemMeasure measure, Func<ItemPart, string>? title, bool lead)
    {
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(parts);
        var barred = parts.Contains(ItemPart.Bar);
        List<ItemField> all = [.. fields.Where(f => parts.Contains(f.Part))];
        if (barred && !parts.Contains(ItemPart.End))
        {
            // [S-21606] A bar without its reading has a column of its own.
            all.Add(new ItemField(ItemPart.Bar));
        }

        double Title(ItemField field) => title is null ? 0 : measure.Wide(field.Title ?? title(field.Part), FamilyType.Caption);
        double Figure(ItemField field) => field.Hold.Length == 0 ? 0 : measure.Wide(field.Hold, Ends(field) ? FamilyType.BodyStrong : FamilyType.Caption);
        double Widest(ItemField field, bool bar)
        {
            var words = field.Part == ItemPart.Bar ? ItemRows.TableBar : Figure(field);
            var whole = bar && Ends(field) ? ItemRows.TableBar + (words > 0 ? FamilySpace.S2 + words : 0) : words;
            return Math.Max(Title(field), field.Others.Select(o => measure.Wide(o, FamilyType.Caption)).Append(whole).Max());
        }

        // [S-21606] A column that may be cut is never narrower than its title: a fixed word is whole.
        // A reading stands without its bar where both have no room.
        ItemField Named(ItemField field) => field.Least > 0 ? field with { Least = Math.Max(field.Least, Title(field)) }
            : barred && Ends(field) ? field with { Bare = Math.Max(Title(field), Figure(field)) } : field;

        List<ItemPart> order = [.. parts];
        var shown = all.OrderBy(f => order.IndexOf(f.Part)).Select(f => (Field: Named(f), Widest: Widest(f, barred))).ToList();
        return Choose(shown, f => all.FindIndex(a => a.Part == f.Part && a.Cell == f.Cell), inner, lead && parts.Contains(ItemPart.Lead));

        static bool Ends(ItemField field) => field is { Part: ItemPart.End, Cell: < 0 };
    }

    /// <summary>
    /// [S-21606] The columns of a row <paramref name="inner"/> wide (inside its side insets), in the order of <paramref name="fields"/> as the user has
    /// them, each with the width it stands whole in (its widest wording or its title). The name and a field that may be cut have none: they take what the
    /// others leave, whatever is said for them here.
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
            widths[name] = Math.Min(room, texts[name].Field.Least is > 0 and var least ? least : NameLeast);
            used = widths[name];
        }

        foreach (var at in Enumerable.Range(0, texts.Count).Where(i => i != name && (texts[i].Widest > 0 || texts[i].Field.Least > 0)).OrderBy(i => importance(texts[i].Field)))
        {
            var bare = Math.Ceiling(texts[at].Field.Bare) is > 0 and var figure && figure < texts[at].Widest;
            var least = bare ? Math.Ceiling(texts[at].Field.Bare) : texts[at].Field.Least is > 0 and var from ? Math.Ceiling(from) : texts[at].Widest;

            // A text beside it keeps more than its least: it grows before another column comes. A second one waits for the name's own.
            var second = name >= 0 && texts[at].Field.Least > 0 && kept.Any(i => i != name && texts[i].Field.Least > 0);
            var named = second ? Math.Max(0, NameLeast - widths[name]) : 0;
            var grown = named + kept.Where(i => i != name).Sum(i => Fair(i) - Math.Min(widths[i], Fair(i)));
            var needs = least + grown + (kept.Count > 0 ? FamilySpace.ColumnGap : 0);
            if (name >= 0 && kept.Count == 1 && texts[at].Field.Bare > 0 && used + needs > room && room - needs >= NameLeastByReading)
            {
                used = widths[name] = room - needs;
            }

            if (used + needs > room)
            {
                break;
            }

            foreach (var i in kept)
            {
                widths[i] = i == name ? widths[i] + named : Math.Max(widths[i], Fair(i));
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

        // The name first grows to what it keeps, the texts to twice their least, then the name to what most names are whole in, then the texts share the rest; without a text the
        // name and every gap share it.
        var spare = room - used;
        if (name >= 0)
        {
            Grow(name, NameLeast - widths[name]);
        }

        int[] cut = [.. kept.Where(i => i != name && texts[i].Field.Least > 0).OrderBy(i => importance(texts[i].Field))];
        foreach (var at in cut)
        {
            Grow(at, Fair(at) - widths[at]);
        }

        if (name >= 0)
        {
            Grow(name, kept.Count == 1 ? spare : ItemRows.NameWhole - widths[name]);
        }

        var parts = cut.Sum(i => texts[i].Field.Least);
        var left = spare;
        foreach (var at in cut)
        {
            Grow(at, at == cut[^1] ? spare : Math.Floor(left * texts[at].Field.Least / parts));
        }

        var gaps = kept.Count - 1;
        if (name >= 0 && gaps > 0)
        {
            Grow(name, Math.Floor(spare / (gaps + 1)));
        }

        // What a text that may be cut keeps beside a column after it; 0 for any other, which stands whole.
        double Fair(int at) => texts[at].Field.Least is > 0 and var least ? Math.Ceiling(FairShare * least) : 0;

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
        [new(ItemPart.Title), new(ItemPart.End, Right: true) { Hold = "888.8 MB/s" }, new(ItemPart.Subtitle) { Least = 96 }, new(ItemPart.Note) { Least = 96 }];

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
