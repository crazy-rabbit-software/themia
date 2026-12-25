using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-16940] [S-16954] [S-16955] [S-16635] The item base's one list (owner, 2026-11-23: "same component as the bluetooth one as
/// well. also with spacing capability"): its items (<see cref="ItemView"/>) in its arrangement, each its one fixed size laid
/// by <see cref="ItemLayout.Lay"/> from the card's edges (the last the card reaches cut by its edge, WR-4), touching or with
/// one block between them on a Transparent widget ([S-20054]); a table's column titles over its rows. It stands on the card's top edge
/// (<see cref="ListEdge"/>) and runs to its foot and both sides (WR-1, WR-3). The items past the card are scrolled to by whole
/// items (<see cref="ItemScroll"/>: the wheel and the touchpad a line a notch, the keys), the rows fading at the foot while
/// more are below. [S-16639] It draws the items its card holds and no other: a read makes every item due
/// (<see cref="ItemDue"/>), and one is drawn as its place comes into the card. An item a click acts on lights under the pointer and pressed (the item layer's row fill, WR-13, WR-92; only
/// its fill changes, WR-12, and only its own box, never the gap), opens on a click, shows its menu on a right click, and takes the keys
/// (the arrows walk, Page Up/Down a page, Home/End, Enter opens, the Menu key its menu, Delete its own step, Escape lets
/// go). On a Transparent widget it names its items' boxes as the card's grounds (<see cref="Grounds"/>).
/// </summary>
public sealed partial class ItemList : Panel, IStatusRoom
{
    private readonly IWidgetHost _host;
    private readonly List<ItemView> _views = [];
    private readonly Grid _titles = new() { Visibility = Visibility.Collapsed };
    private IReadOnlyList<Item> _items = [];
    private ItemDraw _draw = new([], ItemShape.Device);
    private IReadOnlyList<ItemPart> _parts = [];
    private ItemLay _lay = new(ItemStyle.List, false, 1, 0, 0, 0, 0, 0, []);
    private Size _arranged;
    private WidgetArea _area;
    private ItemStyle _style;
    private ItemCells _cells = ItemCells.Base;
    private WidgetGround _ground;
    private int _first;
    private int _carry;
    private int _cursor = -1;

    /// <summary>[S-20522] The item under the pointer and what it shows there (hover, pressed).</summary>
    private (ItemView? View, ItemState State) _under;
    private double _statusRoom;
    private ItemView? _roomed;

    /// <summary>[S-21605] The graph's room at the foot as arranged; 0 for none.</summary>
    private double _graphRoom;

    /// <summary>[S-16639] The items of this read not drawn yet: one is drawn when its place comes into the card.</summary>
    private readonly ItemDue _due = new();

    /// <summary>WR-44, WR-46: the state the list is in with nothing to list (null: it lists its items).</summary>
    private ItemListState? _state;

    /// <summary>WR-44, WR-46: the message base, in place of the items while the list is in a state.</summary>
    private readonly MessageView _message = new() { Margin = default };

    public ItemList(IWidgetHost host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        ListEdge.Apply(this);
        Background = Family.Brush(ColourRole.Clear);
        ItemMark.Mark(_titles);
        Children.Add(_titles);
        Children.Add(_message);
        AddHandler(PointerWheelChangedEvent, new PointerEventHandler(OnWheel), true);
    }

    /// <summary>What a click, a double-click or Enter on an item does (null: nothing); it is not asked in edit mode.</summary>
    public Action<Item>? Opened { get; set; }

    /// <summary>[S-16948] The end's button of an item was pressed (Join); not in edit mode.</summary>
    public Action<Item>? Acted { get; set; }

    /// <summary>
    /// Whether an item a click acts on lights under the pointer (off where its card lights as the one item: a single item's
    /// face). An item no click acts on never lights (WR-92, <see cref="ItemPointer"/>).
    /// </summary>
    public bool LightsItems { get; set; } = true;

    /// <summary>
    /// [S-16939] Whether a click on an item that the list does not take (no <see cref="Opened"/>) opens the card's source
    /// (the view's <see cref="IWidgetOpens.Opens"/>, read on the pointer): with <see cref="Opened"/>, what makes an item a
    /// thing a click acts on, which alone lights (WR-92). Null: the card opens nothing.
    /// </summary>
    public Func<bool>? CardOpens { get; set; }

    /// <summary>Whether an item opens now (false in edit mode, in a preview).</summary>
    public Func<bool>? CanOpen { get; set; }

    /// <summary>An item's menu, read on every right click.</summary>
    public Func<Item, IReadOnlyList<ItemMenuEntry>>? Menu { get; set; }

    /// <summary>Delete on the item under the keyboard cursor (a drive's Eject, a dismissal); null: the key is not this list's.</summary>
    public Action<Item>? Deleted { get; set; }

    /// <summary>A picture only the widget draws for a lead with a key (an app's icon, a contact's photo).</summary>
    public Func<ItemLead, double, FrameworkElement?>? Lead { get; set; }

    /// <summary>[S-16952] A part's words over its table column; null: no titles.</summary>
    public Func<ItemPart, string>? PartTitle { get; set; }

    /// <summary>
    /// [S-11950] A drawn item's place on the view's links (its key lit and published); called again on every draw. [S-16639]
    /// Only an item the card holds is drawn: one past it is decorated when a scroll or a resize brings it in.
    /// </summary>
    public Action<Item, FrameworkElement>? Decorate { get; set; }

    /// <summary>[S-11950] The items are drawn again: what was decorated is forgotten first.</summary>
    public Action? Redrawing { get; set; }

    /// <summary>[S-3307] The keyboard cursor moved onto an item (null: it let go).</summary>
    public Action<Item?>? CursorMoved { get; set; }

    /// <summary>[S-16640] The items' grounds changed (they came, went or moved): the card paints them again.</summary>
    public event Action? GroundsChanged;

    /// <summary>[S-20791] The host its items' pictures come from.</summary>
    internal IWidgetHost Host => _host;

    /// <summary>[S-20791] The room one item needs: its cell's, or a row's with its lead and the start of its name, down to a column of leads.</summary>
    public HeadItem Room => Need;

