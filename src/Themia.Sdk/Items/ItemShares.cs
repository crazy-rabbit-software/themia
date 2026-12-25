using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-22700] The list types that draw what an item measures (WR-193, chosen by the owner from pictures, 2026-12-25): a thick bar of its share
/// in cells, on one line, standing before the name or as columns, and the course of an adapter beside its name or over it. How large an item is,
/// how many stand side by side, and where each part stands in one. The bar is the item's largest part; no graph is drawn at a card's foot. Pure.
/// </summary>
public static class ItemShares
{
    /// <summary>The thickness of the bars: in a cell, on a line, standing before a name, in a table.</summary>
    public const double CellBar = 10, LineBar = 12, StandBar = 14, TableBar = 10;

    /// <summary>[S-22702] The least of a cell and of a column between their gaps, and those gaps.</summary>
    public const double CellLeast = 82, CellGap = FamilySpace.S3, ColumnLeast = 36, ColumnGap = FamilySpace.S2;

    /// <summary>[S-22701] The least height a column or a graph says anything in.</summary>
    public const double StandLeast = 56;

    /// <summary>Under it a line has no bar and an adapter's row a short graph, as the name needs the room.</summary>
    public const double Narrow = 240;

    /// <summary>The least of a line's bar.</summary>
    private const double LineBarLeast = 48;

    /// <summary>A standing bar's length, an adapter's graph beside its name (its height, its width in a narrow card, its share of the width).</summary>
    private const double StandTall = 36, PlotTall = 34, PlotShort = 70, PlotShare = 0.42;

    private const double CellTall = 70, LineTall = FamilyShape.Row1, RowTall = 44;

    /// <summary>Whether <paramref name="style"/> is one of them.</summary>
    public static bool Is(ItemStyle style) => style is ItemStyle.Cells or ItemStyle.Lines or ItemStyle.Standing or ItemStyle.Columns or ItemStyle.ChartRows or ItemStyle.ChartColumns;

    /// <summary>Whether its items stand side by side and share the card's width (<see cref="Fit"/>).</summary>
    public static bool Shares(ItemStyle style) => style is ItemStyle.Cells or ItemStyle.Columns or ItemStyle.ChartColumns;

    /// <summary>Whether its items are the card's whole height, side by side in one line.</summary>
    public static bool Stands(ItemStyle style) => style is ItemStyle.Columns or ItemStyle.ChartColumns;

    /// <summary>Whether its items are rows under each other.</summary>
    public static bool Rows(ItemStyle style) => style is ItemStyle.Lines or ItemStyle.Standing or ItemStyle.ChartRows;

    /// <summary>Whether its bars stand and fill from their foot.</summary>
    public static bool Upright(ItemStyle style) => style is ItemStyle.Standing or ItemStyle.Columns;

    /// <summary>[S-22701] One item's natural height; 0 where it is the card's.</summary>
    public static double Tall(ItemStyle style) => style switch
    {
        ItemStyle.Cells => CellTall,
        ItemStyle.Lines => LineTall,
        ItemStyle.Standing or ItemStyle.ChartRows => RowTall,
        _ => 0,
    };

    /// <summary>[S-22702] How many of <paramref name="count"/> items stand side by side in <paramref name="width"/>: as many as keep their least, never more than there are.</summary>
    public static int Fit(ItemStyle style, double width, int count)
    {
        var (least, gap) = style == ItemStyle.Columns ? (ColumnLeast, ColumnGap) : (CellLeast, CellGap);
        var fits = (int)Math.Floor((FamilySpace.Within(width) + gap + LayoutMath.Tolerance) / (least + gap));
        return Math.Clamp(fits, 1, Math.Max(1, count));
    }

    /// <summary>
    /// [S-22702] The box at <paramref name="at"/> of <paramref name="across"/> in <paramref name="width"/> and what it keeps free at its start and
    /// end: every item draws as wide as the others, the outer ones one inset from the card's edges, and the boxes touch. Items on cards of their own
    /// (<paramref name="apart"/> over 0) stand that far from each other.
    /// </summary>
    public static ItemPlace Slot(ItemStyle style, int at, int across, double width, double apart, double raster)
    {
        var inset = FamilySpace.InsetAt(width);
        if (apart > 0)
        {
            var each = Math.Max(0, (width - ((across - 1) * apart)) / across);
            var (from, to) = (ItemSize.OnPixels(at * (each + apart), raster), at == across - 1 ? width : ItemSize.OnPixels((at * (each + apart)) + each, raster));
            var own = Math.Min(FamilySpace.S2, FamilySpace.InsetAt(to - from));
            return new ItemPlace(0, from, 0, to - from, 0) { Start = own, End = own };
        }

        var gap = style == ItemStyle.Columns ? ColumnGap : CellGap;
        var part = Math.Max(0, (width - (2 * inset) - ((across - 1) * gap)) / across);
        var x = inset + (at * (part + gap));
        // One item's right edge is the next one's left, from the same sum: two sums can round to two pixels.
        double Edge(int n) => n <= 0 ? 0 : n >= across ? width : ItemSize.OnPixels(inset + (n * (part + gap)) - (gap / 2), raster);
        var (left, right) = (Edge(at), Edge(at + 1));
        return new ItemPlace(0, left, 0, right - left, 0) { Start = x - left, End = right - x - part };
    }

