using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Glyphs = Themia.App.Shell.Glyphs;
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
/// <param name="EndWidth">[S-21593] The widest end among the list's items: what a bar or a slider on an item's one line stands before, so they line up; 0 its own.</param>
public sealed record ItemDraw(IReadOnlyCollection<ItemPart> Hidden, ItemShape Shape, bool Stock = false, IReadOnlyList<ItemColumn>? Columns = null, double Inner = 0, double EndWidth = 0)
{
    /// <summary>
    /// [S-19407] The value block's room held to this widest value in a row and a thin row (WR-15): the arrow and the figure stand
    /// still as the reading runs, the figure on the block's end; null for the value's own width.
    /// </summary>
    public Themia.Sdk.Kit.ReadoutText? Held { get; init; }

    /// <summary>
    /// [S-18650] The row item's line holds the shape's room (<see cref="ItemLayout.ListLine"/>: 36 where the shape states a lead, a
    /// reading or a subtitle) whatever this item draws, its parts centred down it: a single item whose parts are each an option
    /// (now playing) stands as tall as its base with what is left centred, never at the top over an empty band. False: the line
    /// is as tall as what the item draws.
    /// </summary>
    public bool HoldsLine { get; init; }

    /// <summary>[S-22703] The widest name among items with a course on their one line: their courses stand in one column after it; 0 its own.</summary>
    public double NameWidth { get; init; }

    /// <summary>[S-21596] The widest reading and the widest word among the items' ends on one line: each kind of end stands by its own.</summary>
    public (double Reading, double Word) Ends { get; init; }

    /// <summary>[S-21612] The widest context before an end among the list's items: it stands in every row or in none; 0 its own.</summary>
    public double ContextWidth { get; init; }

    /// <summary>[S-21596] The items' lead stays at 16 in a narrow card (<see cref="ItemLines.KeepsLead"/>).</summary>
    public bool KeepsLead { get; init; }

    /// <summary>[S-21616] A list of events: their texts start after their colour.</summary>
    public bool OfEvents { get; init; }

    /// <summary>[S-23342] The column of times of a day's events; null in every other list.</summary>
    public Themia.Sdk.Schedule.EventTimes? Times { get; init; }

    /// <summary>[S-21615] Where the items' texts start in an item <paramref name="width"/> wide in <paramref name="density"/>: a quiet line's and a control row's start too.</summary>
    public double TextStart(ItemDensity density, double width)
        => OfEvents ? Themia.Sdk.Schedule.EventEntryLayout.TextStart(width, Times) : ItemLeads.TextStart(Led is { } led ? ItemLeads.SideAt(led, density, width, KeepsLead) : 0);

    /// <summary>[S-21591] What leads the list's items, one class for all of them, so their texts start alike; null: each item's own.</summary>
    public ItemLeadKind? Led { get; init; }

    /// <summary>Whether <paramref name="item"/> draws <paramref name="part"/>: it has one and the user did not leave it out.</summary>
    public bool Draws(Item item, ItemPart part) => item.Has(part) && !Hidden.Contains(part);
}