    internal HeadItem Need
    {
        get
        {
            var (width, height) = ItemLayout.Size(_style, _draw.Shape, _style == ItemStyle.RowList && _cells is { AcrossWidth: null, Icon: null } ? ItemCells.Base with { AcrossWidth = FamilyShape.Row3 } : _cells, Grid());
            if (_style is ItemStyle.Grid or ItemStyle.RowList)
            {
                return new HeadItem(width, height);
            }

            if (ItemShares.Shares(_style))
            {
                return new HeadItem((2 * FamilySpace.Inset) + (_style == ItemStyle.Columns ? ItemShares.ColumnLeast : ItemShares.CellLeast), height > 0 ? height : ItemShares.StandLeast);
            }

            // [S-21594] Under 160 a list's item is its name alone; a table keeps its leads beside the names.
            return HeadItem.Row(RowNarrow.Named(_draw.Shape.Lead && _style == ItemStyle.Table ? FamilyShape.Icon : 0), height, _draw.Shape.Lead && Told());
        }
    }

    /// <summary>[S-20791] Whether the items' leads tell them apart: a column of one glyph over and over says nothing (a table draws people's one glyph, no initials).</summary>
    private bool Told() => _items.Count < 2 || !(_style == ItemStyle.Table && _items[0].Lead?.Monogram is not null) && _items.Any(i => i.Lead is { } lead && _items[0].Lead is { } first && lead with { Role = first.Role } != first);

    /// <summary>[S-20791] <see cref="Need"/> is another: another arrangement, other cells, other parts.</summary>
    internal event Action? NeedChanged;

    private HeadItem? _needed;

    private void TellNeed()
    {
        var need = Need;
        if (_needed != need)
        {
            _needed = need;
            NeedChanged?.Invoke();
        }
    }

    /// <summary>The items it shows, in their order.</summary>
    public IReadOnlyList<Item> Items => _items;

    /// <summary>The layout as last arranged.</summary>
    public ItemLay Lay => _lay;

    /// <summary>
    /// [S-21606] What the kind's table can say, in the order it matters (the room is given out in it): its parts and its items' cells; null: the
    /// item's own parts (<see cref="ItemTable.Fields"/>). The columns stand in the user's order of the parts.
    /// </summary>
    public IReadOnlyList<ItemField>? Fields { get; set; }

    /// <summary>
    /// [S-21605] The graph under the list, for a kind whose list is short by nature and whose figure has a course (<see cref="ListGraph"/>); it is
    /// drawn where every item stands whole over it (<see cref="ItemLayout.GraphRoom"/>), at the foot from edge to edge. Null for none.
    /// </summary>
    public ListGraph? Graph
    {
        get => _graph;
        set
        {
            if (!ReferenceEquals(value, _graph))
            {
                if (_graph is not null)
                {
                    Children.Remove(_graph);
                }

                _graph = value;
                if (value is not null)
                {
                    Children.Add(value);
                }

                InvalidateMeasure();
            }
        }
    }

    private ListGraph? _graph;

    /// <summary>The graph's room under <paramref name="lay"/> in a list <paramref name="height"/> tall.</summary>
    private double GraphRoom(ItemLay lay, double height) => _graph is null || _state is not null || _alone ? 0 : ItemLayout.GraphRoom(lay, _items.Count, height);

    /// <summary>[S-16955] Whether there is anything to walk or scroll to: a click takes the keyboard then.</summary>
    public bool WantsKeys => _state is null && _items.Count > 0;

    /// <summary>The arrangement: its items are made again when it changes.</summary>
    public ItemStyle Arrangement
    {
        get => _style;
        set
        {
            if (value == _style)
            {
                return;
            }

            _style = value;
            _first = 0;
            Unmake();
            InvalidateMeasure();
            GroundsChanged?.Invoke();
        }
    }

    /// <summary>
    /// [S-18685] Whether its items are a single item's face drawn alone (<see cref="ItemFace"/>): in the tile they stand
    /// side by side across the whole card and scale as one (WR-60, <see cref="Themia.Sdk.Bases.TileLayout.Alone"/>); a list's
    /// tiles keep their fixed cells (false, the default).
    /// </summary>
    public bool Alone
    {
        get => _alone;
        set
        {
            if (value != _alone)
            {
                // [S-21594] A lone item draws the face of its base, a list's the list item: made again.
                _alone = value;
                Unmake();
                InvalidateMeasure();
            }
        }
    }

    private bool _alone;

    /// <summary>[S-20604] Whether it is a single item's row or thin row, which takes its form and scale from its card; a list's rows never.</summary>
    private bool LoneRow => _alone && _items.Count == 1 && _state is null && ItemDensities.IsRow(_style);

    /// <summary>Take every item view down: they are made again in the list's arrangement and bar place.</summary>
    private void Unmake()
    {
        foreach (var view in _views)
        {
            Unhook(view);
            Children.Remove(view);
        }

        _views.Clear();
    }

    /// <summary>[S-16953] The kind's own measures (a row list's column, a grid's card); the base's by default.</summary>
    public ItemCells Cells
    {
        get => _cells;
        set
        {
            var own = OwnCell;
            var icon = _cells.Icon;
            _cells = value ?? ItemCells.Base;

            // [S-18646] A grid's items are the tile on the base's cells; in a kind's own cells its stack: made again. [S-19900]
            // In the desktop's icon cell they are the icon face, built for its size and layout: made again where either changes.
            if (own != OwnCell || icon != _cells.Icon)
            {
                Unmake();
            }

            InvalidateMeasure();
        }
    }

    /// <summary>
    /// [S-18646] Whether the kind states its own cell for the arrangement (the forecast's day): its grid draws the stack of its
    /// parts, not the tile (a row list is a kind's own columns alone, [S-16942]).
    /// </summary>
    private bool OwnCell => _style == ItemStyle.Grid && _cells.CellWidth is not null;

    /// <summary>
    /// [S-20054] What the widget stands on, which its view tells (<see cref="Themia.App.Widgets.IWidgetGrounds"/>): Transparent, its items
    /// stand apart. A list nobody tells stands on its card.
    /// </summary>
    public WidgetGround Ground
    {
        get => _ground;
        set
        {
            if (value != _ground)
            {
                _ground = value;
                InvalidateMeasure();
                GroundsChanged?.Invoke();
            }
        }
    }

    /// <summary>[S-20054] Whether the items stand one block apart, each on a card of its own (<see cref="ItemLayout.Apart"/>).</summary>
    public bool Apart => ItemLayout.Apart(_style, _ground);

