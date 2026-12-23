using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Cards;

/// <summary>
/// [S-21580] [S-21581] A card's small table drawn (<see cref="CardTable"/>): its heading line, then its whole rows. It keeps its own sides,
/// so its box is the card's (or a column's) whole width. A table that <see cref="Scrolls"/> holds every row, the last one in sight faded as
/// a list's is while there is more below; another one draws the rows that fit and no more.
/// </summary>
public sealed partial class CardTableView : PlacedPanel
{
    private readonly TextRuler _ruler = new();
    private readonly RowPart _heading = new();
    private readonly RowsPart _rows;
    private readonly ScrollViewer _scroll;
    private IReadOnlyList<TableColumn> _columns = [];
    private IReadOnlyList<TableRow> _shown = [];
    private bool _bare;

    public CardTableView()
    {
        _rows = new RowsPart(this);
        _scroll = new ScrollViewer
        {
            Content = _rows,
            HorizontalScrollMode = ScrollMode.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        _scroll.ViewChanged += (_, _) => _rows.InvalidateMeasure();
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

        _rows.Show(boxes, Scrolls ? _shown.Count : fit, fit);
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

    /// <summary>One row's cells.</summary>
    private sealed partial class RowPart : PlacedPanel
    {
        private readonly List<Cell> _cells = [];
        private IReadOnlyList<TableColumn> _columns = [];
        private IReadOnlyList<GraphBox> _boxes = [];
        private TableRow? _row;
        private TextRuler? _ruler;
        private double _height;

        public void Show(IReadOnlyList<TableColumn> columns, IReadOnlyList<GraphBox> boxes, TableRow row, double height, TextRuler ruler)
        {
            if (height.Equals(_height) && ReferenceEquals(ruler, _ruler) && columns.SequenceEqual(_columns) && boxes.SequenceEqual(_boxes)
                && _row is { } was && was.Tone == row.Tone && was.Cells.SequenceEqual(row.Cells))
            {
                return;
            }

            (_columns, _boxes, _row, _height, _ruler) = (columns, boxes, row, height, ruler);
            Again();
        }

        protected override void Lay(double width, double height)
        {
            if (_row is null || _ruler is null)
            {
                return;
            }

            for (var i = 0; i < Math.Min(_columns.Count, _row.Cells.Count); i++)
            {
                while (_cells.Count <= i)
                {
                    _cells.Add(new Cell());
                }

                var (column, box, cell, part) = (_columns[i], _boxes[i], _row.Cells[i], _cells[i]);
                if (column.Look == ColumnLook.Bar)
                {
                    var filled = Math.Round(box.Width * (double.IsFinite(cell.Share) ? Math.Clamp(cell.Share, 0, 1) : 0));
                    var top = CardForms.Middle(_height, FamilyShape.Track);
                    part.Fill.Opacity = cell.Past ? CardTable.PastFill : 1;
                    Put(part.Track, new GraphBox(box.X, top, box.Width, FamilyShape.Track));
                    Put(part.Fill, new GraphBox(box.X, top, filled, FamilyShape.Track));
                    continue;
                }

                if (cell.Text.Length == 0)
                {
                    continue;
                }

                var (step, role) = CardTable.Type(column.Look, _row.Tone);
                var line = Math.Ceiling(step.LineHeight);
                var noted = cell.Note.Length > 0 && !column.End;
                var (text, note) = noted ? (_ruler.Wide(cell.Text, step), _ruler.Wide(cell.Note, FamilyType.Caption)) : (box.Width, 0);
                noted &= text + CardTable.NoteGap + note <= box.Width;
                Set(part.Text, cell.Text, step, role);
                part.Text.TextAlignment = column.End ? TextAlignment.Right : TextAlignment.Left;
                Put(part.Text, new GraphBox(box.X, CardForms.Middle(_height, line), noted ? text : box.Width, line));
                if (noted)
                {
                    // A smaller text on the same foot: its line hangs one under the Body line's.
                    var small = Math.Ceiling(FamilyType.Caption.LineHeight);
                    Set(part.Note, cell.Note, FamilyType.Caption, ColourRole.TextSecondary);
                    Put(part.Note, new GraphBox(box.X + text + CardTable.NoteGap, CardForms.Middle(_height, small) + 1, note, small));
                }
            }
        }

        private static void Set(TextBlock block, string text, TypeStep step, ColourRole role)
        {
            Family.Step(block, step);
            Family.Figures(block);
            block.Foreground = Family.Brush(role);
            if (block.Text != text)
            {
                block.Text = text;
            }
        }

        private sealed class Cell
        {
            public TextBlock Text { get; } = Family.Text(FamilyType.Body);

            public TextBlock Note { get; } = Family.Text(FamilyType.Caption);

            public Border Track { get; } = Bar(ColourRole.Track);

            public Border Fill { get; } = Bar(ColourRole.Accent);

            private static Border Bar(ColourRole role)
                => new() { Background = Family.Brush(role), CornerRadius = Family.Round(FamilyShape.Track, FamilyShape.Track) };
        }
    }

    /// <summary>The rows, as tall as all of them; only those in sight are drawn, however many there are.</summary>
    private sealed partial class RowsPart(CardTableView table) : Panel
    {
        private readonly List<RowPart> _parts = [];
        private IReadOnlyList<GraphBox> _boxes = [];
        private int _count;
        private int _fit;

        public void Show(IReadOnlyList<GraphBox> boxes, int count, int fit)
        {
            (_boxes, _count, _fit) = (boxes, count, fit);
            InvalidateMeasure();
        }

        /// <summary>The first row in sight.</summary>
        private int First => Math.Clamp((int)Math.Floor(table._scroll.VerticalOffset / CardForms.Row), 0, Math.Max(0, _count - 1));

        protected override Size MeasureOverride(Size availableSize)
        {
            var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
            var first = First;

            // One more than fits: scrolled between two rows, both ends show a part of one.
            var drawn = Math.Min(_fit + 1, _count - first);
            while (_parts.Count < drawn)
            {
                var part = new RowPart();
                _parts.Add(part);
                Children.Add(part);
            }

            for (var i = 0; i < _parts.Count; i++)
            {
                var shows = i < drawn;
                _parts[i].Visibility = shows ? Visibility.Visible : Visibility.Collapsed;
                if (shows)
                {
                    _parts[i].Show(table._columns, _boxes, table._shown[first + i], CardForms.Row, table._ruler);
                    _parts[i].Measure(new Size(width, CardForms.Row));
                }
            }

            InvalidateArrange();
            return new Size(width, _count * CardForms.Row);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var (first, foot) = (First, table._scroll.VerticalOffset + (_fit * CardForms.Row));
            for (var i = 0; i < _parts.Count; i++)
            {
                var top = (first + i) * CardForms.Row;
                _parts[i].Arrange(new Rect(0, top, finalSize.Width, CardForms.Row));

                // The first row in sight is never the faded one, as in the lists.
                _parts[i].Opacity = i == 0 ? 1 : ListFade.Opacity(top, top + CardForms.Row, foot, ListFade.MoreBelow(foot, _count * CardForms.Row), ListFade.DepthIn(_fit * CardForms.Row));
            }

            return finalSize;
        }
    }
}
