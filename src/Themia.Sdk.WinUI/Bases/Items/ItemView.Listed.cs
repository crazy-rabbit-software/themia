using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Glyphs = Themia.App.Shell.Glyphs;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-21594] The one list item drawn: a row of a List in its item size, a table's row, a desktop icon's cell. <see cref="ItemRows"/> says
/// what stands where for the box it gets; this puts one element there for each text, the lead, the bar, the button, the controls and
/// the slider, and decides nothing itself. Every list draws it: the item base's, the kit's (<see cref="KitItemFace"/>), the file lists'.
/// </summary>
public sealed partial class ItemView
{
    /// <summary>The panel its parts stand in; null for a lone item's face, a tile and a kind's own cell.</summary>
    private readonly ItemRowPanel? _listed;

    private readonly Dictionary<(ItemPieceAt At, int Index), FrameworkElement> _pieces = [];
    private readonly Dictionary<FrameworkElement, ItemPiece> _written = [];
    private ItemLines _lines = new();
    private ItemDraw _listDraw = new([], default);
    private double _markRoom;
    private (Size Box, object Type, ItemRowLay Lay)? _rowLay;

    /// <summary>The end's words are being written here; any other change of them is the ticker's.</summary>
    private bool _writing;

    /// <summary>Whether it is a list's item.</summary>
    internal bool IsListed => _listed is not null;

    private ItemRowPanel BuildListed()
    {
        _pieces[(ItemPieceAt.Name, 0)] = _title;
        _pieces[(ItemPieceAt.End, 0)] = _end;
        _lead.VerticalAlignment = VerticalAlignment.Top;
        _lead.HorizontalAlignment = HorizontalAlignment.Left;
        _bar.VerticalAlignment = VerticalAlignment.Top;
        _bar.Quiet = !ItemShares.Is(_style);
        if (ItemShares.Is(_style))
        {
            _bar.Thick();
        }

        _bar.Visibility = _action.Visibility = _end.Visibility = Visibility.Collapsed;
        _action.HorizontalAlignment = HorizontalAlignment.Stretch;
        _end.RegisterPropertyChangedCallback(TextBlock.TextProperty, (_, _) =>
        {
            // The ticker wrote a new age on the end: its words are the item's now, and may be wider.
            if (!_writing && _end.Text.Length > 0 && Item is { End: { Kind: ItemEndKind.Text, Second.Length: 0 } end } item && end.Value != _end.Text)
            {
                Item = item with { End = end with { Value = _end.Text } };
                Relay();
            }
        });
        return new ItemRowPanel(this) { Children = { _lead, _title, _end, _bar, _action } };
    }

    /// <summary>[S-21616] An event's row, in place of the item's own parts; null until the item is one.</summary>
    private Themia.Sdk.WinUI.Schedule.EventRowView? _event;

    /// <summary>[S-21616] <paramref name="item"/>'s event drawn by the one event row in a List; a table's row and a cell say it by their columns and facts.</summary>
    private bool ShowEvent(Item item, ItemDraw draw)
    {
        var shows = item.Event is not null && _icon is null && _style != ItemStyle.Table;
        if (shows && _event is null)
        {
            _event = new Themia.Sdk.WinUI.Schedule.EventRowView();
            _event.SizeChanged += (_, _) => Rule(); // [S-20495] its text starts elsewhere in a narrow row
            Children.Add(_event);
        }

        Stand(_event, shows);
        Stand(_listed, !shows);
        if (shows)
        {
            _event!.Show(item.Event!, draw.Shape.Action && !draw.Hidden.Contains(ItemPart.End) ? _ => Acted?.Invoke(this) : null);
            ToolTipService.SetToolTip(this, item.Tooltip.Length > 0 ? item.Tooltip : null);
        }

        return shows;
    }

