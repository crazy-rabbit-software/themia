using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Cards;

/// <summary>
/// [S-21003] The rows of facts drawn (<see cref="FactRows"/>): as many as stand whole in the height it is given, its own sides kept, so its box is
/// the card's (or a half's) whole width.
/// </summary>
public sealed partial class FactRowsView : PlacedPanel
{
    private sealed class Row
    {
        public TextBlock Name { get; } = Family.Text(FamilyType.Body);

        public TextBlock Value { get; } = Text();

        public ChartBar Bar { get; } = new();

        private static TextBlock Text()
        {
            var text = Family.Text(FamilyType.Body);
            text.TextAlignment = TextAlignment.Right;
            Family.Figures(text);
            return text;
        }
    }

    private readonly TextRuler _ruler = new();
    private readonly List<Row> _drawn = [];
    private IReadOnlyList<FactRow> _rows = [];
    private Func<int, FrameworkElement?>? _lead;
    private bool _bare;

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

    /// <summary>
    /// Show <paramref name="rows"/>; <paramref name="lead"/> gives the 16 mark of a row that has one (<see cref="FactRow.Led"/>), the same element
    /// for the same row every time it is asked.
    /// </summary>
    public void Show(IReadOnlyList<FactRow> rows, Func<int, FrameworkElement?>? lead = null)
    {
        ArgumentNullException.ThrowIfNull(rows);
        _rows = rows;
        _lead = lead;
        Again();
    }

    protected override void Lay(double width, double height)
    {
        var count = FactRows.Count(_rows.Count, height);
        var column = _rows.Take(count).Where(r => r.Share is not null && r.Values.Count > 0).Select(r => Wide(r.Values[0])).DefaultIfEmpty(0).Max();
        for (var i = 0; i < count; i++)
        {
            while (_drawn.Count <= i)
            {
                _drawn.Add(new Row());
            }

            var (row, part) = (_rows[i], _drawn[i]);
            var boxes = FactRows.Of(row, width, [.. row.Names.Select(n => _ruler.Wide(n, FamilyType.Body))], [.. row.Values.Select(Wide)], column, _bare);
            var down = i * CardForms.Row;
            part.Name.Text = row.Names[boxes.Named];
            part.Name.Foreground = Family.Brush(row.Main ? ColourRole.TextPrimary : ColourRole.TextSecondary);
            Put(part.Name, Down(boxes.Name, down));
            if (boxes.Said >= 0)
            {
                Write(part.Value, row.Values[boxes.Said]);
                Put(part.Value, Down(boxes.Value, down));
            }

            if (row.Share is { } share)
            {
                part.Bar.Role(row.BarRole);
                part.Bar.Show(double.IsFinite(share) ? Math.Clamp(share, 0, 1) : 0);
                Put(part.Bar, Down(boxes.Bar, down));
            }

            if (row.Led && _lead?.Invoke(i) is { } lead)
            {
                Put(lead, Down(boxes.Lead, down));
            }
        }
    }

    private static GraphBox Down(GraphBox box, double down) => box with { Y = box.Y + down };

    private double Wide(FactValue value) => _ruler.Wide(value.Text, FamilyType.Body);

    /// <summary>Write a value's pieces: what is read in the primary text, its unit and the words round it in the secondary.</summary>
    internal static void Write(TextBlock text, FactValue value)
    {
        text.Inlines.Clear();
        foreach (var piece in value.Pieces)
        {
            text.Inlines.Add(Family.Run(FamilyType.Body, piece.Quiet ? ColourRole.TextSecondary : ColourRole.TextPrimary, piece.Text));
        }
    }
}
