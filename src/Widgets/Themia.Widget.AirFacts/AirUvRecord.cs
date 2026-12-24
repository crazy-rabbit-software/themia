using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;

namespace Themia.Widget.AirFacts;

/// <summary>
/// [S-22407] The UV index on the one card. It is the weather family's fact (<c>weatherUv</c>), so it is that one's reading, hours and days, and says
/// them in the same words: the two cards beside each other are one card twice in every box, which <c>AirUvTests</c> holds. Pure.
/// </summary>
/// <param name="Reading">The weather answer.</param>
/// <param name="Hours">The place's coming hours; null: not asked for, or not there.</param>
/// <param name="Now">The moment.</param>
/// <param name="Zone">The clock the times are said in.</param>
public sealed record AirUvRecord(CurrentWeather Reading, WeatherHours? Hours, DateTimeOffset Now, TimeZoneInfo Zone)
{
    /// <summary>When the reading was taken: its first day was that moment's today.</summary>
    public DateTimeOffset ReadAt { get; init; } = Now;

    /// <summary>The hours the graph covers, on a card under 560 wide and from there; the setting's ([S-21973]).</summary>
    public (int Card, int Wide) Span { get; init; } = (MetricHours.Weather.Automatic, MetricHours.Weather.Wide);

    /// <summary>Since when an old reading holds; null: it is a new one.</summary>
    public TimeOnly? Stale { get; init; }

    /// <summary>From here the index asks for sun cream, from there for shade (WHO).</summary>
    private const double Cream = 3, Shade = 8;

    /// <summary>The rows of days to come: a week with today.</summary>
    private const int Ahead = 6;

    /// <summary>The widest index a phrase holds the room of ([S-22410]).</summary>
    private const double Widest = 88;

    private static Locale Said => Strings.Current;

    private DateOnly Today => DateOnly.FromDateTime(At(Now).DateTime);

    private DateTimeOffset At(DateTimeOffset moment) => TimeZoneInfo.ConvertTime(moment, Zone);

    /// <summary>The held days from today on: an answer kept over midnight has lost its first ones.</summary>
    private IReadOnlyList<ForecastDay> Days => [.. Reading.Days.Skip(Math.Max(0, Today.DayNumber - DateOnly.FromDateTime(At(ReadAt).DateTime).DayNumber))];

    /// <summary>The record; null: the service sent no index.</summary>
    public FactCard? Card()
    {
        var days = Days;
        if ((Reading.UvIndex ?? days.FirstOrDefault()?.UvMax) is not { } now || !double.IsFinite(now))
        {
            return null;
        }

        var level = FactLevels.Uv(Said, now);
        var words = FactLevels.UvWords(Said);
        var clocked = Hours?.Hours.Select(h => h with { At = At(h.At) }).ToList() ?? [];

        // The day's highest is known only from hours that hold the day.
        List<HourValue> all = [.. clocked.Where(h => h.At > Now).Select(h => new HourValue(h.At, h.Uv ?? double.NaN))];
        List<HourValue> today = all.Count > 0 && AirAhead.On(all[^1].At) > Today ? [.. all.Where(h => AirAhead.On(h.At) == Today)] : [];
        var top = HourCourse.Highest(today) is { } most && Whole(most.Value) > Whole(now) ? most : (HourValue?)null;
        var peak = top is { } high ? Timed(at => AirFactsStr.AirFacts_Uv_UpAt.Format(("value", Number(high.Value)), ("time", at)), high.At,
                wide => AirFactsStr.AirFacts_Uv_UpAt.Format(("value", Number(Widest)), ("time", wide)),
                at => ValueAt(Number(high.Value), at), wide => ValueAt(Number(Widest), wide))
            : today.Count == 0 && days is [{ UvMax: { } max }, ..] && Whole(max) > Whole(now)
                ? new FactWords(AirFactsStr.AirFacts_Uv_UpToday.Format(("value", Number(max)))) { Held = [AirFactsStr.AirFacts_Uv_UpToday.Format(("value", Number(Widest)))] }
            : null;
        List<FactLine> rows = [.. days.Skip(1).Take(Ahead).Where(d => d.UvMax is not null).Select(DayRow)];
        if (top is { } peaked)
        {
            rows.Insert(0, new FactLine(new FactRow(AirFactsStr.AirFacts_Uv_HighestToday.Text(), [FactValue.Plain(ValueAt(Number(peaked.Value), AirWords.Time(Said, peaked.At)))])
                { Shorter = [AirFactsStr.AirFacts_Row_HighestShort.Text()] }) { Held = HeldTime.Widest(AirWords.WidestHours.Select(wide => ValueAt(Number(Widest), wide))) });
        }

        return new FactCard(FactClass.Live, AirWords.Names(AirFactKind.Uv, default), [FactFigure.Of(level.Word!, " " + Number(now)) with { Held = [.. words.Select(w => FactFigure.Of(w, " " + Number(Widest)))] }])
        {
            Tags = AirWords.Tags(AirFactKind.Uv, default),
            Kind = FigureKind.Text,
            ShortFigures = [FactFigure.Of(level.Word!) with { Held = [.. words.Select(w => FactFigure.Of(w))] }],
            Dot = FactFigure.Of(Number(now)) with { Held = [FactFigure.Of(Number(Widest))] },
            Level = new FactLevel(null, level.Colour),
            SmallPicture = FactSegments.Uv(Said, now),
            Context = peak is null ? [Dark(now) ?? Care(now, today)] : [Dark(now) ?? Care(now, today), peak],
            Rows = rows,
            Graph = Course(clocked, now, new FactLimit(Cream, words[(int)UvLevel.Moderate], Warns: true)),
            Awaits = Hours is null ? FactAwaits.Graph : FactAwaits.None,
            Ages = true,
            Stale = Stale,
        };
    }