    private void ShowListed(Item item, ItemDraw draw)
    {
        if (ShowEvent(item, draw))
        {
            return;
        }

        var density = Density(item);
        var lines = _style == ItemStyle.Table || _icon is not null ? new ItemLines() : item.Lines ?? ItemLines.Of(item, density, draw.Hidden);
        _lines = draw.Led is { } led && !item.Control ? lines with { Lead = led } : lines;
        _listDraw = draw;

        var hidden = draw.Hidden.Contains(ItemPart.Lead);
        if (item.Lead is { } lead && !hidden && (_icon is not null || _style == ItemStyle.Table || ItemShares.Is(_style) || _lines.Lead != ItemLeadKind.None))
        {
            // The side its size has; a narrower item takes it down as it is laid.
            _lead.Fit(_icon is { } cell ? cell.IconSide : _style == ItemStyle.Table || ItemShares.Is(_style) ? FamilyShape.Icon : Math.Max(FamilyShape.Icon, ItemLeads.Side(_lines.Lead, density)), cell: _icon is not null);
            _lead.Show(lead, draw.Stock);
        }

        if (item.Slider is { } level)
        {
            // [S-21618] The level where the row has no room for its slider.
            _bar.Show(double.IsFinite(level.Percent) ? Math.Clamp(level.Percent / 100, 0, 1) : 0, 0);
            _bar.Role(level.Role);
            _bar.Segments(null);
        }
        else if (item.Bar is { } bar)
        {
            _bar.Show(Math.Clamp(bar.To, 0, 1), Math.Clamp(bar.From, 0, 1));
            _bar.Role(bar.Role);
            _bar.Segments(bar.Segments);
        }

        if (item.End is { Kind: ItemEndKind.Action } action)
        {
            _action.IsEnabled = action.Enabled;
            if (_action.Content is TextBlock words)
            {
                words.Text = action.Value;
            }
        }

        var controls = _icon is null && _style != ItemStyle.Table ? ItemControls.Shown(item.Controls, ControlsPlace.Slot) : [];
        if (controls.Count > 0 && _controls is null)
        {
            _controls = new ItemControlsPanel();
            _listed!.Children.Add(_controls);
        }

        _controls?.Show(controls, controls.Count > 0 ? ControlsPlace.Slot : ControlsPlace.None);
        ShowListedSlider(item);
        ShowCourse(item);
        if (_style == ItemStyle.Table && draw.Shape.Thick && _bar.Quiet)
        {
            _bar.Quiet = false;
            _bar.Thick();
        }

        ShowLeadPress(item);

        // A table's cells stand from the start: what fills one later (a count, a repository's state) finds it.
        for (var i = 0; _style == ItemStyle.Table && i < item.Cells.Count; i++)
        {
            Piece(ItemPieceAt.Fact, i, item.Cells[i].Glyph is not null);
        }

        var tooltip = _icon is { } icon ? icon.TooltipOf(item, draw.Hidden) : item.Tooltip;
        ToolTipService.SetToolTip(this, tooltip.Length > 0 ? tooltip : null);
        Relay();
    }

    /// <summary>[S-16976] A table cell's words changed after it was drawn (a folder's count, a repository's state came in).</summary>
    public void SetCell(int index, string text)
    {
        if (Item is { } item && index >= 0 && index < item.Cells.Count && item.Cells[index].Text != text)
        {
            Item = item with { Cells = [.. item.Cells.Select((c, i) => i == index ? c with { Text = text } : c)] };
            Relay();
        }
    }

    /// <summary>[S-22705] The item's course; null until its list type draws one.</summary>
    private ItemGraphView? _course;

    private void ShowCourse(Item item)
    {
        if (_style is not (ItemStyle.ChartRows or ItemStyle.ChartColumns))
        {
            return;
        }

        if (_course is null)
        {
            _course = new ItemGraphView(ItemGraphAt.Under);
            _listed!.Children.Add(_course);
        }

        _course.Show(item.Course ?? ItemGraph.Empty);
    }

    /// <summary>[S-22702] What the item keeps free at its start and its end, as its list lays it.</summary>
    internal void Sides(double start, double end)
    {
        if (_sides != (start, end))
        {
            _sides = (start, end);
            Relay();
        }
    }

    private (double Start, double End) _sides;

    /// <summary>[S-22702] How wide it draws in its box where items share the card's width: what is alike of them, as the outer boxes run on to the card's edge; null for any other.</summary>
    public double? DrawnWidth => ItemShares.Shares(_style) ? Math.Max(0, ActualWidth - _sides.Start - _sides.End) : null;

    private void Relay()
    {
        _rowLay = null;
        _listed!.InvalidateMeasure();
    }

