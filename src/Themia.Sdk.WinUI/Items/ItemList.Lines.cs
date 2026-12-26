using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-21615] The lines of a list that are no items: the heading over a group (<see cref="Item.Heading"/>) and the quiet line between two items
/// (<see cref="Item.After"/>), and the line of now (<see cref="Item.Now"/>), one element each, made as its place comes into the card. The pointer falls through them and the keys pass over them.
/// </summary>
public sealed partial class ItemList
{
    private readonly Dictionary<(ItemStackKind Kind, int Index), (FrameworkElement Element, double Height, (bool, bool, bool) Says)> _lines = [];

    private void ClearLines()
    {
        foreach (var (element, _, _) in _lines.Values)
        {
            Children.Remove(element);
        }

        _lines.Clear();
    }

    /// <summary>The element of <paramref name="line"/>, made for its height, on the items' own insets.</summary>
    private FrameworkElement Line(ItemLinePlace line, double width)
    {
        var key = (line.Kind, line.Index);
        var item = _items[line.Index];
        var heading = line.Kind == ItemStackKind.Heading ? item.Heading : null;
        var says = heading?.Says(width - (2 * FamilySpace.Inset), ItemRuler.Measure) ?? default;
        var start = new Thickness(_draw.TextStart(ItemDensities.Of(_style), width), 0, FamilySpace.Inset, 0);
        if (_lines.TryGetValue(key, out var made))
        {
            if (made.Height == line.Height && made.Says == says)
            {
                if (line.Kind == ItemStackKind.Quiet)
                {
                    made.Element.Margin = start;
                }

                return made.Element;
            }

            Children.Remove(made.Element);
        }

        FrameworkElement element = heading is not null ? Head(heading, says, line.Height)
            : line.Kind == ItemStackKind.Now ? new Themia.Sdk.WinUI.Schedule.NowLineView(item.Now, item.Event)
            : Quiet(item, line.Height, start);
        element.IsHitTestVisible = false;
        _lines[key] = (element, line.Height, says);
        Children.Add(element);
        return element;
    }

    /// <summary>A heading's words with what of it stands beside them, its lead drawn by the items' own slot.</summary>
    private Grid Head(ItemHeading heading, (bool Lead, bool Unit, bool End) says, double height)
    {
        var made = SectionHeading.Make(heading.Text, height, heading.Current, says.Unit ? heading.Behind : string.Empty, says.End ? heading.End : string.Empty);
        if (says.Lead && heading.Lead is { } lead)
        {
            var slot = new ItemLeadSlot(_host, FamilyShape.Icon, FamilyShape.Icon, listed: true) { Own = Lead };
            slot.Show(lead, _draw.Stock);
            SectionHeading.Lead(made, slot);
        }

        return made;
    }

    /// <summary>A quiet line's words, Caption in the tertiary role, where its item's text starts.</summary>
    private static TextBlock Quiet(Item item, double height, Thickness start)
    {
        var words = Family.Text(FamilyType.Caption, ColourRole.TextTertiary, item.After);
        words.TextTrimming = TextTrimming.CharacterEllipsis;
        words.MaxLines = 1;
        SectionHeading.Fill(words, height);
        Themia.App.Widgets.ItemMark.Mark(words);
        words.Margin = start;
        return words;
    }

    /// <summary>The lines the card reaches in their places, faded at the foot as the items are; any other taken down.</summary>
    private void ArrangeLines(double width, double foot, bool more)
    {
        foreach (var line in _lay.Between)
        {
            var element = Line(line, width);
            element.Visibility = Visibility.Visible;
            element.Measure(new Size(width, line.Height));
            element.Arrange(new Rect(0, line.Y, width, line.Height));
            LinkShade.Own(element, line.Y > _lay.Header + LayoutMath.Tolerance ? ListFade.Opacity(line.Y, line.Y + line.Height, foot, more) : ListFade.Cut(line.Y + line.Height, foot));
        }

        foreach (var (key, (element, _, _)) in _lines)
        {
            if (!_lay.Between.Any(l => (l.Kind, l.Index) == key))
            {
                element.Visibility = Visibility.Collapsed;
                element.Arrange(default);
            }
        }
    }

    // ---- paging, for a kind that steps through its list (the agenda's days) -------------------------

    /// <summary>[S-23343] Whether the item at <paramref name="index"/> would stand whole in the card with the list at its start.</summary>
    public bool InFirstView(int index) => _lay.Stack is not { } stack || stack.FirstFor(stack.LineOf(index), _lay.Viewport) == 0;

    /// <summary>[S-21617] The item at the card's top: the first the card shows from its start; -1 with none.</summary>
    public int Top => _state is not null || _lay.Boxes.Count == 0 ? -1 : _lay.Boxes[0].Index;

    /// <summary>[S-21617] Whether a line stands before the first shown, and whether one stands after the last.</summary>
    public bool CanGoBack => _state is null && _lay.First > 0;

    public bool CanGoOn => _state is null && _lay.First < _lay.LastFirst;

    /// <summary>[S-21617] Scroll to the item at <paramref name="index"/>, its heading at the card's top, or as near to it as the list's end lets it; the keys' cursor stays where it is.</summary>
    public void GoTo(int index)
    {
        if (_state is not null || index < 0 || index >= _items.Count)
        {
            return;
        }

        _first = Math.Clamp(_lay.Stack?.TopOf(index, _lay.Viewport) ?? _lay.LineOf(index), 0, _lay.LastFirst);
        _carry = 0;
        InvalidateArrange();
    }

    /// <summary>[S-21617] The first line shown is another, or whether there is one before or after it.</summary>
    public event Action? Scrolled;
}
