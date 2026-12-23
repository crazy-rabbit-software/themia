using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>[S-20956] How the system meters write a rate, an amount moved, and what their span did. Pure.</summary>
public static class MeterWords
{
    private const double Step = 1024;

    /// <summary>[S-20957] Under half a kilobyte a second is nothing: written as 0, and at rest for "Quiet for 3 min".</summary>
    public const double AtRest = Step / 2;

    private static readonly Str[] Units =
        [Str.WidgetsB_Units_Kilobytes, Str.WidgetsB_Units_Megabytes, Str.WidgetsB_Units_Gigabytes, Str.WidgetsB_Units_Terabytes, Str.WidgetsB_Units_Petabytes];

    private const int Mega = 1;

    /// <summary>[S-20957] A rate in three figures at most: "286 KB/s", "3.4 MB/s", "13 MB/s", and from 1000 KB/s "1.0 MB/s"; at rest "0 MB/s".</summary>
    public static string Rate(Locale locale, double bytesPerSecond)
        => Strings.Format(locale, Str.WidgetsB_Units_PerSecond, ("value", Written(locale, bytesPerSecond, decimalsFrom: Mega, atRest: Mega)));

    public static string Rate(double bytesPerSecond) => Rate(Strings.Current, bytesPerSecond);

    /// <summary>[S-20957] The widest a rate is written, whatever it is now: what a wording that holds one is chosen by.</summary>
    public static string RateHeld(Locale locale) => Strings.Format(locale, Str.WidgetsB_Units_PerSecond, ("value", Strings.Format(locale, Units[Mega], ("value", LocaleFormat.Integer(locale, 888)))));

    /// <summary>[S-20957] An amount moved: "320 MB", and from a gigabyte on with one decimal, "11.3 GB".</summary>
    public static string Amount(Locale locale, double bytes) => Written(locale, bytes, decimalsFrom: Mega + 1, atRest: Mega, always: true);

    public static string Amount(double bytes) => Amount(Strings.Current, bytes);

    /// <summary>[S-20957] "21 of 37 GB": the unit once where both have the same.</summary>
    public static string Of(Locale locale, double part, double whole)
    {
        var (used, total) = (Formatting.Bytes(locale, part), Formatting.Bytes(locale, whole));
        var (a, b) = (ReadoutRules.Split(used), ReadoutRules.Split(total));
        return Strings.Format(locale, Str.Readings_Of, ("used", a.Unit == b.Unit ? a.Value : used), ("total", total));
    }

    /// <summary>"Average 30%, 52 °C".</summary>
    public static MeterWording And(Locale locale, MeterWording first, MeterWording second)
    {
        string Both(string a, string b) => Strings.Format(locale, Str.Readings_And, ("first", a), ("second", b));
        return new(Both(first.Text, second.Text), Both(first.Held, second.Held));
    }

    /// <summary>[S-20957] A rate as a card's figure: its unit's first letter where the unit has no room, and in the least card the whole in MB/s ("0.3" beside "3.4").</summary>
    public static MeterWord RateFigure(Locale locale, double bytesPerSecond)
    {
        var word = MeterWord.Of(Rate(locale, bytesPerSecond));
        var unit = word.Unit.TrimStart();
        var mega = double.IsFinite(bytesPerSecond) ? Math.Max(0, bytesPerSecond) / (Step * Step) : 0;
        return word with
        {
            Brief = unit.Length > 0 && char.IsLetter(unit[0]) ? word.Unit[..(word.Unit.Length - unit.Length + 1)] : null,
            Least = LocaleFormat.Number(locale, mega, mega > 0 && mega < 9.95 ? 1 : 0),
        };
    }

    public static MeterWord RateFigure(double bytesPerSecond) => RateFigure(Strings.Current, bytesPerSecond);

    private static string Written(Locale locale, double bytes, int decimalsFrom, int atRest, bool always = false)
    {
        var value = double.IsFinite(bytes) ? Math.Max(0, bytes) / Step : 0;
        if (value < AtRest / Step)
        {
            return Strings.Format(locale, Units[atRest], ("value", LocaleFormat.Integer(locale, 0)));
        }

        var unit = 0;

        // By what is written: 999.6 would be written 1000.
        while (Math.Round(value, MidpointRounding.AwayFromZero) >= 1000 && unit < Units.Length - 1)
        {
            value /= Step;
            unit++;
        }

        var decimals = unit >= decimalsFrom && (always ? value < 99.95 : value < 9.95) ? 1 : 0;
        return Strings.Format(locale, Units[unit], ("value", LocaleFormat.Number(locale, value, decimals)));
    }

