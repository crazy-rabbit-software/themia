using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Time;
using Themia.Core.Widgets;

namespace Themia.Widget.Moon;

/// <summary>[S-21264] A named fact of the card, its values the longest first; a coming full or new moon carries its own small disc (<paramref name="Phase"/>).</summary>
public readonly record struct MoonFact(string Name, IReadOnlyList<string> Values, double? Phase = null)
{
    /// <summary>The name where the row is too narrow for it; null: it has one.</summary>
    public string? Shorter { get; init; }
}

/// <summary>
/// [S-21261] The card's words at a moment, each a ladder of whole wordings with the longest first: the view measures and takes
/// the first that fits, never a cut one. A full or new moon is said by its day, never by a clock time: the model behind it is
/// good to a day ([S-04]). Pure over <see cref="MoonSky"/>.
/// </summary>
public sealed record MoonWords
{
    /// <summary>The reading alone: "Full", "New", else how much is lit.</summary>
    public required string Tag { get; init; }

    /// <summary>What stands beside the disc in a flat box.</summary>
    public required IReadOnlyList<string> Pair { get; init; }

    /// <summary>The reading under the disc in a narrow box and the wordings of the line under it.</summary>
    public required (string Value, IReadOnlyList<string> Under) Stack { get; init; }

    /// <summary>What a taller narrow box adds: a name over its time.</summary>
    public required IReadOnlyList<IReadOnlyList<string>> StackMore { get; init; }

    /// <summary>A small box and a tile: what the moon is, over its day or how much of it is lit.</summary>
    public required (IReadOnlyList<string> Over, string Reading) TwoLines { get; init; }

    /// <summary>The tile's caption under them: when it is up.</summary>
    public required IReadOnlyList<string> TileUp { get; init; }

    /// <summary>The sentence under a title bar that says "Moon", and the one that names its subject itself.</summary>
    public required IReadOnlyList<string> AnswerUnderBar { get; init; }

    /// <summary>[S-21261] What the longest of them holds its room for: every sentence of the year, so the box alone gives it its size.</summary>
    public required IReadOnlyList<string> UnderBarHeld { get; init; }

    public required IReadOnlyList<string> Answer { get; init; }

    /// <summary>When it is up.</summary>
    public required IReadOnlyList<string> Line { get; init; }

    /// <summary>The same after how much is lit, where the sentence names the phase alone; else <see cref="Line"/>.</summary>
    public IReadOnlyList<string> LitLine { get => field ?? Line; init; }

    /// <summary>How much is lit, what a strip says at the least; null where the sentence says it (full, new).</summary>
    public string? Share { get; init; }

    /// <summary>The days to the full or new moon the sentence does not name, and which it is.</summary>
    public required (string Value, string Unit, IReadOnlyList<string> Under) Figure { get; init; }

    /// <summary>The name of the row that says how much is lit.</summary>
    public required string LitName { get; init; }

    /// <summary>[S-21264] The facts under the answer, by the number of columns.</summary>
    public required Func<int, IReadOnlyList<IReadOnlyList<MoonFact>>> Facts { get; init; }

    /// <summary>[S-21263] The path's right end, whole and alone.</summary>
    public required IReadOnlyList<string> SetLabel { get; init; }

    /// <summary>[S-21261] The same words with every time, weekday, share and count as wide as it gets: a form is chosen by these, never by today's.</summary>
    public MoonWords? Widest { get; init; }

    public static MoonWords Of(Locale locale, MoonSky sky, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(sky);
        ArgumentNullException.ThrowIfNull(zone);
        return Of(locale, sky, zone, widest: false) with { Widest = Of(locale, sky, zone, widest: true) };
    }

    /// <summary>The widest share a phase is said with (all of it is lit on the full moon's day alone), and the widest count of days to the next full or new moon.</summary>
    private const int WidestShare = 88, WidestDays = 14;