    /// <summary>[S-16952] A table's column titles over its rows.</summary>
    public bool Titles { get; set; }

    /// <summary>
    /// [S-16640] The boxes the card paints item cards under while the items stand <see cref="Apart"/>, in this list's DIPs: each
    /// item the card shows, cut by the card's edge; null while they touch (the card is one ground, or none).
    /// </summary>
    public IReadOnlyList<DipRect>? Grounds
    {
        get
        {
            if (!Apart)
            {
                return null;
            }

            // The box as last arranged (read while the arrange tells of it, before ActualHeight has caught up).
            var (width, height) = (_arranged.Width, _arranged.Height);
            var grounds = new List<DipRect>(_lay.Boxes.Count);
            foreach (var box in _lay.Boxes.Where(b => b.Index < _items.Count))
            {
                var right = Math.Min(box.Right, width);
                var bottom = Math.Min(box.Bottom, height);
                if (right > box.X && bottom > box.Y)
                {
                    grounds.Add(new DipRect(box.X, box.Y, right - box.X, bottom - box.Y));
                }
            }

            foreach (var line in _lay.Between)
            {
                var bottom = Math.Min(line.Y + line.Height, height);
                if (bottom > line.Y)
                {
                    grounds.Add(new DipRect(0, line.Y, width, bottom - line.Y));
                }
            }

            if (_graphRoom > 0)
            {
                grounds.Add(new DipRect(0, height - _graphRoom, width, _graphRoom));
            }

            return grounds;
        }
    }

    /// <summary>
    /// [S-16635] Show <paramref name="items"/> in their order: the item views standing are shown again in place (a drive's
    /// picture is not asked again), the rest made or taken down. <paramref name="parts"/>: the parts shown in their order, a
    /// table's columns.
    /// </summary>
    public void Show(IReadOnlyList<Item> items, ItemDraw draw, IReadOnlyList<ItemPart>? parts = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(draw);
        _state = null;
        _message.Hide();
        Fill(items, draw, parts);
        TellNeed();
        InvalidateMeasure();
    }

    /// <summary>
    /// WR-44, WR-46 (owner, 2026-12-10: "it should not show the individual items anymore"; a list with nothing to show "New base
    /// design too"): nothing to list, so no item is drawn: the message base (<see cref="MessageView"/>) says
    /// <paramref name="state"/> in the list's whole box. Nothing in it lights, opens, takes the keys or scrolls; its action runs
    /// the state's way out and its tooltip says why.
    /// </summary>
    public void ShowState(ItemListState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _state = state;
        _first = 0;
        _carry = 0;
        MoveCursor(-1);
        Fill([], _draw, _parts);
        _message.Show(state);
        TellNeed();
        InvalidateMeasure();
    }

    /// <summary>
    /// [S-18649] The kind's widest value (<see cref="Themia.Sdk.Bases.ITileValue"/>), from its config: every tile draws its value
    /// at the one step it fits (WR-51); null for none.
    /// </summary>
    public Themia.Sdk.Kit.ReadoutText? TileWidest { get; set; }

    /// <summary>The item views made, taken down and shown again for <paramref name="items"/>.</summary>
    private void Fill(IReadOnlyList<Item> items, ItemDraw draw, IReadOnlyList<ItemPart>? parts)
    {
        var was = _items.Count;
        _items = items;
        _grouped = ItemStack.Needed(items);
        ClearLines();
        _draw = draw with { Widest = TileWidest };
        _parts = parts ?? [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.Note, ItemPart.Bar, ItemPart.End];

        // [S-17180] An item's bar place is how it is built: made again where it moves. [S-20604] So is a row that was one item's
        // alone and is one of several now, or the other way round.
        if (_views.Count > 0 && (_views[0].BarAt != draw.Shape.BarAt || (_views[0].Fitted is not null && !LoneRow)))
        {
            Unmake();
        }

        while (_views.Count > items.Count)
        {
            var gone = _views[^1];
            _views.RemoveAt(_views.Count - 1);
            Unhook(gone);
            Children.Remove(gone);
        }

        while (_views.Count < items.Count)
        {
            var view = new ItemView(_host, _style, draw.Shape.BarAt, OwnCell, _cells.Icon, listed: !_alone) { ScalesTile = _alone };
            view.Lead.Own = Lead;
            Hook(view);
            _views.Add(view);
            Children.Add(view);
        }

        Redrawing?.Invoke();
        Draw();

        if (_cursor >= items.Count)
        {
            MoveCursor(items.Count - 1);
        }

        if (Apart && was != items.Count)
        {
            GroundsChanged?.Invoke();
        }
    }

    /// <summary>
    /// [S-16951] Show <paramref name="items"/> as <paramref name="config"/> arranges them: its style, column titles and
    /// parts, for a kind whose items have <paramref name="offered"/>'s parts (an action at their end).
    /// </summary>
    public void Show(IReadOnlyList<Item> items, IItemList config, IReadOnlyList<ItemPart> offered, bool stock = false, bool action = false)
    {
        ArgumentNullException.ThrowIfNull(config);
        Show(items, config, offered, ItemShape.Of(offered, config.HiddenParts, action: action), stock);
    }

