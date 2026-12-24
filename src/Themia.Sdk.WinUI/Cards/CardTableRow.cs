using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Cards;

/// <summary>[S-21580] One row of a card's small table (<see cref="CardTableView"/>): its cells in the columns' boxes.</summary>
internal sealed partial class CardTableRow : PlacedPanel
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