    private static MoonWords Of(Locale locale, MoonSky sky, TimeZoneInfo zone, bool widest)
    {

        // [S-21261] All of it is lit, or none, on the day of the full or the new moon alone; till then it still grows or shrinks.
        var turns = sky.Near?.Days == 0;
        var share = Formatting.Percent(locale, widest && !turns ? WidestShare : turns ? Math.Round(sky.Moon.Illumination) : sky.Moon.Illumination);
        var next = sky.Ahead[0];
        var days = widest ? WidestDays : Days(sky, next, zone);
        var full = next.Name == MoonPhaseName.FullMoon;
        var number = LocaleFormat.Integer(locale, days);
        var figure = Around(MoonStr.Moon_Days.Plural(locale, days), number);
        var facts = FactsOf(locale, sky, share, turns, zone);
        var (line, tileUp, more) = Up(locale, sky, zone, widest);
        var words = new MoonWords
        {
            Tag = share,
            Pair = [],
            Stack = (share, [(sky.Growing ? MoonStr.Moon_Growing : MoonStr.Moon_Shrinking).Text(locale)]),
            StackMore = more,
            TwoLines = ([], string.Empty),
            TileUp = tileUp,
            AnswerUnderBar = [],
            UnderBarHeld = Sentences(locale),
            Answer = [],
            Line = line,
            Figure = (figure.Value, figure.Unit, [(full ? MoonStr.Moon_ToFull : MoonStr.Moon_ToNew).Text(locale), (full ? MoonStr.Moon_ToFullShort : MoonStr.Moon_ToNewShort).Text(locale)]),
            LitName = MoonStr.Moon_Lit.Text(locale),
            Facts = facts,
            SetLabel = sky.Pass is { } pass
                ? [MoonStr.Moon_Axis_SetAt.Format(locale, ("time", Clock(locale, pass.To, zone))), MoonStr.Moon_Axis_Set.Text(locale)]
                : [],
        };
        return sky.Near is { } near ? Named(words, locale, near, zone, widest) : Phase(words, locale, sky, zone, widest);
    }

    /// <summary>[S-21262] A full or new moon at hand is the answer, by its day.</summary>
    private static MoonWords Named(MoonWords words, Locale locale, MoonNear near, TimeZoneInfo zone, bool widest)
    {
        var full = near.Event.Name == MoonPhaseName.FullMoon;
        var date = Day(near.Event.At, zone);
        var weekday = widest ? HeldTime.Weekday(locale) : LocaleFormat.WeekdayName(locale, date.DayOfWeek);
        var shortDay = widest ? HeldTime.Weekday(locale, NameWidth.Short) : LocaleFormat.WeekdayName(locale, date.DayOfWeek, NameWidth.Short);
        var (moon, bare) = near.Days switch
        {
            -1 => full ? (MoonStr.Moon_FullMoon_Yesterday, MoonStr.Moon_Full_Yesterday) : (MoonStr.Moon_NewMoon_Yesterday, MoonStr.Moon_New_Yesterday),
            0 => full ? (MoonStr.Moon_FullMoon_Today, MoonStr.Moon_Full_Today) : (MoonStr.Moon_NewMoon_Today, MoonStr.Moon_New_Today),
            1 => full ? (MoonStr.Moon_FullMoon_Tomorrow, MoonStr.Moon_Full_Tomorrow) : (MoonStr.Moon_NewMoon_Tomorrow, MoonStr.Moon_New_Tomorrow),
            _ => full ? (MoonStr.Moon_FullMoon_Weekday, MoonStr.Moon_Full_Weekday) : (MoonStr.Moon_NewMoon_Weekday, MoonStr.Moon_New_Weekday),
        };
        var day = near.Days switch
        {
            -1 => Strings.Get(locale, Str.Common_Yesterday),
            0 => Strings.Get(locale, Str.Common_Today),
            1 => Strings.Get(locale, Str.Common_Tomorrow),
            _ => weekday,
        };
        var word = (full ? MoonStr.Moon_Word_Full : MoonStr.Moon_Word_New).Text(locale);
        var ofDay = (full ? MoonStr.Moon_FullShort : MoonStr.Moon_NewShort).Format(locale, ("day", shortDay));

        // [S-21262] A day with a name of its own is said by that name in every box, never by its weekday alone while the name has room; today has no shorter wording and stands twice, once with the room of the year, once with its own.
        var said = bare.Format(locale, ("day", weekday));
        string[] underBar = near.Days switch { 0 => [said, said], -1 or 1 => [said, ofDay], _ => [bare.Format(locale, ("day", shortDay)), ofDay] };
        return words with
        {
            Tag = word,
            Pair = near.Days switch { 0 => [said, word], -1 or 1 => [said, ofDay, word], _ => [ofDay, word] },
            Stack = (word, near.Days switch
            {
                0 => [day],
                -1 or 1 => [day, MoonStr.Moon_OnDay.Format(locale, ("day", shortDay)), shortDay],
                _ => [MoonStr.Moon_OnDay.Format(locale, ("day", shortDay)), shortDay],
            }),
            TwoLines = ([Major(locale, near.Event.Name), word], day),
            AnswerUnderBar = underBar,
            Answer = [moon.Format(locale, ("day", weekday)), .. underBar],
        };
    }