    /// <summary>[S-12834] The status mark's room at the right of the first line; the part it stands before, null where it keeps the corner.</summary>
    private FrameworkElement? ListedRoom(double room)
    {
        if (_icon is not null)
        {
            return null;
        }

        if (_event is { Visibility: Visibility.Visible } row)
        {
            // Its row ends sooner by the mark's room; the mark keeps its corner.
            row.Margin = new Thickness(0, 0, room, 0);
            return null;
        }

        if (room != _markRoom)
        {
            _markRoom = room;
            Relay();
        }

        if (room <= 0 || _rowLay is not { Lay: { } lay })
        {
            return null;
        }

        if (_style == ItemStyle.Table)
        {
            // Before the last column, wherever the user put which part; a table of names alone leaves the mark its corner.
            var last = lay.Pieces.Where(p => p.At != ItemPieceAt.Name).OrderByDescending(p => p.Box.X + p.Box.Width).FirstOrDefault();
            return lay.Button is { } at && (last is null || at.X > last.Box.X) ? _action : last is null ? null : _pieces.GetValueOrDefault((last.At, last.Index));
        }

        var name = lay[ItemPieceAt.Name];
        return lay[ItemPieceAt.End] is { } end && name is not null && end.Box.Y < name.Box.Y + name.Step.LineHeight
            ? lay[ItemPieceAt.Before] is null ? _end : _pieces[(ItemPieceAt.Before, 0)]
            : lay.Button is not null ? _action : null;
    }

    /// <summary>[S-21619] The list's item size; a control row's one line in every size.</summary>
    private ItemDensity Density(Item item) => item.Control ? ItemDensity.Compact : ItemDensities.Of(_style);

    /// <summary>What stands where in a box of <paramref name="size"/>.</summary>
    internal ItemRowLay LayIn(Size size)
    {
        if (Item is not { } item)
        {
            return new ItemRowLay([]);
        }

        if (_rowLay is { } laid && laid.Box == size && ReferenceEquals(laid.Type, FamilyLook.Type))
        {
            return laid.Lay;
        }

        var measure = ItemRuler.Measure;
        var hidden = _listDraw.Hidden;
        ItemRowLay lay;
        if (_icon is { } cell)
        {
            lay = ItemRows.Cell(item, cell, size.Width, size.Height, measure, hidden);
        }
        else if (_style == ItemStyle.Table)
        {
            lay = ItemRows.Table(item, ItemRoom.Table(_listDraw.Columns ?? [], _markRoom), size.Height, measure, hidden, FamilySpace.InsetAt(size.Width), _listDraw.Shape.Thick ? ItemShares.TableBar : FamilyShape.Track);
        }
        else if (ItemShares.Is(_style))
        {
            var side = FamilySpace.InsetAt(size.Width);
            var (start, end) = ItemShares.Shares(_style) ? _sides : (side, side);
            lay = ItemShares.Lay(item, _style, size.Width, size.Height, start, end, measure, hidden, _listDraw.NameWidth, _markRoom);
        }
        else
        {
            var controls = 0.0;
            if (_controls is { Shown.Count: > 0 } shown)
            {
                shown.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                controls = Math.Ceiling(shown.DesiredSize.Width);
            }

            lay = ItemRows.Lay(item, _lines, Density(item), size.Width, size.Height, measure, hidden, _markRoom, controls, item.Control ? 0 : _listDraw.EndWidth, _listDraw.NameWidth, item.Control ? _listDraw.TextStart(ItemDensities.Of(_style), size.Width) : 0, item.End?.Kind == ItemEndKind.Reading ? _listDraw.Ends.Reading : _listDraw.Ends.Word, _listDraw.ContextWidth);
        }

        _rowLay = (size, FamilyLook.Type, lay);
        Write(lay);
        Rule();
        return lay;
    }

