using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;

namespace Themia.Widget.Sun;

/// <summary>[S-21253] A named fact of the card: its names and its values, the longest wording first.</summary>
public readonly record struct SunFact(string Name, IReadOnlyList<string> Values)
{
    /// <summary>The name where the row is too narrow for it; null: it has one.</summary>
    public string? Shorter { get; init; }
}

/// <summary>
/// [S-21251] The card's words at a moment, each a ladder of whole wordings with the longest first: the view measures and takes
/// the first that fits, never a cut one. Pure over <see cref="SunSky"/>, so every edge (the event's own minute, a day without
/// one, after midnight) is a test.
/// </summary>
public sealed record SunWords
{
    /// <summary>The least box: whole hours, under one hour the minutes.</summary>
    public required string Dot { get; init; }

    /// <summary>The reading with its unit ("5h" and " left"); a state has no unit.</summary>
    public required (string Value, string Unit) Tag { get; init; }

    /// <summary>The event and the span to it, the longest wordings first; in a polar day or night the state alone, with no name.</summary>
    public required (IReadOnlyList<string> Names, IReadOnlyList<string> Values) Pair { get; init; }

    /// <summary>The three lines of a narrow box.</summary>
    public required IReadOnlyList<string> Stack { get; init; }

    /// <summary>The name of <see cref="Stack"/> in a box too narrow for it; empty where the name is the reading.</summary>
    public required string Short { get; init; }

    /// <summary>A small box of two lines: the event with its time, the longest wordings first, over the span to it.</summary>
    public required (IReadOnlyList<string> Over, string Reading) TwoLines { get; init; }

    /// <summary>A tile's caption, the longest wordings first, its span and the event's time.</summary>
    public required (IReadOnlyList<string> Over, string Figure, string Under) Tile { get; init; }

    public required IReadOnlyList<string> Answer { get; init; }

    /// <summary>
    /// [S-21251] What each wording of <see cref="Answer"/> holds its room for: either event a day away. So by day and by night, in every season, the box
    /// alone gives the sentence its wording and its size.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<string>> AnswerHeld { get; init; } = [];

    public required IReadOnlyList<string> Line { get; init; }

    /// <summary>The line of a card with no room for the figure: the event's time leads it.</summary>
    public required IReadOnlyList<string> LineWithTime { get; init; }

    /// <summary>The event's time and the other end of the day under it; empty in a polar day or night.</summary>
    public required (string Value, string Under) Figure { get; init; }

    /// <summary>The figure as facts, for a card too narrow for it.</summary>
    public required IReadOnlyList<SunFact> FigureFacts { get; init; }

    /// <summary>[S-21253] The facts under the answer, by the number of columns.</summary>
    public required Func<int, IReadOnlyList<IReadOnlyList<SunFact>>> Facts { get; init; }

    /// <summary>[S-21252] The path's middle label.</summary>
    public required string Noon { get; init; }

    /// <summary>[S-21251] The same words with every time and length as wide as it gets: a form is chosen by these, never by the present minute.</summary>
    public SunWords? Widest { get; init; }

    public static SunWords Of(Locale locale, SunSky sky, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(sky);
        ArgumentNullException.ThrowIfNull(zone);
        return Of(locale, sky, zone, widest: false) with { Widest = Of(locale, sky, zone, widest: true) };
    }