    /// <summary>
    /// [S-22716] Whether the box an item is measured in is the one it was arranged in last but for Windows' rounding: a box 102.67 wide is 153.99999
    /// pixels at 150 %, which the measure cuts to 102 and the arrange does not. It is then measured in the arranged one. Else a name that fits only
    /// the wider is trimmed by the one and whole in the other, each asks for the other again, and the layout fails.
    /// A real change of the size settles in one more pass.
    /// </summary>
    public static bool Settled(double width, double height, double arrangedWidth, double arrangedHeight)
        => arrangedWidth > 0 && arrangedHeight > 0 && Math.Abs(width - arrangedWidth) < RoundingMost && Math.Abs(height - arrangedHeight) < RoundingMost;

    /// <summary>Over what the rounding takes: a device pixel in each of the panels round an item, 2 at 100 %; under the 10 a card is resized by.</summary>
    private const double RoundingMost = 4;

    /// <summary>[S-22703] Where the parts of <paramref name="item"/> stand in a box of its list.</summary>
    /// <param name="start">What the box keeps free at its start (<see cref="ItemPlace.Start"/>).</param>
    /// <param name="end">The same at its end.</param>
    /// <param name="names">The widest name of the list, so that the bars of all lines begin at one place.</param>
    /// <param name="mark">The room of the status mark at the right of the first line.</param>
    public static ItemRowLay Lay(Item item, ItemStyle style, double width, double height, double start, double end, ItemMeasure measure, IReadOnlyCollection<ItemPart>? hidden = null, double names = 0, double mark = 0)
    {
        ArgumentNullException.ThrowIfNull(item);
        var pen = new Pen(item, width, height, start, Math.Max(start, width - end), measure, hidden ?? [], mark);
        return style switch
        {
            ItemStyle.Cells => pen.Cell(),
            ItemStyle.Lines => pen.Line(names),
            ItemStyle.Standing => pen.Standing(),
            ItemStyle.Columns => pen.Column(),
            ItemStyle.ChartRows => pen.ChartRow(),
            _ => pen.ChartColumn(),
        };
    }

    private sealed class Pen
    {
        private readonly Item _item;
        private readonly double _w, _h, _x, _right, _mark;
        private readonly ItemMeasure _measure;
        private readonly List<ItemPiece> _pieces = [];
        private readonly bool _led, _barred;
        private readonly ItemEnd? _end;
        private readonly ItemFact _name;
        private readonly TypeStep _body = FamilyType.Body, _caption = FamilyType.Caption;

        public Pen(Item item, double width, double height, double start, double right, ItemMeasure measure, IReadOnlyCollection<ItemPart> hidden, double mark)
        {
            (_item, _w, _h, _x, _right, _measure, _mark) = (item, width, height, start, right, measure, mark);
            _led = item.Lead is not null && !hidden.Contains(ItemPart.Lead);
            _barred = !hidden.Contains(ItemPart.Bar);
            _end = ItemRows.EndOf(item, hidden) is { Value.Length: > 0, Kind: ItemEndKind.Reading or ItemEndKind.Text } said ? said : null;
            _name = ItemRows.Name(item);
        }

        private bool Reads => _end is { Kind: ItemEndKind.Reading };

        /// <summary>Why there is no figure ("Not connected"): it stands in the bar's place or at the end, small.</summary>
        private ItemFact? Why => _end is { Kind: ItemEndKind.Text } ? ItemRows.EndFact(_end) : null;

        private static double Whole(double v) => ItemRows.Whole(v);

