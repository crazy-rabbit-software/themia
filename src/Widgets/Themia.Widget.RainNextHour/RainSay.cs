using Themia.Core.Localization;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Widget.RainNextHour;

/// <summary>[S-21200] What the card is told: the window of quarters from now, the held days, today's date, the clock it is read by.</summary>
public sealed record RainSky(RainOutlook Outlook, IReadOnlyList<ForecastDay> Days, DateOnly Today, TimeZoneInfo Zone, Locale Locale)
{
    /// <summary>The place's clock at <paramref name="moment"/>.</summary>
    public TimeOnly At(DateTimeOffset moment) => TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, Zone).DateTime);

    /// <summary>The wet days after today, by the group's one rule (<see cref="WeatherWords.IsWet(ForecastDay)"/>).</summary>
    public IReadOnlyList<ForecastDay> WetDays { get; } = [.. Days.Where(d => d.Day > Today && WeatherWords.IsWet(d))];
}

/// <summary>A run of wet quarters in the window: its first and its last, the rain in it, and whether its end is known: in the window, or with it.</summary>
public readonly record struct RainRun(int First, int Last, double Millimetres, bool Ends);

/// <summary>
/// [S-21200]..[S-21202] What the rain card says: will I get wet if I go now. Its sentence, the wordings of every form and its facts, from the
/// window's quarters and the held days. Pure.
/// </summary>
public static class RainSay
{
    /// <summary>The small bars at a row's end and at a tile's foot.</summary>
    public const double MarkWidth = 88, MarkHeight = 32, FootHeight = 16;

    /// <summary>[S-21203] The height of a dry window's dashes, no more in a higher card: they say one thing.</summary>
    public const double DryGraph = 44;

    /// <summary>[S-21201] The rain a wording keeps the room of: a tenth is written under ten only.</summary>
    private static string MostRain(Locale locale) => HeldTime.Widest([WeatherWords.Millimetres(locale, 8.8), WeatherWords.Millimetres(locale, 88)]);

    /// <summary>The first run of wet quarters; null: the window is dry.</summary>
    public static RainRun? Run(RainOutlook outlook)
    {
        ArgumentNullException.ThrowIfNull(outlook);
        var steps = outlook.Steps;
        var first = 0;
        while (first < steps.Count && !RainRules.IsWet(steps[first].Millimetres))
        {
            first++;
        }

        if (first == steps.Count)
        {
            return null;
        }

        var last = first;
        while (last + 1 < steps.Count && RainRules.IsWet(steps[last + 1].Millimetres))
        {
            last++;
        }

        return new RainRun(first, last, Math.Round(steps.Skip(first).Take(last - first + 1).Sum(s => s.Millimetres), 1), last + 1 < steps.Count || outlook.DryAfter);
    }

    /// <summary>Whether it rains again in the window after <paramref name="run"/>.</summary>
    private static int Again(RainOutlook outlook, RainRun run)
    {
        for (var i = run.Last + 1; i < outlook.Steps.Count; i++)
        {
            if (RainRules.IsWet(outlook.Steps[i].Millimetres))
            {
                return i;
            }
        }

        return -1;
    }

    public static string Word(Locale locale, RainIntensity intensity) => (intensity switch
    {
        RainIntensity.Heavy => RainNextHourStr.Rain_Heavy,
        RainIntensity.Moderate => RainNextHourStr.Rain_Moderate,
        _ => RainNextHourStr.Rain_Light,
    }).Text(locale);

    /// <summary>The card's sheet; <paramref name="stale"/>: since when an old nowcast holds.</summary>
    public static AnswerSheet Sheet(RainSky sky, string? stale)
    {
        ArgumentNullException.ThrowIfNull(sky);
        if (sky.Outlook.Headline == RainHeadline.Outdated)
        {
            return AnswerSheet.Nothing([RainNextHourStr.Rain_Word.Text(sky.Locale)], [RainNextHourStr.Online_Rain_Outdated.Text(sky.Locale)]) with { Stale = stale };
        }

        var sheet = sky.Outlook.Headline switch
        {
            RainHeadline.StartsIn => Coming(sky, stale is not null),
            RainHeadline.StopsIn => Raining(sky, stale is not null),
            RainHeadline.Continues => Lasting(sky, stale is not null),
            _ => Dry(sky, stale is not null),
        };
        return sheet.Holding(text => Held(sky, text)) with
        {
            RowMark = (MarkWidth, MarkHeight),
            TileFoot = FootHeight,
            Graph = true,
            Facts = columns => Facts(sky, columns),
            Stale = stale,
        };
    }

