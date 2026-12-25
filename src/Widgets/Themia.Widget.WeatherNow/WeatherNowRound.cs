using Themia.App.Shell;
using Themia.Core.Localization;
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
/// [S-21195] What stands round the weather's graph (WR-199): over it what it feels like, the chance of rain, the wind and the humidity, under it the
/// coming hours, each with its sky and its temperature. A card without the room has the graph alone; nothing ever stands on the graph. Pure.
/// </summary>
public static class WeatherNowRound
{
    /// <summary>The line over the graph, the hours' two lines under it, what is free between them and the graph, and the least the graph keeps.</summary>
    private const double Line = FamilyShape.Icon, Free = FamilySpace.S2, LeastGraph = 36;

    /// <summary>Between an icon and its text, and between two things of one line.</summary>
    private const double Beside = FamilySpace.S1, Between = FamilySpace.S3;

    private static readonly double Foot = MeterSteps.Line(MeterStep.Body) + MeterSteps.Line(MeterStep.Caption);

    /// <summary>How many hours one label may stand for: the fewest whose texts have room.</summary>
    private static readonly int[] Steps = [1, 2, 3, 4, 6, 8, 12];

    public static MeterPicture Of(NowSky sky, MeterRuler ruler)
    {
        ArgumentNullException.ThrowIfNull(sky);
        ArgumentNullException.ThrowIfNull(ruler);
        var (graph, said, ahead) = (WeatherNowFacts.Bars(sky), Said(sky), WeatherNowFacts.Ahead(sky));
        return new MeterFramed(graph, (width, height) =>
        {
            var hours = graph.Empty || height < Free + Foot + LeastGraph ? [] : Hours(sky, ahead, width, ruler);
            var under = hours.Count > 0 ? Free + Foot : 0;
            var facts = height < Line + Between + LeastGraph + under ? [] : Facts(said, width, ruler);
            var over = facts.Count > 0 ? Line + Between : 0;
            return (new(0, over, width, height - over - under), [.. facts, .. hours.Select(m => m with { Box = m.Box with { Y = m.Box.Y + height - Foot } })]);
        });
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

    /// <summary>Under the graph, each where its bar begins: the hour's sky and temperature, and the hour.</summary>
    private static List<MeterMark> Hours(NowSky sky, IReadOnlyList<NowHour> ahead, double width, MeterRuler ruler)
    {
        string Degrees(NowHour hour) => WeatherReport.Degrees(hour.Temperature);
        string Named(NowHour hour) => LocaleFormat.Hour(sky.Locale, TimeZoneInfo.ConvertTime(hour.At, sky.Zone).Hour);
        var count = MeterPictures.Count(ahead.Count, width);

        // Held at their widest: colder weather or another hour moves no label.
        var degrees = Math.Ceiling(ruler(WeatherReport.Degrees(-88), MeterStep.Body));
        var need = Math.Max(FamilyShape.Icon + Beside + degrees, Enumerable.Range(0, 24).Max(h => Math.Ceiling(ruler(LocaleFormat.Hour(sky.Locale, h), MeterStep.Caption))));
        var step = Steps.FirstOrDefault(s => s * width / count >= need + Free);
        var marks = new List<MeterMark>();
        for (var i = 0; step > 0 && i < count && MeterPictures.From(i, count, width) + need <= width; i += step)
        {
            var (hour, at, high) = (ahead[i], MeterPictures.From(i, count, width), MeterSteps.Line(MeterStep.Body));
            var sign = hour.Code is null ? 0 : FamilyShape.Icon + Beside;
            if (sign > 0)
            {
                marks.Add(new MeterIcon(new(at, Math.Floor((high - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon), Sky(sky, hour.Code, hour.At)));
            }

            marks.Add(new MeterName(new(at + sign, 0, degrees, high), Degrees(hour), MeterStep.Body));
            marks.Add(new MeterName(new(at, high, need, MeterSteps.Line(MeterStep.Caption)), Named(hour), MeterStep.Caption, ColourRole.TextSecondary));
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