        /// <summary>The icon over the name, the figure at its right, the bar under both.</summary>
        public ItemRowLay Cell()
        {
            var value = ItemLayout.ValueType;
            var top = _led || Reads ? value.LineHeight : 0;
            var foot = _barred ? FamilySpace.S1 + CellBar : 0;
            var named = _h + LayoutMath.Tolerance >= top + _caption.LineHeight + foot;
            var used = top + (named ? _caption.LineHeight : 0) + foot;
            var y = Whole(Math.Max(0, (_h - used) / 2));
            GraphBox? lead = _led ? new(_x, y + Whole((top - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon) : null;
            if (Reads)
            {
                Figure(value, _right - _mark, y);
            }

            y += top;
            if (named)
            {
                Text(ItemPieceAt.Name, _name, _caption, _x, _right, y);
                y += _caption.LineHeight;
            }

            GraphBox? bar = null;
            if (_item.Bar is not null && _barred)
            {
                bar = new(_x, y + FamilySpace.S1, _right - _x, CellBar);
            }
            else if (Why is { } why)
            {
                Text(ItemPieceAt.End, why, _caption, _x, _right, y);
            }

            return Done(lead, bar, _x);
        }

        /// <summary>Icon, name, bar and figure on one line; the bars of all lines begin and end alike.</summary>
        public ItemRowLay Line(double names)
        {
            var strong = _body with { SemiBold = true };
            var y = Whole((_h - _body.LineHeight) / 2);
            var (lead, text) = Led(_x);
            var right = _right - _mark;
            var figure = right - Wide(strong);
            var name = figure - FamilySpace.S2;
            GraphBox? bar = null;
            if (_barred && _w >= Narrow && !(Why is not null && _item.Bar is null))
            {
                var most = figure - FamilySpace.S3 - LineBarLeast - FamilySpace.S3;
                name = Math.Min(most, text + Math.Ceiling(Math.Max(names, _measure.Of(_name, _body))) + 1);
                var from = Whole(name + FamilySpace.S3);
                bar = _item.Bar is null ? null : new(from, Whole((_h - LineBar) / 2), Math.Max(0, figure - FamilySpace.S3 - from), LineBar);
            }

            if (Reads)
            {
                Figure(strong, right, y);
            }
            else if (Why is { } why)
            {
                name = Said(why, right, y + Drop(_body)) - FamilySpace.S2;
            }

            Text(ItemPieceAt.Name, _name, _body, text, name, y);
            return Done(lead, bar, text);
        }

        /// <summary>The bar standing first, then the icon, the name over what else there is to say, and the figure large.</summary>
        public ItemRowLay Standing()
        {
            var tall = Math.Clamp(_h - FamilySpace.S1, 0, StandTall);
            GraphBox? bar = _barred && _item.Bar is not null ? new(_x, Whole((_h - tall) / 2), StandBar, tall) : null;
            var (lead, text) = Led(_barred ? _x + StandBar + FamilySpace.S3 : _x);
            var right = _right - _mark;
            var large = FamilyType.Title;
            var name = right;
            if (Reads)
            {
                name = right - Wide(large) - FamilySpace.S2;
                Figure(large, right, Whole((_h - large.LineHeight) / 2));
            }
            else if (Why is { } why)
            {
                name = Said(why, right, Whole((_h - _caption.LineHeight) / 2)) - FamilySpace.S2;
            }

            Named(text, name, _item.Facts ?? []);
            return Done(lead, bar, text);
        }

        /// <summary>The bar as high as the card, under it the icon and the figure without its unit.</summary>
        public ItemRowLay Column()
        {
            var edge = Edge;
            var label = _led || Reads;
            var foot = _h - edge - (label ? _caption.LineHeight + FamilySpace.S2 : 0);
            var top = Math.Max(edge, _mark > 0 ? FamilySpace.S6 : 0);
            if (foot - top < FamilySpace.S4)
            {
                (label, foot) = (false, _h - edge);
            }

            GraphBox? lead = null;
            if (label)
            {
                var strong = _caption with { SemiBold = true };
                var run = Reads ? ItemRows.EndFact(_end)!.Runs.FirstOrDefault(r => r.Strong) : default;
                var figure = run.Text is null ? 0 : Math.Ceiling(_measure.Wide(run.Text, strong));
                var both = _led && figure > 0;
                var wide = (_led ? FamilyShape.Icon : 0) + (both ? FamilySpace.S1 : 0) + figure;
                var led = _led;
                if (both && wide > _w)
                {
                    (led, wide) = (false, figure);
                }

                var middle = (_x + _right) / 2;
                var x = Whole(Math.Clamp(middle - (wide / 2), 0, Math.Max(0, _w - wide)));
                var y = _h - edge - _caption.LineHeight;
                if (led)
                {
                    lead = new(x, y, FamilyShape.Icon, FamilyShape.Icon);
                    x += FamilyShape.Icon + FamilySpace.S1;
                }

                if (run.Text is not null)
                {
                    _pieces.Add(new(ItemPieceAt.End, new(x, y, figure + 1, strong.LineHeight), new(run.Text, run.Role, true), strong));
                }
            }

            GraphBox? bar = _barred && _item.Bar is not null ? new(_x, top, Math.Max(0, _right - _x), Math.Max(0, foot - top)) : null;
            return Done(lead, bar, _x);
        }

        /// <summary>The name over what goes through now, the graph at the right.</summary>
        public ItemRowLay ChartRow()
        {
            var narrow = _w < Narrow;
            var wide = Math.Min(narrow ? PlotShort : Math.Floor(_w * PlotShare), Math.Max(0, _right - _x));
            var tall = Math.Clamp(_h - FamilySpace.S1, 0, PlotTall);
            Named(_x, _right - wide - FamilySpace.S2, _item.Facts ?? []);
            return Done(null, null, _x) with { Plot = new(_right - wide, Whole((_h - tall) / 2), wide, tall) };
        }

        /// <summary>The graph as high as the card, under it the name and what goes through now.</summary>
        public ItemRowLay ChartColumn()
        {
            var edge = Edge;
            var fact = Fitting(_item.Facts ?? [], _right - _x);
            var words = _caption.LineHeight * 2;
            var foot = _h - edge - words - FamilySpace.S1;
            var top = Math.Max(edge, _mark > 0 ? FamilySpace.S6 : 0);
            if (foot - top < FamilySpace.S4)
            {
                return Done(null, null, _x) with { Plot = new(_x, top, _right - _x, Math.Max(0, _h - edge - top)) };
            }

            Text(ItemPieceAt.Name, _name, _caption, _x, _right, _h - edge - words);
            if (fact is not null)
            {
                Text(ItemPieceAt.Second, fact, _caption, _x, _right, _h - edge - _caption.LineHeight);
            }

            return Done(null, null, _x) with { Plot = new(_x, top, _right - _x, foot - top) };
        }

        /// <summary>What a graph as high as the card keeps over and under it: the inset, less in a low card.</summary>
        private double Edge => _h < 80 ? FamilySpace.S2 : FamilySpace.Inset;

        private (GraphBox? Lead, double Text) Led(double x)
            => _led ? (new(x, Whole((_h - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon), x + FamilyShape.Icon + FamilySpace.GlyphGap) : (null, x);

        /// <summary>The name, and under it the first of <paramref name="facts"/> that stands whole.</summary>
        private void Named(double x, double right, IReadOnlyList<ItemFact> facts)
        {
            var fact = Fitting(facts, right - x);
            var y = Whole((_h - _body.LineHeight - (fact is null ? 0 : _caption.LineHeight)) / 2);
            Text(ItemPieceAt.Name, _name, _body, x, right, y);
            if (fact is not null)
            {
                Text(ItemPieceAt.Second, fact, _caption, x, right, y + _body.LineHeight);
            }
        }

        private ItemFact? Fitting(IReadOnlyList<ItemFact> facts, double room)
            => facts.FirstOrDefault(f => !f.IsEmpty && Math.Max(_measure.Of(f, _caption), _measure.Wide(f.Hold, _caption)) <= room) ?? facts.LastOrDefault(f => !f.IsEmpty && !f.Uncut);

        private void Text(ItemPieceAt at, ItemFact words, TypeStep step, double x, double right, double y)
        {
            if (right > x)
            {
                _pieces.Add(new(at, new(x, y, right - x, step.LineHeight), words, step));
            }
        }

        /// <summary>A small text at the right; where it starts.</summary>
        private double Said(ItemFact words, double right, double y)
        {
            var x = right - Math.Ceiling(_measure.Of(words, _caption));
            _pieces.Add(new(ItemPieceAt.End, new(x, y, right - x, _caption.LineHeight), words, _caption, Align: InkAlign.End));
            return x;
        }

        private double Drop(TypeStep step) => Whole(_measure.Baseline(step) - _measure.Baseline(_caption));

        /// <summary>The room of the widest figure ("100%"), so nothing moves as it changes.</summary>
        private double Wide(TypeStep step)
            => Reads ? Math.Ceiling(ItemRows.EndFact(_end)!.Runs.Sum(r => r.Strong ? Math.Max(_measure.Wide(r.Text, step), _measure.Wide("100", step)) : _measure.Wide(r.Text, _caption))) : 0;

        /// <summary>The figure with its unit small on the same base line, ending at <paramref name="right"/>.</summary>
        private void Figure(TypeStep step, double right, double y)
        {
            var runs = ItemRows.EndFact(_end)!.Runs;
            var x = right;
            for (var i = runs.Count - 1; i >= 0; i--)
            {
                var of = runs[i].Strong ? step : _caption;
                var wide = Math.Ceiling(_measure.Wide(runs[i].Text, of));
                x -= wide;
                _pieces.Add(new(ItemPieceAt.End, new(x, runs[i].Strong ? y : y + Drop(step), wide, of.LineHeight), new(runs[i].Text, runs[i].Role, runs[i].Strong), of, Align: InkAlign.End, Index: i));
            }
        }

        private ItemRowLay Done(GraphBox? lead, GraphBox? bar, double text) => new([.. _pieces]) { Lead = lead, Bar = bar, TextStart = text };
    }
}
