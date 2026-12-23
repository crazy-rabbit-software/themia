using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-16946] Which parts a list draws, across all its items (a part the kind offers and the user did not leave out): the
/// items' one size follows it, so a part left out takes no room.
/// </summary>
/// <param name="BarAt">[S-17180] [S-17730] Where the bar stands: under the row, or under the item's value (the devices').</param>
/// <param name="Even">[S-17181] Every column of the list the same width (the devices'): a table's columns, a row's end.</param>
/// <param name="Controls">[S-18690] The most controls its items show (their controls part, <see cref="ItemControls"/>): where they stand and what they add.</param>
/// <param name="Slider">[S-19744] Its items carry the slider part (<see cref="ItemSliders"/>): the least width keeps its travel.</param>
public readonly record struct ItemShape(bool Lead, bool Subtitle, bool End, bool Bar, bool Note, bool Reading = false, bool Action = false, ItemBarAt BarAt = ItemBarAt.Under, bool Even = false, int Controls = 0, bool Slider = false)
{
    /// <summary>
    /// The parts of <paramref name="offered"/> not in <paramref name="hidden"/>; a reading or an action at the end where the kind
    /// draws one, its bar where <paramref name="barAt"/> stands it, its columns <paramref name="even"/>.
    /// </summary>
    public static ItemShape Of(IReadOnlyCollection<ItemPart> offered, IReadOnlyCollection<ItemPart> hidden, bool reading = false, bool action = false, ItemBarAt barAt = ItemBarAt.Under, bool even = false)
    {
        ArgumentNullException.ThrowIfNull(offered);
        ArgumentNullException.ThrowIfNull(hidden);
        bool On(ItemPart part) => offered.Contains(part) && !hidden.Contains(part);
        return new ItemShape(On(ItemPart.Lead), On(ItemPart.Subtitle), On(ItemPart.End), On(ItemPart.Bar), On(ItemPart.Note), reading && On(ItemPart.End), action && On(ItemPart.End), barAt, even);
    }

    /// <summary>[S-17730] Whether a bar stands under the item's value (a grid's card draws it as a track under its parts).</summary>
    public bool AtValue => Bar && BarAt == ItemBarAt.Value;

    /// <summary>[S-17180] Whether a bar is drawn under the row (a List or Column list item, a grid's card).</summary>
    public bool Under => Bar && BarAt == ItemBarAt.Under;

    /// <summary>Every part, a reading at the end, the bar under it, the columns even: the device item.</summary>
    public static ItemShape Device { get; } = new(true, true, true, true, false, Reading: true, BarAt: ItemBarAt.Value, Even: true);
}

/// <summary>[S-17600] [S-17730] An item's end across its row: the value block's right edge (WR-21) and the left edge and width of the bar under the value (null: no bar).</summary>
public readonly record struct ItemEndPlace(double ValueRight, double? BarLeft, double BarWidth);

/// <summary>[S-18648] An item's action button: its height, its words' type step and its padding either side.</summary>
public readonly record struct ItemButton(double Height, TypeStep Type, double Padding);

/// <summary>[S-16954] One item's box in its list, in DIPs from the card's top-left edge: its index in the list and where it stands.</summary>
public readonly record struct ItemPlace(int Index, double X, double Y, double Width, double Height)
{
    public double Right => X + Width;

    public double Bottom => Y + Height;
}

/// <summary>
/// [S-16954] A list laid in its card: its arrangement, whether its lines run across (side by side) or down, its columns (a grid's),
/// the one pitch of a line along that axis with <see cref="Gap"/> between two, how many lines its items make, the first line
/// shown (scrolled to), a table's column titles' height over the rows, and the box of every item the card reaches from the
/// first line (the last cut by the card's edge).
/// </summary>
public sealed record ItemLay(ItemStyle Style, bool Across, int Columns, double Pitch, double Gap, int Lines, int First, double Header, IReadOnlyList<ItemPlace> Boxes)
{
    /// <summary>The room along the axis the lines take: the card's less a table's titles.</summary>
    public double Viewport { get; init; }

    /// <summary>A line's step: its pitch and the gap after it.</summary>
    public double Step => Pitch + Gap;

    /// <summary>[S-20520] Where the items end: the lowest edge of the boxes the card reaches; null with none laid.</summary>
    public double? Foot => Boxes.Count == 0 ? null : Boxes.Max(b => b.Bottom);

