using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-17601] Where an item's graph stands (owner, 2026-12-08: "i want a graph there as well. one design should be the graph
/// behind the widget and one design should be the graph underneath."): behind the item, the card's whole box, faint; or under
/// the item row, a plot to the card's foot.
/// </summary>
public enum ItemGraphAt
{
    /// <summary>Behind the item's content, its box edge to edge, faint: nothing of the item moves for it.</summary>
    Behind = 0,

    /// <summary>Under the item row, from its foot to the card's, edge to edge.</summary>
    Under = 1,
}

/// <summary>[S-17601] What the top and the foot of an item's graph stand for.</summary>
public enum ItemGraphScale
{
    /// <summary><see cref="ItemGraph.Low"/> to <see cref="ItemGraph.High"/> (a share: 0 to 1).</summary>
    Fixed = 0,

    /// <summary>A rate: <see cref="ItemGraph.Low"/> to the drawn values' peak, never under <see cref="ItemGraph.High"/>; folded slots keep their peak.</summary>
    Peak = 1,

    /// <summary>A price: the drawn values' own low to their high (a flat history a level line through the middle).</summary>
    Values = 2,
}

/// <summary>
/// [S-17601] One item's history as its graph draws it: a series of values oldest first, its scale (<see cref="ItemGraphScale"/> over <see cref="Low"/>..<see cref="High"/>)
/// and its colour role. <see cref="Slots"/> is the span the plot stands for (a history still filling grows in from the right;
/// 0: the values span the plot), <see cref="Added"/> how many values the series ever had (folded slots keep their members).
/// [S-20103] <see cref="Second"/> is set where each value is two readings together (a disk's reads and writes): the second's part
/// of each value (not finite: none), drawn in its own shade.
/// [S-17720] <see cref="Type"/> is how the series is drawn (the filled area, the line alone, columns, candles); <see cref="Ohlc"/>
/// a price's real periods for the candles, one per value (null: the candles are made of the values). [S-19843]
/// <see cref="Rests"/>: every value is a slot that always shows, one at nothing its rest (<see cref="ChartModel.Rests"/>, bars only).
/// [S-20692] <see cref="Rise"/>: a rising candle's role (<see cref="ChartModel.Rise"/>).
/// Plain data: a widget maps its own history onto it (the meters their hub series, a quote its prices).
/// </summary>
public sealed record ItemGraph(
    IReadOnlyList<double> Values,
    IReadOnlyList<double>? Second = null,
    double Low = 0,
    double High = 1,
    ItemGraphScale Scale = ItemGraphScale.Fixed,
    ColourRole Role = ColourRole.Accent,
    int Slots = 0,
    long Added = 0,
    ChartType Type = ChartType.Area,
    IReadOnlyList<Candle>? Ohlc = null,
    bool Rests = false,
    ColourRole Rise = ColourRole.Accent)
{
    /// <summary>Nothing yet: the plot stands at its baseline (WR-10, never no graph).</summary>
    public static ItemGraph Empty { get; } = new([]);
}

/// <summary>
/// [S-17601] [S-17602] The item base's graphs: a new card's size and the chart model each draws (pure); where the item and its plot
/// stand in a card of any size is <see cref="GraphForms"/>'. <b>Behind</b> the item: the item's own size, the plot the card's box,
/// drawn faint (<see cref="BehindStrength"/>) so every word and number in front reads. <b>Under</b> it: the item's row and a plot
/// of <see cref="UnderNatural"/>.
/// </summary>
public static class ItemGraphs
{
    /// <summary>[S-20741] The widest column of an item's graph: a week's seven days are seven slim columns on any card, never slabs.</summary>
    public const double ColumnMost = FamilySpace.S2;

    /// <summary>[S-20741] What a plot keeps free of columns at its sides, clear of the card's round corners: this, or a share of a narrow plot.</summary>
    public const double ColumnSide = FamilySpace.S2, ColumnSideShare = 0.2;

    /// <summary>[S-20744] The fewest candles that read as a price's course; a plot with room for fewer draws the line.</summary>
    public const int CandlesLeast = 6;

    /// <summary>[S-17602] A plot under the items at a new card's: one item's height (60), the card two items tall.</summary>
    public const double UnderNatural = 60;

    /// <summary>
    /// [S-17601] How strong a graph behind an item stays (a factor on the chart's own parts: its line and its wash): a faint
    /// history the item's words and numbers read over in both themes.
    /// </summary>
    public const double BehindStrength = 0.3;

    /// <summary>
    /// [S-17602] A new card of <paramref name="face"/> (the item rows' own) with a graph <paramref name="at"/>: behind, the face's
    /// own; under, the rows and a plot of <see cref="UnderNatural"/> under them.
    /// </summary>
    public static WidgetSizing Sizing(WidgetSizing face, ItemGraphAt at)
    {
        ArgumentNullException.ThrowIfNull(face);
        return at == ItemGraphAt.Behind ? face : WidgetSizing.Of(face.Natural.Width, face.Natural.Height + UnderNatural);
    }

