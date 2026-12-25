using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.WeatherNow;

/// <summary>A reading of the line over the graph.</summary>
/// <param name="Name">What it is, in words.</param>
/// <param name="Glyph">What says so on the card; null: its name does.</param>
/// <param name="Held">The widest it can be, whose room it keeps so nothing beside it moves.</param>
public sealed record NowSaid(string Name, string? Glyph, string Value, string Held);

/// <summary>
/// [S-21195] [S-23380] The weather's coming hours as columns one can read (WR-199; owner, 2026-12-25: "the temperature graph on the bottom is not
/// really usable"): as many hours as have room, each with its temperature over its bar and its sky and the time under it. Over them one line: what it
/// feels like, the chance of rain, the wind and the humidity. A card without the room for that is the hours' bars alone. Pure.
/// </summary>
public static class WeatherNowRound
{
    /// <summary>The line over the hours, what is free under it, and the least a graph keeps.</summary>
    private const double Line = FamilyShape.Icon, LeastGraph = 20;

    /// <summary>Between an icon and its text, and between two things of one line.</summary>
    private const double Beside = FamilySpace.S1, Between = FamilySpace.S3;

    /// <summary>A temperature over its bar, the sky and the time under it, each with what is free before it.</summary>
    private static readonly double Over = MeterSteps.Line(MeterStep.Body), Skies = FamilySpace.S2 + FamilyShape.Icon, Times = FamilySpace.S1 + MeterSteps.Line(MeterStep.Caption);

    /// <summary>How many hours one column may stand for: the fewest whose texts have room.</summary>
    private static readonly int[] Steps = [1, 2, 3, 4, 6, 8, 12];

    public static MeterPicture Of(NowSky sky, MeterRuler ruler)
    {
        ArgumentNullException.ThrowIfNull(sky);
        ArgumentNullException.ThrowIfNull(ruler);
        var (said, ahead) = (Said(sky), WeatherNowFacts.Ahead(sky));
        return new MeterFramed(WeatherNowFacts.Bars(ahead).Empty, (chart, width, height) =>
        {
            var columns = height < Over + LeastGraph + Times ? [] : Columns(ahead, Need(sky, ruler), width);

            // The line goes first, then the skies; the temperatures and the times stay together.
            var under = columns.Count == 0 ? 0 : Times + (height >= Over + LeastGraph + Skies + Times ? Skies : 0);
            var over = columns.Count == 0 ? 0 : Over;
            var facts = height < Line + Between + LeastGraph + over + under ? [] : Facts(said, width, ruler);
            var top = facts.Count > 0 ? Line + Between : 0;
            if (columns.Count == 0)
            {
                return new(WeatherNowFacts.Bars(ahead), new(0, top, width, height - top), facts);
            }

            // Points stand over the middle of their column, bars over all of it.
            var bars = WeatherNowFacts.Bars(columns);
            var half = chart == ChartType.Bars ? 0 : Math.Floor(width / columns.Count / 2);
            var box = new GraphBox(half, top + over, width - (2 * half), height - top - over - under);
            return new(bars, box, [.. facts, .. Named(sky, columns, bars, box, chart, width, height, under > Times)]);
        });
    }

    /// <summary>The widest a column's texts can be, with what is free beside them: colder weather or another hour changes no column.</summary>
    private static double Need(NowSky sky, MeterRuler ruler)
        => FamilySpace.S2 + Math.Ceiling(Math.Max(
            Math.Max(ruler(WeatherReport.Degrees(-88), MeterStep.Body), ruler(AnswerSay.Now(sky.Locale), MeterStep.Caption)),
            Enumerable.Range(0, 24).Max(h => ruler(LocaleFormat.Hour(sky.Locale, h), MeterStep.Caption))));

    /// <summary>The hours that have a column: every one, every second, and so on over the same day; one that skips some says the rain of all it stands for. None where not even two have room.</summary>
    public static IReadOnlyList<NowHour> Columns(IReadOnlyList<NowHour> ahead, double need, double width)
    {
        ArgumentNullException.ThrowIfNull(ahead);
        var step = Steps.FirstOrDefault(s => width / Math.Ceiling(ahead.Count / (double)s) >= need);
        if (step == 0 || ahead.Count <= step)
        {
            return [];
        }

        return [.. ahead.Chunk(step).Select(hours => hours.FirstOrDefault(h => h.Wet) is { Wet: true } wet ? hours[0] with { Wet = true, Code = wet.Code } : hours[0])];
    }

