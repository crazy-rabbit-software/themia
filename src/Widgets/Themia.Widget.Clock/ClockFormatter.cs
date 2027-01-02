using System.Globalization;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Sdk.Faces;
using Themia.Sdk.Kit;
using Themia.Widget.Clock;

namespace Themia.Core.Widgets;

/// <summary>What a clock widget shows at one instant. Plain data, so the view is a pure projection.</summary>
public readonly record struct ClockReading(string Time, string? Meridiem, double HourAngle, double MinuteAngle, double SecondAngle);

/// <summary>
/// Turns an instant plus a <see cref="ClockConfig"/> into display strings and hand angles.
/// <para>
/// [S-1106] Names, dates and the meridiem come from the locale the caller passes (<see cref="LocaleFormat"/>),
/// not from <see cref="Strings.Current"/>, so a test pins the language. [S-3773] The 12/24-hour
/// choice is the shared regional setting (<see cref="RegionFormat"/>), passed in for the same reason.
/// </para>
/// </summary>
public static class ClockFormatter
{
    public static ClockReading Read(DateTimeOffset utcNow, ClockConfig config, Locale locale, bool use24Hour)
    {
        ArgumentNullException.ThrowIfNull(config);

        var zone = config.ResolveTimeZone();
        var local = TimeZoneInfo.ConvertTime(utcNow, zone);

        var hour24 = local.Hour;

        // The app's one wording of a time ([S-21473]), in the language's own digits and with its own separator; its AM or PM apart, for
        // the face stands it beside the figures.
        var whole = LocaleFormat.Time(locale, local.DateTime, use24Hour ? HourCycle.H24 : HourCycle.H12, config.DrawsSeconds);
        var meridiem = use24Hour ? null : hour24 < 12 ? LocaleFormat.Am(locale) : LocaleFormat.Pm(locale);
        var time = meridiem is null ? whole : whole.Replace(meridiem, string.Empty, StringComparison.Ordinal).Trim();

        // [S-51] Hands sweep rather than step, so an analog face reads correctly between ticks. A
        // face without its second hand is drawn once a minute ([S-52]): its minute hand stands on the
        // whole minute, so the face it is drawn with is right for the whole of that minute.
        var secondAngle = local.Second * 6.0;
        var minuteAngle = (local.Minute * 6.0) + (config.DrawsSeconds ? local.Second * 0.1 : 0);
        var hourAngle = ((hour24 % 12) * 30.0) + (local.Minute * 0.5);

        return new ClockReading(time, meridiem, hourAngle, minuteAngle, secondAngle);
    }

    /// <summary>
    /// [S-1483] [S-659] The wider of the language's AM and PM markers, which the clock's row is
    /// measured with (<see cref="HeroFit.Ems"/>): Tamil's "பிற்பகல்" is four times as wide as "PM"
    /// and clipped a tall clock while the ladder still counted it as two letters.
    /// </summary>
    public static string WidestMeridiem(Locale locale)
        => HeldTime.Widest([LocaleFormat.Am(locale), LocaleFormat.Pm(locale)]);

    /// <summary>[S-6013] The word clock's sentence for this instant, in the clock's zone and <paramref name="locale"/>.</summary>
    public static string Words(DateTimeOffset utcNow, ClockConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);

