using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;

namespace Themia.Widget.AirFacts;

/// <summary>
/// [S-22401] What each kind of the air facts says on the one card (<see cref="FactCard"/>): its number and the word for it, and
/// why that matters. Pure: the answers, the clock and the scale in, the record out.
/// </summary>
/// <param name="Kind">The reading.</param>
/// <param name="Air">The air answer.</param>
/// <param name="Hours">The place's coming hours; null: not asked for, or not there.</param>
/// <param name="Scale">The index's scale at the place.</param>
/// <param name="Now">The moment.</param>
/// <param name="Zone">The clock the times are said in.</param>
public sealed record AirRecord(AirFactKind Kind, AirReading Air, AirHours? Hours, AirQualityScale Scale, DateTimeOffset Now, TimeZoneInfo Zone)
{
    /// <summary>The hours the graph covers, the setting's ([S-21973]).</summary>
    public int Span { get; init; } = MetricHours.Air.Automatic;

    private static Locale Said => Strings.Current;

    /// <summary>[S-22408] The card without a reading, <paramref name="why"/> its context.</summary>
    public static FactCard Unread(AirFactKind kind, AirQualityScale scale, string? why)
        => FactCard.Unread(AirWords.Names(kind, scale), AirWords.Tags(kind, scale), why is { Length: > 0 } ? [(FactWords)why] : []);

    /// <summary>The record.</summary>
    public FactCard Card()
    {
        if (AirFactRules.Now(Kind, Air, Scale) is not { } value)
        {
            // [S-22408] Pollen is forecast in Europe alone; any other reading left out has no known reason.
            var pollen = Kind == AirFactKind.Pollen || AirFactRules.Pollen(Kind) is not null;
            return Unread(Kind, Scale, (pollen ? AirFactsStr.AirFacts_Off_Europe : AirFactsStr.AirFacts_Off_Missing).Text());
        }

        return Kind switch
        {
            AirFactKind.Index => Index(value),
            AirFactKind.Uv => throw new InvalidOperationException("The UV is the weather's: AirUvRecord."),
            AirFactKind.Pollen => Pollens(value),
            _ => AirFactRules.Pollen(Kind) is { } type ? Pollen(type, value) : Dust(value),
        };
    }

    private string Number(double value) => AirFactRules.Number(Said, Kind, value);

    /// <summary>[S-22410] The widest a reading gets: three digits.</summary>
    private static string Widest => LocaleFormat.Integer(Said, 200);

    private FactCard Plain(params IReadOnlyList<FactFigure> figures)
        => new(AirWords.Names(Kind, Scale), figures) { Tags = AirWords.Tags(Kind, Scale), Ages = true };

    /// <summary>
    /// [S-22402] A step and its number: the number is the figure, the word the line under it.
    /// </summary>
    private FactCard Stepped(FactLevel level, FactSteps steps, string unit, double value)
        // [S-22410] Its room is a number of three digits.
        => Plain(FactFigure.Of(Number(value), unit) with { Held = [FactFigure.Of(Widest, unit)] }) with { Level = level, Picture = steps };

    // ---- the index ---------------------------------------------------------------------------------------

    private FactCard Index(double index)
    {
        // [S-22403] How long the band holds and what follows, by the rule the air card reads too.
        var outlook = AirOutlook.Of(Scale, Math.Round(index, MidpointRounding.AwayFromZero), Hours, Now, Zone);
        return Stepped(Level(index), FactSegments.Air(Scale, index), string.Empty, index) with
        {
            Context = [.. new[] { AirWords.Holds(outlook), AirWords.Follows(outlook) }.OfType<FactWords>()],
        };
    }

    /// <summary>The index's band by the one name it has in every box: the table's short one where it has two ("Risky", not "Unhealthy for sensitive groups").</summary>
    private FactLevel Level(double index)
    {
        var level = FactLevels.Air(Said, Scale, index);
        return level with { Word = level.Short ?? level.Word, Short = null, Held = [.. level.Held.Select(h => new FactWords(h.Ways[^1]))] };
    }

    // ---- a pollutant -------------------------------------------------------------------------------------