    /// <summary>
    /// [S-21201] The room each wording keeps, whatever falls and when: every step of the sentence's span, the widest times, the longest word for how hard,
    /// the most rain, a sure chance, the longest weekday.
    /// </summary>
    private static AnswerText Held(RainSky sky, AnswerText text)
    {
        var (locale, outlook) = (sky.Locale, sky.Outlook);
        string Span(int minutes) => Formatting.Duration(locale, TimeSpan.FromMinutes(minutes));
        text = text.HoldingFor(Span(outlook.Minutes), HeldTime.Widest([Span(45), Span(105)]))
            .HoldingFor(WeatherReport.Chance(locale, outlook.Chance), WeatherReport.Chance(locale, 100));
        if (Run(outlook) is { } run)
        {
            string At(DateTimeOffset moment) => Clock(locale, sky.At(moment));
            var again = Again(outlook, run);
            foreach (var time in new[] { At(outlook.Steps[run.First].Start), At(outlook.Steps[run.Last].End), again < 0 ? string.Empty : At(outlook.Steps[again].Start) }.Distinct(StringComparer.Ordinal))
            {
                text = text.HoldingFor(time, HeldTime.Clock(locale));
            }

            text = text.HoldingFor(WeatherWords.Millimetres(locale, run.Millimetres), MostRain(locale));
            var words = Enum.GetValues<RainIntensity>().Select(i => Word(locale, i)).ToList();
            text = text.HoldingFor(words.Find(w => text.Words.Contains(w, StringComparison.Ordinal)) ?? string.Empty, HeldTime.Widest(words));
        }

        return sky.WetDays.Count == 0 ? text : WeatherWords.OnAnyDay(locale, text, sky.WetDays[0].Day, sky.Today);
    }

    /// <summary>[S-21878] A clock time as the group writes it: a full hour "11 AM", any other "11:30 AM".</summary>
    public static string Clock(Locale locale, TimeOnly at) => at.Minute == 0 ? LocaleFormat.HourSaid(locale, at.Hour) : LocaleFormat.Time(locale, at);

    /// <summary>What the pointer reads of a card too small for its words.</summary>
    public static string Tooltip(AnswerSheet sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        string?[] lines = [sheet.Answer[0].Words, sheet.Line.Count > 0 ? sheet.Line[0].Words : null, sheet.Stale];
        return string.Join("\n", lines.Where(l => !string.IsNullOrEmpty(l)));
    }

    // ---- the four answers -------------------------------------------------------------------------------

    private static (string Number, string Whole) Minutes(RainSky sky)
    {
        var number = LocaleFormat.Integer(sky.Locale, sky.Outlook.Minutes);
        return (number, Formatting.Duration(sky.Locale, TimeSpan.FromMinutes(sky.Outlook.Minutes)));
    }

    /// <summary>"15m" as a figure, its unit quiet, wherever the language puts the number.</summary>
    private static AnswerText Quiet(string whole, string number)
    {
        var at = whole.IndexOf(number, StringComparison.Ordinal);
        return at < 0 ? whole : new AnswerText(
            new AnswerRun(whole[..at], ColourRole.TextSecondary, false),
            new AnswerRun(number, ColourRole.TextPrimary, true),
            new AnswerRun(whole[(at + number.Length)..], ColourRole.TextSecondary, false));
    }

