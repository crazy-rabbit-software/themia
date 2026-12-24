using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Widget.WeatherNow;

/// <summary>[S-21192] The card's words and facts for every form of the answer frame. Pure.</summary>
public static class WeatherNowSheet
{
    /// <summary>The least the hours need under rows of facts: the temperatures' line, their figures and the rain.</summary>
    public const double GraphLeast = 78;

    /// <summary>The days in a column of their own.</summary>
    private const int DayRows = 5;

    /// <summary>From here a UV index is worth more than "low" ([S-15560]'s bands).</summary>
    private const double UvMiddling = 3;

    public static AnswerSheet Of(NowSky sky, string? stale)
    {
        ArgumentNullException.ThrowIfNull(sky);
        var locale = sky.Locale;
        var news = WeatherNowSay.News(sky);
        var (number, unit) = WeatherReport.TemperatureParts(sky.Reading.Temperature, sky.Unit);
        var degrees = WeatherReport.Degrees(sky.Reading.Temperature);
        var whole = $"{number} {unit}".TrimEnd();
        var said = WeatherReport.Describe(locale, sky.Reading.Code);
        var brief = WeatherWords.Brief(locale, sky.Reading.Code);
        var (feels, high, low) = (WeatherNowSay.Feels(sky), WeatherNowSay.High(sky), WeatherNowSay.Low(sky));
        var today = sky.Day(0);
        var old = stale is not null;
        var figure = AnswerText.Figure(number, " " + unit);

        // The figure alone, and over a narrow stack, goes down a step where it has to; in every other form it keeps the room of the coldest.
        var cold = WeatherReport.TemperatureParts(-88, sky.Unit).Number;
        var heldFigure = figure.Holding(AnswerText.Figure(cold, " " + unit));
        AnswerLine[] both = today is null ? [] : [AnswerLine.Caption(WeatherWords.HighLow(today))];
        var coldest = $"{cold} {unit}".TrimEnd();
        var line = Lines(sky, news, feels);

        // Every sentence keeps the room of the coldest reading, whatever today's is.
        AnswerText Said(string temperature, string coldest, string words) => ((AnswerText)Sentence(temperature, words)).Holding(Sentence(coldest, words));
        IEnumerable<AnswerLine> Kept(IEnumerable<AnswerLine> lines) => lines.Select(l => l with { Wordings = [.. l.Wordings.Select(w => Room(sky, news, w))] });
        string Sentence(string temperature, string words) => WeatherNowStr.WeatherNow_Answer.Format(locale, ("temperature", temperature), ("sky", WeatherWords.Inside(locale, words)));

        AnswerLine[] told = news.Short.Length > 0 ? [AnswerLine.Caption([.. Distinct(news.Full, news.Short).Select(w => Room(sky, news, w))]) with { Role = ColourRole.TextPrimary }] : [];

        return new AnswerSheet
        {
            Dot = [degrees],
            Tag = [figure, degrees],
            PairName = [heldFigure],
            PairValue = [.. (news.Wet ? Distinct(news.Pair, news.Short, news.Top) : Distinct(news.Pair, brief)).Select(w => Room(sky, news, AnswerText.In(w, ColourRole.TextPrimary, false)))],
            PairKeepsName = true,

            Stack = [(AnswerLine.Strong(heldFigure) with { Picture = true, Else = [degrees] }).Aged(old), .. Captions(news.Top), .. Kept(Captions(news.Under))],
            StackMore = [.. news.Under == feels ? [] : Kept(Captions(feels))],
            TwoLines = [(AnswerLine.Strong(heldFigure) with { Picture = true }).Aged(old), .. Captions(ColourRole.TextPrimary, news.Wet ? news.Short : brief), .. news.Wet ? [] : Kept(Captions(feels))],
            Tile =
            [
                (AnswerLine.Title(heldFigure) with { Picture = true }).Aged(old),
                AnswerLine.Strong(said) with { Else = [brief] },
                .. news.Wet ? [.. told, .. Kept(Captions(feels))] : (AnswerLine[])[.. Kept(Captions(feels)), .. told],
            ],
            // The narrowest column holds "Low 6°" but not "High 13°": the two stand in one line, as everywhere.
            Rowed = both,

            // The unit stays in every wording: the sky is said shorter, then goes.
            Answer = [Said(whole, coldest, said)],
            AnswerElse = [Said(whole, coldest, brief), ((AnswerText)whole).Holding(coldest), ((AnswerText)degrees).Holding(WeatherWords.Coldest)],
            Line = line,
            LineWhole = line.Count == 4 ? [line[1], line[^1]] : [.. line.TakeLast(1)],
            StripKeepsAnswer = !news.Wet,

            // How it feels goes from the line where its row stands under it.
            LineOver = rows => news.Full.Length > 0 && rows.Any(r => r.Name == WeatherNowStr.WeatherNow_FeelsLike.Text(locale)) ? Lines(sky, news, string.Empty) : line,
            Figure = high.Length > 0 ? ((AnswerText)high).HoldingFor(WeatherReport.Degrees(today?.High), WeatherWords.Coldest) : null,
            FigureLine = low.Length > 0 ? ((AnswerText)low).HoldingFor(WeatherReport.Degrees(today?.Low), WeatherWords.Coldest) : null,
            QuietFigure = true,
            StripFigure = today is null ? null : WeatherWords.HeldHighLow(today),
            NoStripFigure = today is null,
            Picture = true,
            Graph = WeatherNowHours.Draws(sky),
            GraphLeast = GraphLeast,
            Facts = columns => Facts(sky, columns),
            FigureFacts = today is null ? [] : [new FactRow(Strings.Get(locale, Str.Common_Today), WeatherWords.HighLowFact(today))],
            Stale = stale,
        };
    }