    /// <summary>
    /// [S-17601] <paramref name="graph"/> on the one chart ([S-6750]) <paramref name="width"/> wide: in its type ([S-17720]: the
    /// area line unless it says another), Simple, no words written. A span of more values than the plot has slots for (<see cref="MeterTiming.MinSlotWidth"/> each) folds
    /// neighbours into one (<see cref="MeterTiming.Fold"/>: their peak on a <see cref="ItemGraphScale.Peak"/> scale, their mean
    /// otherwise); the newest on the right edge, a history still filling its slots growing in from the right ([S-6331]); a gap
    /// left out; with fewer than two values the plot lies at its baseline (WR-10). Columns (<see cref="ChartType.Bars"/>) stand on
    /// their slots, each whole inside the plot and clear of its sides ([S-20741]), from the first value on and as wide
    /// as with the span full ([S-20100]: <see cref="ChartModel.Slots"/>). [S-20103] Two readings together are a pair
    /// (<see cref="ChartModel.Pair"/>): stacked on an area and bars, so their top stays the value; two lines at their own values;
    /// candles, a period of one value, draw the two together.
    /// </summary>
    public static ChartModel Model(ItemGraph graph, double width)
    {
        ArgumentNullException.ThrowIfNull(graph);
        if (graph.Type == ChartType.Candles && width < CandlesLeast * ChartPlot.CandleSlot)
        {
            graph = graph with { Type = ChartType.Line };
        }

        var model = new ChartModel { Type = graph.Type, Detail = ChartDetail.Simple, Low = graph.Low, High = Math.Max(graph.Low, graph.High), Rests = graph.Rests };
        if (!(width > 0) || !double.IsFinite(width))
        {
            return model;
        }

        var window = Math.Max(2, graph.Slots > 0 ? graph.Slots : graph.Values.Count);
        var peak = graph.Scale == ItemGraphScale.Peak;
        // [S-20741] A column needs a gap beside it: half as many slots as a line has points, or a tall narrow plot is one block.
        var side = graph.Type == ChartType.Bars ? Math.Min(ColumnSide, width * ColumnSideShare) : 0;
        var inner = width - (2 * side);
        var size = MeterTiming.BucketSize(window, graph.Type == ChartType.Bars ? inner / 2 : width);
        var count = size > 1 ? MeterTiming.Slots(window, size) : window;
        model = model with { Slots = count };
        var added = graph.Added > 0 ? graph.Added : graph.Values.Count;
        double[] Folded(IReadOnlyList<double>? series)
        {
            var raw = (series ?? []).TakeLast(window).Select(v => double.IsFinite(v) ? v : double.NaN).ToArray();
            var folded = size > 1 ? MeterTiming.Fold(raw, added, size, peak) : raw;
            return folded.Length > count ? folded[^count..] : folded;
        }

        var first = Folded(graph.Values);
        if (first.Count(double.IsFinite) < (graph.Type == ChartType.Bars ? 1 : 2))
        {
            return model;
        }

        // [S-20103] The value less the second's part is the first's; folded apart, never over the value they make.
        var pair = graph.Type != ChartType.Candles && graph.Second is { } parts && parts.Any(double.IsFinite);
        double[] alone = [], second = [];
        if (pair)
        {
            double[] part = [.. graph.Values.Select((v, i) => !double.IsFinite(v) ? double.NaN : i < graph.Second!.Count && double.IsFinite(graph.Second[i]) ? Math.Clamp(graph.Second[i], 0, Math.Max(0, v)) : 0)];
            alone = Folded([.. graph.Values.Zip(part, (v, p) => v - p)]);
            second = graph.Type == ChartType.Line ? Folded(part) : first;
        }

        var xs = SparkSlots.Layout(first.Length, first.Length, 1, count, width, FamilyShape.Stroke).X;
        if (graph.Type == ChartType.Bars)
        {
            // [S-20741] Columns stand whole inside the plot, clear of the card's round corners, from side to side.
            var column = Math.Min(ColumnMost, ChartPlot.BarWidth(inner / count));
            model = model with { Column = column };
            xs = [.. xs.Select((_, i) => side + ChartPlot.BarX(count - xs.Length + i, count, inner, column))];
        }

        ChartSample[] Trace(double[] values)
        {
            // The newest value at the newest slot: a shorter series stands at the right end of the slots.
            var offset = xs.Length - values.Length;
            return [.. values.Select((v, i) => (v, i)).Where(p => double.IsFinite(p.v) && p.i + offset >= 0 && p.i + offset < xs.Length).Select(p => new ChartSample(xs[p.i + offset], p.v))];
        }

        var drawn = first.Where(double.IsFinite).ToArray();
        var (low, high) = graph.Scale switch
        {
            ItemGraphScale.Peak => (graph.Low, Math.Max(graph.High, drawn.Max())),
            ItemGraphScale.Values => (drawn.Min(), drawn.Max()),
            _ => (graph.Low, graph.High),
        };

        // [S-17720] Candles of a price's real periods where it has them; else the chart makes them of the series' values.
        // [S-20744] Periods that opened, closed and stood at one price are points: they are made into candles as values are.
        var ohlc = graph.Type == ChartType.Candles && graph.Ohlc is { Count: > 0 } periods && periods.Any(p => p.High > p.Low) ? periods : null;

        // [S-6334] A line whose series says how many values it ever had is a live history: its newest slot and the slots' spacing.
        ChartLive? live = graph.Added > 0 && xs.Length > 1 && graph.Type is ChartType.Area or ChartType.Line
            ? new ChartLive((graph.Added - 1) / Math.Max(1, size), xs[1] - xs[0])
            : null;
        return model with { Low = low, High = Math.Max(low, high), Series = Trace(pair ? alone : first), Second = Trace(second), Pair = pair, Ohlc = ohlc, Rise = graph.Rise, Live = live };
    }
}