    /// <summary>The furthest first line: the step that brings the last line to the far edge (0: they all show).</summary>
    public int LastFirst => ItemScroll.LastFirst(Lines, Step, Viewport + Gap);
}

/// <summary>
/// [S-16940]..[S-16945] [S-16633] [S-16634] The item base's sizes and how a list of items is laid (owner, 2026-11-20: "the widget
/// items should actually have a fixed size ... the last item will be cutoff to some extent then"; 2026-11-23: "optionally it
/// should be possible to add a block gap into the widget so that they are dymanic but it looks like different widgets").
/// Every item has one size in whole grid cells, from the parts the list draws: <b>List</b> the device item (the inset, the
/// lead's 36 line, 12, the bar's track, the inset: 80 on the default grid), down from the card's top edge the card's whole
/// width, or across where the card holds one item's height and two items' width; <b>Column list</b> the Compact row (28 of
/// one line, the bar's 8 under it); <b>Row list</b> a kind's own column of the parts (the forecast's day) side by side from
/// the card's left edge, or one line of the desktop's icon cells ([S-19940], the Horizontal list); <b>Grid</b> tiles of one size ([S-18646], <see cref="TileLayout"/>) from the card's left and top edges, the whole
/// columns the width holds; <b>Table</b>
/// rows of 28 under the column titles. On a Transparent widget the items stand one grid block apart, each on its own card (<see cref="Apart"/>; not in a table). The first line
/// shown is the scroll's (<see cref="ItemScroll"/>). Pure.
/// </summary>
public static class ItemLayout
{
    /// <summary>[S-16633] A List item's natural width side by side: its icon, the reading held to "100%" and a name worth reading.</summary>
    public const double AcrossWidth = 240;

    /// <summary>[S-19940] The widest a new Horizontal list stands: two List items side by side; the user drags it wider.</summary>
    public const double HorizontalNatural = AcrossWidth * 2;

    /// <summary>[S-16942] A row list's standing bar.</summary>
    public const double StandingBar = FamilyShape.IconLarge;

    /// <summary>[S-16634] A list's least width: an item's icon, reading and the start of its name.</summary>
    public const double LeastWidth = 220;

    /// <summary>[S-16634] A new list's width.</summary>
    public const double NaturalWidth = 300;

    /// <summary>[S-16634] The widest a list down grows.</summary>
    public const double MostWidth = 520;

    /// <summary>[S-16945] A table's widths: its columns read whole from 260, a new one 320, a sentence across a room at 720.</summary>
    public static KitWidths TableWidths { get; } = new(260, 320, 720);

    /// <summary>[S-16634] A new list's items.</summary>
    public const int DefaultRows = 3;

    /// <summary>[S-16944] A grid's columns at its natural and its most.</summary>
    public const int GridColumns = 3, MostGridColumns = 5;

    /// <summary>
    /// [S-17730] A List item's value at its end, one line (owner, 2026-12-09: "16 MB/s &lt;- this text should be centered above
    /// the progress bar"): the number semibold at 16 on a line of 24, between the Body and the Title (2026-12-08: "the metric
    /// text can also be made a little smaller so that the progress bar fits properly").
    /// </summary>
    public static TypeStep ValueType
    {
        get
        {
            var body = FamilyType.BodyStrong;
            var scale = body.FontSize / FamilyType.BodySize;
            return body with { FontSize = 16 * scale, LineHeight = 24 * scale };
        }
    }

    /// <summary>
    /// [S-17730] A List item's unit, after its number on its line (owner, 2026-12-09: "the unit should be shown in the same font
    /// size as the value itself"): the value's size, regular, in the secondary role.
    /// </summary>
    public static TypeStep UnitType => FamilyType.Regular(ValueType);

    /// <summary>
    /// [S-17730] [S-17740] The value's line in <paramref name="density"/>, the same block in every arrangement: Regular (a List
    /// item, a grid's card, a row list's column) <see cref="ValueType"/>'s 16 on 24; Compact (a Column list row, a table row)
    /// the Body's 14 on 20; Dense the Caption's 12 on 16; semibold, its unit at the same size (<see cref="FamilyType.Regular"/>).
    /// </summary>
    public static TypeStep ValueTypeOf(ItemDensity density) => density switch
    {
        ItemDensity.Compact => FamilyType.BodyStrong,
        ItemDensity.Dense => FamilyType.Caption with { SemiBold = true },
        _ => ValueType,
    };