    /// <summary>
    /// [S-16951] [S-17180] Show <paramref name="items"/> as <paramref name="config"/> arranges them, drawn as
    /// <paramref name="shape"/> says (the devices': a reading at the end, the bar standing beside it).
    /// </summary>
    public void Show(IReadOnlyList<Item> items, IItemList config, IReadOnlyList<ItemPart> offered, ItemShape shape, bool stock = false)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(offered);
        Arrangement = config.Arrangement;
        Titles = config.ColumnTitles;
        PartTitle ??= Themia.Sdk.Items.ItemParts.Name;
        TileWidest = config.TileWidest(Themia.Core.Localization.Strings.Current);
        Show(items, new ItemDraw(config.HiddenParts, shape, stock), ItemOrder.Shown(offered, config));
    }

    /// <summary>[S-21600] The least width of a column of its items, as its kind states it.</summary>
    public double ColumnLeast => _draw.Shape.ColumnLeast;

    /// <summary>[S-16640] <see cref="Grounds"/> in the view's DIPs: the list stands its margin over the view's top.</summary>
    public IReadOnlyList<DipRect>? ViewGrounds => Grounds?.Select(r => new DipRect(r.X + Margin.Left, r.Y + Margin.Top, r.Width, r.Height)).ToList();

    /// <summary>
    /// [S-16639] The items are to draw again: a table's columns from their texts as they are now, and every item due. The ones
    /// the card holds are drawn at once (a read changes them in place, before the next layout); one past it is drawn when a
    /// scroll or a resize brings its place into the card (<see cref="Bring"/>, from the measure and the arrange).
    /// </summary>
    private void Draw()
    {
        _draw = _style == ItemStyle.Table ? _draw with { Columns = TableColumns(out var inner), Inner = inner } : _draw with { EndWidth = LineEnd(), Ends = (LineEnd(ItemEndKind.Reading), LineEnd(ItemEndKind.Text)), NameWidth = LineName(), ContextWidth = LineContext(), Led = Leads(), KeepsLead = _items.Any(i => i.Lines?.KeepsLead == true), EventText = _items.Any(i => i.Event is not null) ? Themia.Sdk.Schedule.EventRowLayout.TextStart(Themia.Sdk.Schedule.EventRowLayout.TimeColumn(Themia.Core.Localization.Strings.Current, ItemRuler.Measure.Wide)) : 0 };
        _due.Reset(Math.Min(_items.Count, _views.Count));
        ShowTitles(_draw);

        // Never arranged yet: the first measure draws what its box holds.
        if (_arranged.Width > 0 && _arranged.Height > 0)
        {
            Bring(LayIn(_arranged.Width, _arranged.Height));
        }
    }

    /// <summary>
    /// [S-16639] Draw the items <paramref name="lay"/> places that are still due. Returns whether one was drawn: it is to measure again.
    /// </summary>
    private bool Bring(ItemLay lay)
    {
        var placed = lay.Boxes.Where(b => b.Index < _views.Count && b.Index < _items.Count).Select(b => b.Index).ToArray();
        var drawn = _due.Take(placed);
        foreach (var i in drawn)
        {
            _views[i].Show(_items[i], _draw);
            Paint(_views[i]);
            Decorate?.Invoke(_items[i], _views[i]);
            Preview(_views[i]);
        }

        return drawn.Count > 0;
    }

    /// <summary>The card's box: the items are laid in it from its top edge (the list stands the inset over the view).</summary>
    public void Size(WidgetArea area)
    {
        var table = _style == ItemStyle.Table && !area.Width.Equals(_area.Width);
        _area = area;
        if (table)
        {
            Draw();
        }

        InvalidateMeasure();
    }

    // ---- a table's columns -----------------------------------------------------------------------

    /// <summary>[S-16956] The table's columns over the row's width: each part shown at its widest text on any row.</summary>
    private IReadOnlyList<ItemColumn> TableColumns(out double inner)
    {
        inner = FamilySpace.Within(_area.IsMeasured ? _area.Width : ItemLayout.NaturalWidth);
        var measure = ItemRuler.Measure;

        // Whether or not this card is high enough to draw them: a higher table never loses a column to its titles.
        var over = Titles;
        var all = TableFields();

        var barred = !_draw.Hidden.Contains(ItemPart.Bar) && _items.Any(i => i.Bar is not null);

        double Widest(ItemField field, bool bar = true)
        {
            var held = field.Hold.Length == 0 ? 0 : measure.Wide(field.Hold, field is { Part: ItemPart.End, Cell: < 0 } ? FamilyType.BodyStrong : FamilyType.Caption);
            var widest = Math.Max(held, _items.Select(item => Cell(item, field, bar)).DefaultIfEmpty(0).Max());

            // The column titles are part of their column's widest.
            return widest > 0 && over ? Math.Max(widest, Title(field)) : widest;
        }

        double Title(ItemField field) => PartTitle is { } title ? measure.Wide(field.Title ?? title(field.Part), FamilyType.Caption) : 0;

        // [S-21606] A column that may be cut is never narrower than its title: a fixed word is whole.
        // A reading stands without its bar where both have no room.
        ItemField Named(ItemField field) => over && field.Least > 0 ? field with { Least = Math.Max(field.Least, Title(field)) }
            : barred && field is { Part: ItemPart.End, Cell: < 0 } ? field with { Bare = Widest(field, bar: false) } : field;

        double Cell(Item item, ItemField field, bool bar)
        {
            if (field.Cell >= 0)
            {
                return field.Cell >= item.Cells.Count ? 0 : item.Cells[field.Cell].Glyph is not null ? FamilyShape.Icon : measure.Wide(item.Cells[field.Cell].Text, FamilyType.Caption);
            }

            return field.Part switch
            {
                ItemPart.Title => measure.Of(ItemRows.Name(item), FamilyType.Body),
                ItemPart.Subtitle => measure.Wide(item.Subtitle, FamilyType.Caption),
                ItemPart.Note => measure.Wide(item.Note, FamilyType.Caption),
                ItemPart.Bar => item.Bar is null ? 0 : ItemRows.TableBar,
                ItemPart.End when item.End is { Kind: ItemEndKind.Action } action => ItemRows.ButtonWide(action.Value, measure),
                ItemPart.End => ItemRows.EndWide(ItemRows.EndOf(item, _draw.Hidden), measure) is var end && bar && item.Bar is not null && !_draw.Hidden.Contains(ItemPart.Bar)
                    ? ItemRows.TableBar + (end > 0 ? FamilySpace.S2 + end : 0) : end,
                _ => 0,
            };
        }

        ItemPart[] order = [.. _parts];

        // In the user's order of the parts; what one part has several of, in the kind's.
        var shown = all.Where(f => _parts.Contains(f.Part)).OrderBy(f => Array.IndexOf(order, f.Part)).Select(f => (Field: Named(f), Widest: Widest(f))).ToList();
        var lead = _parts.Contains(ItemPart.Lead) && !_draw.Hidden.Contains(ItemPart.Lead) && ItemLeads.InTable(_items);
        return ItemTable.Choose(shown, f => all.FindIndex(a => a.Part == f.Part && a.Cell == f.Cell), inner, lead);
    }

    /// <summary>[S-21606] What the table can say now: the kind's fields less the parts the user left out; a bar without its reading has a column of its own.</summary>
    private List<ItemField> TableFields()
    {
        List<ItemField> fields = [.. (Fields ?? ItemTable.Fields).Where(f => !_draw.Hidden.Contains(f.Part))];
        if (_draw.Hidden.Contains(ItemPart.End) && !_draw.Hidden.Contains(ItemPart.Bar) && _items.Any(i => i.Bar is not null))
        {
            fields.Add(new ItemField(ItemPart.Bar));
        }

        return fields;
    }

    private ItemField? FieldOf(ItemColumn column) => (Fields ?? ItemTable.Fields).FirstOrDefault(f => f.Part == column.Part && f.Cell == column.Cell);

    /// <summary>[S-21591] The list's one class of lead (<see cref="ItemLeads.OfList"/>).</summary>
    private ItemLeadKind? Leads() => _draw.Hidden.Contains(ItemPart.Lead) || _items.Count == 0 ? null : ItemLeads.OfList(_items);

    /// <summary>[S-21593] The widest end of a list's items: a bar or a slider on their one line stands before it, and in every item size their parts come and go by it, all alike; 0 for a table and for cells.</summary>
    private double LineEnd() => Math.Max(LineEnd(ItemEndKind.Reading), LineEnd(ItemEndKind.Text));

    /// <summary>The widest end of <paramref name="kind"/>.</summary>
    private double LineEnd(ItemEndKind kind)
        => _style is ItemStyle.ColumnList or ItemStyle.DenseList or ItemStyle.List
            ? _items.Where(i => i.End?.Kind == kind).Select(i => ItemRows.EndWide(ItemRows.EndOf(i, _draw.Hidden), ItemRuler.Measure)).DefaultIfEmpty().Max() : 0;

    /// <summary>[S-21618] The widest name where the items' one line has a slider after it; 0 for any other list.</summary>
    private double LineName()
        => _style == ItemStyle.Lines || (_style == ItemStyle.ColumnList && _items.Any(i => i.Slider is not null))
            ? _items.Max(i => ItemRuler.Measure.Of(ItemRows.Name(i), FamilyType.Body with { SemiBold = i.Strong })) : 0;

    /// <summary>[S-21612] The widest context before an end (<see cref="ItemLines.Before"/>).</summary>
    private double LineContext() => _items.Select(i => ItemRuler.Measure.Of(i.Lines?.Before, FamilyType.Caption)).DefaultIfEmpty().Max();

    /// <summary>[S-21606] Where a title stands over its column: a little into the gap beside it, or the rounding to the screen's pixels would cut a word as wide as its column.</summary>
    private static Thickness TitleRoom(ItemColumn column, double inner, bool end)
        => new(Math.Max(0, column.X - (end ? FamilySpace.S1 : 0)), 0, Math.Max(0, inner - column.Right - (end ? 0 : FamilySpace.S1)), 0);

    /// <summary>[S-16952] A table's column titles: each its part's words over its column, Caption secondary, the band one row tall.</summary>
    private void ShowTitles(ItemDraw draw)
    {
        _titles.Children.Clear();
        var on = _style == ItemStyle.Table && Titles && PartTitle is not null && draw.Columns is { Count: > 0 } columns && columns.Any(c => c.Part != ItemPart.Lead);
        _titles.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        if (!on)
        {
            return;
        }

        var side = FamilySpace.InsetAt(_area.IsMeasured ? _area.Width : ItemLayout.NaturalWidth);
        _titles.Padding = new Thickness(side, 0, side, 0);
        _titleColumns = draw.Columns!;
        _titleInner = draw.Inner;
        foreach (var column in draw.Columns!)
        {
            if (column.Part is ItemPart.Lead)
            {
                continue;
            }

            // [S-21606] Its words over the column, at the end its cells stand at.
            var field = FieldOf(column);
            var end = field?.Right == true;
            var title = Family.Text(FamilyType.Caption, ColourRole.TextSecondary, field?.Title ?? PartTitle!(column.Part));
            title.TextTrimming = TextTrimming.CharacterEllipsis;
            title.MaxLines = 1;
            title.VerticalAlignment = VerticalAlignment.Center;
            title.Margin = TitleRoom(column, draw.Inner, end);
            title.Tag = (column.Part, column.Cell);
            title.HorizontalAlignment = end ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            title.TextAlignment = end ? TextAlignment.Right : TextAlignment.Left;
            _titles.Children.Add(title);
        }
    }

    // ---- laying -------------------------------------------------------------------------------

    /// <summary>[S-21615] Whether its items stand under headings or have quiet lines between them now.</summary>
    private bool Groups => !_alone && _state is null && (ItemDensities.IsRow(_style) || _style == ItemStyle.Table) && _grouped;

    private bool _grouped;

    private bool TitlesOver => Titles && _style == ItemStyle.Table && PartTitle is not null && _draw.Columns is not [{ Part: ItemPart.Lead }];

    private ItemLay LayIn(double width, double height)

        // [S-19940] With nothing to lay (a state) a row list asks its cells for no size: a kind that is leaving the Horizontal
        // list may have put the base's cells back before its next items bring the new arrangement.
        => _items.Count == 0 && _style == ItemStyle.RowList ? new ItemLay(_style, true, 1, 0, 0, 0, 0, 0, []) { Viewport = width }
            : _alone && _style == ItemStyle.Grid && !OwnCell
            ? new ItemLay(_style, true, Math.Max(1, _items.Count), width / Math.Max(1, _items.Count), 0, 1, 0, 0, Themia.Sdk.Bases.TileLayout.Alone(_items.Count, width, height)) { Viewport = width }
            : LoneRow ? new ItemLay(_style, false, 1, height, 0, 1, 0, 0, [new ItemPlace(0, 0, 0, width, height)]) { Viewport = height }
            : Groups ? ItemLayout.Grouped(_style, _items, width, height, _ground, _draw.Shape, Grid(), _first, TitlesOver)
            : ItemLayout.Lay(_style, _items.Count, width, height, _ground, _draw.Shape, _cells, Grid(), _first, TitlesOver);

    /// <summary>[S-2139] [S-20495] The design's divider over every row that follows another the card shows (<see cref="RowDividers.Over"/>).</summary>
    private void Divide(ItemLay lay)
    {
        foreach (var box in lay.Boxes.Where(b => b.Index < _views.Count))
        {
            _views[box.Index].Divided = RowDividers.Over(box, lay, _ground);
        }
    }

    /// <summary>
    /// [S-20520] Where the item its card lights as (<see cref="LightsItems"/> off) ends, in this list's DIPs
    /// (<see cref="CardItem"/>); null for a list whose items light themselves, or one in a state.
    /// </summary>
    internal double? CardFoot => LightsItems || _state is not null ? null : _lay.Foot;

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : ItemLayout.NaturalWidth;
        var height = double.IsFinite(availableSize.Height) ? availableSize.Height : _area.IsMeasured ? _area.Height + FamilySpace.Inset : 0;

        // WR-44: the message in the list's whole box while it is in a state.
        _message.Measure(_state is null ? default : new Size(width, height));

        // The measure's own lay: the arranged one (what the grounds are) is the arrange's alone.
        var lay = LayIn(width, height);

        // [S-16639] An item whose place came into the box (the first layout, a resize) is drawn before it is measured.
        Bring(lay);
        var sizes = new Size[_views.Count];
        foreach (var box in lay.Boxes.Where(b => b.Index < sizes.Length))
        {
            sizes[box.Index] = new Size(box.Width, box.Height);
            _views[box.Index].Sides(box.Start, box.End);
        }

        Divide(lay);
        for (var i = 0; i < _views.Count; i++)
        {
            _views[i].Bare = _area.Bare;
            _views[i].Measure(LoneRow ? Fitted(_views[i], sizes[i]) : sizes[i]);
        }

        foreach (var line in lay.Between)
        {
            Line(line, width).Measure(new Size(width, line.Height));
        }

        _titles.Measure(new Size(width, lay.Header));
        _graph?.Measure(new Size(width, GraphRoom(lay, height)));

        // [S-20520] The item a card is asks for its own height alone: a face that stands at the card's top is the item's box.
        return new Size(width, !LightsItems && _state is null && lay.Foot is { } foot ? Math.Min(height, foot) : height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var before = _lay;
        var resized = finalSize != _arranged;
        _arranged = finalSize;
        _lay = LayIn(finalSize.Width, finalSize.Height);
        _first = _lay.First;
        var shown = new bool[_views.Count];
        var down = !_lay.Across;
        var viewBottom = _lay.Header + _lay.Viewport;
        var more = _state is null && _lay.First < _lay.LastFirst;
        var boxes = _lay.Boxes.Where(b => b.Index < _views.Count).ToList();
        foreach (var box in boxes)
        {
            shown[box.Index] = true;
            _views[box.Index].Visibility = Visibility.Visible;
        }

        // [S-16639] An item a scroll brought in (or one this box holds and the measure's did not) is drawn here, and
        // measured in its box before it is arranged.
        var late = Bring(_lay);
        Divide(_lay);
        foreach (var box in boxes)
        {
            var view = _views[box.Index];
            if (LoneRow)
            {
                view.Measure(Fitted(view, new Size(box.Width, box.Height)));
                view.ArrangeRow(box.Width, box.Height);
                continue;
            }

            view.Sides(box.Start, box.End);
            if (late)
            {
                view.Measure(new Size(box.Width, box.Height));
            }

            view.Arrange(new Rect(box.X, box.Y, box.Width, box.Height));

            // [S-1281] What the edge the list runs to cuts fades while more follow, as in the kit's lists: the foot, and a horizontal list's right edge.
            var (from, to) = down ? (box.Y, box.Bottom) : (box.X, box.X + box.Width);
            view.Opacity = from > _lay.Header + LayoutMath.Tolerance ? ListFade.Opacity(from, to, viewBottom, more) : ListFade.Cut(to, viewBottom);
        }

        for (var i = 0; i < _views.Count; i++)
        {
            if (!shown[i])
            {
                // Scrolled past, or past the card's edge: not drawn (the card shows what its box holds, [S-14410]).
                _views[i].Visibility = Visibility.Collapsed;
                _views[i].Arrange(new Rect(0, 0, 0, 0));
            }
        }

        ArrangeLines(finalSize.Width, viewBottom, more);
        if (before.First != _lay.First || before.LastFirst != _lay.LastFirst)
        {
            Scrolled?.Invoke();
        }

        // [S-20795] Titles with no room for a row under them leave to the rows.
        _titles.Opacity = _lay.Header > 0 ? 1 : 0;
        _titles.Arrange(new Rect(0, 0, finalSize.Width, _lay.Header));
        var graphWas = _graphRoom;
        _graphRoom = GraphRoom(_lay, finalSize.Height);
        if (_graph is not null)
        {
            _graph.Opacity = _graphRoom > 0 ? 1 : 0;
            _graph.Arrange(new Rect(0, finalSize.Height - _graphRoom, finalSize.Width, _graphRoom));
        }

        _message.Arrange(_state is null ? default : new Rect(0, 0, finalSize.Width, finalSize.Height));
        ApplyRoom();
        Clip = new Microsoft.UI.Xaml.Media.RectangleGeometry { Rect = new Rect(0, 0, finalSize.Width, finalSize.Height) };
        if (Apart && (resized || graphWas != _graphRoom || !SameBoxes(before, _lay)))
        {
            GroundsChanged?.Invoke();
        }

        return finalSize;
    }

    /// <summary>
    /// [S-12813] [S-12834] The status glyph over the card's top end corner (a stale list's warning, the busy ring) stands beside
    /// the top end item's text, never over it: that item's texts (or a table's column titles) end that much sooner, its end
    /// where every item's is; the mark stands before that end (<see cref="ItemView.Room"/>, <see cref="KitStatus.Before"/>).
    /// </summary>
    public void StatusRoom(double width)
    {
        _statusRoom = double.IsFinite(width) ? Math.Max(0, width) : 0;
        InvalidateArrange();
    }

    /// <summary>
    /// [S-12834] WR-54: whether the list stands at the content's top end, under the status's corner (true by default). A list
    /// under a field of its own (the contacts' search) is not: the field takes the mark (<see cref="SearchBox.TakesStatus"/>),
    /// and the list leaves its top item whole and the mark where the field puts it.
    /// </summary>
    public bool TakesStatus
    {
        get => _takesStatus;
        set
        {
            if (_takesStatus != value)
            {
                _takesStatus = value;
                InvalidateArrange();
            }
        }
    }

    private bool _takesStatus = true;

    /// <summary>[S-18676] The table's columns its titles stand in, as laid (before the mark's room).</summary>
    private IReadOnlyList<ItemColumn> _titleColumns = [];
    private double _titleInner;

    /// <summary>
    /// [S-18676] The column titles over a table take the mark's room as its rows do: from the widest flexible column, the end's
    /// title where every row's end is; the mark stands before the last title, or in the corner where that is the name's.
    /// </summary>
    private FrameworkElement? TitlesRoom(double room)
    {
        var laid = ItemRoom.Table(_titleColumns, room);
        FrameworkElement? end = null;
        foreach (var title in _titles.Children.OfType<TextBlock>())
        {
            if (title.Tag is (ItemPart part, int cell) && laid.FirstOrDefault(c => c.Part == part && c.Cell == cell) is { Width: > 0 } column)
            {
                title.Margin = TitleRoom(column, _titleInner, title.HorizontalAlignment == HorizontalAlignment.Right);
                end = title;
            }
        }

        return room > 0 && _titles.Children.Count > 1 ? end : null;
    }

    /// <summary>The room laid on the item (or the titles) at the card's top end corner, the one before let go.</summary>
    private void ApplyRoom()
    {
        if (!_takesStatus)
        {
            _titles.Margin = default;
            TitlesRoom(0);
            _roomed?.Room(0);
            _roomed = null;
            return;
        }

        var titled = _titles.Visibility == Visibility.Visible && _lay.Header > 0;
        _titles.Margin = default;
        var box = titled ? null : _lay.Boxes.Where(b => b.Index < _views.Count && b.Y <= _lay.Header + LayoutMath.Tolerance).OrderByDescending(b => b.Right).Cast<ItemPlace?>().FirstOrDefault();
        var top = box is { } at ? _views[at.Index] : null;
        if (_roomed is not null && !ReferenceEquals(_roomed, top))
        {
            _roomed.Room(0);
        }

        _roomed = top;

        // [S-18676] A last column cut by the card's edge shows only what reaches it; a table under its titles: the titles' end.
        var before = top?.Room(_statusRoom, box is { } shown ? _arranged.Width - shown.X : double.PositiveInfinity);
        KitStatus.Before(this, titled ? TitlesRoom(_statusRoom) : before);
    }

    /// <summary>[S-20604] The room a lone row is laid in: its card's over the scale of the form it takes there.</summary>
    private static Size Fitted(ItemView view, Size card)
    {
        var scale = view.FitRow(card.Width, card.Height);
        return new Size(card.Width / scale, card.Height / scale);
    }

    private ItemGrid Grid() => _area.Grid(XamlRoot?.RasterizationScale ?? 1);

    private static bool SameBoxes(ItemLay a, ItemLay b) => a.Across == b.Across && a.Boxes.SequenceEqual(b.Boxes);

    // ---- scrolling ------------------------------------------------------------------------------

    /// <summary>[S-16955] A wheel or touchpad turn: a line a notch, the rest carried; a list that shows every item lets it go on.</summary>
    private void OnWheel(object sender, PointerRoutedEventArgs args)
    {
        if (_lay.LastFirst == 0 || _state is not null)
        {
            return;
        }

        var properties = args.GetCurrentPoint(this).Properties;

        // A tilt to the right reads as a turn down: the next items, as a row list runs.
        var delta = properties.IsHorizontalMouseWheel ? -properties.MouseWheelDelta : properties.MouseWheelDelta;
        (_first, _carry) = ItemScroll.Wheel(_first, _carry, delta, _lay.LastFirst);
        InvalidateArrange();
        args.Handled = true;
    }

    /// <summary>[S-16955] Bring the line of <paramref name="index"/> into the card: the least scroll that shows it whole.</summary>
    private void Reveal(int index)
    {
        if (index < 0 || _lay.Step <= 0)
        {
            return;
        }

        var line = _lay.LineOf(index);
        var page = ItemScroll.Page(_lay.Step, _lay.Viewport + _lay.Gap);
        var first = _lay.Stack is { } stack ? stack.Reveal(index, _first, _lay.Viewport)
            : line < _first ? line : line >= _first + page ? line - page + 1 : _first;
        if (first != _first)
        {
            _first = Math.Clamp(first, 0, _lay.LastFirst);
            _carry = 0;
            InvalidateArrange();
        }
    }

    // ---- keys ------------------------------------------------------------------------------------

    /// <summary>[S-16635] [S-16955] The keys over the items: walk (a grid's lines by Up/Down), a page, the first and the last, open, menu, the list's own Delete, let go.</summary>
    public bool HandleKey(WidgetKey key)
    {
        var count = _items.Count;
        if (count == 0 || _state is not null)
        {
            return false;
        }

        // [S-21602] Items running down their columns: Down is the next, a step across is the next column's on that line.
        var columns = _lay.Down ? 1 : Math.Max(1, _lay.Columns);
        var page = Math.Max(1, ItemScroll.Page(_lay.Step, _lay.Viewport + _lay.Gap)) * columns;
        int? next = key switch
        {
            WidgetKey.Down when columns > 1 => _cursor < 0 ? 0 : _lay.Stack?.Beside(_cursor, 1) ?? _cursor + columns,
            WidgetKey.Up when columns > 1 => _cursor < 0 ? 0 : _lay.Stack?.Beside(_cursor, -1) ?? _cursor - columns,
            WidgetKey.Right => _cursor < 0 ? 0 : _lay.Beside(_cursor, 1),
            WidgetKey.Left => _cursor < 0 ? 0 : _lay.Beside(_cursor, -1),
            WidgetKey.Down => _cursor < 0 ? 0 : _cursor + 1,
            WidgetKey.Up => _cursor < 0 ? 0 : _cursor - 1,
            WidgetKey.PageDown => _cursor < 0 ? 0 : _cursor + page,
            WidgetKey.PageUp => _cursor < 0 ? 0 : _cursor - page,
            WidgetKey.Home => 0,
            WidgetKey.End => count - 1,
            _ => null,
        };

        if (next is { } to)
        {
            MoveCursor(Math.Clamp(to, 0, count - 1));
            Reveal(_cursor);
            return true;
        }

        switch (key)
        {
            case WidgetKey.Enter when _cursor >= 0:
                Open(_items[_cursor]);
                return true;
            case WidgetKey.Menu when _cursor >= 0 && Menu is { } menu:
                return ItemMenu.Open(_views[_cursor], menu(_items[_cursor]));
            case WidgetKey.Delete when _cursor >= 0 && Deleted is { } deleted:
                deleted(_items[_cursor]);
                return true;
            case WidgetKey.Escape:
                MoveCursor(-1);
                return false;
            default:
                return false;
        }
    }

    /// <summary>Put the keyboard cursor on the item at <paramref name="index"/> and bring it into the card (a search's first, type-ahead).</summary>
    public void Point(int index)
    {
        if (index >= 0 && index < _items.Count)
        {
            MoveCursor(index);
            Reveal(index);
        }
    }

    /// <summary>Let the keyboard cursor go (the widget reads something else now).</summary>
    public void Release() => MoveCursor(-1);

    // ---- pointer -----------------------------------------------------------------------------------

    private void Hook(ItemView view)
    {
        view.PointerEntered += OnEntered;
        view.PointerExited += OnLeft;
        view.PointerCaptureLost += OnLeft;
        view.PointerCanceled += OnLeft;
        view.AddHandler(PointerPressedEvent, new PointerEventHandler(OnPressed), handledEventsToo: true);
        view.AddHandler(PointerReleasedEvent, new PointerEventHandler(OnReleased), handledEventsToo: true);
        view.Tapped += OnTapped;
        view.RightTapped += OnRightTapped;
        view.Acted += OnActed;
    }

    /// <summary>
    /// [S-16939] What an item shows under the pointer, for the renders' --hover and --pressed (WR-13, WR-92): the item layer's
    /// row fill over its whole box, hover and pressed, where a click on it acts (<see cref="Acts"/>); nothing where it does
    /// not. Registered after the widget decorated it, so a view link's part on the same item (which lights only an item that
    /// is a linked thing, a device with an address) never stands in for it: the list's own look, as the pointer itself
    /// lights it (<see cref="OnEntered"/>).
    /// </summary>
    private void Preview(ItemView view)
    {
        if (LightsItems && Acts)
        {
            PointerPreview.Register(view, pressed => Under(view, ItemPointer.Under(acts: true, pressed)));
        }
        else
        {
            // [S-16959] A state's placeholders, and an item no click acts on (WR-92), are no thing to point at.
            PointerPreview.Forget(view);
        }
    }

    /// <summary>
    /// [S-16939] WR-92: whether a click on an item acts, by what the list is: its own open, or the card's the click falls
    /// through to, and never in a state. The renders draw this (a preview opens nothing, yet shows how it would light).
    /// </summary>
    private bool Acts => ItemPointer.Acts(listed: _state is null, opens: Opened is not null, cardOpens: CardOpens?.Invoke() == true);

    /// <summary>And now: not in edit mode or a preview, where the widget says so (<see cref="CanOpen"/>).</summary>
    private bool ActsNow => Acts && CanOpen?.Invoke() != false;

    private void Unhook(ItemView view)
    {
        view.PointerEntered -= OnEntered;
        view.PointerExited -= OnLeft;
        view.PointerCaptureLost -= OnLeft;
        view.PointerCanceled -= OnLeft;
        view.Tapped -= OnTapped;
        view.RightTapped -= OnRightTapped;
        view.Acted -= OnActed;
        PointerPreview.Forget(view);
        if (ReferenceEquals(view, _under.View))
        {
            _under = default;
        }
    }

    private void OnEntered(object sender, PointerRoutedEventArgs args)
    {
        if (sender is ItemView view && LightsItems && ActsNow)
        {
            Under(view, ItemState.Hover);
        }
    }

    /// <summary>[S-20522] What <paramref name="view"/> shows under the pointer from now on, kept through every redraw until the pointer changes it.</summary>
    private void Under(ItemView view, ItemState state)
    {
        _under = (view, state);
        Paint(view);
    }

    private void OnLeft(object sender, PointerRoutedEventArgs args)
    {
        if (sender is ItemView view)
        {
            // The next item may have the pointer already: only this one's look is let go.
            if (ReferenceEquals(view, _under.View))
            {
                _under = default;
            }

            Paint(view);
        }
    }

    private void OnPressed(object sender, PointerRoutedEventArgs args)
    {
        if (sender is ItemView view && LightsItems && ActsNow)
        {
            Under(view, ItemState.Pressed);
        }
    }

    private void OnReleased(object sender, PointerRoutedEventArgs args)
    {
        if (sender is ItemView view)
        {
            Under(view, ItemPointer.Under(LightsItems && ActsNow, pressed: false));
        }
    }

    private void OnTapped(object sender, TappedRoutedEventArgs args)
    {
        if (sender is ItemView { Item: { } item })
        {
            args.Handled = Open(item);
        }
    }

    private void OnRightTapped(object sender, RightTappedRoutedEventArgs args)
    {
        if (sender is ItemView { Item: { } item } view && Menu is { } menu && _state is null)
        {
            ItemMenu.Show(view, args, menu(item));
        }
    }

    /// <summary>
    /// [S-16948] The end's button: the item's action, never in edit mode or a render. [S-16959] In a state the first item's
    /// button is the state's way out (Accounts, Retry, Allow), as the state's row's button was.
    /// </summary>
    private void OnActed(ItemView view)
    {
        if (_state is not null)
        {
            if (_state.Action is { } way && _views.IndexOf(view) == 0)
            {
                way.Run();
            }

            return;
        }

        if (view.Item is { } item && Acted is { } acted && CanOpen?.Invoke() != false)
        {
            acted(item);
        }
    }

    private bool Openable => _state is null && Opened is not null && CanOpen?.Invoke() != false;

    private bool Open(Item item)
    {
        if (!Openable)
        {
            return false;
        }

        Opened!(item);
        return true;
    }

    /// <summary>An item as it stands: its look under the pointer, the selected fill where the keyboard cursor is on it, else its rest.</summary>
    private void Paint(ItemView view)
    {
        var at = _views.IndexOf(view);
        var under = ReferenceEquals(view, _under.View) ? _under.State : ItemState.Rest;

        // [S-20219] On a card of its own the fill is as round as that card.
        view.CornerRadius = Apart ? IGroundCorners.Of(this) : default;
        ItemFill.Paint(view, ItemRole.Row, ItemPointer.Drawn(under, cursor: at >= 0 && at == _cursor));
    }

    private void MoveCursor(int index)
    {
        var was = _cursor;
        _cursor = index;
        if (was >= 0 && was < _views.Count)
        {
            Paint(_views[was]);
        }

        if (index >= 0 && index < _views.Count)
        {
            Paint(_views[index]);
        }

        CursorMoved?.Invoke(index >= 0 && index < _items.Count ? _items[index] : null);
    }
}