    /// <summary>What the pointer reads of a card too small for its words.</summary>
    public static string Tooltip(AnswerSheet sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        string?[] lines = [sheet.Answer[0].Words, sheet.Line.Count > 0 ? sheet.Line[0].Words : null, sheet.Stale];
        return string.Join("\n", lines.Where(l => !string.IsNullOrEmpty(l)));
    }

    /// <summary>The room a wording of the news and of how it feels keeps: any hour, the coldest reading.</summary>
    private static AnswerText Room(NowSky sky, NowNews news, AnswerText text)
        => WeatherWords.AtAnyHour(sky.Locale, text, news.Hour).HoldingFor(WeatherReport.Degrees(sky.Reading.FeelsLike), WeatherWords.Coldest);

    /// <summary>The line under the sentence: the news primary, how it feels after it.</summary>
    private static IReadOnlyList<AnswerText> Lines(NowSky sky, NowNews news, string feels)
    {
        var locale = sky.Locale;
        AnswerText Kept(AnswerText text) => Room(sky, news, text);
        if (news.Full.Length == 0)
        {
            return feels.Length > 0 ? [Kept(feels)] : [];
        }

        AnswerText Both(string said) => AnswerText.Marked(WeatherNowStr.WeatherNow_Line.Format(locale, ("news", said), ("feels", WeatherWords.Inside(locale, feels))), said);
        var full = AnswerText.In(news.Full, ColourRole.TextPrimary);
        var brief = AnswerText.In(news.Short, ColourRole.TextPrimary);
        return [.. (feels.Length > 0 ? new[] { Both(news.Full), Both(news.Short), full, brief } : [full, brief]).Select(Kept)];
    }

    private static IEnumerable<string> Distinct(params string[] words) => words.Where(w => w.Length > 0).Distinct(StringComparer.Ordinal);

    private static IEnumerable<AnswerLine> Captions(params string[] words) => Captions(ColourRole.TextSecondary, words);

    private static IEnumerable<AnswerLine> Captions(ColourRole role, params string[] words)
        => words.Where(w => w.Length > 0).Select(w => AnswerLine.Caption(w) with { Role = role });

    // ---- the facts --------------------------------------------------------------------------------------

    /// <summary>[S-21193] The facts under the answer: what comes after today first, then today's; none tells what the news over them tells.</summary>
    public static IReadOnlyList<IReadOnlyList<FactRow>> Facts(NowSky sky, int columns)
    {
        ArgumentNullException.ThrowIfNull(sky);
        var news = WeatherNowSay.News(sky);
        IReadOnlyList<FactRow> days = [.. Enumerable.Range(1, DayRows).Select(i => Day(sky, i, news.Tells)).OfType<FactRow>()];
        FactRow?[][] standing = columns switch
        {
            1 => [[days.Count > 0 ? days[0] : null, .. Today()]],
            _ => [[.. Today()], [.. days]],
        };
        return [.. standing.Select(column => (IReadOnlyList<FactRow>)[.. column.OfType<FactRow>()]).Where(column => column.Count > 0)];

        // With no news the line itself is how it feels.
        FactRow?[] Today() => [Wind(sky, news.Tells), Rain(sky, news.Tells), Uv(sky), Sun(sky), news.Full.Length > 0 ? Feels(sky) : null];
    }

    private static FactRow? Day(NowSky sky, int ahead, NowTopic told)
    {
        if (sky.Day(ahead) is not { } day)
        {
            return null;
        }

        var locale = sky.Locale;
        var said = WeatherReport.Describe(locale, day.Code);
        var name = WeatherWords.Day(locale, day.Day, sky.Today);
        if (ahead > 1 || told == NowTopic.Tomorrow || WeatherNowSay.Warmer(sky) is not { } by || by == 0)
        {
            return new FactRow(name, WeatherWords.HighLowFact(day, said), WeatherWords.HighLowFact(day, WeatherWords.Brief(locale, day.Code)), WeatherWords.HighLowFact(day));
        }

        var change = (by < 0 ? WeatherNowStr.WeatherNow_Colder : WeatherNowStr.WeatherNow_Warmer).Format(locale, ("degrees", WeatherReport.Degrees(Math.Abs(by))));
        var both = WeatherNowStr.WeatherNow_SkyChange.Format(locale, ("sky", said), ("change", change));
        return new FactRow(name, WeatherWords.HighLowFact(day, both), WeatherWords.HighLowFact(day, change), WeatherWords.HighLowFact(day));
    }