/// <summary>
/// [S-16940] [S-16631] One item of the item base, in its arrangement's face (owner, 2026-11-23: "they have to share the base ...
/// it is just so that they look as similar as possible"). <b>List</b>: in the card's inset its lead (36: a drive's own picture,
/// a glyph at 28), 8, its title (Body, primary, left-aligned, cut with its ellipsis) with its subtitle right under it
/// (Caption, secondary), 12, its end (a reading: its number and its unit on one line, [S-17730]; a text; a button) at the item's end; 12 under that row the bar across
/// it, the inset under the bar. <b>Column list</b> (the Compact density, [S-17331]): one line, a 16 lead, the title and its
/// subtitle after it on that line in Body secondary (dropped where the title leaves it no room), the end in Body, no bar ([S-18642], WR-42), a button its own smaller one ([S-18648], WR-45).
/// <b>Dense list</b> (the Dense density, [S-17470]): the List item tighter, 40 tall: a 24 lead, the title (Body) over its subtitle
/// (Caption), the end in Caption, all centred down the row.
/// <b>Grid</b> and <b>Row list</b>: the desktop's icon cell ([S-19900], [S-19940]).
/// <b>Table</b>: each part in its column. [S-17730] [S-17740] A reading is the value block in every arrangement (its number and
/// its unit at one size on one line, at the arrangement's density); a bar at the value (the devices', the readings') lies under
/// that line; the block
/// ends one inset from the item's edge and an item without a bar ends its line on that edge
/// (WR-21); a table's bar is its column. A part the user left out ([S-16670]) takes no room and is not drawn: the others close
/// up. The item is its box edge to edge (WR-3): the list lights it under the pointer.
/// </summary>
public sealed partial class ItemView : Grid, IRuledRow
{
    private readonly ItemStyle _style;
    private readonly ItemLeadSlot _lead;
    private readonly TextBlock _title;
    private readonly TextBlock _subtitle;
    private readonly TextBlock _figure;

    /// <summary>[S-19405] A reading's trend arrow before its figure, on the value's line; collapsed for an end without one.</summary>
    private readonly FontIcon _arrow = Family.Glyph(Glyphs.TrendFlat, FamilyShape.Icon, ColourRole.TextSecondary);
    private readonly TextBlock _end;
    private readonly TextBlock _second;
    private readonly ItemEndsPanel _ends;
    private readonly Button _action;
    private readonly ChartBar _bar;
    private readonly Panel? _texts;
    private readonly ItemBarAt _barAt;

    /// <summary>[S-18650] The row item's face whose first grid row is its line of parts (the List's, a bar under it).</summary>
    private bool _lineRow;

    // [S-17730] [S-17740] The value block, one in every arrangement: the end's line (a reading's number and unit, a text, a
    // button) and, where the bar lies at the value, the bar under it (a table's bar is its column).
    private readonly Grid _line;
    private readonly StackPanel _block;
    private readonly bool _atValue;

    /// <summary>[S-19900] The desktop icon cell it is drawn in; null for every other face.</summary>
    private readonly ItemIconCell? _icon;

    /// <summary>
    /// An item in <paramref name="style"/>, its bar under the row or (<paramref name="barAt"/> Value) under its value. [S-19900] A
    /// Grid's item, and [S-19940] a Row list's, in the desktop's icon cell (<paramref name="icon"/>), a table's row and a row of a list
    /// (<paramref name="listed"/>) are the one list item ([S-21594], <c>ItemView.Listed.cs</c>); a row that is not is a single item's face.
    /// </summary>
    public ItemView(IWidgetHost host, ItemStyle style, ItemBarAt barAt = ItemBarAt.Under, ItemIconCell? icon = null, bool listed = false)
    {
        ArgumentNullException.ThrowIfNull(host);
        _style = style;
        _icon = style is ItemStyle.Grid or ItemStyle.RowList ? icon ?? ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below).Icon : null;

        // [S-17740] A bar at the value lies under the value's line in every arrangement but a table, whose bar is its column.
        _barAt = barAt;
        _atValue = barAt == ItemBarAt.Value && style != ItemStyle.Table;
        listed = _icon is not null || ItemShares.Is(style) || style is ItemStyle.Table or ItemStyle.DenseList || (listed && ItemDensities.IsRow(style));
        Background = Family.Brush(ColourRole.Clear);

        // [S-12831] An item of its widget: the layout dump and the item check see its box.
        ItemMark.Mark(this);

        var compact = style == ItemStyle.ColumnList;