    /// <summary>
    /// [S-17740] The density of an arrangement's value block: a table's rows are the Compact row's height, so its block is the
    /// Compact one; a grid and a row list draw the Regular block; a list its density's.
    /// </summary>
    public static ItemDensity ValueDensity(ItemStyle style) => style == ItemStyle.Table ? ItemDensity.Compact : ItemDensities.Of(style);

    /// <summary>[S-17730] What stands between a value's line and the bar under it: Regular 8; a Dense or Compact row 4.</summary>
    public static double BarGap(ItemDensity density) => density == ItemDensity.Regular ? FamilySpace.S2 : FamilySpace.S1;

    /// <summary>
    /// [S-17730] A List item's content band: the lead's 36, and the value block's (its line of 24, 8, the bar's 4).
    /// </summary>
    public static double ValueBand => BlockSide(ItemDensity.Regular);

    /// <summary>
    /// [S-17730] [S-17740] The value block's side in <paramref name="density"/>, the width of the bar under a value (owner,
    /// 2026-12-09: "the progress bar should basically have the width of the height, therfore square"): as wide as the block is
    /// tall, its line, the gap and the bar: Regular 36 (24, 8, 4), Compact 28 (20, 4, 4), Dense 24 (16, 4, 4).
    /// </summary>
    public static double BlockSide(ItemDensity density)
        => ValueTypeOf(density).LineHeight + BarGap(density) + FamilyShape.Track;

    /// <summary>
    /// [S-18680] A row's value block across, the width of the bar under a row's value (WR-55, owner, 2026-12-10: "could we
    /// increase the width of the text area and the progress bar? (for all widgets in that matter) and additionally allow the
    /// value to grow to the left side as well. it should not move the progress bar though."; of 36, 48, 60 and 72 he picked
    /// "B: 60 wide"): Regular five insets (60), Compact four (48), Dense three (36). The square of 2026-12-09
    /// (<see cref="BlockSide"/>) stays the block's height, and its width in a card or a column.
    /// </summary>
    public static double BlockWide(ItemDensity density)
        => FamilySpace.Inset * density switch { ItemDensity.Regular => 5, ItemDensity.Compact => 4, _ => 3 };

    /// <summary>
    /// [S-17730] The value's line of <paramref name="worst"/> (the widest a kind writes): its number at <see cref="ValueType"/>,
    /// a space and its unit at <see cref="UnitType"/> on the one line, estimated in DIPs.
    /// </summary>
    public static double ValueWidth(ReadoutText worst)
    {
        var unit = (worst.Unit ?? string.Empty).Trim();
        return Math.Ceiling((HeroFit.Ems(worst.Value) * ValueType.FontSize) + (unit.Length > 0 ? HeroFit.Ems(" " + unit) * UnitType.FontSize : 0))
            + (worst.Lead ? ArrowRoom : 0);
    }

    /// <summary>
    /// [S-19405] The room a reading's trend arrow takes before its figure (<see cref="ItemEnd.Arrow"/>): the 16 glyph and the gap
    /// after it; a value block whose widest is stated with its lead (<see cref="ReadoutText.Lead"/>) counts it.
    /// </summary>
    public const double ArrowRoom = FamilyShape.Icon + FamilySpace.GlyphGap;

    /// <summary>
    /// [S-17600] Where an item's end stands across a row <paramref name="width"/> wide (WR-21, owner, 2026-12-08: "the base of
    /// the disk widget should try to display the value of the metric on the same position all the time so that they nicely
    /// right align"): the value block's right edge one inset from the item's right edge in every item, with a bar or without
    /// one. [S-17730] [S-18680] A <paramref name="bar"/> lies under the value, <see cref="BlockWide"/> wide, its right end on
    /// that edge; the value's line ends on that edge too, with a bar or without (WR-55: "Right edge"), and a line wider than
    /// its bar grows to the left, the bar where it is.
    /// </summary>
    public static ItemEndPlace EndPlace(double width, bool bar, ItemDensity density = ItemDensity.Regular)
    {
        width = double.IsFinite(width) ? Math.Max(0, width) : 0;
        var right = Math.Max(0, width - FamilySpace.Inset);
        var side = BlockWide(density);
        return new ItemEndPlace(right, bar ? Math.Max(0, right - side) : null, side);
    }