    /// <summary>The words of <paramref name="lay"/> on their elements, and what it does not draw taken down.</summary>
    private void Write(ItemRowLay lay)
    {
        foreach (var piece in lay.Pieces)
        {
            var element = Piece(piece.At, piece.Index, piece.Glyph is not null);
            Stand(element, true);
            if (_written.TryGetValue(element, out var was) && was with { Box = piece.Box } == piece && (element as TextBlock)?.Text is var now && (now is null || now == piece.Words.Drawn))
            {
                continue;
            }

            _written[element] = piece;
            if (element is TextBlock text)
            {
                _writing = true;
                Words(text, piece);
                _writing = false;
                if (piece.At == ItemPieceAt.Name)
                {
                    // [S-186] Done is struck through.
                    text.TextDecorations = Item?.Done == true ? Windows.UI.Text.TextDecorations.Strikethrough : Windows.UI.Text.TextDecorations.None;
                }
            }
            else if (element is FontIcon icon)
            {
                icon.Glyph = piece.Glyph!.Length > 0 ? piece.Glyph : Glyphs.File;
                icon.Opacity = piece.Glyph.Length > 0 ? 1 : 0;
                icon.Foreground = Family.Brush(piece.Words.Runs[0].Role);
                icon.HorizontalAlignment = piece.Align == InkAlign.End ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            }
        }

        foreach (var (key, element) in _pieces)
        {
            if (!lay.Pieces.Any(p => p.At == key.At && p.Index == key.Index))
            {
                _written.Remove(element);
                Stand(element, false);
            }
        }

        var leads = lay.Lead is not null && Item?.Lead is not null && !_listDraw.Hidden.Contains(ItemPart.Lead);
        Stand(_lead, leads);
        if (leads)
        {
            _lead.Fit(lay.Lead!.Value.Width, cell: _icon is not null);
        }

        Stand(_bar, lay.Bar is not null);
        Stand(_action, lay.Button is not null);
        Stand(_controls, lay.Controls is not null);
        Stand(_seek, lay.Slider is not null);
        Stand(_course, lay.Plot is not null);
    }

    private static void Words(TextBlock text, ItemPiece piece)
    {
        var runs = piece.Words.Runs;
        if (runs.Count == 1)
        {
            Family.Step(text, piece.Step with { SemiBold = runs[0].Strong });
            text.Foreground = Family.Brush(runs[0].Role);
            text.Text = runs[0].Text;
        }
        else
        {
            Family.Step(text, piece.Step with { SemiBold = false });
            text.Inlines.Clear();
            foreach (var run in runs)
            {
                var words = Family.Run(piece.Step with { SemiBold = run.Strong }, run.Role, run.Text);
                if (run.Icon)
                {
                    words.FontFamily = Family.IconFont;
                }

                text.Inlines.Add(words);
            }
        }

        text.MaxLines = piece.Lines;
        text.TextWrapping = piece.Lines > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap;
        text.TextAlignment = piece.Align switch { InkAlign.End => TextAlignment.Right, InkAlign.Center => TextAlignment.Center, _ => TextAlignment.Left };
    }

    /// <summary>The element of a piece, made the first time it is asked for.</summary>
    private FrameworkElement Piece(ItemPieceAt at, int index, bool glyph)
    {
        if (_pieces.TryGetValue((at, index), out var element) && element is FontIcon == glyph)
        {
            return element;
        }

        if (element is not null)
        {
            _written.Remove(element);
            _listed!.Children.Remove(element);
        }

        if (glyph)
        {
            element = Family.Glyph(Glyphs.File, FamilyShape.Icon, ColourRole.TextSecondary);
            element.VerticalAlignment = VerticalAlignment.Center;
        }
        else
        {
            var text = Line(FamilyType.Caption, ColourRole.TextSecondary);
            Family.Figures(text);
            text.VerticalAlignment = VerticalAlignment.Top;
            element = text;
        }

        _pieces[(at, index)] = element;
        _listed!.Children.Add(element);
        return element;
    }

    /// <summary>A part shown or taken down; a name another box stands in for (a rename) stays down.</summary>
    private void Stand(FrameworkElement? part, bool stands)
    {
        if (part is null || (stands && ReferenceEquals(part, _title) && _listed!.StandIn is not null))
        {
            return;
        }

        var to = stands ? Visibility.Visible : Visibility.Collapsed;
        if (part.Visibility != to)
        {
            part.Visibility = to;
        }
    }

    /// <summary>Its parts with their boxes, for the panel to measure and arrange.</summary>
    internal IEnumerable<(FrameworkElement Part, GraphBox Box)> Placed(ItemRowLay lay)
    {
        foreach (var piece in lay.Pieces)
        {
            if (piece.At == ItemPieceAt.Name && _listed!.StandIn is { } stand)
            {
                yield return (stand, piece.Box);
                continue;
            }

            yield return (_pieces[(piece.At, piece.Index)], piece.Box);
        }

        (FrameworkElement? Part, GraphBox? Box)[] parts = [(_lead, lay.Lead), (_bar, lay.Bar), (_action, lay.Button), (_controls, lay.Controls), (_seek, lay.Slider), (_course, lay.Plot)];
        foreach (var (part, box) in parts)
        {
            if (part is not null && box is { } at && part.Visibility == Visibility.Visible)
            {
                yield return (part, at);
            }
        }
    }

