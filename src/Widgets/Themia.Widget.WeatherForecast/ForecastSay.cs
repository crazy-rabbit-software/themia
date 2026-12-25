using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.WeatherForecast;

/// <summary>[S-21210] What the card is told: the held days from today on, in order, today's date and the language.</summary>
public sealed record ForecastWeek(IReadOnlyList<ForecastDay> Days, DateOnly Today, Locale Locale)
{
    /// <summary>The held days of an answer: the ones gone by since it was read are no forecast.</summary>
    public static ForecastWeek Of(IReadOnlyList<ForecastDay>? days, DateOnly today, Locale locale)
        => new([.. (days ?? []).Where(d => d.Day >= today).OrderBy(d => d.Day)], today, locale);
}

/// <summary>A run of days, by their place in the week.</summary>
public readonly record struct ForecastRun(int First, int Last)
{
    public int Count => Last - First + 1;
}

/// <summary>
/// [S-21210] The title bar's sentence, and the line its tooltip adds: which days are good, when does it rain. By the group's one rule of a wet day
/// (<see cref="WeatherWords.IsWet(ForecastDay)"/>); a day whose rain is not known is neither wet nor dry. Pure.
/// </summary>
public static class ForecastSay
{
    /// <summary>A dry run worth the sentence: this long, starting at most this many days from today.</summary>
    public const int RunLeast = 2, StartsWithin = 2;

    /// <summary>From this many dry days on it is "all week".</summary>
    public const int WholeWeek = 7;

    private static bool Known(ForecastDay day) => day.Precipitation is not null || day.PrecipitationChance is not null;

    private static bool Dry(ForecastDay day) => Known(day) && !WeatherWords.IsWet(day);

    /// <summary>The longest dry run that starts soon, the first of equals; null: none.</summary>
    public static ForecastRun? DryRun(ForecastWeek week)
    {
        ArgumentNullException.ThrowIfNull(week);
        ForecastRun? best = null;
        for (var i = 0; i < week.Days.Count; i++)
        {
            if (!Dry(week.Days[i]))
            {
                continue;
            }

            var run = Run(week, i, Dry);
            if (run.Count >= RunLeast && run.Count > (best?.Count ?? 0) && week.Days[i].Day.DayNumber - week.Today.DayNumber <= StartsWithin)
            {
                best = run;
            }

            i = run.Last;
        }

        return best;
    }

    /// <summary>The days in a row from <paramref name="first"/> on that <paramref name="are"/> alike; a missing date ends it.</summary>
    private static ForecastRun Run(ForecastWeek week, int first, Func<ForecastDay, bool> are)
    {
        var last = first;
        while (last + 1 < week.Days.Count && are(week.Days[last + 1]) && week.Days[last + 1].Day == week.Days[last].Day.AddDays(1))
        {
            last++;
        }

        return new ForecastRun(first, last);
    }

    /// <summary>The sentence, longest first; its last wordings name the day short.</summary>
    public static IReadOnlyList<string> Answer(ForecastWeek week)
    {
        ArgumentNullException.ThrowIfNull(week);
        var (days, locale) = (week.Days, week.Locale);
        if (!days.Any(Known))
        {
            return days.Count == 0 ? [] : [WeatherReport.Describe(locale, days[0].Code)];
        }

        if (DryRun(week) is not { } run)
        {
            return days.FirstOrDefault(Dry) is not { } dry
                ? [WeatherForecastStr.Forecast_EveryDay.Format(locale, ("rain", Word(locale, days)))]
                : dry.Day == week.Today ? [WeatherForecastStr.Forecast_DryToday.Text(locale)]
                : Named(week, dry.Day, d => WeatherForecastStr.Forecast_StaysDry.Format(locale, ("day", d)));
        }

        var (from, to) = (days[run.First].Day, days[run.Last].Day);
        var ahead = from.DayNumber - week.Today.DayNumber;
        var on = run.Last == days.Count - 1;
        if (ahead == 0)
        {
            return on && run.Count >= WholeWeek
                ? [WeatherForecastStr.Forecast_DryWeek.Text(locale)]
                : to == week.Today ? [WeatherForecastStr.Forecast_DryToday.Text(locale)]
                : to == week.Today.AddDays(1) ? [WeatherForecastStr.Forecast_DryTodayTomorrow.Text(locale), WeatherForecastStr.Forecast_DryToday.Text(locale)]
                : [.. Named(week, to, d => WeatherForecastStr.Forecast_DryTodayTo.Format(locale, ("day", d))), WeatherForecastStr.Forecast_DryToday.Text(locale)];
        }

        IReadOnlyList<string> since = ahead == 1
            ? [WeatherForecastStr.Forecast_DryFromTomorrow.Text(locale), WeatherForecastStr.Forecast_DryFrom.Format(locale, ("day", Day(week, from, NameWidth.Short)))]
            : Named(week, from, d => WeatherForecastStr.Forecast_DryFrom.Format(locale, ("day", d)));
        return on ? since :
        [
            ahead == 1
                ? WeatherForecastStr.Forecast_DryTomorrowTo.Format(locale, ("day", Day(week, to)))
                : WeatherForecastStr.Forecast_DrySpan.Format(locale, ("from", Day(week, from)), ("to", Day(week, to))),
            .. since,
        ];
    }