    /// <summary>The readings the line has, the first the last to go; one the answer does not hold is not there.</summary>
    public static IReadOnlyList<NowSaid> Said(NowSky sky)
    {
        ArgumentNullException.ThrowIfNull(sky);
        var (locale, reading, whole) = (sky.Locale, sky.Reading, WeatherReport.Humidity(sky.Locale, 100));
        List<NowSaid> said = [];
        if (reading.FeelsLike is { } feels && double.IsFinite(feels))
        {
            said.Add(new(WeatherNowStr.WeatherNow_FeelsLike.Text(locale), null, WeatherReport.Degrees(feels), "-88°"));
        }

        if (sky.Today?.PrecipitationChance is { } chance)
        {
            said.Add(new(WeatherNowStr.WeatherNow_Rain.Text(locale), Glyphs.Rain, WeatherReport.Chance(locale, chance), whole));
        }

        if (reading.WindKilometresPerHour is { } wind && double.IsFinite(wind))
        {
            said.Add(new(WeatherNowStr.WeatherNow_Wind.Text(locale), Glyphs.Wind, WeatherReport.Wind(wind), WeatherReport.Wind(88)));
        }

        if (reading.Humidity is { } humid && double.IsFinite(humid))
        {
            said.Add(new(WeatherNowStr.WeatherNow_Humidity.Text(locale), Glyphs.Droplet, WeatherReport.Humidity(locale, humid), whole));
        }

        return said;
    }

    /// <summary>As many of them as stand whole side by side, from one end of the line to the other.</summary>
    private static List<MeterMark> Facts(IReadOnlyList<NowSaid> said, double width, MeterRuler ruler)
    {
        double Wide(string text) => Math.Ceiling(ruler(text, MeterStep.Caption));
        var each = said.Select(s => (Said: s, Before: s.Glyph is null ? Wide(s.Name) : FamilyShape.Icon, Held: Math.Max(Wide(s.Held), Wide(s.Value)))).ToList();
        double Taken() => each.Sum(e => e.Before + Beside + e.Held);
        while (each.Count > 0 && Taken() + ((each.Count - 1) * Between) > width)
        {
            each.RemoveAt(each.Count - 1);
        }

        var marks = new List<MeterMark>();
        var (at, gap) = (0.0, each.Count < 2 ? 0 : Math.Floor((width - Taken()) / (each.Count - 1)));
        foreach (var (one, before, held) in each)
        {
            marks.Add(one.Glyph is null
                ? new MeterName(new(at, 0, before, Line), one.Name, MeterStep.Caption, ColourRole.TextSecondary)
                : new MeterIcon(new(at, 0, FamilyShape.Icon, Line), one.Glyph));
            marks.Add(new MeterName(new(at + before + Beside, 0, held, Line), one.Value, MeterStep.Caption));
            at += before + Beside + held + gap;
        }

        return marks;
    }

    /// <summary>What each column says: its temperature on its bar, or free over the line, its sky and its time at the foot.</summary>
    private static List<MeterMark> Named(NowSky sky, IReadOnlyList<NowHour> hours, MeterColumns bars, GraphBox box, ChartType chart, double width, double height, bool skies)
    {
        var (marks, count, line) = (new List<MeterMark>(), hours.Count, MeterSteps.Line(MeterStep.Caption));
        double Share(int i) => double.IsFinite(bars.Bars[i].Value) ? Math.Clamp((bars.Bars[i].Value - bars.Low) / Math.Max(bars.High - bars.Low, 1e-9), 0, 1) : 0;
        for (var i = 0; i < count; i++)
        {
            var (from, to) = chart == ChartType.Bars
                ? (MeterPictures.From(i, count, width), MeterPictures.Until(i, count, width))
                : (Math.Round(i * width / count), Math.Round((i + 1) * width / count));
            var top = Share(i);
            if (chart != ChartType.Bars)
            {
                // A line that climbs to its neighbour passes under half the text's width.
                foreach (var next in new[] { i - 1, i + 1 }.Where(n => n >= 0 && n < count))
                {
                    top = Math.Max(top, Share(i) + ((Share(next) - Share(i)) * Math.Min(1, FamilyShape.Icon / (to - from))));
                }
            }

            var at = box.Y + box.Height - Math.Max(MeterBars.Least, Math.Round(top * box.Height));
            marks.Add(new MeterName(new(from, at - Over, to - from, Over), WeatherReport.Degrees(hours[i].Temperature), MeterStep.Body) { Centred = true });
            if (skies && hours[i].Code is { } code)
            {
                marks.Add(new MeterIcon(new(from + Math.Round((to - from - FamilyShape.Icon) / 2), height - line - FamilySpace.S1 - FamilyShape.Icon, FamilyShape.Icon, FamilyShape.Icon), Sky(sky, code, hours[i].At)));
            }

            var time = i == 0 ? AnswerSay.Now(sky.Locale) : LocaleFormat.Hour(sky.Locale, TimeZoneInfo.ConvertTime(hours[i].At, sky.Zone).Hour);
            marks.Add(new MeterName(new(from, height - line, to - from, line), time, MeterStep.Caption, ColourRole.TextSecondary) { Centred = true });
        }

        return marks;
    }

    /// <summary>The sky's glyph at a moment: a clear one between a sunset and the next sunrise is the moon.</summary>
    public static string Sky(NowSky sky, int? code, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(sky);
        var night = sky.Hours is { Daylight: { Count: > 0 } days }
            ? !days.Any(d => d.Rise <= at && at < d.Set)
            : WeatherGlyph.IsNight(sky.Today, TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, sky.Zone).DateTime));
        return WeatherGlyph.Of(WeatherReport.Look(code), night);
    }
}