    private static AnswerSheet Coming(RainSky sky, bool old)
    {
        var (locale, run) = (sky.Locale, Run(sky.Outlook)!.Value);
        var (number, whole) = Minutes(sky);
        var word = Word(locale, Peak(sky, run));
        var amount = WeatherWords.Millimetres(locale, run.Millimetres);
        var steps = sky.Outlook.Steps;
        var end = Clock(locale, sky.At(steps[run.Last].End));
        var until = RainNextHourStr.Rain_Until.Format(locale, ("time", end));
        var on = RainNextHourStr.Rain_NoEnd.Text(locale);
        IReadOnlyList<AnswerText> brief = run.Ends
            ? [RainNextHourStr.Rain_WordAmountUntil.Format(locale, ("word", word), ("amount", amount), ("time", end)), RainNextHourStr.Rain_WordUntil.Format(locale, ("word", word), ("time", end)), RainNextHourStr.Rain_AmountUntil.Format(locale, ("amount", amount), ("time", end)), until]
            : [RainNextHourStr.Rain_WordAmount.Format(locale, ("word", word), ("amount", amount)), word];
        return Wet(sky, run) with
        {
            Dot = [number],
            Tag = [Quiet(whole, number), number],
            PairName = [RainNextHourStr.Rain_Word.Text(locale)],
            PairValue = [whole],
            Stack = [AnswerLine.Caption(RainNextHourStr.Rain_In.Text(locale)), AnswerLine.Strong(whole).Aged(old)],
            StackMore = run.Ends
                ? [AnswerLine.Caption(word), AnswerLine.Caption(RainNextHourStr.Rain_UntilWord.Text(locale)) with { Refers = true }, AnswerLine.Caption(end) with { Refers = true }]
                : [AnswerLine.Caption(word)],
            Tile = [AnswerLine.Caption(RainNextHourStr.Rain_In.Text(locale)), AnswerLine.Title(Quiet(whole, number)).Aged(old), .. run.Ends ? [AnswerLine.Caption(until, RainNextHourStr.Rain_To.Format(locale, ("time", end)))] : Array.Empty<AnswerLine>(), AnswerLine.Caption(word)],
            Answer = [RainNextHourStr.Rain_InSpan.Format(locale, ("span", whole))],
            Line = run.Ends
                ?
                [
                    RainNextHourStr.Rain_Span.Format(locale, ("word", word), ("from", Clock(locale, sky.At(steps[run.First].Start))), ("to", end)),
                    RainNextHourStr.Rain_WordUntil.Format(locale, ("word", word), ("time", end)),
                    until,
                ]
                : [RainNextHourStr.Rain_WordNoEnd.Format(locale, ("word", word)), on, word],
            RowLine = [brief[0]],
            LineWhole = run.Ends ? [RainNextHourStr.Rain_WordUntil.Format(locale, ("word", word), ("time", end)), brief[0]] : [],

            // Where the amount has no place at the end, the line says it.
            NarrowLine = brief,
        };
    }

    private static AnswerSheet Raining(RainSky sky, bool old)
    {
        var (locale, run) = (sky.Locale, Run(sky.Outlook)!.Value);
        var (number, whole) = Minutes(sky);
        var word = Word(locale, Now(sky));
        var amount = WeatherWords.Millimetres(locale, run.Millimetres);
        var end = Clock(locale, sky.At(sky.Outlook.Steps[run.Last].End));
        var until = RainNextHourStr.Rain_Until.Format(locale, ("time", end));
        var now = RainNextHourStr.Rain_WordNow.Format(locale, ("word", word));
        var again = Again(sky.Outlook, run) is var next and >= 0 ? RainNextHourStr.Rain_Again.Format(locale, ("time", Clock(locale, sky.At(sky.Outlook.Steps[next].Start)))) : null;
        var dry = RainNextHourStr.Rain_DryIn.Text(locale);
        IReadOnlyList<AnswerText> ends = [RainNextHourStr.Rain_WordUntil.Format(locale, ("word", word), ("time", end)), until];
        IReadOnlyList<AnswerText> brief = again is not null
            ? [again]
            : [RainNextHourStr.Rain_WordAmountUntil.Format(locale, ("word", word), ("amount", amount), ("time", end)), RainNextHourStr.Rain_WordUntil.Format(locale, ("word", word), ("time", end)), RainNextHourStr.Rain_AmountUntil.Format(locale, ("amount", amount), ("time", end)), until];
        return Wet(sky, run) with
        {
            Dot = [number],
            Tag = [Quiet(whole, number), number],
            PairName = [RainNextHourStr.Rain_Stops.Text(locale)],
            PairValue = [whole],
            Stack = [AnswerLine.Caption(dry), AnswerLine.Strong(whole).Aged(old)],
            StackMore = [AnswerLine.Caption(word)],
            Tile = [AnswerLine.Caption(dry), AnswerLine.Title(Quiet(whole, number)).Aged(old), AnswerLine.Caption(again is null ? [now, word] : [again, now, word])],
            Answer = [RainNextHourStr.Rain_StopsInSpan.Format(locale, ("span", whole)), RainNextHourStr.Rain_DryInSpan.Format(locale, ("span", whole))],

            // Rain that comes back in the window is worth more than how hard it falls now.
            Line = again is null ? ends : [again],
            LineOver = rows => again is null || rows.Any(r => r.Name == RainNextHourStr.Rain_After.Text(locale)) ? ends : [again],
            RowLine = [brief[0]],
            LineWhole = again is null ? [ends[0], brief[0]] : [],
            NarrowLine = brief,
            StripLine = again is null ? [now] : [again, now],
        };
    }