    private static SunWords Of(Locale locale, SunSky sky, TimeZoneInfo zone, bool widest)
    {
        var facts = FactsOf(locale, sky, zone);
        var noon = SunStr.Sun_Axis_Noon.Format(locale, ("time", Clock(locale, sky.Noon.At, zone)));
        if (sky.Next is not { } next)
        {
            return Polar(locale, sky, zone, widest) with { Facts = facts, Noon = noon };
        }

        var sunset = next.Kind == SunEventKind.Sunset;
        var left = next.At - sky.Now;

        // The other end of the day: when it rose, or at night when it set. No span to the next one is longer than the way from there.
        var other = sunset ? sky.Pass?.From : sky.LastSet;
        var most = other is { } since ? next.At - since : TimeSpan.FromDays(1);
        string Long(TimeSpan length, TimeSpan top) => widest ? HeldTime.Length(locale, top + TimeSpan.FromMinutes(2)) : Span(locale, length);
        string At(DateTimeOffset at) => widest ? HeldTime.Clock(locale) : Clock(locale, at, zone);
        var span = Long(left, most);
        var time = At(next.At);
        var bare = Figures(time);
        var name = Name(locale, next.Kind);
        var brief = (sunset ? SunStr.Sun_Short_Set : SunStr.Sun_Short_Rise).Text(locale);
        var length = sky.Pass is { } pass ? Long(pass.Length, pass.Length) : null;
        var otherTime = other is { } o ? At(o) : string.Empty;
        var otherName = Name(locale, sunset ? SunEventKind.Sunrise : SunEventKind.Sunset);
        var hours = widest ? HeldTime.Widest([Hours(locale, most), HeldTime.Length(locale, TimeSpan.FromHours(1))]) : Hours(locale, left);
        SunFact[] figureFacts = other is null
            ? [new SunFact(name, Times(time))]
            : [new SunFact(name, Times(time)), new SunFact(otherName, Times(otherTime))];
        return new SunWords
        {
            Dot = !widest && left < TimeSpan.FromHours(1) ? LocaleFormat.Digits(locale, Whole(left).ToString(System.Globalization.CultureInfo.InvariantCulture)) : hours,
            Tag = sunset ? Around(SunStr.Sun_Left.Format(locale, ("span", hours)), hours) : Around(SunStr.Sun_DarkLeft.Format(locale, ("span", hours)), hours),
            Pair = ([(sunset ? SunStr.Sun_Tile_Sunset : SunStr.Sun_Tile_Sunrise).Text(locale), name], [span, hours]),
            Stack = [name, bare, span],
            Short = brief,
            TwoLines =
            (
                [
                    .. new[] { time, bare }.Select(at => (sunset ? SunStr.Sun_At_Sunset : SunStr.Sun_At_Sunrise).Format(locale, ("time", at))),
                    (sunset ? SunStr.Sun_Short_SetAt : SunStr.Sun_Short_RiseAt).Format(locale, ("time", bare)),
                    brief,
                ],
                span),
            Tile = ([(sunset ? SunStr.Sun_Tile_Sunset : SunStr.Sun_Tile_Sunrise).Text(locale), name, brief], span, time),
            Answer =
            [
                (sunset ? SunStr.Sun_Answer_Sunset : SunStr.Sun_Answer_Sunrise).Format(locale, ("span", span)),
                (sunset ? SunStr.Sun_Answer_SunsetShort : SunStr.Sun_Answer_SunriseShort).Format(locale, ("span", span)),
            ],
            AnswerHeld = [Either(SunStr.Sun_Answer_Sunset, SunStr.Sun_Answer_Sunrise), Either(SunStr.Sun_Answer_SunsetShort, SunStr.Sun_Answer_SunriseShort)],
            Line = length is null ? [] : Lines(locale, sky, next, length, zone, widest),
            LineWithTime = length is null ? [time] : [SunStr.Sun_LightShortAt.Format(locale, ("time", time), ("span", length)), time],
            Figure = (time, other is null ? string.Empty : (sunset ? SunStr.Sun_Rose : SunStr.Sun_Set).Format(locale, ("time", otherTime))),
            FigureFacts = figureFacts,
            Facts = facts,
            Noon = noon,
        };

        string[] Either(params SunStr[] sentences) => [.. sentences.Select(sentence => sentence.Format(locale, ("span", HeldTime.Length(locale, TimeSpan.FromDays(1)))))];
    }