    /// <summary>[S-21261] On any other day the phase is the answer; one the app still counts as full or new is named by its shape.</summary>
    private static MoonWords Phase(MoonWords words, Locale locale, MoonSky sky, TimeZoneInfo zone, bool widest)
    {
        var name = sky.Moon.Name switch
        {
            MoonPhaseName.FullMoon => sky.Growing ? MoonPhaseName.WaxingGibbous : MoonPhaseName.WaningGibbous,
            MoonPhaseName.NewMoon => sky.Growing ? MoonPhaseName.WaxingCrescent : MoonPhaseName.WaningCrescent,
            var own => own,
        };
        var whole = (name switch
        {
            MoonPhaseName.WaxingCrescent => MoonStr.Moon_Phase_WaxingCrescent,
            MoonPhaseName.FirstQuarter => MoonStr.Moon_Phase_FirstQuarter,
            MoonPhaseName.WaxingGibbous => MoonStr.Moon_Phase_WaxingGibbous,
            MoonPhaseName.WaningGibbous => MoonStr.Moon_Phase_WaningGibbous,
            MoonPhaseName.LastQuarter => MoonStr.Moon_Phase_LastQuarter,
            _ => MoonStr.Moon_Phase_WaningCrescent,
        }).Text(locale);
        var quarter = name is MoonPhaseName.FirstQuarter or MoonPhaseName.LastQuarter;
        var shape = (quarter ? MoonStr.Moon_Shape_Quarter
            : name is MoonPhaseName.WaxingCrescent or MoonPhaseName.WaningCrescent ? MoonStr.Moon_Shape_Crescent
            : MoonStr.Moon_Shape_Gibbous).Text(locale);
        string[] small = quarter ? [shape, MoonStr.Moon_Shape_QuarterShort.Text(locale)] : [shape];
        return words with
        {
            Pair = [words.Tag],
            TwoLines = ([whole, .. small], words.Tag),
            AnswerUnderBar = [whole, .. small],
            Answer = [whole, .. small],
            Share = words.Tag,
            LitLine = LitUp(locale, sky, words.Tag, zone, widest),
        };
    }