    /// <summary>What stands in for the name (a rename's box): the one child that is no part of the item's.</summary>
    internal FrameworkElement? Foreign(UIElementCollection children)
        => children.OfType<FrameworkElement>().FirstOrDefault(c => !ReferenceEquals(c, _lead) && !ReferenceEquals(c, _bar) && !ReferenceEquals(c, _action)
            && !ReferenceEquals(c, _controls) && !ReferenceEquals(c, _seek) && !ReferenceEquals(c, _course) && !_pieces.ContainsValue(c));
}

/// <summary>[S-21594] An item's parts, each in the box <see cref="ItemRows"/> gives it.</summary>
internal sealed partial class ItemRowPanel(ItemView item) : Panel
{
    /// <summary>The box standing in for the name while it is renamed.</summary>
    public FrameworkElement? StandIn => item.Foreign(Children);

    /// <summary>[S-22716] The box it was arranged in last (<see cref="ItemShares.Settled"/>).</summary>
    private Size _arranged;

    protected override Size MeasureOverride(Size availableSize)
    {
        var size = new Size(
            double.IsFinite(availableSize.Width) ? availableSize.Width : ItemLayout.NaturalWidth,
            double.IsFinite(availableSize.Height) ? availableSize.Height : ItemLayout.RowNatural(ItemDensities.Of(item.Arrangement)));
        Lay(item.LayIn(ItemShares.Settled(size.Width, size.Height, _arranged.Width, _arranged.Height) ? _arranged : size), arrange: false);
        return size;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        _arranged = finalSize;
        Lay(item.LayIn(finalSize), arrange: true);
        return finalSize;
    }

    /// <summary>[S-21594] A part on the display's own pixels ([S-21005]): what stands at the item's right holds its right edge, so nothing passes the inset by the layout's rounding.</summary>
    private (double X, double Width) OnPixels(FrameworkElement part, GraphBox box)
    {
        var scale = XamlRoot?.RasterizationScale ?? 1;
        var (from, length) = CardPixels.On(box.X, box.Width, scale, fromEnd: false);
        var (last, wide) = CardPixels.On(box.X, box.Width, scale, fromEnd: true);
        return part switch
        {
            // A bar gives a pixel of its length rather than an edge.
            ChartBar => (from, Math.Max(0, last + wide - from)),
            TextBlock { TextAlignment: TextAlignment.Right } or Button or ItemControlsPanel => (last, wide),
            _ => (from, length),
        };
    }

    private void Lay(ItemRowLay lay, bool arrange)
    {
        var placed = item.Placed(lay).ToList();
        foreach (var (part, box) in placed)
        {
            // A box laid anew in the arrange (another size than was measured) is measured in it first.
            part.Measure(new Size(box.Width, box.Height));
            if (arrange)
            {
                var (x, width) = OnPixels(part, box);
                part.Arrange(new Rect(x, box.Y, width, box.Height));
            }
        }

        if (!arrange)
        {
            return;
        }

        foreach (var child in Children)
        {
            if (!placed.Any(p => ReferenceEquals(p.Part, child)))
            {
                child.Arrange(default);
            }
        }
    }
}

/// <summary>[S-21594] The texts of every list measured as they are drawn: one ruler for all of them.</summary>
public static class ItemRuler
{
    private static readonly TextRuler Ruler = new();
    private static readonly Dictionary<TypeStep, double> Baselines = [];
    private static object? _type;

    /// <summary>What <see cref="ItemRows"/> asks: a text's width on a step, a step's base line.</summary>
    public static ItemMeasure Measure { get; } = new(Ruler.Wide, Baseline);

    private static double Baseline(TypeStep step)
    {
        if (!ReferenceEquals(_type, FamilyLook.Type))
        {
            _type = FamilyLook.Type;
            Baselines.Clear();
        }

        if (!Baselines.TryGetValue(step, out var line))
        {
            var text = Family.Text(step, ColourRole.TextPrimary, "x");
            text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Baselines[step] = line = text.BaselineOffset;
        }

        return line;
    }
}
