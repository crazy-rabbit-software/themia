using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Items;

/// <summary>[S-16954] What every item of a draw shares: the parts left out, the parts' order, what the list draws, a table's columns.</summary>
/// <param name="Hidden">The parts the user left out.</param>
/// <param name="Shape">The parts the list draws (its items' one size follows it).</param>
/// <param name="Stock">Drives wear their kinds' stock icons (a render's).</param>
/// <param name="Columns">A table's columns, every row's the same; empty in the other arrangements.</param>
/// <param name="Inner">A table row's width inside its side insets: its columns' room.</param>
/// <param name="EndWidth">[S-17181] The one width of a List or Column list item's end where the list's columns are even; 0 its own.</param>
public sealed record ItemDraw(IReadOnlyCollection<ItemPart> Hidden, ItemShape Shape, bool Stock = false, IReadOnlyList<ItemColumn>? Columns = null, double Inner = 0, double EndWidth = 0)
{
    /// <summary>Whether <paramref name="item"/> draws <paramref name="part"/>: it has one and the user did not leave it out.</summary>
    public bool Draws(Item item, ItemPart part) => item.Has(part) && !Hidden.Contains(part);
}

/// <summary>
/// [S-16940] [S-16631] One item of the item base, in its arrangement's face (owner, 2026-11-23: "they have to share the base ...
/// it is just so that they look as similar as possible"). <b>List</b>: in the card's inset its lead (36: a drive's own picture,
/// a glyph at 28), 8, its title (Body, primary, left-aligned, cut with its ellipsis) with its subtitle right under it
/// (Caption, secondary), 12, its end (a reading: its number and its unit on one line, [S-17730]; a text; a button) at the item's end; 12 under that row the bar across
/// it, the inset under the bar. <b>Column list</b> (the Compact density, [S-17331]): one line, a 16 lead, the title and its
/// subtitle after it on that line in Body secondary (dropped where the title leaves it no room), the end in Body, the bar under it.
/// <b>Dense list</b> (the Dense density, [S-17470]): the List item tighter, 40 tall: a 24 lead, the title (Body) over its subtitle
/// (Caption), the end in Caption, all centred down the row.
/// <b>Row list</b> and <b>Grid</b>: a column of its parts, centred: the title, the 32 lead, the end, the bar (standing up in a
/// row list), the subtitle, the note. <b>Table</b>: each part in its column. [S-17730] A bar under the value (the devices', the
/// readings') lies under the item's end instead, as wide as the value block is tall (<see cref="ItemLayout.BlockSide"/>), its
/// right end one inset from the item's edge (<see cref="ItemLayout.EndPlace"/>), the value's line centred over it; an item
/// without a bar ends its line on that edge (WR-21): in a List item, a Dense and a Column list row; a grid's card draws it as
/// its track under the parts. A part the item has none of, or the user left
/// out ([S-16670]), takes no room and is not drawn: the others close up. The item is its box edge to edge (WR-3): the list
/// lights it under the pointer.
/// </summary>
public sealed partial class ItemView : Grid
{
    private readonly ItemStyle _style;
    private readonly ItemLeadSlot _lead;
    private readonly TextBlock _title;
    private readonly TextBlock _subtitle;
    private readonly TextBlock _note;
    private readonly StackPanel? _reading;
    private readonly TextBlock _figure;
    private readonly TextBlock _end;
    private readonly TextBlock _second;
    private readonly StackPanel _ends;
    private readonly Button _action;
    private readonly ChartBar _bar;
    private readonly Panel? _texts;
    private readonly ItemBarAt _barAt;
    private readonly bool _side;

    // [S-17730] A Dense or Compact row's end with its bar under it (a List item's is its reading's block).
    private readonly StackPanel? _endBlock;

