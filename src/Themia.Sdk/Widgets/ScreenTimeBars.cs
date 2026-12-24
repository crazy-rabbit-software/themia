using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>One day of a chart: its seconds, the words that name it, longest first, and its time whole and short.</summary>
public sealed record ScreenTimeBar(double Seconds, string Day, string Initial, string Date, string Time, string ShortTime)
{
    public static ScreenTimeBar Of(LocalDay day, double seconds) => new(
        seconds,
        CalendarText.WeekdayShort(day.DayOfWeek),
        CalendarText.WeekdayInitial(day.DayOfWeek),
        LocaleFormat.Date(day.Date, DateStyle.MonthDayShort),
        ScreenTimeRules.Length(seconds),
        ScreenTimeRules.ShortLength(seconds));
}

/// <summary>
/// [S-21143] The days as bars. <paramref name="Hot"/>: the chosen day's place (-1: none). <paramref name="Level"/>: what is
/// usual for that day, marked over its bar alone, or with <paramref name="Across"/> the days' average, dashed across them all.
/// </summary>
public sealed record ScreenTimeChart(IReadOnlyList<ScreenTimeBar> Bars, int Hot, double? Level, bool Across);

/// <summary>
/// [S-21143] The one drawing of days as bars, for every screen-time widget: the first and the last bar flush with the chart's
/// sides, never wider than 28; the chosen day in the full accent, the others fainter; the highest value fills the height and
/// the level counts for the scale.
/// </summary>
public static class ScreenTimeBars
{
    /// <summary>The widest a bar gets, however wide the card: the figure stays the loudest part.</summary>
    public const double Widest = 28;

    /// <summary>How faint a day that is not the chosen one is.</summary>
    public const double Faint = 0.45;

    private const double Share = 0.68, ShareOfMany = 0.7, Radius = 2, DayFrom = 32, InitialFrom = 19;

    /// <summary>The least height of the bars under the times over them.</summary>
    private const double TimedLeast = 32;

    /// <summary>
    /// [S-21154] The tallest a chart <paramref name="wide"/> gets: it takes the room that is left to the card's foot, up to three times its own
    /// width, past which a strip of bars reads as a stripe.
    /// </summary>
    public static double Tallest(double wide) => Math.Floor(3 * wide);

    /// <summary>The width from which a chart of seven has every day's whole time over its bar ("23h 59m" held).</summary>
    public static double WholeTimesFrom(FaceDraw draw)
    {
        ArgumentNullException.ThrowIfNull(draw);
        return TimesFrom(draw.Wide(ScreenTimeRules.Length(ScreenTimeRules.FullDay), FamilyType.Caption), 7);
    }

    /// <summary>The height from which a chart with its day names has times over its bars, where it is wide enough.</summary>
    public static double TimesHigh => Names + Over + TimedLeast;

    /// <summary>A line over a bar, and what parts it from the bar.</summary>
    private static double Over => Math.Round(FamilyType.Caption.LineHeight) + (FamilySpace.S1 / 2);

    /// <summary>The width in which <paramref name="count"/> bars have words <paramref name="held"/> wide over each.</summary>
    private static double TimesFrom(double held, int count) => ((held + FamilySpace.S1) * Math.Max(1, count - 1)) + Widest + (2 * FamilySpace.S2);

    /// <summary>The room a chart's day names take under its bars.</summary>
    public static double Names => Math.Round(FamilyType.Caption.LineHeight) + FamilySpace.S1;