    /// <summary>The tooltip's second line: the wet days, today's always named first where it is wet; longest first.</summary>
    public static IReadOnlyList<string> Line(ForecastWeek week)
    {
        ArgumentNullException.ThrowIfNull(week);
        var (days, locale) = (week.Days, week.Locale);
        var known = days.Where(Known).ToList();
        if (known.Count == 0)
        {
            return days.Count == 0 ? [] : [WeatherWords.HighLow(days[0]).Words];
        }

        var wet = Enumerable.Range(0, days.Count).Where(i => WeatherWords.IsWet(days[i])).ToList();
        if (wet.Count == 0)
        {
            return [WeatherForecastStr.Forecast_NoRain.Text(locale)];
        }

        if (wet.Count == known.Count && known.Count > 1 && known.All(d => d.Precipitation is not null))
        {
            var least = known.MinBy(d => d.Precipitation)!.Day;
            var falls = ("rain", WeatherWords.Inside(locale, Word(locale, known)));
            return least == week.Today ? [WeatherForecastStr.Forecast_LeastToday.Format(locale, falls)]
                : least == week.Today.AddDays(1) ? [WeatherForecastStr.Forecast_LeastTomorrow.Format(locale, falls)]
                : Named(week, least, d => WeatherForecastStr.Forecast_Least.Format(locale, falls, ("day", d)));
        }

        if (days[wet[0]].Day != week.Today)
        {
            var first = days[wet[0]];
            var rains = ("rain", Word(locale, [first]));
            return first.Day == week.Today.AddDays(1)
                ? [WeatherForecastStr.Forecast_Tomorrow.Format(locale, rains)]
                : [WeatherForecastStr.Forecast_OnDay.Format(locale, rains, ("day", Day(week, first.Day))), .. Named(week, first.Day, d => WeatherForecastStr.Forecast_Brief.Format(locale, rains, ("day", d)))];
        }

        var now = Run(week, wet[0], WeatherWords.IsWet);
        var again = wet.FirstOrDefault(i => i > now.Last, -1);
        var rain = ("rain", Word(locale, again < 0 ? days.Take(now.Count) : [.. days.Take(now.Count), days[again]]));
        if (now.Count == 2)
        {
            // Rain that comes back is said over "today and tomorrow", with the day's name.
            return [.. again < 0 ? [] : (string[])[WeatherForecastStr.Forecast_UntilAgain.Format(locale, rain, ("day", LocaleFormat.WeekdayName(locale, days[now.Last].Day.DayOfWeek, NameWidth.Wide)), ("next", Day(week, days[again].Day)))],
                WeatherForecastStr.Forecast_TodayTomorrow.Format(locale, rain), WeatherForecastStr.Forecast_Today.Format(locale, rain)];
        }

        if (now.Count > 2)
        {
            var until = Named(week, days[now.Last].Day, d => WeatherForecastStr.Forecast_Until.Format(locale, rain, ("day", d)));
            return again < 0 ? until : [WeatherForecastStr.Forecast_UntilAgain.Format(locale, rain, ("day", Day(week, days[now.Last].Day)), ("next", Day(week, days[again].Day))), .. until];
        }

        return again < 0
            ? [WeatherForecastStr.Forecast_Today.Format(locale, rain)]
            :
            [
                WeatherForecastStr.Forecast_TodayAgain.Format(locale, rain, ("day", Day(week, days[again].Day))),
                WeatherForecastStr.Forecast_Again.Format(locale, rain, ("day", Day(week, days[again].Day))),
                .. Named(week, days[again].Day, d => WeatherForecastStr.Forecast_Brief.Format(locale, rain, ("day", d))),
            ];
    }

    /// <summary>The first day's own words: "Light rain, 75%", "Rain, 75%", "Overcast".</summary>
    public static IReadOnlyList<string> Now(ForecastWeek week)
    {
        ArgumentNullException.ThrowIfNull(week);
        var (day, locale) = (week.Days[0], week.Locale);
        var (said, brief) = (WeatherReport.Describe(locale, day.Code), WeatherWords.Brief(locale, day.Code));
        var chance = WeatherWords.IsWet(day) ? WeatherReport.Chance(locale, day.PrecipitationChance) : string.Empty;
        string With(string sky) => WeatherForecastStr.Forecast_Now.Format(locale, ("sky", sky), ("chance", chance));
        return [.. (chance.Length > 0 ? new[] { With(said), With(brief), brief } : [said, brief]).Distinct(StringComparer.Ordinal)];
    }

