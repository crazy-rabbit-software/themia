using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Cards;

/// <summary>
/// [S-21581] The rows of a card's small table (<see cref="CardTableView"/>), as tall as all of them; only those in sight are drawn, however
/// many there are. Not a <c>PlacedPanel</c>: which rows it draws follows the scroll as well as its size.
/// </summary>
internal sealed partial class CardTableRows : Panel
{
    private readonly List<CardTableRow> _parts = [];
    private IReadOnlyList<TableColumn> _columns = [];
    private IReadOnlyList<GraphBox> _boxes = [];
    private IReadOnlyList<TableRow> _shown = [];
    private TextRuler _ruler = new();
    private int _count;
    private int _fit;
    private double _offset;

    /// <summary>Show the first <paramref name="count"/> of <paramref name="rows"/>, <paramref name="fit"/> of them in sight at once.</summary>
    public void Show(IReadOnlyList<TableColumn> columns, IReadOnlyList<GraphBox> boxes, IReadOnlyList<TableRow> rows, int count, int fit, TextRuler ruler)
    {
        (_columns, _boxes, _shown, _count, _fit, _ruler) = (columns, boxes, rows, count, fit, ruler);
        Changed();
    }

    /// <summary>Scrolled <paramref name="offset"/> down.</summary>
    public void ScrollTo(double offset)
    {
        _offset = offset;
        Changed();
    }

    /// <summary>The first row in sight.</summary>
    private int First => Math.Clamp((int)Math.Floor(_offset / CardForms.Row), 0, Math.Max(0, _count - 1));

    /// <summary>Other rows or other places: both passes, said before either runs.</summary>
    private void Changed()
    {
        InvalidateMeasure();
        InvalidateArrange();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
        var first = First;

        // One more than fits: scrolled between two rows, both ends show a part of one.
        var drawn = Math.Min(_fit + 1, _count - first);
        while (_parts.Count < drawn)
        {
            var part = new CardTableRow();
            _parts.Add(part);
            Children.Add(part);
        }

        for (var i = 0; i < _parts.Count; i++)
        {
            var shows = i < drawn;
            _parts[i].Visibility = shows ? Visibility.Visible : Visibility.Collapsed;
            if (shows)
            {
                _parts[i].Show(_columns, _boxes, _shown[first + i], CardForms.Row, _ruler);
                _parts[i].Measure(new Size(width, CardForms.Row));
            }
        }

        return new Size(width, _count * CardForms.Row);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var (first, foot) = (First, _offset + (_fit * CardForms.Row));
        for (var i = 0; i < _parts.Count; i++)
        {
            var top = (first + i) * CardForms.Row;
            _parts[i].Arrange(new Rect(0, top, finalSize.Width, CardForms.Row));

            // The first row in sight is never the faded one, as in the lists.
            _parts[i].Opacity = i == 0 ? ListFade.Cut(top + CardForms.Row, foot) : ListFade.Opacity(top, top + CardForms.Row, foot, ListFade.MoreBelow(foot, _count * CardForms.Row), ListFade.DepthIn(_fit * CardForms.Row));
        }

        return finalSize;
    }
}