    /// <summary>
    /// Draw <paramref name="chart"/> in <paramref name="box"/>. <paramref name="names"/>: the days named under the bars.
    /// <paramref name="times"/>: each day's time over its bar, whole or short, where a chart of seven has the room for
    /// that form's widest over every one: all of them alike or none, by the box alone. <paramref name="namesBy"/>: the width the days' names
    /// are chosen by where the same chart is narrower in a higher card.
    /// </summary>
    public static void Draw(FaceDraw draw, ScreenTimeChart chart, DipRect box, FaceSay says = FaceSay.Days, bool names = true, bool times = false, double namesBy = double.PositiveInfinity)
    {
        ArgumentNullException.ThrowIfNull(draw);
        ArgumentNullException.ThrowIfNull(chart);
        var bars = chart.Bars;
        var count = bars.Count;
        if (count == 0 || box.Width <= 0 || box.Height <= 0)
        {
            return;
        }

        draw.Chart(box);
        var caption = FamilyType.Caption;
        var line = Math.Round(caption.LineHeight);
        var over = Over;
        var plot = Math.Floor(box.Height - (names ? Names : 0));
        times = times && count <= 7 && plot - over >= TimedLeast;
        var whole = times && TimesFrom(draw.Wide(ScreenTimeRules.Length(ScreenTimeRules.FullDay), caption), count) <= box.Width;
        times = whole || (times && new[] { ScreenTimeRules.FullDay, 59 * 60 }.All(s => TimesFrom(draw.Wide(ScreenTimeRules.ShortLength(s), caption), count) <= box.Width));
        string Time(int i) => whole ? bars[i].Time : bars[i].ShortTime;
        var top = times ? over : 0;
        var wide = Math.Max(1, Math.Floor(Math.Min(Widest, box.Width / count * (count > 7 ? ShareOfMany : Share))));

        // What a whole time is wider than its bar stands inside the chart; a short one is no wider.
        var pad = whole ? FamilySpace.S2 : 0;
        var step = count > 1 ? (box.Width - wide - (2 * pad)) / (count - 1) : 0;
        var level = chart.Level ?? 0;
        var most = Math.Max(bars.Max(b => b.Seconds), level);
        double Tall(double seconds) => seconds > 0 && most > 0 ? Math.Max(1, Math.Round((plot - top) * seconds / most)) : 0;
        double At(int i) => box.X + Math.Round(pad + (i * step));
        double Middle(int i) => At(i) + (wide / 2);
        var foot = box.Y + plot;

        for (var i = 0; i < count; i++)
        {
            var tall = Tall(bars[i].Seconds);
            draw.Fill(says, At(i), foot - tall, wide, tall, ColourRole.Accent, i == chart.Hot ? 1 : Faint, Radius);
            if (times)
            {
                var y = foot - tall - over;
                if (i == chart.Hot && !chart.Across && level > 0 && foot - Tall(level) is var mark && mark - FamilyShape.Stroke < y + line && mark + FamilyShape.Stroke > y)
                {
                    // The usual's mark would cross the time: the time stands over it.
                    y = mark - FamilyShape.Stroke - line;
                }

                draw.Centre(FaceSay.Label, Time(i), caption, i == chart.Hot ? ColourRole.TextPrimary : ColourRole.TextSecondary, Middle(i), y, box.X, box.X + box.Width);
            }
        }

        if (chart.Level is > 0)
        {
            Level(foot - Tall(level));
        }

        if (names)
        {
            Name();
        }

        void Level(double y)
        {
            if (chart.Across)
            {
                // Open where a day's time stands on it.
                var from = box.X;
                for (var i = 0; times && i < count; i++)
                {
                    var words = foot - Tall(bars[i].Seconds) - over;
                    if (words < y + 2 && words + line > y - 2)
                    {
                        // Where the time stands: an outer day's long one is moved inside the chart.
                        var said = draw.Wide(Time(i), caption) / 2;
                        var middle = Math.Max(box.X + said, Math.Min(box.X + box.Width - said, Middle(i)));
                        var half = Math.Ceiling(said) + FamilySpace.S1;
                        draw.Line(from, y, Math.Floor(middle - half) - from, FamilyShape.Hairline, dashed: true);
                        from = Math.Max(from, Math.Ceiling(middle + half));
                    }
                }

                draw.Line(from, y, box.X + box.Width - from, FamilyShape.Hairline, dashed: true);
                return;
            }

            if (chart.Hot < 0 || chart.Hot >= count)
            {
                return;
            }

            var past = wide < FamilySpace.S3 ? FamilySpace.S1 / 2 : FamilySpace.S1;
            var start = Math.Max(box.X, At(chart.Hot) - past);
            draw.Line(start, y - (FamilyShape.Stroke / 2), Math.Min(box.X + box.Width, At(chart.Hot) + wide + past) - start, FamilyShape.Stroke, dashed: false);
        }

        void Name()
        {
            var y = box.Y + box.Height - line;
            var by = Math.Min(box.Width, namesBy);
            void Put(int i, string words)
                => draw.Centre(FaceSay.Label, words, i == chart.Hot ? caption with { SemiBold = true } : caption, i == chart.Hot ? ColourRole.TextPrimary : ColourRole.TextTertiary, Middle(i), y, box.X, box.X + box.Width);

            // Every name whole and none against the next, whichever day comes first and whichever is the bright one: any two that follow each other
            // in the week, either of them bold, fit the least step there is, and the outer ones, kept inside the chart, stand nearer.
            bool Fits(Func<ScreenTimeBar, string> of)
            {
                if (count < 2)
                {
                    return true;
                }

                // Judged for a narrower chart, the names stand as they would there.
                var narrow = by < box.Width;
                var bar = narrow ? Math.Max(1, Math.Floor(Math.Min(Widest, by / count * Share))) : wide;
                var least = Math.Floor(narrow ? (by - bar) / (count - 1) : step);
                var plain = bars.Select(b => draw.Wide(of(b), caption)).ToList();
                var bold = bars.Select(b => draw.Wide(of(b), caption with { SemiBold = true })).ToList();
                var pair = Enumerable.Range(0, count).Max(i => Math.Max(bold[i] + plain[(i + 1) % count], plain[i] + bold[(i + 1) % count])) / 2;
                var inward = Math.Max(0, ((bold.Max() - bar) / 2) - (narrow ? 0 : pad));
                return pair + inward + 1 <= least;
            }

            // The room without what the times keep at the sides: a higher card with times names its days as fully.
            var room = count > 1 ? (by - Math.Min(wide, Math.Floor(by / count * Share))) / (count - 1) : by;
            if (count > 7)
            {
                Ends(b => b.Date);
            }
            else if (room >= DayFrom && Fits(b => b.Day))
            {
                Each(b => b.Day);
            }
            else if (room >= InitialFrom && Fits(b => b.Initial))
            {
                Each(b => b.Initial);
            }
            else
            {
                Ends(b => b.Day);
            }

            void Each(Func<ScreenTimeBar, string> of)
            {
                for (var i = 0; i < count; i++)
                {
                    Put(i, of(bars[i]));
                }
            }

            void Ends(Func<ScreenTimeBar, string> of)
            {
                var last = count - 1;
                var strong = caption with { SemiBold = true };
                if (last > 0 && draw.Wide(of(bars[0]), strong) + draw.Wide(of(bars[last]), strong) + FamilySpace.S1 <= by)
                {
                    Put(0, of(bars[0]));
                }

                // A date the least chart has no room for is its weekday, judged by the narrower chart too; no name is ever cut.
                if (new[] { of(bars[last]), bars[last].Day }.FirstOrDefault(n => Math.Ceiling(draw.Wide(n, strong)) <= by) is { } name)
                {
                    Put(last, name);
                }
            }
        }
    }
}