    /// <summary>
    /// [S-16631] The List item's line of parts: the lead's (36) where it leads or ends with a reading (the number over its unit
    /// is as tall), else the title over its subtitle (Body and Caption), never under the action's button.
    /// </summary>
    public static double ListLine(ItemShape shape)
    {
        var line = shape.Lead || shape.Reading
            ? FamilyType.Big28.LineHeight
            : FamilyType.Body.LineHeight + (shape.Subtitle || shape.Note ? FamilyType.Caption.LineHeight : 0);
        return shape.Action ? Math.Max(line, FamilyShape.Button) : line;
    }

    /// <summary>
    /// [S-17180] What a bar under the row adds under a grid card's parts: 4 and the bar's track. [S-17740] A bar at the value lies
    /// in the value block under the end's line in every arrangement but the table (its bar is its column).
    /// </summary>
    public const double CellBar = FamilySpace.S1 + FamilyShape.Track;

    /// <summary>
    /// [S-16633] [S-17180] A List item's natural height: the inset, its line of parts, 12 and the bar's track where it has one
    /// under the row, the inset under it (owner, 2026-11-23: "there is no proper spacing between the bottom border and the
    /// progress bar"): 76, 80 on the default grid; a bar under the value adds no height (it lies in the 36 band, under the
    /// value's line): a device's 60.
    /// </summary>
    public static double ListNatural(ItemShape shape)
        => FamilySpace.ContentTop + ListLine(shape) + (shape.Under ? FamilySpace.S3 + FamilyShape.Track : 0) + FamilySpace.Inset;

    /// <summary>
    /// [S-18642] Whether an item in <paramref name="style"/> draws its bar: every arrangement but the Column list, the thin row
    /// item (owner, 2026-12-10, WR-42: "the narrow base item should not have the progress bar."). There the value stands
    /// alone at the item's end, and a bar takes no room.
    /// </summary>
    public static bool DrawsBar(ItemStyle style) => style != ItemStyle.ColumnList;

    /// <summary>
    /// [S-18648] The action's button at an item's end in <paramref name="style"/> (a meeting's Join, a state's Retry): the row
    /// item's and every other arrangement's the family's text button (28 tall, Body, 12 either side); the thin row item's a size
    /// of its own (owner, 2026-12-10, WR-45: "in the thin row the button should have a different size."): 22 tall
    /// (<see cref="FamilyShape.SmallButton"/>), Caption, 8 either side, centred on the row's one line with room over and under
    /// it (4 in the 30 row). Its words are never cut: the end's column takes them whole and the title gives way.
    /// </summary>
    public static ItemButton ActionButton(ItemStyle style) => style == ItemStyle.ColumnList
        ? new ItemButton(FamilyShape.SmallButton, FamilyType.Caption, FamilySpace.S2)
        : new ItemButton(FamilyShape.Button, FamilyType.Body, FamilyShape.ButtonPadding);

    /// <summary>
    /// [S-16943] [S-17331] [S-18642] A Column list row's (the Compact density's, the thin row item's) natural height: the
    /// family's row of one line (28, 30 on the default grid) whatever its parts: a subtitle stands on its line and it has no
    /// bar (<see cref="DrawsBar"/>).
    /// </summary>
    public static double CompactNatural(ItemShape shape) => FamilyShape.Row1;

    /// <summary>
    /// [S-17470] A Dense list row's natural height: the family's row of two lines (a Body title over a Caption subtitle, 2 over
    /// and under them: 40, four cells on the default grid) whatever its parts, the bar's 8 under it where it lies under the row
    /// (under the 24 lead it stands in the row).
    /// </summary>
    public static double DenseNatural(ItemShape shape)
        => FamilyShape.Row2 + (shape.Under ? FamilySpace.S1 + FamilyShape.Track : 0);

    /// <summary>[S-17470] A Dense row's lead: its slot's side (a glyph's box, an avatar's circle, a file's or an app's icon), 24.</summary>
    public const double DenseLead = FamilyShape.Icon + FamilySpace.S2;

    /// <summary>[S-17470] A Dense row's glyph in its 24 lead: the family's 20.</summary>
    public const double DenseGlyph = FamilyType.TitleSize;

    /// <summary>
    /// [S-17330] [S-17470] A row's natural height in <paramref name="density"/> where its list holds every row to one height
    /// whatever its item has (a kit list's): Regular the List item with its lead (the inset, 36, the inset: 60), Dense the two
    /// lines (40), Compact the one line (28).
    /// </summary>
    public static double RowNatural(ItemDensity density) => density switch
    {
        ItemDensity.Compact => CompactNatural(default),
        ItemDensity.Dense => DenseNatural(default),
        _ => ListNatural(new ItemShape(Lead: true, Subtitle: true, End: true, Bar: false, Note: false)),
    };