    /// <summary>The minutes the span's words say: the span's own, or what of it is filled since a start.</summary>
    public static int Minutes(MeterSpan span)
    {
        ArgumentNullException.ThrowIfNull(span);

        // A minute short of full is full: the oldest part is let go a part at a time.
        return !span.HasReadings || span.Filled.TotalSeconds + 60 >= span.Seconds
            ? Math.Max(1, span.Seconds / 60)
            : Math.Max(1, (int)Math.Round(span.Filled.TotalMinutes));
    }

    /// <summary>"Last hour", "Last 15 min"; filling after a start "Last 12 min".</summary>
    public static string Legend(Locale locale, MeterSpan span) => Said(locale, span, Str.Readings_LegendHour, Str.Readings_LegendMinutes);

    /// <summary><paramref name="what"/> over the span, longest first: "Peak 74% in the last hour", "Peak 74% in 1 h", "Peak 74%".</summary>
    public static IReadOnlyList<MeterWording> During(Locale locale, MeterSpan span, MeterWording what, bool alone = true)
    {
        MeterWording Of(Str hour, Str minutes) => new(Said(locale, span, hour, minutes, what.Text), Said(locale, span, hour, minutes, what.Held));
        var (whole, brief) = (Of(Str.Readings_DuringHour, Str.Readings_DuringMinutes), Of(Str.Readings_DuringHourShort, Str.Readings_DuringMinutesShort));
        return alone ? [whole, brief, what] : [whole, brief];
    }

    /// <summary>"Peak 74%", held at the widest <paramref name="held"/> it can be.</summary>
    public static MeterWording Peak(Locale locale, string value, string held) => new(Strings.Format(locale, Str.Readings_Peak, ("value", value)), Strings.Format(locale, Str.Readings_Peak, ("value", held)));

    /// <summary>"Average 30%".</summary>
    public static MeterWording Average(Locale locale, string value, string held) => new(Strings.Format(locale, Str.Readings_Average, ("value", value)), Strings.Format(locale, Str.Readings_Average, ("value", held)));

    /// <summary>The legend's end: <paramref name="peak"/> with when it was ("Peak 74% at 10:10", "Peak 74% now"), then alone.</summary>
    public static IReadOnlyList<MeterWording> LegendEnds(Locale locale, MeterSpan span, MeterWording peak, DateTimeOffset now)
        => [When(locale, span, peak.Text, now), peak];

    /// <summary>"Peak at 9:47", where the figure stands elsewhere.</summary>
    public static string PeakAt(Locale locale, MeterSpan span, DateTimeOffset now) => When(locale, span, Strings.Get(locale, Str.Readings_PeakAlone), now);

    private static string When(Locale locale, MeterSpan span, string what, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(span);
        return span.PeakIsNow
            ? Strings.Format(locale, Str.Readings_Now, ("what", what))
            : Strings.Format(locale, Str.Readings_At, ("what", what), ("time", LocaleFormat.Time(locale, TimeOnly.FromDateTime((now - span.PeakAgo).LocalDateTime))));
    }

    /// <summary>"Down, peak 8.9 MB/s" over the span, the peak alone, and the direction alone.</summary>
    public static IReadOnlyList<MeterWording> Direction(Locale locale, MeterSpan span, string name, string peak, string held)
        => span is { HasReadings: true }
            ? [.. During(locale, span, new MeterWording(Strings.Format(locale, Str.Readings_DirectionPeak, ("name", name), ("value", peak)), Strings.Format(locale, Str.Readings_DirectionPeak, ("name", name), ("value", held)))), name]
            : [name];

    /// <summary>The row "Average, last hour", short "Average".</summary>
    public static MeterRow AverageRow(Locale locale, MeterSpan span, string value)
        => MeterRow.Of(Said(locale, span, Str.Readings_AverageRowHour, Str.Readings_AverageRowMinutes), value, Strings.Get(locale, Str.Readings_AverageRow));

    /// <summary>"Quiet for 3 min", "Quiet"; none while it is not at rest.</summary>
    public static IReadOnlyList<MeterWording> Quiet(Locale locale, MeterSpan span)
    {
        ArgumentNullException.ThrowIfNull(span);
        MeterWording quiet = Strings.Get(locale, Str.Readings_Quiet);
        var minutes = (int)span.Quiet.TotalMinutes;
        return !span.HasReadings || span.Quiet <= TimeSpan.Zero ? []
            : minutes < 1 ? [quiet]
            : [Strings.Format(locale, Str.Readings_QuietFor, ("time", Strings.Format(locale, Str.Readings_Minutes, ("count", LocaleFormat.Integer(locale, minutes))))), quiet];
    }

    private static string Said(Locale locale, MeterSpan span, Str hour, Str minutes, string what = "")
    {
        var count = Minutes(span);
        return count == 60
            ? Strings.Format(locale, hour, ("what", what))
            : Strings.Format(locale, minutes, ("what", what), ("count", LocaleFormat.Integer(locale, count)));
    }
}