        // [S-17330] A single item's row takes its lead from ItemLayout, a list's item its side as it is laid (ItemLeads).
        var (side, glyph) = style switch
        {
            _ when ItemDensities.IsRow(style) => (ItemLayout.LeadSide(ItemDensities.Of(style)), ItemLayout.LeadGlyph(ItemDensities.Of(style))),
            _ => (FamilyShape.Icon, FamilyShape.Icon),
        };
        _lead = new ItemLeadSlot(host, side, glyph, listed);

        _title = Line(FamilyType.Body, ColourRole.TextPrimary);
        // [S-17331] A compact row's subtitle stands on the title's line, so in its type.
        _subtitle = Line(compact ? FamilyType.Body : FamilyType.Caption, ColourRole.TextSecondary);
        _end = Line(FamilyType.Body, ColourRole.TextSecondary);
        _second = Line(FamilyType.Body, ColourRole.TextSecondary);
        // [S-17742] An end text cut with its ellipsis where its card is narrower than it (a row's end column takes its whole width).
        _second.TextTrimming = TextTrimming.None;
        Family.Figures(_end);
        Family.Figures(_second);
        _ends = new ItemEndsPanel { Children = { _end, _second } };
        // [S-16948] Plain in a list and a table, where every row may have one: a card fills one button at most.
        _action = ControlsBlock.TextButton(string.Empty, main: !listed, () => Acted?.Invoke(this));
        // [S-18648] The thin row's button has its own size (WR-45): smaller type and height, centred on its one line.
        var button = ItemLayout.ActionButton(listed ? ItemStyle.ColumnList : style);
        _action.Height = button.Height;
        _action.Padding = new Thickness(button.Padding, 0, button.Padding, 0);
        _action.FontSize = button.Type.FontSize;
        if (_action.Content is TextBlock words)
        {
            Family.Step(words, button.Type);
        }
        _bar = new ChartBar(vertical: ItemShares.Upright(style));

        // [S-17730] [S-17740] A reading's number and its unit on one line, the unit at the number's size (owner, 2026-12-09: "the
        // unit should be shown in the same font size as the value itself"), at the arrangement's density; right-aligned at the
        // item's edge, or centred over its bar where it has one (LayValue).
        var density = ItemLayout.ValueDensity(style);
        if (listed)
        {
            // A list's item stands its parts itself, its end among them: the value block below is a single item's.
            _ends.Children.Clear();
            _figure = _second;
            _line = new Grid();
            _block = new StackPanel();
            _listed = BuildListed();
            Children.Add(_listed);
            return;
        }

        _figure = Line(ItemLayout.ValueTypeOf(density), ColourRole.TextPrimary);
        _figure.TextTrimming = TextTrimming.None;
        Family.Figures(_figure);
        _line = new Grid { Children = { _arrow, _figure, _ends, _action } };
        foreach (var part in new FrameworkElement[] { _arrow, _figure, _ends, _action })
        {
            part.VerticalAlignment = VerticalAlignment.Center;
        }

        // [S-19405] The arrow stands before the figure on its line, its gap after it; the end's other parts in the second column.
        _line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _arrow.Margin = new Thickness(0, 0, FamilySpace.GlyphGap, 0);
        _arrow.Visibility = Visibility.Collapsed;
        _arrow.IsHitTestVisible = false;
        foreach (var part in new FrameworkElement[] { _figure, _ends, _action })
        {
            Grid.SetColumn(part, 1);
        }