        var local = TimeZoneInfo.ConvertTime(utcNow, config.ResolveTimeZone());
        return WordClock.Compose(locale, local.Hour, local.Minute);
    }

    /// <summary>
    /// [S-1482] The label over the time: the city of a chosen zone ("Tokyo"), else nothing: a clock on
    /// the machine's own zone stays label-free, the classic look; a name of the user's own stands in its place (<see cref="City"/>). (The original also dropped the label when the chosen zone <i>was</i> the local one; a
    /// Windows zone covers many cities, so here choosing any city labels the clock with it.)
    /// </summary>
    public static string? Label(ClockConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        return config.IsWorldClock && ZoneCatalog.Find(config.TimeZoneId) is { } entry ? entry.City : null;
    }

    /// <summary>
    /// [S-15802] [S-21474] The city of a world clock (<see cref="Label"/>) with what its line says of it (<see cref="Relations"/>); for a
    /// zone chosen that this Windows does not resolve, why the face tells local time, in the city's place (WR-10: the face stays and
    /// says why, in the longest wording that stands whole). [S-25141] The clock's name stands where the city's would, before the same words, and alone
    /// on this PC's own zone. Null for a clock without a name on this PC's own zone: it has no such line.
    /// </summary>
    public static ClockCity? City(DateTimeOffset utcNow, ClockConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        return (Isolated(config.Name) ?? Label(config)) is { } said && !config.ZoneMissing
            ? new ClockCity(said, config.IsWorldClock ? Relations(utcNow, config.ResolveTimeZone(), TimeZoneInfo.Local, config.OffsetMode, locale) : [])
            : config.ZoneMissing ? new ClockCity(ClockStr.Clock_ZoneMissing.Text(locale), [])
            {
                Shorter = [ClockStr.Clock_ZoneMissingShort.Text(locale), ClockStr.Clock_ZoneMissingShortest.Text(locale)],
            }
            : null;
    }

    /// <summary>[S-25143] What opens and closes a text whose direction is its own.</summary>
    private const string Opens = "\u2068", Closes = "\u2069";

    /// <summary>[S-25143] A name in a direction of its own: its letters do not draw the figures of "8h ahead" to their side.</summary>
    private static string? Isolated(string? name) => name is null ? null : Opens + name + Closes;

    /// <summary>
    /// [S-25142] What the clock's line says when it is pointed at, where the name stands in the city's place: the city; <paramref name="cut"/>: the
    /// whole name too. Null: the line says it all itself.
    /// </summary>
    public static string? Tip(ClockConfig config, bool cut)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.Name is not { } name || config.ZoneMissing)
        {
            return null;
        }

        var city = string.Equals(Label(config), name, StringComparison.OrdinalIgnoreCase) ? null : Label(config);
        return !cut ? city : city is null ? name : name + "\n" + city;
    }

    /// <summary>
    /// [S-21474] What a city's line says after its name, the longest wording first: "tomorrow, 8h ahead", "tomorrow"; "8h ahead"
    /// alone while the date there is this PC's. The day is one comparison of the two dates at this instant.
    /// </summary>
    public static IReadOnlyList<string> Relations(DateTimeOffset utcNow, TimeZoneInfo there, TimeZoneInfo here, ClockOffsetMode mode, Locale locale)
    {
        var (far, near) = (TimeZoneInfo.ConvertTime(utcNow, there), TimeZoneInfo.ConvertTime(utcNow, here));
        var day = far.Date.CompareTo(near.Date) switch
        {
            > 0 => ClockStr.Clock_Tomorrow.Text(locale),
            < 0 => ClockStr.Clock_Yesterday.Text(locale),
            _ => null,
        };
        var offset = mode switch
        {
            ClockOffsetMode.Utc => UtcText(far.Offset),
            ClockOffsetMode.Local => LocalText(far.Offset - near.Offset, locale),
            _ => null,
        };
        return (day, offset) switch
        {
            (null, null) => [],
            (null, { } alone) => [alone],
            ({ } alone, null) => [alone],
            ({ } first, { } second) => [ClockStr.Clock_DayAndOffset.Format(locale, ("day", first), ("offset", second)), first],
        };
    }

    /// <summary>[S-21474] "8h ahead", "3h 30m behind", "45m ahead", "same time as here": a zone from this PC's, the time between in the app's one wording of a length of time (<see cref="Formatting.Duration(Locale, TimeSpan)"/>).</summary>
    public static string LocalText(TimeSpan difference, Locale locale)
    {
        if (difference == TimeSpan.Zero)
        {
            return ClockStr.WidgetsA_Clock_Offset_SameAsLocal.Text(locale);
        }

        var time = Formatting.Duration(locale, difference.Duration());
        return (difference > TimeSpan.Zero ? ClockStr.Clock_Ahead : ClockStr.Clock_Behind).Format(locale, ("time", time));
    }

    /// <summary>[S-1485] "UTC+2", "UTC+5:30", "UTC−3", "UTC": a zone from UTC, Latin in every language beside "UTC" ([S-1115]). Minus is U+2212, the typographic sign.</summary>
    public static string UtcText(TimeSpan offset)
    {
        if (offset == TimeSpan.Zero)
        {
            return "UTC";
        }

        var (sign, magnitude) = (offset < TimeSpan.Zero ? "−" : "+", offset.Duration());
        return magnitude.Minutes == 0 ? $"UTC{sign}{(int)magnitude.TotalHours}" : $"UTC{sign}{(int)magnitude.TotalHours}:{magnitude.Minutes:D2}";
    }

    /// <summary>[S-21473] Everything the clock's faces say at this instant (<see cref="ClockFace"/>).</summary>
    public static ClockSays Says(DateTimeOffset utcNow, ClockConfig config, Locale locale, bool use24Hour)
    {
        ArgumentNullException.ThrowIfNull(config);
        var reading = Read(utcNow, config, locale, use24Hour);
        var between = reading.Time.First(c => !char.IsDigit(c)).ToString();
        var parts = reading.Time.Split(between);
        var words = config.Style == ClockStyle.Word ? new ClockWords(Words(utcNow, config, locale), WordClock.Day(locale), WordClock.Lead(locale)) : null;
        return new ClockSays(
            parts[0],
            parts[1],
            parts.Length > 2 ? parts[2] : null,
            reading.Meridiem,
            use24Hour ? null : WidestMeridiem(locale),
            FigureTemplate.OfTime(LocaleFormat.Digits(locale, "10")),
            City(utcNow, config, locale),
            words) { Between = between };
    }

    /// <summary>[S-24903] The sample's instant: the sample day's time on this PC, whatever zone the clock shows, so another city's clock says the time it is there then.</summary>
    internal static DateTimeOffset SampleTime => Themia.Sdk.Samples.SampleDay.At(Themia.Sdk.Samples.SampleDay.Today, Themia.Sdk.Samples.SampleDay.Time.Add(TimeSpan.FromSeconds(18)), TimeZoneInfo.Local);
}