    private FactCard Dust(double value)
    {
        var guide = AirFactRules.Guide(Kind)!.Value;
        var points = AirAhead.Points(Kind, Hours, Scale, value, Now, Zone);

        // [S-22405] Held against the guide only over the time the guide is for; with one reading alone the card names the guide and judges nothing.
        var mean = AirAhead.Mean(Kind, points);
        string bare = AirFactsStr.AirFacts_Say_Guide.Format(("limit", LocaleFormat.Number(guide, 0)));
        FactWords Against(double over) => new(FactLevels.Guide(Said, over, guide).Word!, bare);
        var against = mean is { } held ? new FactWords([.. Against(held).Ways]) { Held = [Against(0), Against(2 * guide)] } : new FactWords(bare);
        var (top, step) = Kind switch { AirFactKind.Pm25 => (30, 10), AirFactKind.Pm10 => (60, 20), _ => (130, 50) };
        return Plain(FactFigure.Of(Number(value), AirFactRules.Dust) with { Held = [FactFigure.Of(Widest, AirFactRules.Dust)] }) with
        {
            Note = Next(points, value, mean > guide ? guide : null),
            Context = [against],
            Graph = Course(points, value, top, step),
        };
    }

    /// <summary>[S-22404] What comes: back under its guide where it is over it, else its highest ahead, else how low it goes; none where it stays as it is.</summary>
    private FactWords? Next(IReadOnlyList<HourValue> points, double value, double? over)
    {
        if (points.Count == 0)
        {
            return null;
        }

        if (over is { } guide && AirAhead.Under(Kind, points, guide) is { } day)
        {
            return AirWords.Back(day, Today);
        }

        var ahead = points.Skip(1).ToList();
        var (high, low) = (HourCourse.Highest(ahead)!.Value, HourCourse.Lowest(ahead)!.Value);
        var up = high.Value > value && Number(high.Value) != Number(value);
        if (!up && (low.Value >= value || Number(low.Value) == Number(value)))
        {
            return null;
        }

        var to = up ? high : low;
        if (to.At == ahead[^1].At)
        {
            // [S-22360] The hours end before it turns: which way it goes is known, how far is not.
            return (up ? AirFactsStr.AirFacts_Say_Rising : AirFactsStr.AirFacts_Say_Falling).Text();
        }

        return AirWords.Peak(Number(to.Value), Widest, to.At, Today, down: !up);
    }

    // ---- pollen ------------------------------------------------------------------------------------------

    private FactCard Pollen(PollenType type, double grains)
    {
        var level = AirQualityRules.Level(type, grains);
        FactWords from = level < PollenLevel.Moderate
            ? AirFactsStr.AirFacts_Say_ModerateFrom.Format(("count", LocaleFormat.Integer(From(i => AirQualityRules.Level(type, i) >= PollenLevel.Moderate))))
            : AirFactsStr.AirFacts_Say_HighFrom.Format(("count", LocaleFormat.Integer(From(i => AirQualityRules.Level(type, i) >= PollenLevel.High))));
        return Grains(type, grains) with { Context = level == PollenLevel.High ? [] : [from] };
    }

    private FactCard Pollens(double grains)
    {
        var ranked = AirQualityRules.Pollen(Air);
        if (ranked.Count == 0)
        {
            // "None" is all there is to say.
            return Grains(PollenType.Grass, 0);
        }

        var worst = ranked[0].Type;
        var name = AirWords.Pollen(worst);
        return Grains(worst, grains) with
        {
            Context =
            [
                ranked.Count == 1
                    ? new(AirFactsStr.AirFacts_Say_Only.Format(("pollen", Inside(worst))), name)
                    : new(AirFactsStr.AirFacts_Say_Then.Format(("pollen", Inside(worst)), ("next", Inside(ranked[1].Type))), name),
            ],
        };
    }

    private FactCard Grains(PollenType type, double grains) => Stepped(FactLevels.Pollen(Said, type, grains), FactSegments.Pollen(type, grains), AirFactRules.Grains, grains);

    /// <summary>A pollen as it stands inside a sentence: "only grass".</summary>
    private static string Inside(PollenType type) => WeatherWords.Inside(Said, AirWords.Pollen(type));

    // ---- what they share ---------------------------------------------------------------------------------

    private DateOnly Today => AirAhead.On(TimeZoneInfo.ConvertTime(Now, Zone));

    /// <summary>The first whole number at which <paramref name="holds"/> says yes: where a level begins, read off the rule that has it.</summary>
    private static int From(Func<int, bool> holds) => Enumerable.Range(0, 1001).First(holds);

    /// <summary>[S-22404] The hours ahead on the kind's fixed scale, from 0 to <paramref name="top"/>, widened by whole <paramref name="step"/>s; it starts at the reading.</summary>
    private FactCourse? Course(IReadOnlyList<HourValue> points, double value, double top, double step)
    {
        var values = points.Count == 0 ? [] : FactHours.Of(Hours!.Hours, h => h.At, h => h.At <= Now && h.At > Now.AddHours(-1) ? value : AirFactRules.Hourly(Kind, h, Scale), Now, Span);
        if (values.Count == 0)
        {
            return null;
        }

        var (low, high) = FactCourse.Scale(values, 0, top, step);
        return new FactCourse(values, low, high);
    }
}