    /// <summary>
    /// [S-17330] [S-17470] The lead slot's side in <paramref name="density"/>, every list's alike (WR-19): Regular 36 (the reading's
    /// line), Dense 24, Compact 16.
    /// </summary>
    public static double LeadSide(ItemDensity density) => density switch
    {
        ItemDensity.Compact => FamilyShape.Icon,
        ItemDensity.Dense => DenseLead,
        _ => FamilyType.Big28.LineHeight,
    };

    /// <summary>
    /// [S-17330] [S-17470] The lead's glyph in <paramref name="density"/> (a widget's own picture stands at the slot's side,
    /// <see cref="LeadSide"/>, in Dense and Compact): Regular 28, Dense 20, Compact 16.
    /// </summary>
    public static double LeadGlyph(ItemDensity density) => density switch
    {
        ItemDensity.Compact => FamilyShape.Icon,
        ItemDensity.Dense => DenseGlyph,
        _ => FamilyType.Big28.FontSize,
    };

    /// <summary>
    /// [S-17742] The end's slot in a column or a card, as tall as the tallest end the kind's items draw (every item's end then
    /// stands at one place): a Body text, a reading's line (<see cref="ValueType"/>), an action's button, and under it the value's
    /// bar where the bar lies at the value (<see cref="BarGap"/> and the track: the Regular value block, 36).
    /// </summary>
    public static double EndSlot(ItemShape shape)
        => Math.Max(FamilyType.Body.LineHeight, Math.Max(shape.Reading ? ValueType.LineHeight : 0, shape.Action ? FamilyShape.Button : 0))
            + (shape.AtValue ? BarGap(ItemDensity.Regular) + FamilyShape.Track : 0);

    /// <summary>
    /// [S-16942] [S-17742] A column's or a card's parts, top to bottom, 4 apart: the title, the lead, the end's slot
    /// (<see cref="EndSlot"/>), a bar under the row (standing up in a row list, a track in a card), the subtitle and the note.
    /// </summary>
    public static double StackNatural(ItemShape shape, bool standingBar)
    {
        var body = FamilyType.Body.LineHeight;
        var parts = body
            + (shape.Lead ? FamilySpace.S1 + FamilyShape.IconLarge : 0)
            + (shape.End ? FamilySpace.S1 + EndSlot(shape) : 0)
            + (shape.Under ? (standingBar ? FamilySpace.S1 + StandingBar : CellBar) : 0)
            + (shape.Subtitle ? FamilySpace.S1 + body : 0)
            + (shape.Note ? FamilySpace.S1 + FamilyType.Caption.LineHeight : 0);
        return parts;
    }

    /// <summary>
    /// [S-16942] A kind's own column's natural height for <paramref name="shape"/>'s parts and the inset over and under them (the
    /// forecast's day).
    /// </summary>
    public static double ColumnNatural(ItemShape shape) => FamilySpace.ContentTop + StackNatural(shape, standingBar: true) + FamilySpace.Inset;

    /// <summary>[S-16944] A kind's own grid cell's natural height for <paramref name="shape"/>'s parts and 8 over and under them (the column's stack).</summary>
    public static double CellNatural(ItemShape shape) => StackNatural(shape, standingBar: false) + (2 * FamilySpace.S2);

    /// <summary>[S-16945] A table row's one height (28, 30 on the default grid), its column titles' too.</summary>
    public static double TableNatural => FamilyShape.RowHeight(1);

    /// <summary>
    /// [S-16954] An item's one size in <paramref name="style"/> on <paramref name="grid"/> (its natural in whole cells); 0 on
    /// the axis that follows the card.
    /// </summary>
    public static (double Width, double Height) Size(ItemStyle style, ItemShape shape, ItemCells cells, ItemGrid grid)
    {
        ArgumentNullException.ThrowIfNull(cells);
        return style switch
        {
            // [S-19940] The Horizontal list: the desktop's icon cell, the grid's own.
            ItemStyle.RowList when cells.Icon is { } icon => (ItemSize.Optimal(icon.Cell.Width, grid), ItemSize.Optimal(icon.Cell.Height, grid)),
            // [S-16942] A kind's own column (the forecast's 60), the stack of its parts' height: the row list has no base's cells.
            ItemStyle.RowList => (ItemSize.Optimal(cells.AcrossWidth ?? throw new ArgumentException("A row list is a kind's own columns: it states their width.", nameof(cells)), grid), ItemSize.Optimal(ColumnNatural(shape), grid)),
            ItemStyle.ColumnList => (0, ItemSize.Optimal(CompactNatural(shape), grid)),
            ItemStyle.DenseList => (0, ItemSize.Optimal(DenseNatural(shape), grid)),
            // [S-18646] The base's grid is of tiles, one size for every kind; a kind with its own cell (the forecast's day) its own.
            ItemStyle.Grid => cells.CellWidth is { } own ? (ItemSize.Optimal(own, grid), ItemSize.Optimal(cells.CellHeight ?? CellNatural(shape), grid)) : TileLayout.Size(grid),
            ItemStyle.Table => (0, ItemSize.Optimal(TableNatural, grid)),
            _ => (ItemSize.Optimal(AcrossWidth, grid), ItemSize.Optimal(ListNatural(shape), grid)),
        };
    }