    /// <summary>An item in <paramref name="style"/>, its bar under it or (<paramref name="barAt"/> Side) up at its right side.</summary>
    public ItemView(IWidgetHost host, ItemStyle style, ItemBarAt barAt = ItemBarAt.Under)
    {
        ArgumentNullException.ThrowIfNull(host);
        _style = style;

        // [S-17180] A row list's bar stands in its column and a table's is its column, and a grid's card draws it under its
        // parts, wherever the kind puts it.
        _barAt = barAt;
        _side = barAt == ItemBarAt.Value && style is ItemStyle.List or ItemStyle.DenseList or ItemStyle.ColumnList;
        Background = Family.Brush(ColourRole.Clear);

        // [S-12831] An item of its widget: the layout dump and the item check see its box.
        ItemMark.Mark(this);

        var vertical = style is ItemStyle.RowList or ItemStyle.Grid;
        var compact = style is ItemStyle.ColumnList or ItemStyle.Table;
        var dense = style == ItemStyle.DenseList;

        // [S-17330] [S-17470] A density's row takes its lead from the one place every list's does (ItemLayout).
        var (side, glyph) = style switch
        {
            _ when ItemDensities.IsRow(style) => (ItemLayout.LeadSide(ItemDensities.Of(style)), ItemLayout.LeadGlyph(ItemDensities.Of(style))),
            _ when vertical => (FamilyShape.IconLarge, FamilyShape.IconLarge),
            _ => (FamilyShape.Icon, FamilyShape.Icon),
        };
        _lead = new ItemLeadSlot(host, side, glyph);

        _title = Line(FamilyType.Body, ColourRole.TextPrimary);
        // [S-17331] A compact row's subtitle stands on the title's line, so in its type.
        _subtitle = Line(vertical || compact ? FamilyType.Body : FamilyType.Caption, ColourRole.TextSecondary);
        _note = Line(FamilyType.Caption, ColourRole.TextSecondary);
        // [S-17470] A dense row's end in Caption, as its second line.
        _end = Line(dense ? FamilyType.Caption : FamilyType.Body, ColourRole.TextSecondary);
        _second = Line(dense ? FamilyType.Caption : FamilyType.Body, ColourRole.TextSecondary);
        _end.TextTrimming = TextTrimming.None;
        _second.TextTrimming = TextTrimming.None;
        Family.Figures(_end);
        Family.Figures(_second);
        _ends = new StackPanel { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S2, VerticalAlignment = VerticalAlignment.Center, Children = { _end, _second } };
        _action = ControlsBlock.TextButton(string.Empty, main: true, () => Acted?.Invoke(this));
        _action.VerticalAlignment = VerticalAlignment.Center;
        _bar = new ChartBar(vertical: style == ItemStyle.RowList);

        // [S-17730] A reading's number and its unit on one line, the unit at the number's size (owner, 2026-12-09: "the unit
        // should be shown in the same font size as the value itself"); right-aligned at the item's edge, or centred over its
        // bar where it has one (LayValue).
        _figure = Line(ItemLayout.ValueType, ColourRole.TextPrimary);
        _figure.TextTrimming = TextTrimming.None;
        _figure.HorizontalAlignment = HorizontalAlignment.Right;
        _figure.TextAlignment = TextAlignment.Right;
        Family.Figures(_figure);
        if (style == ItemStyle.List)
        {
            _reading = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Children = { _figure } };
        }

