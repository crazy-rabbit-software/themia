using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Widget.WeatherNow;

/// <summary>A figure over the line at <paramref name="X"/>, its words' top at <paramref name="Top"/>.</summary>
public readonly record struct HourFigure(double X, double Top, string Words);

/// <summary>A wet hour: a bar on the axis.</summary>
public readonly record struct HourBar(double Left, double Width, double Height);

/// <summary>What the hours' graph draws in one size.</summary>
public sealed record HourPlot(IReadOnlyList<ChartPoint> Line, IReadOnlyList<HourBar> Rain, IReadOnlyList<HourFigure> Figures, IReadOnlyList<AnswerLabel> Labels);

/// <summary>
/// [S-21194] The coming hours: a slot of two hours for every 50 of width, its middle the hour it names, the first now. The temperature is a line from
/// edge to edge with its figure over each slot, a wet hour a bar between its two hours. Pure.
/// </summary>
public static class WeatherNowHours
{
    /// <summary>The least width of a slot.</summary>
    public const double Slot = 50;

    /// <summary>The rain that fills the room under the line, mm in an hour.</summary>
    public const double FullRain = 2.5;

    /// <summary>The least a wet hour stands high.</summary>
    public const double LeastRain = 5;

    /// <summary>What the line keeps free under it, of the plot, and at least.</summary>
    private const double Under = 0.42, LeastUnder = 14;

    private const double RainGap = 2;

    /// <summary>Whether two hours and more are held from the one under way.</summary>
    public static bool Draws(NowSky sky) => Hours(sky).Count(h => h.Hour.Temperature is not null) > 1;

    /// <summary>The held hours, each its hours from now's: the one before it (-1) to the last.</summary>
    private static IReadOnlyList<(int At, WeatherHour Hour)> Hours(NowSky sky)
    {
        ArgumentNullException.ThrowIfNull(sky);
        var held = sky.Hours?.Hours ?? [];
        return held.LastOrDefault(h => h.At <= sky.Now) is not { } now || sky.Now - now.At >= TimeSpan.FromHours(1) ? []
            : [.. held.Select(h => ((int)Math.Round((h.At - now.At).TotalHours), h)).Where(h => h.Item1 >= -1)];
    }

    /// <summary>The graph of <paramref name="sky"/>; <paramref name="wide"/>: how wide a figure is written.</summary>
    public static HourPlot Of(NowSky sky, double width, double foot, bool tall, Func<string, double> wide)
    {
        ArgumentNullException.ThrowIfNull(wide);
        var hours = Hours(sky);
        if (hours.Count == 0)
        {
            return new([], [], [], []);
        }

        var slots = (int)Math.Clamp(Math.Floor(width / Slot), 1, Math.Max(1, (hours[^1].At + 1) / 2));
        var half = width / slots / 2;
        double X(int at) => (at + 1) * half;
        IReadOnlyList<(int At, WeatherHour Hour)> shown = [.. hours.Where(h => h.At < slots * 2)];
        IReadOnlyList<(int At, double Value)> read = [.. shown.Where(h => h.Hour.Temperature is not null).Select(h => (h.At, WeatherWords.In(sky.Unit, h.Hour.Temperature)!.Value))];

        var line = AnswerType.Caption.LineHeight;
        var top = line + FamilySpace.S2;
        var bottom = foot - Math.Max(LeastUnder, (foot - top) * Under);
        var (least, most) = (read.Min(r => r.Value), read.Max(r => r.Value));
        double Y(double value) => most - least < 0.05 ? (top + bottom) / 2 : bottom - ((value - least) / (most - least) * (bottom - top));

        var room = foot - bottom - FamilySpace.S1 - RainGap;
        var rain = shown.Where(h => h.At >= 0 && h.Hour.Precipitation > 0)
            .Select(h => new HourBar(X(h.At - 1) + RainGap, half - (2 * RainGap), tall ? Math.Max(LeastRain, Math.Min(1, h.Hour.Precipitation!.Value / FullRain) * room) : LeastRain));

        // The line runs to both edges, held level past the last hour that is held.
        List<ChartPoint> points = [.. read.Select(r => new ChartPoint(X(r.At), Y(r.Value)))];
        if (points.Count > 0 && points[0].X > 0)
        {
            points.Insert(0, new ChartPoint(0, points[0].Y));
        }

        if (points.Count > 0 && points[^1].X < width)
        {
            points.Add(new ChartPoint(width, points[^1].Y));
        }

        var figures = new List<HourFigure>();
        var labels = new List<AnswerLabel>();
        for (var slot = 0; slot < slots; slot++)
        {
            if (shown.FirstOrDefault(h => h.At == slot * 2) is not { Hour: { } hour })
            {
                continue;
            }

            var at = sky.At(hour.At);
            var said = slot == 0 ? sky.Reading.Temperature : WeatherWords.In(sky.Unit, hour.Temperature);
            labels.Add(new AnswerLabel(
                X(slot * 2),
                slot == 0 ? AnswerSay.Now(sky.Locale) : at.Hour == 0 ? LocaleFormat.WeekdayName(sky.Locale, at.DayOfWeek, NameWidth.Short) : LocaleFormat.Hour(sky.Locale, at.Hour),
                Now: slot == 0));
            if (said is not null && hour.Temperature is not null)
            {
                // A figure stands clear of the line over its whole width: a steep one climbs beside its middle.
                var (x, words) = (X(slot * 2), WeatherReport.Degrees(said));
                var side = wide(words) / 2;
                var under = tall ? AnswerLineReach.Of(points, x - side, x + side, highest: true) ?? top : foot - FamilySpace.S1;
                figures.Add(new HourFigure(x, Math.Floor(under - line - FamilySpace.S1), words));
            }
        }

        return new(tall ? points : [], [.. rain], figures, labels);
    }
}