    /// <summary>
    /// [S-20054] Whether the items of a list drawn in <paramref name="style"/> stand apart, each on a card of its own, on
    /// <paramref name="ground"/>: every arrangement of a Transparent widget but the table, whose rows touch on either ground.
    /// </summary>
    public static bool Apart(ItemStyle style, WidgetGround ground) => ground == WidgetGround.Transparent && style != ItemStyle.Table;

    /// <summary>[S-16634] The room between two items: one block of the grid where they stand apart (<see cref="Apart"/>), else none.</summary>
    public static double GapOf(ItemStyle style, WidgetGround ground, ItemGrid grid) => Apart(style, ground) ? grid.Pitch : 0;

    /// <summary>
    /// [S-16633] Whether <paramref name="count"/> List items stand side by side in a card <paramref name="width"/> ×
    /// <paramref name="height"/> (from its top edge): the card holds one item's height but not two, and two items' width.
    /// </summary>
    public static bool Across(int count, double width, double height, WidgetGround ground, ItemShape shape, ItemGrid grid)
    {
        var (w, h) = Size(ItemStyle.List, shape, ItemCells.Base, grid);
        return count > 1
            && double.IsFinite(width) && double.IsFinite(height)
            && height + LayoutMath.Tolerance < (2 * h) + GapOf(ItemStyle.List, ground, grid)
            && width + LayoutMath.Tolerance >= (2 * w) + GapOf(ItemStyle.List, ground, grid);
    }

    /// <summary>
    /// [S-16954] Lay <paramref name="count"/> items in a card <paramref name="width"/> × <paramref name="height"/> (the room from
    /// the card's top edge to its foot) in <paramref name="style"/>: each its one fixed size from the card's start (a table's
    /// rows under its column titles where <paramref name="titles"/>), the gap between two, from line <paramref name="first"/>
    /// (held to the scroll's limits) every one the card reaches (at least one), the last cut by the card's edge. Every edge
    /// on a whole device pixel.
    /// </summary>
    public static ItemLay Lay(ItemStyle style, int count, double width, double height, WidgetGround ground, ItemShape shape, ItemCells cells, ItemGrid grid, int first = 0, bool titles = false)
    {
        ArgumentNullException.ThrowIfNull(cells);
        count = Math.Max(0, count);
        width = double.IsFinite(width) ? Math.Max(0, width) : 0;
        height = double.IsFinite(height) ? Math.Max(0, height) : 0;
        // The gap across between columns and down between lines.
        var g = GapOf(style, ground, grid);
        var (w, h) = Size(style, shape, cells, grid);
        var raster = grid.Raster;

        bool across;
        int columns;
        double pitch, header = 0;
        switch (style)
        {
            case ItemStyle.RowList:
                (across, columns, pitch) = (true, 1, w);
                break;
            case ItemStyle.Grid:
                // [S-16944] The whole columns the width holds at the card's one width, the room past them empty (WR-4).
                columns = Math.Max(1, (int)Math.Floor((width + g + LayoutMath.Tolerance) / (w + g)));
                (across, pitch) = (false, h);
                break;
            case ItemStyle.Table:
                header = titles ? h : 0;
                (across, columns, pitch) = (false, 1, h);
                break;
            case ItemStyle.ColumnList or ItemStyle.DenseList:
                (across, columns, pitch) = (false, 1, h);
                break;
            default:
                across = Across(count, width, height, ground, shape, grid);
                (columns, pitch) = (1, across ? w : h);
                break;
        }

        var lines = columns > 1 ? (count + columns - 1) / columns : count;
        var viewport = Math.Max(0, (across ? width : height) - header);
        var lay = new ItemLay(style, across, columns, pitch, g, lines, 0, header, []) { Viewport = viewport };
        first = Math.Clamp(first, 0, lay.LastFirst);

        var boxes = new List<ItemPlace>();
        for (var line = first; line < lines; line++)
        {
            var at = line - first;
            var start = header + ItemSize.OnPixels(at * (pitch + g), raster);
            if (line > first && start >= header + viewport - LayoutMath.Tolerance)
            {
                break;
            }

            var length = header + ItemSize.OnPixels((at * (pitch + g)) + pitch, raster) - start;
            for (var c = 0; c < columns; c++)
            {
                var index = (line * columns) + c;
                if (index >= count)
                {
                    break;
                }

                if (across)
                {
                    boxes.Add(new ItemPlace(index, start, 0, length, h));
                }
                else if (style == ItemStyle.Grid)
                {
                    var x = ItemSize.OnPixels(c * (w + g), raster);
                    boxes.Add(new ItemPlace(index, x, start, ItemSize.OnPixels((c * (w + g)) + w, raster) - x, length));
                }
                else
                {
                    boxes.Add(new ItemPlace(index, 0, start, width, length));
                }
            }
        }

        return lay with { First = first, Boxes = boxes };
    }