    /// <summary>[S-21263] When it is up: the line's wordings, the tile's, and the name over the time in a narrow box.</summary>
    private static (string[] Line, string[] Tile, string[][] More) Up(Locale locale, MoonSky sky, TimeZoneInfo zone, bool widest)
    {
        string At(DateTimeOffset at) => widest ? HeldTime.Clock(locale) : Clock(locale, at, zone);
        var rise = sky.Rise is { } r ? At(r) : null;
        switch (sky.Tonight)
        {
            case MoonTonight.Up when sky.Set is { } set:
                var until = At(set);
                return (
                    [MoonStr.Moon_UpUntil.Format(locale, ("time", until)), MoonStr.Moon_Until.Format(locale, ("time", until))],
                    [.. new[] { MoonStr.Moon_UpUntil, MoonStr.Moon_Until }.SelectMany(up => new[] { until, Figures(until) }.Select(time => up.Format(locale, ("time", time))))],
                    [[MoonStr.Moon_UpUntilWord.Text(locale), MoonStr.Moon_Short_Until.Text(locale)], [until, Figures(until)]]);
            case MoonTonight.Up:
                return ([MoonStr.Moon_UpAlways.Text(locale)], [MoonStr.Moon_UpAlways.Text(locale)], []);
            case MoonTonight.Rises when rise is not null:
                return (
                    [MoonStr.Moon_UpTonight.Format(locale, ("time", rise)), MoonStr.Moon_UpFrom.Format(locale, ("time", rise)), MoonStr.Moon_Up.Format(locale, ("time", rise))],
                    [MoonStr.Moon_Up.Format(locale, ("time", rise)), MoonStr.Moon_Up.Format(locale, ("time", Figures(rise)))],
                    [[MoonStr.Moon_UpFromWord.Text(locale), MoonStr.Moon_Short_Up.Text(locale)], [rise, Figures(rise)]]);
            default:
                var away = MoonStr.Moon_Away.Text(locale);
                return rise is null
                    ? ([away], [away], [])
                    : ([MoonStr.Moon_AwayRises.Format(locale, ("time", rise)), MoonStr.Moon_RisesAt.Format(locale, ("time", rise))], [MoonStr.Moon_RisesAt.Format(locale, ("time", rise)), MoonStr.Moon_RisesAt.Format(locale, ("time", Figures(rise)))], [[MoonStr.Moon_Rises.Text(locale)], [rise, Figures(rise)]]);
        }
    }

    /// <summary>[S-21261] How much is lit and when it is up, the longest first: what the smallest forms say stays in every larger one.</summary>
    private static string[] LitUp(Locale locale, MoonSky sky, string share, TimeZoneInfo zone, bool widest)
    {
        string Time(DateTimeOffset at) => widest ? HeldTime.Clock(locale) : Clock(locale, at, zone);
        var rise = sky.Rise is { } r ? Time(r) : null;
        return sky.Tonight switch
        {
            MoonTonight.Up when sky.Set is { } set => [At(MoonStr.Moon_Lit_UpUntil, Time(set)), At(MoonStr.Moon_Lit_Until, Time(set)), At(MoonStr.Moon_Lit_Until, Figures(Time(set)))],
            MoonTonight.Up => [MoonStr.Moon_Lit_Always.Format(locale, ("share", share)), MoonStr.Moon_Lit_AlwaysUp.Format(locale, ("share", share))],
            MoonTonight.Rises when rise is not null => [At(MoonStr.Moon_Lit_UpTonight, rise), At(MoonStr.Moon_Lit_UpFrom, rise), At(MoonStr.Moon_Lit_UpFrom, Figures(rise))],
            _ when rise is not null => [At(MoonStr.Moon_Lit_AwayRises, rise), At(MoonStr.Moon_Lit_Rises, rise), At(MoonStr.Moon_Lit_Rises, Figures(rise))],
            _ => [MoonStr.Moon_Lit_Away.Format(locale, ("share", share)), MoonStr.Moon_Lit_NotUp.Format(locale, ("share", share))],
        };

        string At(MoonStr pattern, string time) => pattern.Format(locale, ("share", share), ("time", time));
    }