    /// <summary>"Rain", or "Snow" where every day named is one of snow.</summary>
    private static string Word(Locale locale, IEnumerable<ForecastDay> days)
        => (days.All(d => WeatherReport.Look(d.Code) == WeatherLook.Snow) ? WeatherForecastStr.Forecast_Snow : WeatherForecastStr.Forecast_Rain).Text(locale);

    private static string Day(ForecastWeek week, DateOnly day, NameWidth width = NameWidth.Wide) => WeatherWords.Day(week.Locale, day, week.Today, width);

    /// <summary>A wording with the day whole, then short.</summary>
    private static IReadOnlyList<string> Named(ForecastWeek week, DateOnly day, Func<string, string> say)
        => [.. new[] { Day(week, day), Day(week, day, NameWidth.Short) }.Select(say).Distinct(StringComparer.Ordinal)];
}

/// <summary>[S-21210] [S-21211] What the title bar says, and the forecast's sheet of today alone for the answer frame. Pure.</summary>
public static class ForecastSheet
{
    /// <summary>[S-21210] The sentence as the title bar says it at its end, longest first; quiet, as a list's phrase is.</summary>
    public static IReadOnlyList<IReadOnlyList<MeterRun>> Bar(ForecastWeek week)
        => [.. ForecastSay.Answer(week).Select(words => (IReadOnlyList<MeterRun>)[new MeterRun(words, MeterStep.Caption, ColourRole.TextSecondary)])];

    /// <summary>[S-21211] Today alone, for a card with no room for days, the same in every style.</summary>
    public static AnswerSheet Small(ForecastWeek week, string? stale)
    {
        ArgumentNullException.ThrowIfNull(week);
        var (day, old) = (week.Days[0], stale is not null);
        var name = WeatherWords.Day(week.Locale, day.Day, week.Today, NameWidth.Short);
        var both = WeatherWords.HighLow(day);
        var now = Texts(week, ForecastSay.Now(week));
        var next = Texts(week, ForecastSay.Answer(week));
        return new AnswerSheet
        {
            Tag = [both, WeatherReport.Degrees(day.High)],
            PairName = [name],
            PairValue = [both],
            Stack = [AnswerLine.Pictured, AnswerLine.Caption(name), new AnswerLine([both, WeatherReport.Degrees(day.High)], AnswerType.CaptionStrong).Aged(old)],
            TwoLines = [AnswerLine.Caption(name) with { Picture = true }, AnswerLine.Strong(both).Aged(old)],
            Tile = [AnswerLine.Caption(name) with { Picture = true }, AnswerLine.Title(both).Aged(old), AnswerLine.Caption(now) with { Role = ColourRole.TextPrimary }, AnswerLine.Caption(next)],

            // Its chance outranks the line beside it: the bare sky is the last resort.
            Answer = [.. now.Take(Math.Max(1, now.Count - 1))],
            AnswerElse = now,
            Line = next,
            Figure = WeatherWords.HeldHighLow(day),
            FigureLine = name,
            Picture = true,
            Stale = stale,
        };
    }

    /// <summary>What the pointer reads of the card: the sentence, the wet days, how old it is.</summary>
    public static string Tooltip(ForecastWeek week, string? stale)
        => string.Join("\n", new[] { ForecastSay.Answer(week).FirstOrDefault(), ForecastSay.Line(week).FirstOrDefault(), stale }.Where(l => !string.IsNullOrEmpty(l)));

    /// <summary>A day in words, its tooltip: its date, its sky, its rain, its strongest wind.</summary>
    public static string Describe(ForecastDay day, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(day);
        string[] parts =
        [
            LocaleFormat.Date(locale, day.Day, DateStyle.WeekdayMonthDayShort),
            WeatherReport.Describe(locale, day.Code),
            WeatherWords.IsWet(day) ? WeatherWords.AmountChance(locale, day.Precipitation, day.PrecipitationChance)[0] : string.Empty,
            day.WindMax is null ? string.Empty : WeatherReport.Wind(day.WindMax),
        ];
        return string.Join(" · ", parts.Where(p => p.Length > 0));
    }

    /// <summary>[S-20416] The days the rolled-up bar shows the skies of: from today on, one with no sky left out.</summary>
    public static IReadOnlyList<ForecastDay> Overview(ForecastWeek week)
    {
        ArgumentNullException.ThrowIfNull(week);
        return [.. week.Days.Where(d => d.Code is not null).Take(Skies)];
    }

    /// <summary>The skies a rolled-up bar shows.</summary>
    private const int Skies = 5;

    /// <summary>The wordings, each with the room of the longest weekdays held for the days it names.</summary>
    private static IReadOnlyList<AnswerText> Texts(ForecastWeek week, IReadOnlyList<string> words)
        => [.. words.Select(w => week.Days.Aggregate((AnswerText)w, (text, day) => day.Day == week.Today ? text : WeatherWords.OnAnyDay(week.Locale, text, day.Day, week.Today)))];
}
