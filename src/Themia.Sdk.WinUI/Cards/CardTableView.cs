using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Cards;

/// <summary>
/// [S-21580] [S-21581] A card's small table drawn (<see cref="CardTable"/>): its heading line, then its whole rows. It keeps its own sides,
/// so its box is the card's (or a column's) whole width. A table that <see cref="Scrolls"/> holds every row, the last one in sight faded as
/// a list's is while there is more below; another one draws the rows that fit and no more.
/// </summary>
public sealed partial class CardTableView : PlacedPanel
{
    private readonly TextRuler _ruler = new();
    private readonly CardTableRow _heading = new();
    private readonly CardTableRows _rows = new();
    private readonly ScrollViewer _scroll;
    private IReadOnlyList<TableColumn> _columns = [];
    private IReadOnlyList<TableRow> _shown = [];
    private bool _bare;

    public CardTableView()
    {
        _scroll = new ScrollViewer
        {
            Content = _rows,
            HorizontalScrollMode = ScrollMode.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        _scroll.ViewChanged += (_, _) => _rows.ScrollTo(_scroll.VerticalOffset);
    }

    /// <summary>[S-21581] Whether the rows past the foot are a scroll away; without it they are not drawn.</summary>
    public bool Scrolls { get; init; }

    /// <summary>On a transparent card: no inset at the sides.</summary>
    public bool Bare
    {
        get => _bare;
        set
        {
            if (value != _bare)
            {
                _bare = value;
                Again();
            }
        }
    }

    /// <summary>Show <paramref name="rows"/> in <paramref name="columns"/>, each row with a cell a column. A heading line stands over them where a column has a heading.</summary>
    public void Show(IReadOnlyList<TableColumn> columns, IReadOnlyList<TableRow> rows)
    {
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        _columns = columns;
        _shown = rows;
        Again();
    }

    protected override void Lay(double width, double height)
    {
        var headed = _columns.Any(c => c.Heading.Length > 0);
        var top = headed ? CardTable.Heading : 0;
        var fit = CardTable.Count(_shown.Count, height, headed);
        if (fit == 0)
        {
            return;
        }

        var boxes = CardTable.Columns(_columns, [.. _columns.Select(Longest)], width, _bare);
        if (headed)
        {
            _heading.Show([.. _columns.Select(c => c with { Look = ColumnLook.Small })], boxes, new TableRow(RowTone.Normal, [.. _columns.Select(c => new TableCell(c.Heading))]), CardTable.Heading, _ruler);
            Put(_heading, new GraphBox(0, 0, width, CardTable.Heading));
        }

        _rows.Show(_columns, boxes, _shown, Scrolls ? _shown.Count : fit, fit, _ruler);
        _scroll.VerticalScrollMode = Scrolls && fit < _shown.Count ? ScrollMode.Enabled : ScrollMode.Disabled;
        Put(_scroll, new GraphBox(0, top, width, fit * CardForms.Row));
    }

    /// <summary>
    /// A column's longest text. Every figure is as wide as an 8, so texts that differ in their figures alone are measured once, however
    /// many rows there are.
    /// </summary>
    private double Longest(TableColumn column, int index)
    {
        if (column.Room != ColumnRoom.Longest)
        {
            return 0;
        }

        var rows = _shown
            .Where(r => index < r.Cells.Count)
            .Select(r => (Shape: new string([.. r.Cells[index].Text.Select(c => char.IsDigit(c) ? '8' : c)]), r.Tone))
            .Distinct()
            .Select(r => _ruler.Wide(r.Shape, CardTable.Type(column.Look, r.Tone).Step));
        return rows.Append(_ruler.Wide(column.Heading, FamilyType.Caption)).Max();
    }
}