    /// <summary>[S-21264] The coming full and new moons lead in one column; beside each other tonight's facts stand in the first column and they in the second, never mixed.</summary>
    private static Func<int, IReadOnlyList<IReadOnlyList<MoonFact>>> FactsOf(Locale locale, MoonSky sky, string share, bool turns, TimeZoneInfo zone)
    {
        MoonFact Coming(int index)
        {
            var next = sky.Ahead[index];
            var date = Day(next.At, zone);
            var days = Days(sky, next, zone);
            var day = LocaleFormat.Date(locale, date, DateStyle.WeekdayMonthDayShort);
            var plain = LocaleFormat.Date(locale, date, DateStyle.MonthDayShort);

            // The figure says the first one's days already.
            string[] values = index == 0 ? [day, plain] : [MoonStr.Moon_InDays.Format(locale, ("date", day), ("when", LocaleFormat.Relative(locale, RelativeUnit.Day, days))), day, plain];
            var isFull = next.Name == MoonPhaseName.FullMoon;
            return new MoonFact(Major(locale, next.Name), values, isFull ? 0.5 : 0) { Shorter = (isFull ? MoonStr.Moon_Word_Full : MoonStr.Moon_Word_New).Text(locale) };
        }

        var lit = new MoonFact(MoonStr.Moon_Lit.Text(locale), turns ? [share] : [(sky.Growing ? MoonStr.Moon_StillGrowing : MoonStr.Moon_StillShrinking).Format(locale, ("share", share)), share]);
        MoonFact? dark = sky.Dark is { } night
            ? new MoonFact(MoonStr.Moon_DarkSky.Text(locale),
                [
                    MoonStr.Moon_DarkHours.Format(locale, ("from", Clock(locale, night.From, zone)), ("to", Clock(locale, night.To, zone))),
                    MoonStr.Moon_DarkFrom.Format(locale, ("time", Clock(locale, night.From, zone))),
                    MoonStr.Moon_DarkFrom.Format(locale, ("time", Figures(Clock(locale, night.From, zone)))),
                ])
            : null;
        MoonFact? sets = sky.Pass is { } pass ? new MoonFact(MoonStr.Moon_Sets.Text(locale), At(pass.To)) : null;
        return columns => columns switch
        {
            1 => [Held(Coming(0), Coming(1), lit, dark, sets, Coming(2))],
            _ => [Held(dark, sets, lit), Held(Coming(0), Coming(1), Coming(2))],
        };

        string[] At(DateTimeOffset at)
        {
            var time = Clock(locale, at, zone);
            return Day(at, zone) == Day(sky.Now, zone).AddDays(1) ? [MoonStr.Moon_TomorrowAt.Format(locale, ("time", time)), time, Figures(time)] : [time, Figures(time)];
        }

        static IReadOnlyList<MoonFact> Held(params MoonFact?[] facts) => [.. facts.OfType<MoonFact>()];
    }

    /// <summary>Every sentence a title bar can stand over: the phases, and a full or new moon at hand by its day.</summary>
    private static string[] Sentences(Locale locale) =>
    [
        .. new[]
        {
            MoonStr.Moon_Phase_WaxingCrescent, MoonStr.Moon_Phase_FirstQuarter, MoonStr.Moon_Phase_WaxingGibbous,
            MoonStr.Moon_Phase_WaningGibbous, MoonStr.Moon_Phase_LastQuarter, MoonStr.Moon_Phase_WaningCrescent,
            MoonStr.Moon_Full_Yesterday, MoonStr.Moon_Full_Today, MoonStr.Moon_Full_Tomorrow,
            MoonStr.Moon_New_Yesterday, MoonStr.Moon_New_Today, MoonStr.Moon_New_Tomorrow,
        }.Select(sentence => sentence.Text(locale)),
        .. new[] { MoonStr.Moon_Full_Weekday, MoonStr.Moon_New_Weekday }.Select(sentence => sentence.Format(locale, ("day", HeldTime.Weekday(locale, NameWidth.Short)))),
    ];

    private static string Major(Locale locale, MoonPhaseName name)
        => (name == MoonPhaseName.FullMoon ? MoonStr.Moon_FullName : MoonStr.Moon_NewName).Text(locale);

    /// <summary>The days of the calendar from today to <paramref name="next"/>.</summary>
    private static int Days(MoonSky sky, MoonEvent next, TimeZoneInfo zone) => Day(next.At, zone).DayNumber - Day(sky.Now, zone).DayNumber;

    private static DateOnly Day(DateTimeOffset at, TimeZoneInfo zone) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime);

    private static string Clock(Locale locale, DateTimeOffset at, TimeZoneInfo zone)
        => LocaleFormat.Time(locale, TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime));

    /// <summary>A time without its AM or PM ("3:38 PM" is "3:38").</summary>
    private static string Figures(string time)
    {
        var digits = Enumerable.Range(0, time.Length).Where(i => char.IsDigit(time[i])).ToArray();
        return digits.Length == 0 ? time : time[digits[0]..(digits[^1] + 1)];
    }

    private static (string Value, string Unit) Around(string text, string value)
        => text.StartsWith(value, StringComparison.Ordinal) ? (value, text[value.Length..]) : (text, string.Empty);
}
