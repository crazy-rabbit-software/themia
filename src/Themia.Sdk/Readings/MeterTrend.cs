using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>[S-22631] How a history that is over is drawn.</summary>
public enum TrendLook
{
    /// <summary>Bars from the foot, as every system widget's.</summary>
    Bars,

    /// <summary>The line over its wash.</summary>
    Area,

    /// <summary>The line alone.</summary>
    Line,

    /// <summary>A candle a period.</summary>
    Candles,
}

/// <summary>[S-22631] A history that is over, oldest first, with what it did: the graph's one colour (WR-168).</summary>
/// <param name="Values">The values.</param>
/// <param name="Role">What the change says: a gain, a loss, or neither.</param>
/// <param name="Look">How it is drawn.</param>
public sealed record MeterTrend(IReadOnlyList<double> Values, ColourRole Role, TrendLook Look = TrendLook.Bars)
{
    /// <summary>Each period's open, high, low and close; empty: there are none, and candles are drawn as bars.</summary>
    public IReadOnlyList<Candle> Periods { get; init; } = [];

    /// <summary>[S-22632] How many periods of its span are still to come (a trading day under way): their room stays empty at the end.</summary>
    public int Ahead { get; init; }

    /// <summary>[S-24230] What is written beside it; null: nothing, the graph alone.</summary>
    public TrendAxis? Axis { get; init; }

    /// <summary>The newest of it.</summary>
    internal double Newest => Look == TrendLook.Candles && Periods.Count > 0 ? Periods[^1].Close : Values[^1];

    /// <summary>[S-22632] The part of the width its history has.</summary>
    public double Filled
    {
        get
        {
            var known = Look == TrendLook.Candles && Periods.Count > 0 ? Periods.Count : Values.Count;
            return (double)known / Math.Max(1, known + Ahead);
        }
    }
}

/// <summary>[S-22631] Where a trend stands in its field. Pure.</summary>
public static class MeterTrends
{
    /// <summary>How much of the field the lowest bar has: a price is never near nothing, so its bars tell the moves apart and all stand.</summary>
    public const double Foot = 0.2;

    /// <summary>[S-24231] What <paramref name="trend"/> reaches from and to in a field, and how far down a value stands in it.</summary>
    internal static (double Low, double High, Func<double, double> At) ScaleOf(MeterTrend trend, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(trend);
        if (trend.Look == TrendLook.Candles && trend.Periods.Count > 0)
        {
            var (low, high) = (trend.Periods.Min(c => Math.Min(c.Low, Math.Min(c.Open, c.Close))), trend.Periods.Max(c => Math.Max(c.High, Math.Max(c.Open, c.Close))));
            return (low, high, Scale(low, high, height));
        }

        if (trend.Values.Count == 0)
        {
            return (0, 0, _ => height / 2);
        }

        if (trend.Look is TrendLook.Area or TrendLook.Line)
        {
            var (low, high) = (trend.Values.Min(), trend.Values.Max());
            return (low, high, Scale(low, high, height));
        }

        var shown = Shown(trend.Values, trend.Ahead, width).Values;
        var (least, most) = (shown.Min(), shown.Max());
        return (least, most, v => height - Math.Max(MeterBars.Least, Math.Round(Share(v, least, most) * height)));
    }

    /// <summary>[S-24232] The middle of what value or candle <paramref name="index"/> is drawn as, from the graph's left side.</summary>
    internal static double Middle(MeterTrend trend, int index, double width)
    {
        ArgumentNullException.ThrowIfNull(trend);
        if (trend.Look is TrendLook.Area or TrendLook.Line)
        {
            return index * width / Math.Max(1, trend.Values.Count - 1 + Math.Max(0, trend.Ahead));
        }

        var known = trend.Look == TrendLook.Candles && trend.Periods.Count > 0 ? trend.Periods.Count : trend.Values.Count;
        var (cells, count) = Cells(known, trend.Ahead, width);
        var cell = (int)((((long)index + 1) * count) - 1) / known;
        var (left, wide) = trend.Look == TrendLook.Candles ? Body(cell, cells, width) : Bar(cell, cells, width);
        return left + (wide / 2);
    }

    /// <summary>The values that have a bar, and of how many bars' room.</summary>
    private static (double[] Values, int Cells) Shown(IReadOnlyList<double> values, int ahead, double width)
    {
        var (cells, count) = Cells(values.Count, ahead, width);
        return ([.. Enumerable.Range(1, count).Select(i => values[(int)((long)i * values.Count / count) - 1])], cells);
    }