    private static AnswerSheet Lasting(RainSky sky, bool old)
    {
        var (locale, run) = (sky.Locale, Run(sky.Outlook)!.Value);
        var span = Window(sky);
        var word = Word(locale, Now(sky));
        var title = RainNextHourStr.Rain_For.Text(locale);
        return Wet(sky, run) with
        {
            Dot = [span],
            Tag = [RainNextHourStr.Rain_Word.Text(locale)],
            PairName = [title],
            PairValue = [span],
            Stack = [AnswerLine.Caption(title), AnswerLine.Strong(span).Aged(old)],
            StackMore = [AnswerLine.Caption(word)],
            Tile = [AnswerLine.Caption(title), AnswerLine.Title(span).Aged(old), AnswerLine.Caption(RainNextHourStr.Rain_WordNow.Format(locale, ("word", word)), word)],
            Answer = [RainNextHourStr.Rain_ForSpan.Format(locale, ("span", span))],
            Line = run.Ends
                ? [RainNextHourStr.Rain_WordUntil.Format(locale, ("word", word), ("time", Clock(locale, sky.At(sky.Outlook.Steps[run.Last].End)))), word]
                : [RainNextHourStr.Rain_WordNoEnd.Format(locale, ("word", word)), RainNextHourStr.Rain_NoEnd.Text(locale), word],
        };
    }

    private static AnswerSheet Dry(RainSky sky, bool old)
    {
        var locale = sky.Locale;
        var span = Window(sky);
        var title = RainNextHourStr.Rain_DryFor.Text(locale);
        var (line, inBar, tile) = Next(sky);
        return new AnswerSheet
        {
            Dot = [AnswerText.In(span, ColourRole.TextSecondary)],
            Tag = [RainNextHourStr.Rain_Dry.Text(locale)],
            PairName = [title],
            PairValue = [span],
            Stack = [AnswerLine.Caption(title), AnswerLine.Strong(span).Aged(old)],
            Tile = [AnswerLine.Caption(title), AnswerLine.Title(span).Aged(old), AnswerLine.Caption([.. tile.Select(t => (AnswerText)t)])],
            Answer = [RainNextHourStr.Rain_DryForSpan.Format(locale, ("span", span))],
            AnswerElse = [RainNextHourStr.Rain_Dry.Text(locale)],
            Line = [.. line.Select(t => (AnswerText)t)],
            BarLine = [.. inBar.Select(t => (AnswerText)t)],

            // The next wet day's amount is its row's to say.
            LineOver = rows => [.. (rows.Count > 0 ? inBar : line).Select(t => (AnswerText)t)],
            NoStripFigure = true,

            // Nothing to plot: the dashes stay right under the words, one block with them.
            GraphLeast = DryGraph,
            GraphMost = DryGraph,
        };
    }