        if (_side)
        {
            // The bar under the value: as wide as the block is tall, its gap over it.
            var density = ItemDensities.Of(style);
            _bar.Width = ItemLayout.BlockSide(density);
            _bar.Height = FamilyShape.Track;
            _bar.HorizontalAlignment = HorizontalAlignment.Center;
            _bar.Margin = new Thickness(0, ItemLayout.BarGap(density), 0, 0);
            if (_reading is not null)
            {
                _reading.Children.Add(_bar);
            }
            else
            {
                _ends.VerticalAlignment = VerticalAlignment.Top;
                _endBlock = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Children = { _ends, _bar } };
            }
        }

        if (vertical)
        {
            BuildStack();
        }
        else if (style == ItemStyle.Table)
        {
            Padding = new Thickness(FamilySpace.Inset, 0, FamilySpace.Inset, 0);
            foreach (var part in new FrameworkElement[] { _lead, _title, _subtitle, _note, _ends, _action, _bar })
            {
                part.VerticalAlignment = VerticalAlignment.Center;
                Children.Add(part);
            }

            _bar.HorizontalAlignment = HorizontalAlignment.Stretch;
            _ends.HorizontalAlignment = HorizontalAlignment.Right;
            _action.HorizontalAlignment = HorizontalAlignment.Right;
        }
        else
        {
            _texts = compact
                ? new ItemLinePanel { VerticalAlignment = VerticalAlignment.Center, Children = { _title, _subtitle } }
                : new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _title, _subtitle } };
            BuildRow(compact, dense);
        }
    }

    private Thickness? _padding;
    private double _room;

    /// <summary>
    /// [S-12834] The status mark stands beside the top end item's parts, never over them, and never moves its end (WR-21: the
    /// value at one place in every item and state). A row with an end (a value, a time, a button) takes the
    /// <paramref name="width"/> from its texts, between them and the end, and returns the part the mark stands before (centred
    /// on it); a row with none, or a face of another shape, ends its parts that much sooner and returns null (the mark keeps
    /// the card's top end corner). 0: as laid.
    /// </summary>
    public FrameworkElement? Room(double width)
    {
        var room = double.IsFinite(width) ? Math.Max(0, width) : 0;
        _padding ??= Padding;
        var basis = _padding.Value;
        var row = ItemDensities.IsRow(_style) && ColumnDefinitions.Count > 2;
        var end = row ? ShownEnd() : null;
        Padding = basis with { Right = basis.Right + (end is null ? room : 0) };
        _room = end is null ? 0 : room;
        if (row)
        {
            // Every part of the end column (one shows): the gap before it and the mark's room.
            var before = new Thickness(FamilySpace.S3 + _room, 0, 0, 0);
            foreach (var part in new FrameworkElement?[] { _reading, _endBlock ?? _ends, _action })
            {
                if (part is not null)
                {
                    part.Margin = before;
                }
            }
        }

        return end switch
        {
            null => null,
            _ when ReferenceEquals(end, _reading) => _figure,
            _ when ReferenceEquals(end, _endBlock) => _ends,
            _ => end,
        };
    }

    /// <summary>The end part shown in the row's end column (the reading, the end's texts or block, the button), or null.</summary>
    private FrameworkElement? ShownEnd()
        => _reading is { Visibility: Visibility.Visible } reading ? reading
            : _ends.Visibility == Visibility.Visible ? _endBlock ?? (FrameworkElement)_ends
            : _action.Visibility == Visibility.Visible ? _action
            : null;

    /// <summary>[S-17180] Where its bar stands (made so: a list whose bar moves makes its items again).</summary>
    public ItemBarAt BarAt => _barAt;

    /// <summary>The item it shows; null before the first.</summary>
    public Item? Item { get; private set; }

    /// <summary>The lead's slot (a widget's own picture is hooked on it).</summary>
    public ItemLeadSlot Lead => _lead;

    /// <summary>[S-17332] The title's words (a kit row's rename box stands in their box).</summary>
    public TextBlock TitleText => _title;

    /// <summary>[S-17332] The end's text (a kit row's age, rewritten on the ticker).</summary>
    public TextBlock EndText => _end;

    /// <summary>[S-16948] The end's button was pressed (Join).</summary>
    public event Action<ItemView>? Acted;

    /// <summary>A text line of the item: one line, cut with its ellipsis.</summary>
    private static TextBlock Line(TypeStep step, ColourRole role)
    {
        var text = Family.Text(step, role);
        text.TextWrapping = TextWrapping.NoWrap;
        text.TextTrimming = TextTrimming.CharacterEllipsis;
        text.MaxLines = 1;
        return text;
    }

    /// <summary>
    /// [S-16631] [S-16943] The row faces: the lead, the texts, the end; the bar under them. [S-17730] Or the bar under the
    /// item's value, in its end's block (<see cref="ItemLayout.EndPlace"/>), every part centred down the item; every item's
    /// end stands one inset from its right edge with a bar or without (WR-21).
    /// </summary>
    private void BuildRow(bool compact, bool dense)
    {
        Padding = compact || dense || _side
            ? new Thickness(FamilySpace.Inset, 0, FamilySpace.Inset, 0)
            : new Thickness(FamilySpace.Inset, FamilySpace.ContentTop, FamilySpace.Inset, 0);
        FrameworkElement ends = _endBlock is null ? _ends : _endBlock;
        ends.Margin = new Thickness(FamilySpace.S3, 0, 0, 0);
        _ends.HorizontalAlignment = HorizontalAlignment.Right;
        _action.Margin = new Thickness(FamilySpace.S3, 0, 0, 0);
        _action.HorizontalAlignment = HorizontalAlignment.Right;

        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        if (_side)
        {
            // One row, every part centred down it: the bar is in the end's block (the reading's, a dense or compact end's).
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            _lead.Margin = new Thickness(0, 0, FamilySpace.GlyphGap, 0);
            _lead.VerticalAlignment = VerticalAlignment.Center;
            Place(_lead, 0, 0);
        }
        else if (compact || dense)
        {
            // [S-17331] [S-17470] The Compact row's one line (a Dense row's two) centred in the row, the bar's track 4 under it
            // (its 8 the row's natural adds).
            _lead.Margin = new Thickness(0, 0, FamilySpace.GlyphGap, 0);
            _bar.Margin = new Thickness(0, 0, 0, FamilySpace.S1);
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Place(_lead, 0, 0);
            Place(_bar, 1, 0, 3);
        }
        else
        {
            _lead.Margin = new Thickness(0, 0, FamilySpace.GlyphGap, 0);
            _bar.Margin = new Thickness(0, FamilySpace.S3, 0, 0);
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Place(_lead, 0, 0);
            Place(_bar, 1, 0, 3);
        }

        Place(_texts!, 0, 1);
        if (_reading is not null)
        {
            _reading.Margin = new Thickness(FamilySpace.S3, 0, 0, 0);
            Place(_reading, 0, 2);
        }

        Place(ends, 0, 2);
        Place(_action, 0, 2);
    }

    /// <summary>
    /// [S-17181] The width its end takes now (the reading, the text or the button with the 12 before it; 0 for none): a list
    /// of even columns holds every item's end to the widest.
    /// </summary>
    public double EndWidth()
    {
        if (ShownEnd() is not { } end)
        {
            return 0;
        }

        // [S-12834] The status mark's room before the top end item's end is the texts', never the end's.
        end.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        return Math.Max(0, end.DesiredSize.Width - _room);
    }

    /// <summary>[S-17181] Hold its end's column to <paramref name="width"/> (0: its own), the end on the column's end.</summary>
    public void HoldEnd(double width)
    {
        if (ItemDensities.IsRow(_style) && ColumnDefinitions.Count > 2)
        {
            ColumnDefinitions[2].MinWidth = double.IsFinite(width) ? Math.Max(0, width) : 0;
        }
    }

    /// <summary>[S-16942] [S-16944] The column faces: the parts stacked and centred; a row list's bar standing up in what is left.</summary>
    private void BuildStack()
    {
        var standing = _style == ItemStyle.RowList;
        Padding = standing
            ? new Thickness(FamilySpace.S1, FamilySpace.ContentTop, FamilySpace.S1, FamilySpace.Inset)
            : new Thickness(FamilySpace.S2, FamilySpace.S2, FamilySpace.S2, FamilySpace.S2);
        _title.TextAlignment = TextAlignment.Center;
        _subtitle.TextAlignment = TextAlignment.Center;
        _note.TextAlignment = TextAlignment.Center;
        _ends.HorizontalAlignment = HorizontalAlignment.Center;
        _action.HorizontalAlignment = HorizontalAlignment.Center;
        _lead.HorizontalAlignment = HorizontalAlignment.Center;
        _bar.HorizontalAlignment = standing ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;

        // The parts in stacks (a stack's spacing skips a part not drawn, a grid's row spacing would not): over and under a
        // row list's standing bar, which takes the room they leave; a card's parts together in its middle, the bar a track.
        var top = new StackPanel { Spacing = FamilySpace.S1, Children = { _title, _lead, _ends, _action } };
        var under = new StackPanel { Spacing = FamilySpace.S1, Children = { _subtitle, _note } };
        RowDefinitions.Add(new RowDefinition { Height = standing ? GridLength.Auto : new GridLength(1, GridUnitType.Star) });
        RowDefinitions.Add(new RowDefinition { Height = standing ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = standing ? GridLength.Auto : new GridLength(1, GridUnitType.Star) });
        if (standing)
        {
            _bar.Margin = new Thickness(0, FamilySpace.S1, 0, FamilySpace.S1);
            Place(top, 0, 0);
            Place(_bar, 1, 0);
            Place(under, 2, 0);
        }
        else
        {
            _bar.Margin = new Thickness(FamilySpace.S2, 0, FamilySpace.S2, 0);
            top.VerticalAlignment = VerticalAlignment.Bottom;
            var middle = new StackPanel { Spacing = FamilySpace.S1, Children = { top, under } };
            top.Children.Add(_bar);
            Place(middle, 1, 0);
        }
    }

    /// <summary>
    /// [S-16631] Show <paramref name="item"/> without the parts <paramref name="draw"/> leaves out; what is the same as before
    /// is not touched (a drive's picture is asked once).
    /// </summary>
    public void Show(Item item, ItemDraw draw)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(draw);
        Item = item;

        if (item.Lead is { } lead && !draw.Hidden.Contains(ItemPart.Lead))
        {
            _lead.Visibility = Visibility.Visible;
            _lead.Show(lead, draw.Stock);
        }
        else
        {
            // [S-16590] A table's lead column keeps its width on a row that has none.
            _lead.Visibility = _style == ItemStyle.Table ? Visibility.Visible : Visibility.Collapsed;
            if (_style == ItemStyle.Table)
            {
                _lead.Show(new ItemLead(string.Empty), draw.Stock);
            }
        }

        _title.Text = item.Title;
        Family.Step(_title, item.Strong ? FamilyType.BodyStrong : FamilyType.Body);
        _title.Foreground = Family.Brush(item.Muted ? ColourRole.TextSecondary : ColourRole.TextPrimary);
        _title.Visibility = Shown(draw.Draws(item, ItemPart.Title));

        // The row faces carry the note on the subtitle's line; the columns and the table draw it on its own.
        var rowFace = ItemDensities.IsRow(_style);
        var note = draw.Draws(item, ItemPart.Note) ? item.Note : string.Empty;
        var subtitle = draw.Draws(item, ItemPart.Subtitle) ? item.Subtitle : string.Empty;
        _subtitle.Text = rowFace && note.Length > 0 ? (subtitle.Length > 0 ? $"{subtitle} · {note}" : note) : subtitle;
        _subtitle.Visibility = Shown(_subtitle.Text.Length > 0);
        _subtitle.Foreground = Family.Brush(item.SubtitleRole);
        _note.Text = note;
        _note.Visibility = Shown(!rowFace && note.Length > 0);

        ShowEnd(item.End is { } end && !draw.Hidden.Contains(ItemPart.End) ? end : null);

        if (item.Bar is { } bar && !draw.Hidden.Contains(ItemPart.Bar))
        {
            _bar.Visibility = Visibility.Visible;
            _bar.Show(Math.Clamp(bar.To, 0, 1), Math.Clamp(bar.From, 0, 1));
            _bar.Role(bar.Role);
        }
        else
        {
            _bar.Visibility = Visibility.Collapsed;
        }

        LayValue();

        if (_style == ItemStyle.Table && draw.Columns is { } columns)
        {
            Columns(columns, draw.Inner);
        }

        HoldEnd(draw.EndWidth);

        ToolTipService.SetToolTip(this, item.Tooltip.Length > 0 ? item.Tooltip : null);
    }

    /// <summary>[S-16948] The end slot: a reading (at 28 in a List item, Body elsewhere), a text, or the action's button.</summary>
    private void ShowEnd(ItemEnd? end)
    {
        _action.Visibility = Visibility.Collapsed;
        _ends.Visibility = Visibility.Collapsed;
        if (_reading is not null)
        {
            _reading.Visibility = Visibility.Collapsed;
        }

        switch (end)
        {
            case null:
                return;

            case { Kind: ItemEndKind.Action }:
                _action.Visibility = Visibility.Visible;
                _action.IsEnabled = end.Enabled;
                if (_action.Content is TextBlock label)
                {
                    label.Text = end.Value;
                }
                else
                {
                    _action.Content = end.Value;
                }

                return;

            case { Kind: ItemEndKind.Reading } when _reading is not null:
                // [S-17730] One line: the number, a space and its unit at the number's size, regular and secondary; the number
                // alone where it has no unit (a Turkish "%55" is all figure).
                _reading.Visibility = Visibility.Visible;
                _figure.Inlines.Clear();
                _figure.Inlines.Add(new Run { Text = end.Value });
                if (end.Unit.Trim() is { Length: > 0 } unit)
                {
                    _figure.Inlines.Add(new Run { Text = " " + unit, FontWeight = Microsoft.UI.Text.FontWeights.Normal, Foreground = Family.Brush(ColourRole.TextSecondary) });
                }

                return;

            default:
                _ends.Visibility = Visibility.Visible;
                _end.Text = end.Kind == ItemEndKind.Reading ? end.Value + end.Unit : end.Value;
                _end.Foreground = Family.Brush(end.Kind == ItemEndKind.Reading ? ColourRole.TextPrimary : end.Role);
                _second.Text = end.Second;
                _second.Visibility = Shown(end.Second.Length > 0);
                return;
        }
    }

    /// <summary>[S-16956] A table row: each part shown in its column, every row's the same; the end on its column's end.</summary>
    private void Columns(IReadOnlyList<ItemColumn> columns, double inner)
    {
        FrameworkElement[] all = [_lead, _title, _subtitle, _note, _ends, _action, _bar];
        var placed = new HashSet<FrameworkElement>();
        foreach (var column in columns)
        {
            FrameworkElement[] parts = column.Part switch
            {
                ItemPart.Lead => [_lead],
                ItemPart.Title => [_title],
                ItemPart.Subtitle => [_subtitle],
                ItemPart.Note => [_note],
                ItemPart.End => [_ends, _action],
                _ => [_bar],
            };
            foreach (var part in parts)
            {
                part.Margin = new Thickness(column.X, 0, Math.Max(0, inner - column.Right), 0);
                part.HorizontalAlignment = column.Part switch
                {
                    ItemPart.End => HorizontalAlignment.Right,
                    ItemPart.Lead => HorizontalAlignment.Left,
                    _ => HorizontalAlignment.Stretch,
                };
                placed.Add(part);
            }
        }

        foreach (var part in all)
        {
            if (!placed.Contains(part))
            {
                part.Visibility = Visibility.Collapsed;
            }
        }
    }

    private static Visibility Shown(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>
    /// [S-17730] The value block as the item has it now (owner, 2026-12-09: "16 MB/s &lt;- this text should be centered above the
    /// progress bar"; "the progress bar should basically have the width of the height, therfore square"; "when no bar is shown it
    /// should just align to the right"): with its bar, the value's line and the bar are centred on each other in a block as wide as
    /// the wider of the two, the block ending on the item's right inset (a line wider than the bar never leaves the item);
    /// without one, the line alone ends on the inset.
    /// </summary>
    private void LayValue()
    {
        if (!_side)
        {
            return;
        }

        var barred = _bar.Visibility == Visibility.Visible;
        FrameworkElement line = _reading is null ? _ends : _figure;

        line.HorizontalAlignment = barred ? HorizontalAlignment.Center : HorizontalAlignment.Right;
        _figure.TextAlignment = barred ? TextAlignment.Center : TextAlignment.Right;
    }

    private void Place(FrameworkElement element, int row, int column, int span = 1)
    {
        SetRow(element, row);
        SetColumn(element, column);
        SetColumnSpan(element, span);
        Children.Add(element);
    }
}

