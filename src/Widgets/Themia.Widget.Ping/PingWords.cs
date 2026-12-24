using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.Ping;

/// <summary>
/// [S-21382] [S-21383] [S-21384] What the ping card writes, from what its probes say (<see cref="PingHour"/>). Each line is a list of
/// wordings, longest first: the card draws the first that fits whole. The host stands in the title and is never said here.
/// </summary>
internal static class PingWords
{
    /// <summary>
    /// [S-21382] The line under the latency of a host that answers: the word, then what was lost ("Quick, none lost"); with losses the
    /// loss comes first and the word names what it judges ("3 lost, pace quick"): "30 lost, fine" would call the loss fine.
    /// </summary>
    public static IReadOnlyList<MeterWording> Context(Locale locale, PingHour hour)
    {
        ArgumentNullException.ThrowIfNull(hour);
        if (Loss(locale, hour) is { } lost)
        {
            if (hour.Pace is not { } slow)
            {
                return [lost];
            }

            var after = Held(locale, slow, After);
            string Both(string loss, string word) => PingStr.Ping_LostPace.Format(locale, ("lost", loss), ("pace", word));
            return [new(Both(lost.Text, after.Text), Both(lost.Held, after.Held)), lost];
        }

        if (hour.Pace is not { } pace)
        {
            return [PingStr.Ping_NoneLost.Text(locale)];
        }

        var word = Held(locale, pace, Word);
        string With(string text) => PingStr.Ping_PaceNoneLost.Format(locale, ("pace", text));
        MeterWording both = new(With(word.Text), With(word.Held));
        return [both, word];
    }

    /// <summary>[S-21382] "3 lost", all a line or a row says of a host that loses answers: the pace beside it would cost the row its graph. Null: none was lost.</summary>
    public static MeterWording? Loss(Locale locale, PingHour hour)
    {
        ArgumentNullException.ThrowIfNull(hour);
        string Said(int count) => PingStr.Ping_Lost.Format(locale, ("count", LocaleFormat.Integer(locale, count)));
        return hour.Lost > 0 ? new MeterWording(Said(hour.Lost), Said(888)) : default(MeterWording?);
    }

    /// <summary>[S-21382] How long a silent host has not answered: "No answer for 3m", "For 3m"; under a minute "No answer".</summary>
    public static IReadOnlyList<MeterWording> Silent(Locale locale, PingHour hour)
    {
        ArgumentNullException.ThrowIfNull(hour);
        if (hour.SilentFor < TimeSpan.FromMinutes(1))
        {
            return [PingStr.Ping_NoAnswer.Text(locale)];
        }

        MeterWording Said(PingStr words)
        {
            string At(TimeSpan time) => words.Format(locale, ("time", Formatting.Duration(locale, time)));
            return new(At(hour.SilentFor), FigureTemplate.Of(At(LongSilence)));
        }

        return [Said(PingStr.Ping_NoAnswerFor), Said(PingStr.Ping_SilentFor)];
    }

    /// <summary>What a silence is held at: it grows by the minute and the card keeps its form.</summary>
    private static readonly TimeSpan LongSilence = new(23, 58, 0);

    /// <summary>[S-21383] The span's slowest answer: "Slowest 38 ms".</summary>
    public static MeterWording Slowest(Locale locale, double ms)
    {
        string Said(double latency) => PingStr.Ping_Slowest.Format(locale, ("time", Formatting.Latency(locale, latency)));
        return new(Said(ms), Said(888)) { OfGraph = true };
    }

    /// <summary>
    /// [S-21384] The rows in the order a larger card adds them: the average over the span, the fastest answer, how much it varies
    /// (the jitter), how many were answered. What there is no answer for has no row.
    /// </summary>
    public static IReadOnlyList<MeterRow> Rows(Locale locale, PingHour hour)
    {
        ArgumentNullException.ThrowIfNull(hour);
        var rows = new List<MeterRow>(4);
        if (hour.Stats.Average is { } average)
        {
            rows.Add(MeterWords.AverageRow(locale, Formatting.Latency(locale, average), Formatting.Latency(locale, 888)));
        }

        if (hour.Stats.Min is { } fastest)
        {
            rows.Add(MeterRow.Of(PingStr.Ping_Facts_Fastest.Text(locale), Formatting.Latency(locale, fastest)) with { Held = Formatting.Latency(locale, 888) });
        }

        if (hour.Stats.Jitter is { } jitter)
        {
            rows.Add(MeterRow.Of(PingStr.Ping_Facts_VariesBy.Text(locale), Swing(locale, jitter)) with { Held = Formatting.Latency(locale, 888) });
        }

        if (hour.Stats.Sent > 0)
        {
            string Of(int answered) => Strings.Format(locale, Str.Readings_Of, ("used", LocaleFormat.Integer(locale, answered)), ("total", LocaleFormat.Integer(locale, hour.Stats.Sent)));
            rows.Add(MeterRow.Of(PingStr.Ping_Facts_Answered.Text(locale), Of(hour.Stats.Answered)) with { Held = FigureTemplate.Of(Of(hour.Stats.Sent)) });
        }

        return rows;
    }

    /// <summary>A pace's word, held at the longest of the four: a line gone slow does not change what the card says.</summary>
    private static MeterWording Held(Locale locale, PingPace pace, Func<PingPace, PingStr> word)
        => new(word(pace).Text(locale), Enum.GetValues<PingPace>().Select(p => word(p).Text(locale)).MaxBy(text => text.Length)!);

    /// <summary>The word at a line's start.</summary>
    private static PingStr Word(PingPace pace) => pace switch
    {
        PingPace.Quick => PingStr.Ping_Pace_Quick,
        PingPace.Fine => PingStr.Ping_Pace_Fine,
        PingPace.Slow => PingStr.Ping_Pace_Slow,
        PingPace.VerySlow => PingStr.Ping_Pace_VerySlow,
        _ => throw new ArgumentOutOfRangeException(nameof(pace), pace, "no such pace"),
    };

    /// <summary>The word after "pace".</summary>
    private static PingStr After(PingPace pace) => pace switch
    {
        PingPace.Quick => PingStr.Ping_Pace_QuickAfter,
        PingPace.Fine => PingStr.Ping_Pace_FineAfter,
        PingPace.Slow => PingStr.Ping_Pace_SlowAfter,
        PingPace.VerySlow => PingStr.Ping_Pace_VerySlowAfter,
        _ => throw new ArgumentOutOfRangeException(nameof(pace), pace, "no such pace"),
    };

    /// <summary>A jitter: with a decimal under 10 ms, where the whole number would be most of it.</summary>
    private static string Swing(Locale locale, double ms)
        => ms < 9.95 ? Strings.Format(locale, Str.WidgetsB_Units_Milliseconds, ("value", LocaleFormat.Number(locale, ms, 1))) : Formatting.Latency(locale, ms);
}