    /// <summary>
    /// [S-16634] [S-16954] A list's sizing in <paramref name="style"/>: <paramref name="rows"/> items at its natural (a block
    /// between two where they stand apart on <paramref name="ground"/>; a grid's in lines of three, a row list's side by side), one item at its least, twenty at
    /// its most; a list down 220..520 wide, a new one 300 (a table's <see cref="TableWidths"/>); every cell between.
    /// </summary>
    public static WidgetSizing Sizing(ItemStyle style, int rows, ItemShape shape, ItemCells? cells = null, bool titles = false, WidgetGround ground = WidgetGround.Card)
    {
        cells ??= ItemCells.Base;
        var grid = ItemGrid.Default();
        rows = KitSizing.ClampRows(rows);
        var g = GapOf(style, ground, grid);
        var (w, h) = Size(style, shape, cells, grid);
        double Run(int n, double each) => (n * each) + (Math.Max(0, n - 1) * g);
        switch (style)
        {
            case ItemStyle.RowList when cells.Icon is not null:
            {
                // [S-19940] One line of desktop icon cells, never a second: one cell high whatever its rows, at least as many
                // across as the grid of them, a new one its rows' count as far as whole cells fit its natural width.
                var least = FenceGrid.MinAcross(new SizeDip(w, h));
                var fit = (int)Math.Floor((HorizontalNatural + g + LayoutMath.Tolerance) / (w + g));
                var across = Math.Max(least, Math.Min(rows, fit));
                return WidgetSizing.Range(new(Run(least, w), h), new(Run(across, w), h), new(Run(KitSizing.MaxRows, w), h)) with { KeepsHeight = true };
            }

            case ItemStyle.RowList:
                // [S-16942] Its columns from the card's left and top edges, one height: its parts' column. [S-20191] A taller card
                // leaves empty room under them.
                return WidgetSizing.Range(new(w, h), new(Run(rows, w), h), new(Run(KitSizing.MaxRows, w), h)) with { KeepsHeight = true };

            case ItemStyle.Grid when cells.Icon is not null:
            {
                // [S-19900] A grid of desktop icon cells is at least as many across as a fence's body (two, or one of text
                // beside's wide ones: a column on its own, FenceGrid.MinAcross); a new one stands its rows in lines of that
                // wide cell alone or of three.
                var least = FenceGrid.MinAcross(new SizeDip(w, h));
                var across = least == 1 ? 1 : Math.Min(GridColumns, rows);
                var down = (rows + across - 1) / across;
                return WidgetSizing.Range(
                    new(Run(least, w), h),
                    new(Run(Math.Max(across, least), w), Run(down, h)),
                    new(Run(MostGridColumns, w), Run((KitSizing.MaxRows + GridColumns - 1) / GridColumns, h)));
            }

            case ItemStyle.Grid:
            {
                var across = Math.Min(GridColumns, rows);
                var down = (rows + across - 1) / across;
                return WidgetSizing.Range(new(w, h), new(Run(across, w), Run(down, h)), new(Run(MostGridColumns, w), Run((KitSizing.MaxRows + GridColumns - 1) / GridColumns, h)));
            }

            case ItemStyle.Table:
            {
                var over = titles ? h : 0;
                var widths = TableWidths;
                return WidgetSizing.Range(
                    new(widths.Min, over + h),
                    new(widths.Natural, over + (rows * h)),
                    new(widths.Max, over + (KitSizing.MaxRows * h))) with { Room = StretchRoom.List };
            }

            default:
                // [S-19744] Items with a slider keep its least travel beside their lead, name and value.
                return WidgetSizing.Range(
                    new(shape.Slider ? ItemSliders.ListLeast(style, shape) : LeastWidth, h),
                    new(NaturalWidth, Run(rows, h)),
                    new(MostWidth, Run(KitSizing.MaxRows, h))) with { Room = StretchRoom.List };
        }
    }