    /// <summary>[S-21251] The day's length, on the day it is, and against yesterday's where that is a minute or more.</summary>
    private static List<string> Lines(Locale locale, SunSky sky, SunEvent next, string length, TimeZoneInfo zone, bool widest)
    {
        // The day drawn is tomorrow's from the evening on, today's again after midnight.
        var tomorrow = next.Kind == SunEventKind.Sunrise && Day(next.At, zone) > Day(sky.Now, zone);
        if (tomorrow)
        {
            return [SunStr.Sun_DaylightTomorrow.Format(locale, ("span", length)), SunStr.Sun_TomorrowShort.Format(locale, ("span", length))];
        }

        var lines = new List<string>();
        if (sky.Change is { } change && Math.Abs(change.TotalMinutes) >= 1)
        {
            lines.Add((change > TimeSpan.Zero ? SunStr.Sun_DaylightMore : SunStr.Sun_DaylightLess)
                .Format(locale, ("span", length), ("change", widest ? HeldTime.Length(locale, TimeSpan.FromHours(1)) : Span(locale, change.Duration()))));
        }

        lines.Add(SunStr.Sun_DaylightToday.Format(locale, ("span", length)));
        lines.Add(SunStr.Sun_Daylight.Format(locale, ("span", length)));
        lines.Add(SunStr.Sun_LightShort.Format(locale, ("span", length)));
        return lines;
    }

    /// <summary>[S-21254] Nothing rises or sets: the state, and the day that ends it.</summary>
    private static SunWords Polar(Locale locale, SunSky sky, TimeZoneInfo zone, bool widest)
    {
        string On(DateTimeOffset at, DateStyle style) => widest ? HeldTime.Date(locale, style) : LocaleFormat.Date(locale, Day(at, zone), style);
        var state = (sky.Light ? SunStr.Sun_Light : SunStr.Sun_Dark).Text(locale);
        var allDay = (sky.Light ? SunStr.Sun_LightAllDay : SunStr.Sun_DarkAllDay).Text(locale);
        string[] back = sky.Return is { } end
            ? [.. new[] { DateStyle.MonthDay, DateStyle.MonthDayShort }
                .Select(style => (sky.Light ? SunStr.Sun_NextSunset : SunStr.Sun_NextSunrise)
                    .Format(locale, ("date", On(end.At, style))))]
            : [];
        string[] onDay = sky.Return is { } ends
            ? [Name(locale, ends.Kind), On(ends.At, DateStyle.MonthDayShort)]
            : [];
        return new SunWords
        {
            Dot = Hour(locale, sky.Light ? 24 : 0),
            Tag = (state, string.Empty),
            Pair = ([], [allDay, state]),
            Stack = [state, .. onDay],
            Short = string.Empty,
            TwoLines = onDay.Length > 0 ? ([(sky.Light ? SunStr.Sun_LightUntil : SunStr.Sun_DarkUntil).Text(locale), state], onDay[1]) : ([allDay], state),
            Tile = (onDay.Length > 0 ? [allDay, state] : [allDay], onDay.Length > 0 ? onDay[1] : state, onDay.Length > 0 ? onDay[0] : string.Empty),
            Answer = [allDay, state],
            Line = back,
            LineWithTime = back,
            Figure = (string.Empty, string.Empty),
            FigureFacts = [],
            Facts = static _ => [],
            Noon = string.Empty,
        };
    }

    /// <summary>
    /// [S-21253] The facts in their order; beside each other today's stand in the first column and the coming sunsets in the second,
    /// never mixed; there is no third group.
    /// </summary>
    private static Func<int, IReadOnlyList<IReadOnlyList<SunFact>>> FactsOf(Locale locale, SunSky sky, TimeZoneInfo zone)
    {
        var last = (sky.Light || sky.Next is null) && sky.LastLight is { } dusk ? Fact(SunStr.Sun_LastLight.Text(locale), Times(Clock(locale, dusk, zone))) : null;
        var first = sky.FirstLight is { } dawn
            ? sky.Light && Day(dawn, zone) > Day(sky.Now, zone)
                ? new SunFact(SunStr.Sun_FirstLightTomorrow.Text(locale), Times(Clock(locale, dawn, zone))) { Shorter = SunStr.Sun_FirstLight.Text(locale) }
                : Fact(SunStr.Sun_FirstLight.Text(locale), Times(Clock(locale, dawn, zone)))
            : null;
        var noon = sky.Noon.AltitudeDegrees > 0.5
            ? Fact(SunStr.Sun_Noon.Text(locale), SunStr.Sun_NoonUp.Format(locale, ("degrees", SkyText.Degrees(locale, sky.Noon.AltitudeDegrees))))
            : null;
        SunFact? Ahead(int month) => month < sky.Ahead.Count ? AheadOf(locale, sky.Ahead[month], zone) : null;
        return columns => columns switch
        {
            1 => [Held(sky.Light ? [last, Ahead(0), first, noon, Ahead(1), Ahead(2)] : [first, Ahead(0), noon, Ahead(1), Ahead(2)])],
            _ => Filled(Held(last, first, noon), Held(Ahead(0), Ahead(1), Ahead(2))),
        };

        static SunFact? Fact(string name, params string[] values) => new SunFact(name, values);
        static IReadOnlyList<SunFact> Held(params SunFact?[] facts) => [.. facts.OfType<SunFact>()];
        static IReadOnlyList<IReadOnlyList<SunFact>> Filled(params IReadOnlyList<SunFact>[] columns) => [.. columns.Where(c => c.Count > 0)];
    }