    /// <summary>What every wet answer has: the rain that comes in one go, and the chance of it.</summary>
    private static AnswerSheet Wet(RainSky sky, RainRun run)
    {
        var amount = WeatherWords.Millimetres(sky.Locale, run.Millimetres);
        var most = MostRain(sky.Locale);
        var split = amount.LastIndexOf(' ');
        var chance = WeatherReport.Chance(sky.Locale, sky.Outlook.Chance);
        return new AnswerSheet
        {
            Answer = [],
            Line = [],
            Figure = split > 0 ? AnswerText.Figure(amount[..split], amount[split..]).Holding(AnswerText.Figure(most[..most.LastIndexOf(' ')], amount[split..])) : amount,
            FigureLine = chance.Length > 0 ? (AnswerText)RainNextHourStr.Online_Rain_Chance.Format(sky.Locale, ("percent", chance)) : null,
            FigureFacts = [new FactRow(RainNextHourStr.Rain_Amount.Text(sky.Locale), [.. WeatherWords.AmountChance(sky.Locale, run.Millimetres, sky.Outlook.Chance).Skip(1).DefaultIfEmpty(amount).Select(FactValue.Plain)])],
        };
    }

    /// <summary>The window's length; whole hours, rounded down, for a nowcast that is running out.</summary>
    private static string Window(RainSky sky)
        => Formatting.Duration(sky.Locale, TimeSpan.FromHours(Math.Max(1, sky.Outlook.Steps.Count / (int)(TimeSpan.FromHours(1) / RainRules.Step))));

    private static RainIntensity Now(RainSky sky) => RainRules.Intensity(sky.Outlook.Steps[0].Millimetres);

    private static RainIntensity Peak(RainSky sky, RainRun run) => RainRules.Intensity(sky.Outlook.Steps.Skip(run.First).Take(run.Last - run.First + 1).Max(s => s.Millimetres));

    /// <summary>When it rains next, for a dry window: its line, the line under the title bar and a tile's.</summary>
    private static (IReadOnlyList<string> Line, IReadOnlyList<string> InBar, IReadOnlyList<string> Tile) Next(RainSky sky)
    {
        var locale = sky.Locale;
        if (sky.Days.Count == 0)
        {
            var none = WeatherWords.Millimetres(locale, 0);
            return ([none], [none], [none]);
        }

        // The day's rain may still come or be over: it is named, no dry day promised.
        if (sky.Days.FirstOrDefault(d => d.Day == sky.Today) is { } today && WeatherWords.IsWet(today))
        {
            string[] wet = [.. WeatherWords.AmountChance(locale, today.Precipitation, today.PrecipitationChance).Select(a => RainNextHourStr.Rain_InToday.Format(locale, ("amount", a)))];
            return (wet, wet, wet);
        }

        if (sky.WetDays.Count == 0)
        {
            var dry = RainNextHourStr.Rain_NoneInSight.Text(locale);
            return ([dry], [dry], [dry]);
        }

        var next = sky.WetDays[0];
        var (day, brief) = (DayIn(sky, next.Day, NameWidth.Wide), DayIn(sky, next.Day, NameWidth.Short));
        var plain = RainNextHourStr.Rain_NextOn.Format(locale, ("day", day));
        return (
            next.Precipitation is null ? [plain] : [RainNextHourStr.Rain_NextOnAmount.Format(locale, ("day", day), ("amount", WeatherWords.Millimetres(locale, next.Precipitation))), plain],
            [RainNextHourStr.Rain_NoneBefore.Format(locale, ("day", day)), RainNextHourStr.Rain_NoneBefore.Format(locale, ("day", brief))],
            [RainNextHourStr.Rain_OnDay.Format(locale, ("day", day)), RainNextHourStr.Rain_OnDay.Format(locale, ("day", brief))]);
    }

    /// <summary>A day inside a sentence: "tomorrow", "Monday", "Wed, Dec 30".</summary>
    private static string DayIn(RainSky sky, DateOnly day, NameWidth width)
        => day == sky.Today.AddDays(1) ? RainNextHourStr.Rain_Tomorrow.Text(sky.Locale) : WeatherWords.Day(sky.Locale, day, sky.Today, width);

    // ---- the facts --------------------------------------------------------------------------------------