        _block = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Stretch, Children = { _line } };
        if (_atValue)
        {
            // The bar under the value, its gap over it. [S-18680] In a row it is the block's width (60) and ends on the item's
            // right inset whatever the value's width (WR-55).
            _bar.Width = ItemLayout.BlockWide(density);
            _bar.Height = FamilyShape.Track;
            _bar.HorizontalAlignment = HorizontalAlignment.Right;
            _bar.Margin = new Thickness(0, ItemLayout.BarGap(density), 0, 0);
            _block.Children.Add(_bar);
        }

        _texts = compact
            ? new ItemLinePanel { VerticalAlignment = VerticalAlignment.Center, Children = { _title, _subtitle } }
            : new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _title, _subtitle } };
        BuildRow(compact);
    }

    /// <summary>The padding its face was built with, before the status mark's room; read once, on the first <see cref="Pad"/>.</summary>
    private Thickness? _padding;

    /// <summary>[S-12834] What a row with no end gives the status mark at its right (0: none).</summary>
    private double _right;

    /// <summary>The face's padding: the one it was built with and the status mark's room at its right.</summary>
    private void Pad()
    {
        _padding ??= Padding;
        var basis = _padding.Value;
        Padding = new Thickness(basis.Left, basis.Top, basis.Right + _right, basis.Bottom);
        Rule();
    }

    /// <summary>
    /// [S-12834] The status mark stands beside the top end item's parts, never over them, and never moves its end (WR-21: the
    /// value at one place in every item and state). A row with an end (a value, a time, a button) takes the
    /// <paramref name="width"/> from its texts, between them and the end, and returns the part the mark stands before (centred
    /// on it); a row with none ends its parts that much sooner and returns null (the mark keeps the card's top end corner).
    /// [S-18676] A face that is no row shortens only the line the mark stands on, never the whole item (<see cref="ItemRoom"/>):
    /// a table row's widest flexible column gives it before the end (the mark before the end). 0: as laid.
    /// </summary>
    public FrameworkElement? Room(double width)
    {
        var room = double.IsFinite(width) ? Math.Max(0, width) : 0;
        _right = 0;
        if (_listed is not null)
        {
            return ListedRoom(room);
        }

        if (_fit is { } fit)
        {
            return RowRoom(room, fit);
        }

        var row = ItemDensities.IsRow(_style) && ColumnDefinitions.Count > 2;
        var end = row ? ShownEnd() : null;
        _right = end is null ? room : 0;
        Pad();
        if (row)
        {
            // [S-17740] The end column holds the one value block: the gap before it and the mark's room.
            _block.Margin = new Thickness(FamilySpace.S3 + (end is null ? 0 : room), 0, 0, 0);
        }

        return end;
    }

    /// <summary>[S-2139] The hairline over it; null until one is drawn.</summary>
    private Microsoft.UI.Xaml.Shapes.Rectangle? _divider;
    private bool _divided;

    /// <summary>
    /// [S-20495] Whether it follows another row of its list, so the design's divider (<see cref="RowRule"/>) stands over it: its list
    /// says so (<see cref="RowDividers.Over"/>). Never set for an item that is a kit row's face, whose row draws it.
    /// </summary>
    public bool Divided
    {
        get => _divided;
        set
        {
            if (value == _divided)
            {
                return;
            }

            if (value)
            {
                RowRule.Track(this);
            }

            _divided = value;
            Rule();
        }
    }

    /// <summary>[S-20495] Where its text starts, from its start edge: its title's column in a table, else past its lead.</summary>
    internal double TextStart => Item?.Event is not null && _event is { Visibility: Visibility.Visible }
        ? Themia.Sdk.Schedule.EventEntryLayout.TextStart(ActualWidth, Item.Event.Track?.Times)
        : _listed is not null
        ? _rowLay?.Lay.TextStart ?? 0
        : RowDividers.TextStart(_lead.Visibility == Visibility.Visible ? ItemLayout.LeadSide(ItemDensities.Of(_style)) : 0);

    void IRuledRow.Rule() => Rule();

    private void Rule() => RowRule.Draw(this, ref _divider, _divided, _divided ? TextStart : 0);

    /// <summary>The part shown on the value block's line in the row's end column (the reading, the end's texts, the button), or null.</summary>
    private FrameworkElement? ShownEnd()
        => _block.Visibility != Visibility.Visible ? null
            : _figure.Visibility == Visibility.Visible ? _figure
            : _ends.Visibility == Visibility.Visible ? _ends
            : _action.Visibility == Visibility.Visible ? _action
            : null;

    /// <summary>The arrangement it is drawn in (the layout dump states a row's fixed size from it, [S-14813]).</summary>
    public ItemStyle Arrangement => _style;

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
    /// item's value, in its end's block, every part centred down the item; every item's
    /// end stands one inset from its right edge with a bar or without (WR-21).
    /// </summary>
    private void BuildRow(bool compact)
    {
        Padding = compact || _atValue
            ? new Thickness(FamilySpace.Inset, 0, FamilySpace.Inset, 0)
            : new Thickness(FamilySpace.Inset, FamilySpace.ContentTop, FamilySpace.Inset, 0);
        _block.Margin = new Thickness(FamilySpace.S3, 0, 0, 0);
        _ends.HorizontalAlignment = HorizontalAlignment.Right;
        _action.HorizontalAlignment = HorizontalAlignment.Right;

        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        if (_atValue)
        {
            // One row, every part centred down it: the bar is in the end's block (the reading's, a dense or compact end's).
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            _lead.Margin = new Thickness(0, 0, FamilySpace.GlyphGap, 0);
            _lead.VerticalAlignment = VerticalAlignment.Center;
            Place(_lead, 0, 0);
        }
        else if (compact)
        {
            // [S-17331] The thin row's one line centred in the row, the bar's track 4 under it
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
            _lineRow = true;
            _lead.Margin = new Thickness(0, 0, FamilySpace.GlyphGap, 0);
            _bar.Margin = new Thickness(0, FamilySpace.S3, 0, 0);
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Place(_lead, 0, 0);
            Place(_bar, 1, 0, 3);
        }

        Place(_texts!, 0, 1);
        Place(_block, 0, 2);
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
        if (_listed is not null)
        {
            ShowListed(item, draw);
            return;
        }

        if (item.Lead is { } lead && !draw.Hidden.Contains(ItemPart.Lead))
        {
            _lead.Visibility = Visibility.Visible;
            _lead.Show(lead, draw.Stock);
        }
        else
        {
            _lead.Visibility = Visibility.Collapsed;
        }

        _title.Text = item.Title;
        Family.Step(_title, item.Strong ? FamilyType.BodyStrong : FamilyType.Body);
        _title.Foreground = Family.Brush(item.Muted ? ColourRole.TextSecondary : ColourRole.TextPrimary);
        _title.Visibility = Shown(draw.Draws(item, ItemPart.Title));

        // The note stands on the subtitle's line.
        var note = draw.Draws(item, ItemPart.Note) ? item.Note : string.Empty;
        var subtitle = draw.Draws(item, ItemPart.Subtitle) ? item.Subtitle : string.Empty;
        _subtitle.Text = note.Length > 0 ? (subtitle.Length > 0 ? $"{subtitle} · {note}" : note) : subtitle;
        _subtitle.Visibility = Shown(_subtitle.Text.Length > 0);
        _subtitle.Foreground = Family.Brush(item.SubtitleRole);
        if (_texts is ItemLinePanel)
        {
            // [S-20530] On the title's line in the title's type, or small.
            Family.Step(_subtitle, item.SmallSubtitle ? FamilyType.Caption : FamilyType.Body);
        }

        if (_lineRow && _fit is null)
        {
            // [S-18650] The line's room held where the draw asks: its parts are centred in it (each part's own alignment).
            RowDefinitions[0].MinHeight = draw.HoldsLine ? ItemLayout.ListLine(draw.Shape) : 0;
        }

        ShowEnd(item.End is { } end && !draw.Hidden.Contains(ItemPart.End) ? end : null);
        // [S-19407] The held line: the reading's figure, or a text end that holds its room (ItemEnd.Holds).
        var holding = _figure.Visibility == Visibility.Visible ? _figure : _ends.Visibility == Visibility.Visible && item.End is { Holds: true } ? _end : null;
        HoldValue(holding is not null ? draw.Held : null, holding ?? _figure);
        // [S-18642] The thin row item draws no bar (WR-42): its value stands alone at its end. [S-19743] A slider shown is the share.
        if (item.Bar is { } bar && !draw.Hidden.Contains(ItemPart.Bar) && Themia.Sdk.Bases.ItemSliders.DrawsBar(_style, item.Slider is not null))
        {
            _bar.Visibility = Visibility.Visible;
            _bar.Opacity = 1;
            _bar.Show(Math.Clamp(bar.To, 0, 1), Math.Clamp(bar.From, 0, 1));
            _bar.Role(bar.Role);

            // [S-18696] A bar cut in segments (the Pomodoro's phases) draws them; one that is not draws its one fill.
            _bar.Segments(bar.Segments);
        }
        else
        {
            // A bar at the value takes no room (WR-10: the line stands at its place over it either way).
            _bar.Visibility = Visibility.Collapsed;
        }

        var drawsEnd = _line.Children.Any(c => c.Visibility == Visibility.Visible);
        var valueBar = _atValue && _bar.Visibility == Visibility.Visible;
        _block.Visibility = Shown(drawsEnd || valueBar);

        LayValue();

        ShowControls(item, draw);
        ShowSlider(item);
        ShowLeadPress(item);

        ToolTipService.SetToolTip(this, item.Tooltip.Length > 0 ? item.Tooltip : null);

        // [S-20495] The divider starts at the text, which a lead that came or went, or other columns, moved.
        Rule();

        // [S-20604] A single item's row takes its form from these parts in the next measure.
        Drawn(draw);
        if (ItemDensities.IsRow(_style))
        {
            Texts.Visibility = Visibility.Visible;
            if (_controls is not null)
            {
                _controls.Visibility = Shown(_controls.Shown.Count > 0);
            }
        }
    }

    /// <summary>[S-16948] [S-17740] The end slot: a reading (the value block's line in every arrangement), a text, or the action's button.</summary>
    private void ShowEnd(ItemEnd? end)
    {
        ToolTipService.SetToolTip(_figure, null);
        ShowArrow(end is { Kind: ItemEndKind.Reading } ? end.Arrow : null);
        _action.Visibility = Visibility.Collapsed;
        _ends.Visibility = Visibility.Collapsed;
        _figure.Visibility = Visibility.Collapsed;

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

            case { Kind: ItemEndKind.Reading }:
                // [S-17730] One line: the number, a space and its unit at the number's size, regular and secondary; the number
                // alone where it has no unit (a Turkish "%55" is all figure). [S-17740] The same line in every arrangement.
                _figure.Visibility = Visibility.Visible;
                _figure.Foreground = Family.Brush(end.Role);
                Runs(_figure, end.Value, end.Unit);
                return;

            default:
                _ends.Visibility = Visibility.Visible;
                _end.Text = end.Value;
                _end.Foreground = Family.Brush(end.Role);
                _second.Text = end.Second;
                _second.Visibility = Shown(end.Second.Length > 0);
                return;
        }
    }

    /// <summary>
    /// [S-17730] A reading's runs on <paramref name="line"/>: its figure, then its unit as <see cref="Themia.Sdk.Kit.ReadoutRules.Behind"/> says (where <paramref name="unit"/>)
    /// regular and secondary; [S-19406] a reading of several figures ("3.4 GB / 7.8 GB") each figure so and each unit so (WR-11).
    /// </summary>
    private static void Runs(TextBlock line, string value, string unit, bool withUnit = true)
    {
        line.Inlines.Clear();
        var parts = withUnit && unit.Trim().Length == 0 ? Themia.Sdk.Kit.ReadoutRules.Parts(value) : [(value, true)];
        foreach (var (text, figure) in parts)
        {
            line.Inlines.Add(figure ? new Run { Text = text } : UnitRun(text));
        }

        if (withUnit && Themia.Sdk.Kit.ReadoutRules.Behind(unit) is { Length: > 0 } of)
        {
            line.Inlines.Add(UnitRun(of));
        }

        Family.Weigh(line);
    }

    private static Run UnitRun(string text)
        => new() { Text = text, FontWeight = Microsoft.UI.Text.FontWeights.Normal, Foreground = Family.Brush(ColourRole.TextSecondary) };

    private TextBlock? _probe;
    private Themia.Sdk.Kit.ReadoutText? _heldValue;

    /// <summary>
    /// [S-19407] Hold the room of <paramref name="line"/> (the figure, or a text end) to <paramref name="held"/> as drawn in its
    /// type (WR-15: the kind's widest value, so the arrow and the value never move as the reading runs), the value on its end;
    /// null lets both go. The value's line is marked a held reading's box.
    /// </summary>
    private void HoldValue(Themia.Sdk.Kit.ReadoutText? held, TextBlock line)
    {
        _figure.MinWidth = 0;
        _end.MinWidth = 0;
        if (held is not { } widest)
        {
            HoldMark.Forget(_line);
            return;
        }

        if (_heldValue != widest || _probe is null || _probeOf != line || !ReferenceEquals(_probeType, FamilyLook.Type) || _probe.FontSize != line.FontSize || _probe.FontWeight.Weight != line.FontWeight.Weight)
        {
            _probe ??= new TextBlock { TextWrapping = TextWrapping.NoWrap };
            _probe.FontFamily = line.FontFamily;
            _probe.FontSize = line.FontSize;
            _probe.FontWeight = line.FontWeight;
            _probe.CharacterSpacing = line.CharacterSpacing;
            Family.Figures(_probe);
            Runs(_probe, widest.Value, widest.Unit, true);
            _probe.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            _heldValue = widest;
            _probeOf = line;
            _probeType = FamilyLook.Type;
        }

        line.MinWidth = Math.Ceiling(_probe.DesiredSize.Width);
        line.TextAlignment = TextAlignment.Right;
        HoldMark.Mark(_line);
    }

    private TextBlock? _probeOf;
    private TypeLook? _probeType;

    /// <summary>
    /// [S-19405] A reading's trend arrow: its glyph before the figure in the secondary role, its room kept blank while it has none
    /// (empty), no room at all for an end without one (null).
    /// </summary>
    private void ShowArrow(string? arrow)
    {
        if (arrow is null)
        {
            _arrow.Visibility = Visibility.Collapsed;
            return;
        }

        _arrow.Visibility = Visibility.Visible;
        _arrow.Glyph = arrow.Length > 0 ? arrow : Glyphs.TrendFlat;
        _arrow.Opacity = arrow.Length > 0 ? 1 : 0;
    }

    private static Visibility Shown(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>
    /// [S-17730] [S-17740] The value block as the item has it now (owner, 2026-12-09: "16 MB/s &lt;- this text should be centered
    /// above the progress bar"; "the progress bar should basically have the width of the height, therfore square"; "when no bar
    /// is shown it should just align to the right"): in a row, with its bar, the value's line and the bar are centred on each
    /// other in a block as wide as its end column (the widest of the list's blocks where its columns are even, so every bar
    /// stands at one place), the block ending on the item's right inset (a line wider than the bar never leaves the item);
    /// without one, the line alone ends on the inset. A card's and a column's block stands centred in it as one block; a table's
    /// line ends on its column's end.
    /// </summary>
    private void LayValue()
    {
        // [S-18680] In a row the value ends on the item's right inset with a bar or without (WR-55, owner 2026-12-10:
        // "Right edge"): values line up down a view; one wider than its bar grows to the left, the bar where it is.
        _figure.HorizontalAlignment = HorizontalAlignment.Right;
        _ends.HorizontalAlignment = HorizontalAlignment.Right;
        _figure.TextAlignment = TextAlignment.Right;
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
/// [S-17742] An end's text and its second value side by side, 8 apart: the second whole, the text in the room left (cut with its
/// ellipsis where a card or a column is narrower than it; a row's end column gives it all it asks).
/// </summary>
internal sealed partial class ItemEndsPanel : Panel
{
    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size availableSize)
    {
        if (Children.Count < 2)
        {
            return default;
        }

        var (text, second) = (Children[0], Children[1]);
        second.Measure(new Windows.Foundation.Size(double.PositiveInfinity, availableSize.Height));
        var after = second.Visibility == Visibility.Visible ? FamilySpace.S2 + second.DesiredSize.Width : 0;
        text.Measure(new Windows.Foundation.Size(Math.Max(0, availableSize.Width - after), availableSize.Height));
        return new Windows.Foundation.Size(text.DesiredSize.Width + after, Math.Max(text.DesiredSize.Height, second.DesiredSize.Height));
    }

    protected override Windows.Foundation.Size ArrangeOverride(Windows.Foundation.Size finalSize)
    {
        if (Children.Count < 2)
        {
            return finalSize;
        }

        var (text, second) = (Children[0], Children[1]);
        var after = second.Visibility == Visibility.Visible ? FamilySpace.S2 + second.DesiredSize.Width : 0;
        var width = Math.Max(0, Math.Min(text.DesiredSize.Width, finalSize.Width - after));
        text.Arrange(new Windows.Foundation.Rect(0, 0, width, finalSize.Height));
        second.Arrange(new Windows.Foundation.Rect(width + (after > 0 ? FamilySpace.S2 : 0), 0, second.DesiredSize.Width, finalSize.Height));
        return finalSize;
    }
}

/// <summary>
/// [S-17331] A compact row's one line: the title as wide as its text (cut with its ellipsis at the line's end), the subtitle
/// after it 8 apart in the room left, cut too, and dropped where that room would not show a word's start (24): the title is
/// what is read. Both on one baseline, whatever their type steps ([S-20530]).
/// </summary>
internal sealed partial class ItemLinePanel : Panel
{
    /// <summary>The least room a subtitle stands in: under it the line is the title's alone.</summary>
    private const double Least = 24;

    private double _subtitle;

    /// <summary>[S-20604] The subtitle under the title, in a single item's stacked form; false: after it on the line.</summary>
    public bool Stacked
    {
        get => _stacked;
        set
        {
            if (value != _stacked)
            {
                _stacked = value;
                InvalidateMeasure();
            }
        }
    }

    private bool _stacked;

    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size availableSize)
    {
        if (_stacked)
        {
            var widest = 0.0;
            var tall = 0.0;
            foreach (var child in Children)
            {
                child.Measure(availableSize);
                widest = Math.Max(widest, child.DesiredSize.Width);
                tall += child.DesiredSize.Height;
            }

            return new Windows.Foundation.Size(widest, tall);
        }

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

        if (_stacked)
        {
            var top = 0.0;
            foreach (var child in Children)
            {
                child.Arrange(new Windows.Foundation.Rect(0, top, finalSize.Width, child.DesiredSize.Height));
                top += child.DesiredSize.Height;
            }

            return finalSize;
        }

        var title = Children[0];
        var titleWidth = Math.Min(finalSize.Width, title.DesiredSize.Width);
        title.Arrange(new Windows.Foundation.Rect(0, 0, titleWidth, finalSize.Height));
        for (var i = 1; i < Children.Count; i++)
        {
            var x = titleWidth + FamilySpace.S2;
            var width = i == 1 ? Math.Max(0, Math.Min(_subtitle, finalSize.Width - x)) : 0;
            var y = title is TextBlock name && Children[i] is TextBlock text ? Math.Max(0, name.BaselineOffset - text.BaselineOffset) : 0;
            Children[i].Arrange(new Windows.Foundation.Rect(x, y, width, width > 0 ? Math.Max(0, finalSize.Height - y) : 0));
        }

        return finalSize;
    }
}
