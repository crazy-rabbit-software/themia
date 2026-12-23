using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Cards;

/// <summary>[S-21003] A piece of a fact's value: what is read, or (<paramref name="Quiet"/>) its unit and the words round it.</summary>
/// <param name="Role">A colour that means something (a gain, a reading past its warning level); null: the text's own.</param>
public readonly record struct FactPiece(string Text, bool Quiet, ColourRole? Role = null)
{
    /// <summary>The role it is drawn in where what is read is in <paramref name="read"/>.</summary>
    public ColourRole Ink(ColourRole read = ColourRole.TextPrimary) => Role ?? (Quiet ? ColourRole.TextSecondary : read);
}

/// <summary>[S-21003] A fact's value as it is drawn: the figures in the primary text, the unit and the words round them in the secondary.</summary>
public sealed record FactValue(IReadOnlyList<FactPiece> Pieces)
{
    /// <summary>The whole value as one text.</summary>
    public string Text => string.Concat(Pieces.Select(p => p.Text));

    /// <summary>The same value with what is read in <paramref name="role"/>, its unit and the words round it quiet as they were.</summary>
    public FactValue In(ColourRole role) => new([.. Pieces.Select(p => p.Quiet ? p : p with { Role = role })]);

    /// <summary>A value with nothing quiet in it.</summary>
    public static FactValue Plain(string text) => new([new FactPiece(text, false)]);

    /// <summary>A figure and its unit ("18 %", "3.4 MB/s"): the unit is quiet.</summary>
    public static FactValue Figure(string text)
    {
        var split = ReadoutRules.Split(text);
        return split.Unit.Length == 0 ? Plain(text) : new([new FactPiece(split.Value, false), new FactPiece(split.Unit, true)]);
    }

    /// <summary>
    /// A translated sentence that holds <paramref name="read"/> ("3 h 41 min left" with "3 h 41 min"): those pieces, in their order, are what is
    /// read, the rest of the sentence is quiet. One the sentence does not hold is passed over.
    /// </summary>
    public static FactValue Of(string sentence, params ReadOnlySpan<string> read)
    {
        ArgumentNullException.ThrowIfNull(sentence);
        var pieces = new List<FactPiece>();
        var at = 0;
        foreach (var part in read)
        {
            var found = part.Length > 0 ? sentence.IndexOf(part, at, StringComparison.Ordinal) : -1;
            if (found < 0)
            {
                continue;
            }

            if (found > at)
            {
                pieces.Add(new FactPiece(sentence[at..found], true));
            }

            pieces.Add(new FactPiece(part, false));
            at = found + part.Length;
        }

        if (at < sentence.Length)
        {
            pieces.Add(new FactPiece(sentence[at..], pieces.Count > 0));
        }

        return new(pieces);
    }
}

/// <summary>
/// [S-21003] One fact, 30 high: its name at the start, its value at the end. <see cref="Values"/> are the ways to say the value, the longest
/// first: the row takes the first that fits beside its whole name.
/// </summary>
/// <param name="Name">What it is.</param>
/// <param name="Values">The value, the longest way first; empty: none.</param>
public sealed record FactRow(string Name, params IReadOnlyList<FactValue> Values)
{
    /// <summary>
    /// [S-21003] Shorter ways to say the name, the longest first ("First light tomorrow", then "First light"); empty: only
    /// <paramref name="Name"/>. One is taken only where no way to say the value fits beside a longer one.
    /// </summary>
    public IReadOnlyList<string> Shorter { get; init; } = [];

    /// <summary>Every way to say the name, the longest first.</summary>
    public IReadOnlyList<string> Names => [Name, .. Shorter];

    /// <summary>[S-21003] A bar before the value, 0..1; null: none. It is read, never dragged.</summary>
    public double? Share { get; init; }

    /// <summary>The bar's fill.</summary>
    public ColourRole BarRole { get; init; } = ColourRole.Accent;

    /// <summary>Whether its name is what the row is about (an output, an app) and not the label of its value: then primary.</summary>
    public bool Main { get; init; }