    /// <summary>[S-21202] What follows, the heaviest quarters, then the wet days one a row; with more columns the wet days have theirs.</summary>
    public static IReadOnlyList<IReadOnlyList<FactRow>> Facts(RainSky sky, int columns)
    {
        ArgumentNullException.ThrowIfNull(sky);
        IReadOnlyList<FactRow> days = [.. sky.WetDays.Select(d => WetDay(sky, d))];
        var (after, heavy) = (After(sky), Heaviest(sky));
        IReadOnlyList<FactRow> now = [.. new[] { after, heavy }.OfType<FactRow>()];
        IReadOnlyList<IReadOnlyList<FactRow>> standing = columns == 1 ? [[.. now, .. days]] : [now, days];
        return [.. standing.Where(c => c.Count > 0)];
    }

    private static FactRow WetDay(RainSky sky, ForecastDay day)
    {
        var amounts = WeatherWords.AmountChance(sky.Locale, day.Precipitation, day.PrecipitationChance).Skip(1).DefaultIfEmpty(WeatherWords.Millimetres(sky.Locale, day.Precipitation)).ToList();
        return new FactRow(
            WeatherWords.Day(sky.Locale, day.Day, sky.Today),
            [FactValue.Plain(RainNextHourStr.Rain_DayWords.Format(sky.Locale, ("sky", WeatherReport.Describe(sky.Locale, day.Code)), ("amount", amounts[0]))), .. amounts.Select(FactValue.Plain)]);
    }

    /// <summary>What follows the rain; null without days, or where its end is not known.</summary>
    private static FactRow? After(RainSky sky)
    {
        if (Run(sky.Outlook) is not { Ends: true } run || sky.Days.Count == 0)
        {
            return null;
        }

        var locale = sky.Locale;
        FactRow Row(params IReadOnlyList<FactValue> says) => new(RainNextHourStr.Rain_After.Text(locale), says) { Shorter = [RainNextHourStr.Rain_AfterShort.Text(locale)] };
        if (Again(sky.Outlook, run) is var again and >= 0)
        {
            return Row(FactValue.Plain(RainNextHourStr.Rain_Again.Format(locale, ("time", Clock(locale, sky.At(sky.Outlook.Steps[again].Start))))));
        }

        // Rain of today's that the window does not hold is still to come, or fell already: nothing is promised.
        if (sky.Days.FirstOrDefault(d => d.Day == sky.Today) is { Precipitation: { } all } && all - sky.Outlook.Total >= WeatherWords.WetDayMillimetres)
        {
            return null;
        }

        return Row(sky.WetDays.Count == 0
            ? [FactValue.Plain(RainNextHourStr.Rain_NoneInSight.Text(locale))]
            : [.. new[] { NameWidth.Wide, NameWidth.Short }.Select(w => FactValue.Plain(RainNextHourStr.Rain_DryUntil.Format(locale, ("day", DayIn(sky, sky.WetDays[0].Day, w)))))]);
    }

    /// <summary>The heaviest quarters of rain on its way, side by side ones as one span; null while it rains.</summary>
    private static FactRow? Heaviest(RainSky sky)
    {
        if (sky.Outlook.Headline != RainHeadline.StartsIn || Run(sky.Outlook) is not { } run || run.Last == run.First)
        {
            return null;
        }

        var (steps, locale) = (sky.Outlook.Steps, sky.Locale);
        var most = steps.Skip(run.First).Take(run.Last - run.First + 1).Max(s => s.Millimetres);
        var first = run.First;
        while (steps[first].Millimetres < most)
        {
            first++;
        }

        var last = first;
        while (last < run.Last && steps[last + 1].Millimetres >= most)
        {
            last++;
        }

        var span = RainNextHourStr.Rain_Times.Format(locale, ("from", Clock(locale, sky.At(steps[first].Start))), ("to", Clock(locale, sky.At(steps[last].End))));
        var hard = (RainRules.Intensity(most) switch
        {
            RainIntensity.Heavy => RainNextHourStr.Rain_SpanHeavy,
            RainIntensity.Moderate => RainNextHourStr.Rain_SpanModerate,
            _ => RainNextHourStr.Rain_SpanLight,
        }).Format(locale, ("span", span));
        return new FactRow(RainNextHourStr.Rain_Heaviest.Text(locale), FactValue.Plain(hard), FactValue.Plain(span), FactValue.Plain(Clock(locale, sky.At(steps[first].Start))));
    }
}