/// <summary>
/// [S-17331] A compact row's one line: the title as wide as its text (cut with its ellipsis at the line's end), the subtitle
/// after it 8 apart in the room left, cut too, and dropped where that room would not show a word's start (24): the title is
/// what is read. Both on one baseline (one type step).
/// </summary>
internal sealed partial class ItemLinePanel : Panel
{
    /// <summary>The least room a subtitle stands in: under it the line is the title's alone.</summary>
    private const double Least = 24;

    private double _subtitle;

    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : double.PositiveInfinity;
        var height = 0.0;
        var used = 0.0;
        _subtitle = 0;
        for (var i = 0; i < Children.Count; i++)
        {
            var child = Children[i];
            if (i == 0)
            {
                child.Measure(new Windows.Foundation.Size(width, availableSize.Height));
                used = child.DesiredSize.Width;
            }
            else
            {
                var room = width - used - FamilySpace.S2;
                var shown = child.Visibility == Visibility.Visible && room >= Least;
                child.Measure(new Windows.Foundation.Size(shown ? room : 0, availableSize.Height));
                if (shown)
                {
                    _subtitle = Math.Min(room, child.DesiredSize.Width);
                    used += FamilySpace.S2 + _subtitle;
                }
            }

            height = Math.Max(height, child.DesiredSize.Height);
        }

        return new Windows.Foundation.Size(double.IsFinite(width) ? Math.Min(width, used) : used, height);
    }

    protected override Windows.Foundation.Size ArrangeOverride(Windows.Foundation.Size finalSize)
    {
        if (Children.Count == 0)
        {
            return finalSize;
        }

        var title = Children[0];
        var titleWidth = Math.Min(finalSize.Width, title.DesiredSize.Width);
        title.Arrange(new Windows.Foundation.Rect(0, 0, titleWidth, finalSize.Height));
        for (var i = 1; i < Children.Count; i++)
        {
            var x = titleWidth + FamilySpace.S2;
            var width = i == 1 ? Math.Max(0, Math.Min(_subtitle, finalSize.Width - x)) : 0;
            Children[i].Arrange(new Windows.Foundation.Rect(x, 0, width, width > 0 ? finalSize.Height : 0));
        }

        return finalSize;
    }
}