    /// <summary>Whether a 16 mark stands before the name (an app's icon, an output's ring).</summary>
    public bool Led { get; init; }
}

/// <summary>[S-21003] Where a row's parts stand along its width; an empty box is not drawn. <paramref name="Said"/>: which of its values it says (-1: none).</summary>
public readonly record struct FactRowBoxes(GraphBox Lead, GraphBox Name, GraphBox Bar, GraphBox Value, int Said)
{
    /// <summary>Which of the row's names it says (<see cref="FactRow.Names"/>).</summary>
    public int Named { get; init; }
}

/// <summary>
/// [S-21003] The rows of facts under a card's head line, or in its right half: 30 high, whole or not at all, never faded nor scrolled (they are
/// no list), so what does not fit is not begun. Pure.
/// </summary>
public static class FactRows
{
    /// <summary>The bar's width, and in a row under <see cref="Room"/> wide.</summary>
    public const double Bar = 60, ShortBar = 32;

    /// <summary>The row's width from which the bar has its full width, and the least a row without a figure needs for the short one.</summary>
    public const double Room = 260, ShortRoom = 190;

    /// <summary>How many of <paramref name="rows"/> stand whole in <paramref name="height"/>.</summary>
    public static int Count(int rows, double height)
        => double.IsFinite(height) ? (int)Math.Clamp(Math.Floor(height / CardForms.Row), 0, Math.Max(0, rows)) : Math.Max(0, rows);

    /// <summary>A row with one name, <paramref name="name"/> wide.</summary>
    public static FactRowBoxes Of(FactRow row, double width, double name, IReadOnlyList<double> values, double column = 0, bool bare = false)
        => Of(row, width, [name], values, column, bare);

    /// <summary>
    /// A row's parts in <paramref name="width"/>: its names' widths <paramref name="names"/> and its values' widths <paramref name="values"/>
    /// (each the longest way first: the longest name that stands whole beside a value, with the longest such value), <paramref name="column"/> the room its rows share for a value after a bar, so their bars end on one line.
    /// </summary>
    public static FactRowBoxes Of(FactRow row, double width, IReadOnlyList<double> names, IReadOnlyList<double> values, double column = 0, bool bare = false)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(values);
        var side = CardForms.Side(bare);
        var line = Math.Ceiling(FamilyType.Body.LineHeight);
        var top = CardForms.Middle(CardForms.Row, line);
        var x = side + (row.Led ? FamilyShape.Icon + FamilySpace.GlyphGap : 0);
        var bar = row.Share is null ? 0 : width >= Room ? Bar : values.Count == 0 && width >= ShortRoom ? ShortBar : 0;
        var end = width - side;
        var before = bar > 0 ? bar + FamilySpace.ColumnGap : 0;

        // What stands after the name: a value with its bar, or the bar alone, or nothing.
        double[] after = values.Count > 0
            ? [.. values.Select(v => FamilySpace.ColumnGap + before + Math.Max(v, bar > 0 ? column : 0))]
            : [before];
        var (named, said) = (Math.Max(0, names.Count - 1), values.Count - 1);
        for (var i = 0; i < names.Count * after.Length; i++)
        {
            var (n, v) = Math.DivRem(i, after.Length);
            if (x + names[n] + after[v] <= end)
            {
                (named, said) = (n, values.Count > 0 ? v : -1);
                break;
            }
        }

        GraphBox value = default, bars = default;
        if (said >= 0)
        {
            var wide = Math.Min(Math.Max(values[said], bar > 0 ? column : 0), Math.Max(0, end - x));
            value = new GraphBox(end - wide, top, wide, line);
            end -= wide + FamilySpace.ColumnGap;
        }

        if (bar > 0)
        {
            bars = new GraphBox(end - bar, CardForms.Middle(CardForms.Row, FamilyShape.Track), bar, FamilyShape.Track);
            end -= bar + FamilySpace.ColumnGap;
        }

        return new FactRowBoxes(
            row.Led ? new GraphBox(side, CardForms.Middle(CardForms.Row, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon) : default,
            new GraphBox(x, top, Math.Max(0, end - x), line),
            bars,
            value,
            said) { Named = named };
    }
}