    /// <summary>[S-21253] A sunset months ahead: its time and how much later the clock says then, where the two can be compared.</summary>
    private static SunFact AheadOf(Locale locale, SunAhead ahead, TimeZoneInfo zone)
    {
        var time = Clock(locale, ahead.At, zone);
        var date = LocaleFormat.Date(locale, Day(ahead.At, zone), DateStyle.MonthDayShort);
        var name = SunStr.Sun_SunsetOn.Format(locale, ("date", date));
        var shorter = SunStr.Sun_SetOn.Format(locale, ("date", date));
        if (ahead.MinutesLater is not { } later || later == 0)
        {
            return new SunFact(name, Times(time)) { Shorter = shorter };
        }

        var by = Math.Abs(later);
        var span = Span(locale, TimeSpan.FromMinutes(by));
        return new SunFact(name, [(later > 0 ? SunStr.Sun_Later : SunStr.Sun_Earlier).Format(locale, ("time", time), ("span", span)), .. Times(time)]) { Shorter = shorter };
    }

    /// <summary>An event's name: Sunrise, Sunset.</summary>
    public static string Name(Locale locale, SunEventKind kind)
        => Strings.Get(locale, kind == SunEventKind.Sunrise ? Str.WidgetUi_Sunrise : Str.WidgetUi_Sunset);

    /// <summary>A time of day in the app's clock, in <paramref name="zone"/>.</summary>
    private static string Clock(Locale locale, DateTimeOffset at, TimeZoneInfo zone)
        => LocaleFormat.Time(locale, TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime));

    private static DateOnly Day(DateTimeOffset at, TimeZoneInfo zone) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime);

    /// <summary>A time without its AM or PM ("4:38 PM" is "4:38"); a 24-hour one as it is.</summary>
    private static string Figures(string time)
    {
        var digits = Enumerable.Range(0, time.Length).Where(i => char.IsDigit(time[i])).ToArray();
        return digits.Length == 0 ? time : time[digits[0]..(digits[^1] + 1)];
    }

    /// <summary>A time as a row says it: whole, and without its AM or PM where a narrow row would cut it.</summary>
    private static string[] Times(string time) => Figures(time) is var bare && bare != time ? [time, bare] : [time];

    /// <summary>A reading in its sentence: the value, and what stands after it. A language that puts words before it gets all of it as the value.</summary>
    private static (string Value, string Unit) Around(string text, string value)
        => text.StartsWith(value, StringComparison.Ordinal) ? (value, text[value.Length..]) : (text, string.Empty);

    /// <summary>[S-21251] The minutes alone, rounded down; the event's own last minute is one, never none.</summary>
    private static int Whole(TimeSpan span) => Math.Max(1, (int)Math.Floor(span.TotalMinutes));

    /// <summary>"5h 56m", "42m", "&lt;1m" ([S-22030]).</summary>
    private static string Span(Locale locale, TimeSpan span) => Formatting.Duration(locale, span);

    /// <summary>"5h", under an hour "42m".</summary>
    private static string Hours(Locale locale, TimeSpan span) => span < TimeSpan.FromHours(1) ? Span(locale, span) : Hour(locale, (int)Math.Floor(span.TotalHours));

    private static string Hour(Locale locale, int hours) => Strings.Format(locale, Str.WidgetsB_Units_Hours, ("hours", hours));
}