    private static double Share(double value, double low, double high) => high > low ? Foot + ((1 - Foot) * (value - low) / (high - low)) : 0.5;

    /// <summary>A bar's part of the width, less its gap.</summary>
    private static (double Left, double Width) Bar(int i, int cells, double width)
    {
        double At(int at) => Math.Round(at * (width + MeterBars.Gap) / cells);
        return (At(i), At(i + 1) - MeterBars.Gap - At(i));
    }

    /// <summary>The bars: one a value where they have their room, else one a run of values, up to the last of it. The first begins at one side, the last ends at the other.</summary>
    public static IReadOnlyList<MeterBar> Bars(IReadOnlyList<double> values, double width, double height, int ahead = 0)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count == 0 || width < 1 || height < 1)
        {
            return [];
        }

        var (shown, cells) = Shown(values, ahead, width);
        var (low, high) = (shown.Min(), shown.Max());
        return
        [
            .. shown.Select((v, i) =>
            {
                var (left, wide) = Bar(i, cells, width);
                return new MeterBar(left, wide, height - Math.Max(MeterBars.Least, Math.Round(Share(v, low, high) * height)), height, MeterTone.First);
            }),
        ];
    }

    /// <summary>[S-23969] The widest a candle's body is that fills its part of the width: over it, half of the part, so a few periods in a wide card stay candles and are no blocks. Odd, its wick in the middle.</summary>
    private const double Slim = FamilySpace.S3 - FamilyShape.Hairline;

    /// <summary>Where a candle's body stands.</summary>
    private static (double Left, double Width) Body(int i, int cells, double width)
    {
        var part = (width + MeterBars.Gap) / cells;
        if (cells < 2 || part <= Slim + MeterBars.Gap)
        {
            return Bar(i, cells, width);
        }

        var body = Math.Max(Slim, (2 * Math.Floor(part / 4)) + 1);
        return (Math.Round(i * (width - body) / (cells - 1)), body);
    }

    /// <summary>The line from side to side, its highest and lowest half a stroke inside the field.</summary>
    public static IReadOnlyList<ChartPoint> Line(IReadOnlyList<double> values, double width, double height, int ahead = 0)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count < 2 || width < 1 || height < 1)
        {
            return [];
        }

        var y = Scale(values.Min(), values.Max(), height);
        return [.. values.Select((v, i) => new ChartPoint(i * width / (values.Count - 1 + Math.Max(0, ahead)), y(v)))];
    }

    /// <summary>The candles: body and wick in whole DIPs, the first at one side and the last at the other.</summary>
    public static IReadOnlyList<CandleShape> Candles(IReadOnlyList<Candle> periods, double width, double height, int ahead = 0)
    {
        ArgumentNullException.ThrowIfNull(periods);
        if (periods.Count == 0 || width < 1 || height < 1)
        {
            return [];
        }

        var (cells, count) = Cells(periods.Count, ahead, width);
        var shown = ChartPlot.Bucket(periods, count);
        var y = Scale(shown.Min(c => c.Low), shown.Max(c => c.High), height);
        return
        [
            .. shown.Select((c, i) =>
            {
                var (left, wide) = Body(i, cells, width);
                var (top, foot) = (y(Math.Max(c.Open, c.Close)), y(Math.Min(c.Open, c.Close)));
                return new CandleShape(left, top, wide, Math.Max(FamilyShape.Hairline, foot - top), left + Math.Floor((wide - FamilyShape.Hairline) / 2) + (FamilyShape.Hairline / 2), y(c.High), y(c.Low), c.Rises);
            }),
        ];
    }

    /// <summary>[S-22632] The cells of the whole span, one a period where they have their room, and how many of them the <paramref name="known"/> ones fill.</summary>
    private static (int Cells, int Filled) Cells(int known, int ahead, double width)
    {
        var all = known + Math.Max(0, ahead);
        var cells = Math.Min(all, Math.Max(1, (int)Math.Floor((width + MeterBars.Gap) / MeterBars.Pitch)));
        return (cells, Math.Clamp((int)Math.Round((double)known * cells / all), 1, known));
    }

    private static Func<double, double> Scale(double low, double high, double height)
    {
        const double Air = FamilyShape.Stroke;
        return v => high > low ? Air + ((height - (2 * Air)) * (high - v) / (high - low)) : height / 2;
    }
}
