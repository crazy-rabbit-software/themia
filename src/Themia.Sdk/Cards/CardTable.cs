using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Cards;

/// <summary>[S-21580] How wide a column is.</summary>
public enum ColumnRoom
{
    /// <summary>Its stated width.</summary>
    Fixed = 0,

    /// <summary>Its longest text, its note and its heading included, and never under its stated width.</summary>
    Longest = 1,

    /// <summary>What the other columns leave; several share it alike.</summary>
    Rest = 2,
}

/// <summary>[S-21580] What a column's cells are drawn as.</summary>
public enum ColumnLook
{
    /// <summary>Body in the primary text: the name, the figure.</summary>
    Main = 0,

    /// <summary>Body in the secondary text: a second figure.</summary>
    Second = 1,

    /// <summary>Caption in the secondary text: a time, a length beside the name.</summary>
    Small = 2,

    /// <summary>A bar 4 high as wide as the column, <see cref="TableCell.Share"/> of it filled.</summary>
    Bar = 3,
}

/// <summary>[S-21580] A row's voice among the others.</summary>
public enum RowTone
{
    Normal = 0,

    /// <summary>The one that counts now: its main text strong, its small texts primary.</summary>
    Strong = 1,

    /// <summary>One that is over: every text tertiary.</summary>
    Quiet = 2,
}

/// <summary>[S-21580] A column of a card's table. <paramref name="End"/>: its texts stand at its end, as figures do.</summary>
public readonly record struct TableColumn(ColumnRoom Room, double Width = 0, ColumnLook Look = ColumnLook.Main, bool End = false, string Heading = "");

/// <summary>[S-21580] One cell: its text, and <paramref name="Note"/> (Caption, secondary) after it, left out where it does not fit whole.</summary>
public readonly record struct TableCell(string Text, string Note = "")
{
    /// <summary>In a <see cref="ColumnLook.Bar"/> column: how much of the bar is filled, 0..1.</summary>
    public double Share { get; init; }

    /// <summary>The bar's fill in the family's quiet strength (<see cref="CardTable.PastFill"/>): what is over; else the full accent.</summary>
    public bool Past { get; init; }

    public static TableCell Bar(double share, bool past) => new(string.Empty) { Share = share, Past = past };
}

/// <summary>[S-21580] A row of a card's table.</summary>
public sealed record TableRow(RowTone Tone, params IReadOnlyList<TableCell> Cells);

/// <summary>
/// [S-21580] A small table in a card: rows 30 high with their texts in columns, 12 in at both sides, 12 between two columns, a heading line
/// over them where it is given. It is neither a list (nothing in it is an item) nor a fact (<see cref="FactRow"/>: a name and its value). Pure.
/// </summary>
public static class CardTable
{
    /// <summary>The strength of a bar's fill for what is over, on the fill alone, never on its track.</summary>
    public const double PastFill = 0.45;

    /// <summary>The least between a cell's text and its note.</summary>
    public const double NoteGap = FamilySpace.S1;

    /// <summary>The heading line's height.</summary>
    public static double Heading => CardForms.Of(20);

    /// <summary>How many of <paramref name="rows"/> stand whole in <paramref name="height"/>, under the heading where there is one.</summary>
    public static int Count(int rows, double height, bool heading)
        => FactRows.Count(rows, height - (heading ? Heading : 0));

    /// <summary>
    /// A column's longest text, its heading and the note after a text counted: a note is said in every row or in none. Every figure is as
    /// wide as an 8, so texts that differ in their figures alone are measured once, however many rows there are.
    /// </summary>
    public static double Longest(TableColumn column, int index, IReadOnlyList<TableRow> rows, Func<string, TypeStep, double> wide)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(wide);
        if (column.Room != ColumnRoom.Longest)
        {
            return 0;
        }

        return rows
            .Where(r => index < r.Cells.Count)
            .Select(r => (Shape: new string([.. r.Cells[index].Text.Select(c => char.IsDigit(c) ? '8' : c)]), Note: column.End ? string.Empty : r.Cells[index].Note, r.Tone))
            .Distinct()
            .Select(r => wide(r.Shape, Type(column.Look, r.Tone).Step) + (r.Note.Length > 0 ? NoteGap + wide(r.Note, FamilyType.Caption) : 0))
            .Append(wide(column.Heading, FamilyType.Caption))
            .Max();
    }

    /// <summary>
    /// Where each column stands in <paramref name="width"/>: its X and width in whole DIPs. <paramref name="longest"/> is each column's
    /// longest text. Too narrow for them all, the last ones are cut short at the end's inset: none ever stands over another.
    /// </summary>
    public static IReadOnlyList<GraphBox> Columns(IReadOnlyList<TableColumn> columns, IReadOnlyList<double> longest, double width, bool bare = false)
    {
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(longest);
        var side = CardForms.Side(bare);
        var room = Math.Max(0, width - (2 * side) - (Math.Max(0, columns.Count - 1) * FamilySpace.ColumnGap));
        var wide = columns.Select((c, i) => c.Room switch
        {
            ColumnRoom.Fixed => CardForms.Of(c.Width),
            ColumnRoom.Longest => Math.Max(CardForms.Of(c.Width), Math.Ceiling(longest[i])),
            _ => 0,
        }).ToArray();

        var free = Math.Max(0, room - wide.Sum());
        var sharing = columns.Count(c => c.Room == ColumnRoom.Rest);
        for (var i = 0; i < columns.Count && sharing > 0; i++)
        {
            if (columns[i].Room == ColumnRoom.Rest)
            {
                wide[i] = Math.Floor(free / sharing);
                free -= wide[i];
                sharing--;
            }
        }

        var boxes = new GraphBox[columns.Count];
        var (x, end) = (side, Math.Max(side, width - side));
        for (var i = 0; i < boxes.Length; i++)
        {
            boxes[i] = new GraphBox(Math.Min(x, end), 0, Math.Max(0, Math.Min(wide[i], end - x)), CardForms.Row);
            x += wide[i] + FamilySpace.ColumnGap;
        }

        return boxes;
    }

    /// <summary>The type and the colour of a cell in <paramref name="look"/> on a row of <paramref name="tone"/>.</summary>
    public static (TypeStep Step, ColourRole Role) Type(ColumnLook look, RowTone tone)
    {
        var step = look == ColumnLook.Small ? FamilyType.Caption : look == ColumnLook.Main && tone == RowTone.Strong ? FamilyType.BodyStrong : FamilyType.Body;
        var role = tone == RowTone.Quiet ? ColourRole.TextTertiary
            : look == ColumnLook.Main || tone == RowTone.Strong ? ColourRole.TextPrimary
            : ColourRole.TextSecondary;
        return (step, role);
    }
}