    private static FactRow? Wind(NowSky sky, NowTopic told)
    {
        var (locale, reading) = (sky.Locale, sky.Reading);
        if (reading.WindKilometresPerHour is null)
        {
            return null;
        }

        var (from, speed) = (WeatherReport.WindFrom(locale, reading.WindKilometresPerHour, reading.WindDirection), WeatherReport.Wind(reading.WindKilometresPerHour));
        var later = WeatherNowSay.StrongestGust(sky);
        var gust = later?.Gusts ?? reading.WindGusts;
        List<FactValue> values = [];
        if (told != NowTopic.Gust && gust is { } strongest && strongest > reading.WindKilometresPerHour)
        {
            var most = WeatherReport.Uv(strongest);
            if (later is not null)
            {
                values.Add(FactValue.Plain(WeatherNowStr.WeatherNow_WindGustsAt.Format(locale, ("wind", from), ("gusts", most), ("time", LocaleFormat.HourSaid(locale, sky.At(later.At).Hour)))));
            }

            values.Add(FactValue.Plain(WeatherNowStr.WeatherNow_WindGusts.Format(locale, ("wind", from), ("gusts", most))));
            values.Add(FactValue.Plain(WeatherNowStr.WeatherNow_WindGusts.Format(locale, ("wind", speed), ("gusts", most))));
        }

        values.Add(FactValue.Plain(from));
        return new FactRow(WeatherNowStr.WeatherNow_Wind.Text(locale), values);
    }

    private static FactRow? Rain(NowSky sky, NowTopic told)
        => sky.Day(0) is { Precipitation: not null } today
            ? new FactRow(
                (WeatherReport.Look(today.Code) == WeatherLook.Snow ? WeatherNowStr.WeatherNow_SnowToday : WeatherNowStr.WeatherNow_RainToday).Text(sky.Locale),
                [.. WeatherWords.AmountChance(sky.Locale, today.Precipitation, told == NowTopic.Chance ? null : today.PrecipitationChance).Select(FactValue.Plain)])
            : null;

    private static FactRow? Uv(NowSky sky)
    {
        if (sky.Day(0) is not { UvMax: { } most })
        {
            return null;
        }

        var index = WeatherReport.Uv(most);
        var values = most < UvMiddling
            ? new[] { WeatherNowStr.WeatherNow_UvLowDay.Format(sky.Locale, ("index", index)), WeatherNowStr.WeatherNow_UvLow.Format(sky.Locale, ("index", index)), index }
            : WeatherNowSay.Rest(sky).Where(h => h.Uv is not null).MaxBy(h => h.Uv) is { Uv: >= UvMiddling } peak
                ? [WeatherNowStr.WeatherNow_UvAt.Format(sky.Locale, ("index", WeatherReport.Uv(peak.Uv)), ("time", LocaleFormat.HourSaid(sky.Locale, sky.At(peak.At).Hour))), index]
                : [index];
        return new FactRow(WeatherNowStr.WeatherNow_Uv.Text(sky.Locale), [.. values.Select(FactValue.Plain)]);
    }

    /// <summary>The sun's next edge: today's sunrise before it, today's sunset, then tomorrow's sunrise.</summary>
    private static FactRow? Sun(NowSky sky)
    {
        var now = TimeOnly.FromDateTime(sky.Local);
        var (today, next) = (sky.Day(0), sky.Day(1));
        var (sets, at) = today?.Sunrise is { } rise && now < rise ? (false, rise)
            : today?.Sunset is { } set && now < set ? (true, set)
            : (false, next?.Sunrise);
        return at is { } time
            ? new FactRow((sets ? WeatherNowStr.WeatherNow_Sunset : WeatherNowStr.WeatherNow_Sunrise).Text(sky.Locale), FactValue.Plain(LocaleFormat.Time(sky.Locale, time)))
            : null;
    }

    private static FactRow? Feels(NowSky sky)
    {
        if (sky.Reading.FeelsLike is not { } feels)
        {
            return null;
        }

        var now = WeatherReport.Degrees(feels);
        List<FactValue> values = [];
        if (WeatherNowSay.Rest(sky).Where(h => h.FeelsLike is not null).MaxBy(h => h.FeelsLike) is { } peak
            && WeatherReport.Degrees(WeatherWords.In(sky.Unit, peak.FeelsLike)) is var later && later != now && WeatherWords.In(sky.Unit, peak.FeelsLike) > feels)
        {
            values.Add(FactValue.Plain(WeatherNowStr.WeatherNow_FeelsLater.Format(sky.Locale, ("now", now), ("later", later), ("time", LocaleFormat.HourSaid(sky.Locale, sky.At(peak.At).Hour)))));
        }

        values.Add(FactValue.Plain(now));
        return new FactRow(WeatherNowStr.WeatherNow_FeelsLike.Text(sky.Locale), values);
    }
}