    // ---- what to do ----------------------------------------------------------------------------------------

    /// <summary>[S-22407] Shade or cream until the index is under its level again, cream from the hour it reaches it, or nothing.</summary>
    private static FactWords Care(double index, IReadOnlyList<HourValue> hours)
    {
        FactWords Until(AirFactsStr until, AirFactsStr plain, double level)
            => HourCourse.When(hours, v => Whole(v) < level) is { } end
                ? Timed(at => until.Format(("time", at)), end, wide => until.Format(("time", wide)), _ => plain.Text(), _ => plain.Text())
                : new FactWords(plain.Text());
        return Whole(index) switch
        {
            >= Shade => Until(AirFactsStr.AirFacts_Uv_ShadeUntil, AirFactsStr.AirFacts_Uv_Shade, Shade),
            >= Cream => Until(AirFactsStr.AirFacts_Uv_CreamUntil, AirFactsStr.AirFacts_Uv_Cream, Cream),
            _ => HourCourse.When(hours, v => Whole(v) >= Cream) is { } start
                ? Timed(at => AirFactsStr.AirFacts_Uv_CreamFrom.Format(("time", at)), start, wide => AirFactsStr.AirFacts_Uv_CreamFrom.Format(("time", wide)))
                : new FactWords(AirFactsStr.AirFacts_Uv_None.Text(), AirFactsStr.AirFacts_Uv_NoneShort.Text()),
        };
    }

    /// <summary>Before sunrise and after sunset: when there is sun again.</summary>
    private FactWords? Dark(double index)
    {
        if (Whole(index) != 0 || Hours?.Daylight is not { Count: > 0 } light || light.Any(d => d.Rise <= Now && Now < d.Set) || light.All(d => d.Rise <= Now))
        {
            return null;
        }

        string Say(string time) => AirFactsStr.AirFacts_Uv_NoSun.Format(("time", time));
        return new FactWords(Say(LocaleFormat.Time(Said, TimeOnly.FromDateTime(At(light.First(d => d.Rise > Now).Rise).DateTime)))) { Held = [Say(HeldTime.Clock(Said))] };
    }

    // ---- words -----------------------------------------------------------------------------------------------

    /// <summary>A phrase with an hour in it, and a shorter one, each with the room of the widest hours.</summary>
    private static FactWords Timed(Func<string, string> say, DateTimeOffset at, Func<string, string> wide, Func<string, string>? brief = null, Func<string, string>? wideBrief = null)
    {
        var hour = AirWords.Time(Said, at);
        return new FactWords(say(hour), brief?.Invoke(hour) ?? string.Empty) { Held = [.. AirWords.WidestHours.Select(w => new FactWords(wide(w), wideBrief?.Invoke(w) ?? string.Empty))] };
    }

    private static string ValueAt(string value, string time) => AirFactsStr.AirFacts_Say_PeakAt.Format(("value", value), ("time", time));

    private static FactLine DayRow(ForecastDay day, int at)
    {
        var (date, today) = (day.Day, day.Day.AddDays(-1 - at));
        var most = Number(day.UvMax!.Value);
        return new FactLine(new FactRow(WeatherWords.Day(Said, date, today),
            [.. AirWords.Distinct([AirFactsStr.AirFacts_Uv_Level.Format(("level", FactLevels.Uv(Said, day.UvMax.Value).Word!), ("value", most)), AirFactsStr.AirFacts_Say_Up.Format(("value", most))]).Select(FactValue.Plain)])
        {
            Shorter = [WeatherWords.Day(Said, date, today, NameWidth.Short)],
        })
        {
            Keeps = true,
            Held = AirFactsStr.AirFacts_Say_Up.Format(("value", Number(Widest))),
            HeldNames = [at == 0 ? WeatherWords.Day(Said, date, today) : HeldTime.Weekday(Said), HeldTime.Weekday(Said, NameWidth.Short)],
        };
    }

    // ---- the graph -----------------------------------------------------------------------------------------

    /// <summary>[S-21973] The hours ahead on a scale of 0 to 8, widened by fours; now the figure on the card, but for an old one, which is not now's.</summary>
    private FactCourse? Course(IReadOnlyList<WeatherHour> hours, double now, FactLimit limit)
    {
        FactCourse? Of(int span)
        {
            var (values, words) = FactHours.Of(Said, hours, h => h.At, h => h.Uv, Now, span);
            if (values.Count < 3)
            {
                return null;
            }

            if (Stale is null)
            {
                values = [values[0], now, .. values.Skip(2)];
            }

            var (low, high) = FactCourse.Scale(values, 0, 8, 4);
            var peak = Enumerable.Range(1, values.Count - 1).Where(i => double.IsFinite(values[i])).DefaultIfEmpty(1).MaxBy(i => values[i]);
            return new FactCourse(values, low, high)
            {
                Now = AnswerSay.Now(Said),
                Hours = words,
                Limit = limit,
                Peaks = peak > 1 ? [new FactPeak(peak, Number(values[peak]))] : [],
            };
        }

        return Of(Span.Card) is not { } course ? null : Span.Wide == Span.Card ? course : course with { Longer = Of(Span.Wide) };
    }

    private static double Whole(double value) => Math.Round(value, MidpointRounding.AwayFromZero);

    private static string Number(double value) => AirFactRules.Number(Said, AirFactKind.Uv, value);
}