    /// <summary>[S-16954] <paramref name="config"/>'s sizing on <paramref name="ground"/> for a kind whose items have <paramref name="offered"/>'s parts.</summary>
    public static WidgetSizing Sizing(IItemList config, IReadOnlyList<ItemPart> offered, bool reading = false, bool action = false, ItemCells? cells = null, WidgetGround ground = WidgetGround.Card)
    {
        ArgumentNullException.ThrowIfNull(config);
        return Sizing(config.Arrangement, config.Rows, ItemShape.Of(offered, config.HiddenParts, reading, action), cells, config.ColumnTitles, ground);
    }

    /// <summary>
    /// [S-16637] One item's face's sizing (a Drive, a Bluetooth device, a Meeting, a Contact): one List item from the card's top
    /// edge, the card one item tall, 220..520 wide, a new one 300; never narrower than its lead, its end and the start of its
    /// subtitle (<paramref name="widestLine"/> up to 96 DIP: past it the subtitle is cut with its ellipsis) and
    /// <paramref name="end"/> wide at its end. [S-17101] One item that does not repeat: a new card is as tall as it, a taller one leaves room under it ([S-20191]);
    /// [S-17190] <paramref name="count"/> such items (the network's download and upload) as tall as they are together.
    /// [S-19403] <paramref name="whole"/>: its title and subtitle held whole (<paramref name="widestLine"/> the wider, uncut).
    /// </summary>
    public static WidgetSizing Face(ItemShape shape, double widestLine, double end, int count = 1, bool whole = false)
    {
        var h = Math.Max(1, count) * ItemSize.Optimal(ListNatural(shape), ItemGrid.Default());
        var lead = shape.Lead ? FamilyType.Big28.LineHeight + FamilySpace.GlyphGap : 0;
        var least = Math.Max(LeastWidth, Math.Ceiling(ItemSliders.Middle(ItemBase.Row, shape.Slider, LineRoom(widestLine, whole)) + lead + FamilySpace.S3 + end + (2 * FamilySpace.Inset)));
        return WidgetSizing.Range(new(least, h), new(Math.Max(NaturalWidth, least), h), new(Math.Max(MostWidth, least), h)) with { KeepsHeight = true };
    }

    /// <summary>
    /// [S-17181] The one width of a list's end column where its columns are even (owner, 2026-11-23: "the columns in the device
    /// view should also all get the same width"): the widest end any of its items draws, so every item's name and details
    /// take the same room and their readings line up.
    /// </summary>
    public static double EvenEnd(IEnumerable<double> ends)
        => Math.Ceiling((ends ?? []).Where(double.IsFinite).DefaultIfEmpty(0).Max());

    /// <summary>[S-16631] [S-17730] A share's widest value line ("100 %"), estimated.</summary>
    public static double ReadingWidth => ValueWidth(new ReadoutText("100", "%"));

    /// <summary>
    /// [S-16637] The room an item's texts take at its least: the start of its subtitle, <paramref name="widestLine"/> up to 96 (past
    /// it the subtitle is cut with its ellipsis); [S-19403] all of it where the line is held <paramref name="whole"/>.
    /// </summary>
    public static double LineRoom(double widestLine, bool whole = false)
    {
        var line = double.IsFinite(widestLine) ? Math.Max(0, widestLine) : 0;
        return whole ? line : Math.Min(line, FamilySpace.ColumnGap * 8);
    }

    /// <summary>[S-16637] The widest of <paramref name="lines"/> on the item's subtitle (Caption), estimated in DIPs.</summary>
    public static double WidestLine(IEnumerable<string> lines) => (lines ?? []).Select(HeroFit.Ems).DefaultIfEmpty(0).Max() * FamilyType.Caption.FontSize;
}
