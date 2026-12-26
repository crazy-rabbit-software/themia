using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>[S-24230] What is written beside a history that is over: the prices at its right, the times under it. Only a kind whose graph says them sets it (a stock's).</summary>
/// <param name="Times">The moment of each of the trend's values or candles, oldest first, in the user's zone.</param>
/// <param name="Rate">What one of its values is in the currency the card says it in.</param>
/// <param name="Last">The newest value as the card says it, marked at its height where the card says it nowhere else; empty: never.</param>
public sealed record TrendAxis(IReadOnlyList<DateTimeOffset> Times, Locale Locale, double Rate = 1, string Last = "");

/// <summary>[S-24231] A price beside the graph: its text's top, from the graph's own, and where its line runs across.</summary>
public readonly record struct TrendPrice(string Text, double Top, double Line, bool Last = false);

/// <summary>[S-24232] A time under the graph: where its text begins, and how wide it is.</summary>
public readonly record struct TrendTime(string Text, double Left, double Width);

/// <summary>[S-24230] The graph's own box in its field, from the field's top-left corner, and what is written beside and under it.</summary>
/// <param name="Width">The graph's width: the field's less the prices' column.</param>
/// <param name="Height">Its height: the field's less the line of times.</param>
/// <param name="Prices">The prices, the lowest first, each right-aligned at the field's right edge.</param>
/// <param name="Times">The times, oldest first.</param>
public sealed record TrendFrame(double Width, double Height, IReadOnlyList<TrendPrice> Prices, IReadOnlyList<TrendTime> Times);

/// <summary>
/// [S-24230]..[S-24233] Where a history's prices and times stand. Round prices only, at even steps; a time stands under the first value of its hour, day,
/// month or year. Nothing written is over the graph: it has a column and a line of its own. In a small card the times go first, then the prices: the graph stays. Pure.
/// </summary>
public static class TrendAxes
{
    /// <summary>The least the graph itself keeps: under it nothing is written beside or below it.</summary>
    public const double LeastWidth = 96, LeastHeight = 40;

    /// <summary>How far a text stands from the graph and from the next time.</summary>
    private const double Beside = FamilySpace.S2, Between = FamilySpace.S4;

    /// <summary>The most times under a graph, however wide.</summary>
    private const int MostTimes = 6;

    /// <summary>The line of times and what is between it and the graph.</summary>
    public const double Foot = FamilyType.CaptionLine + FamilySpace.S1;

    /// <param name="trend">The history, with its <see cref="MeterTrend.Axis"/> or none.</param>
    /// <param name="width">The field's width.</param>
    /// <param name="height">The field's height.</param>
    /// <param name="ruler">How wide a caption is.</param>
    /// <param name="alone">Whether the card says its value nowhere else (no title bar): the newest price is then marked.</param>
    public static TrendFrame Of(MeterTrend trend, double width, double height, Func<string, double> ruler, bool alone = false)
    {
        ArgumentNullException.ThrowIfNull(trend);
        ArgumentNullException.ThrowIfNull(ruler);
        var plain = new TrendFrame(width, height, [], []);
        if (trend.Axis is not { } axis || axis.Times.Count < 2 || width < LeastWidth || height < LeastHeight)
        {
            return plain;
        }

        // The times go first: a price says more of a price's graph.
        var high = height - Foot >= LeastHeight ? height - Foot : height;
        var prices = Prices(trend, axis, width, high, alone && axis.Last.Length > 0);
        var column = prices.Count == 0 ? 0 : prices.Max(p => ruler(p.Text)) + Beside;
        if (width - column < LeastWidth)
        {
            (prices, column) = ([], 0);
        }

        var wide = width - column;
        var times = high < height ? Times(trend, axis, wide, ruler) : [];
        if (times.Count == 0 && high < height)
        {
            // Nothing to say under it: the line is the graph's again.
            return prices.Count == 0 ? plain : new TrendFrame(wide, height, Prices(trend, axis, wide, height, alone && axis.Last.Length > 0), []);
        }

        return new TrendFrame(wide, high, prices, times);
    }

    /// <summary>[S-24231] The round prices the graph spans, a line and a half apart at the least, closer where that would leave one alone; the newest one's mark takes the place of any it would touch.</summary>
    private static IReadOnlyList<TrendPrice> Prices(MeterTrend trend, TrendAxis axis, double width, double height, bool last)
    {
        const double Line = FamilyType.CaptionLine;
        var scale = MeterTrends.ScaleOf(trend, width, height);
        if (!(scale.High > scale.Low) || !(axis.Rate > 0))
        {
            return [];
        }

        // A price a little off the graph's top or foot stands a little off its line, never outside.
        double Top(double y) => Math.Clamp(Math.Round(y - (Line / 2)), 0, Math.Floor(height - Line));
        bool Holds(double y) => Math.Abs(Top(y) + (Line / 2) - y) <= FamilySpace.S1 + 0.5;
        var (low, high) = (scale.Low * axis.Rate, scale.High * axis.Rate);
        List<TrendPrice> Of(double step)
        {
            var decimals = Decimals(step);
            return
            [
                .. Enumerable.Range(0, (int)Math.Floor((high - low) / step) + 1).Select(n => (Math.Ceiling((low / step) - 1e-9) + n) * step).Where(t => t <= high + (step * 1e-9))
                    .Select(t => (Text: LocaleFormat.Number(axis.Locale, t, decimals), Y: scale.At(t / axis.Rate)))
                    .Where(t => Holds(t.Y)).Select(t => new TrendPrice(t.Text, Top(t.Y), Math.Round(t.Y))),
            ];
        }

        var found = Of(ChartPlot.Step(high - low, 1 + Math.Clamp((int)Math.Floor(height / ChartPlot.ValueGap), 1, 5)));
        if (found.Count < 2)
        {
            // A low graph: one price says no distance. The widest step there is that leaves two, 2.5 and 4 among them, whose texts do not touch.
            var per = Math.Abs(scale.At(scale.High) - scale.At(scale.Low)) / (high - low);
            var ten = Math.Pow(10, Math.Floor(Math.Log10(high - low)));
            foreach (var step in new[] { 10, 5, 4, 2.5, 2, 1, 0.5, 0.4, 0.25, 0.2 }.Select(f => f * ten).Where(s => s * per >= Line + FamilyShape.Hairline))
            {
                if (Of(step) is { Count: > 1 } more)
                {
                    found = more;
                    break;
                }
            }
        }

        // The last one at the top may have moved towards the one under it.
        found = [.. found.Where((p, i) => i == 0 || found[i - 1].Top - p.Top >= Line)];
        if (last)
        {
            var y = scale.At(trend.Newest);
            var mark = new TrendPrice(axis.Last, Top(y), Math.Round(y), Last: true);
            found = [.. found.Where(p => Math.Abs(p.Top - mark.Top) >= Line), mark];
        }

        return found;
    }

    /// <summary>The decimals a price at even steps of <paramref name="step"/> needs: none for whole ones, else at least the two a price has.</summary>
    private static int Decimals(double step) => Math.Abs(step - Math.Round(step)) < 1e-9 ? 0 : Math.Max(2, (int)Math.Ceiling(1 - Math.Log10(step) - 1e-9));

    /// <summary>A way to divide the time: what a moment is counted as, and what its first value is called.</summary>
    private readonly record struct Unit(Func<DateTimeOffset, long> Of, Func<DateTimeOffset, string> Say, bool First = false);

    /// <summary>[S-24232] The times: the shortest unit of the span whose names have room side by side, at most <see cref="MostTimes"/> of them.</summary>
    private static List<TrendTime> Times(MeterTrend trend, TrendAxis axis, double width, Func<string, double> ruler)
    {
        List<TrendTime> best = [];
        foreach (var unit in Units(axis))
        {
            List<TrendTime> said = [];
            var whole = true;
            for (var i = 0; i < axis.Times.Count && whole; i++)
            {
                if (i == 0 ? !unit.First : unit.Of(axis.Times[i]) == unit.Of(axis.Times[i - 1]))
                {
                    continue;
                }

                var text = unit.Say(axis.Times[i]);
                var wide = Math.Ceiling(ruler(text));
                var middle = MeterTrends.Middle(trend, i, width);
                var left = Math.Round(Math.Clamp(middle - (wide / 2), 0, Math.Max(0, width - wide)));
                whole = said.Count < MostTimes && wide <= width && (said.Count == 0 || left >= said[^1].Left + said[^1].Width + Between);
                said.Add(new(text, left, wide));
            }

            if (whole && said.Count > 1)
            {
                return said;
            }

            if (whole && said.Count > best.Count)
            {
                best = said;
            }
        }

        return best;
    }

    /// <summary>The units of a span, shortest first: hours in a day, days by name in a week and by date in a month, then months and years, a year's first month its year.</summary>
    private static IEnumerable<Unit> Units(TrendAxis axis)
    {
        var (locale, from, to) = (axis.Locale, axis.Times[0], axis.Times[^1]);
        var days = (to - from).TotalDays;
        if (days <= 1.5)
        {
            foreach (var minutes in new[] { 15, 30, 60, 120, 180, 240, 360, 720 })
            {
                yield return new(t => t.DateTime.Ticks / TimeSpan.FromMinutes(minutes).Ticks, t => t.Minute == 0 && !RegionFormat.Uses24Hour(locale) ? LocaleFormat.Hour(locale, t.Hour) : LocaleFormat.Time(locale, t.DateTime));
            }

            yield break;
        }

        static long Day(DateTimeOffset t) => DateOnly.FromDateTime(t.DateTime).DayNumber;
        if (days <= 8)
        {
            // The first day begins the graph; its name goes where the second's is too near it.
            foreach (var (each, first) in new[] { (1, true), (1, false), (2, false), (3, false) })
            {
                yield return new(t => Day(t) / each, t => LocaleFormat.WeekdayName(locale, t.DayOfWeek, NameWidth.Short), first);
            }

            yield break;
        }

        if (days <= 45)
        {
            foreach (var each in new[] { 1, 2, 7, 14 })
            {
                // Day 0 was a Monday: a week begins on one.
                yield return new(t => Day(t) / each, t => LocaleFormat.Date(locale, DateOnly.FromDateTime(t.DateTime), DateStyle.MonthDayShort));
            }

            yield break;
        }

        static long Month(DateTimeOffset t) => (t.Year * 12L) + t.Month - 1;
        if (days <= 800)
        {
            foreach (var each in new[] { 1, 2, 3, 6 })
            {
                yield return new(t => Month(t) / each, t => t.Month == 1 ? Year(t) : LocaleFormat.MonthName(locale, t.Month, NameWidth.Short));
            }
        }

        foreach (var each in new[] { 1, 2, 5 })
        {
            yield return new(t => t.Year / each, Year);
        }

        string Year(DateTimeOffset t) => LocaleFormat.Digits(locale, t.Year.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
