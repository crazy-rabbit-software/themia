using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;

namespace Themia.Widget.Ping;

/// <summary>
/// [S-21382] [S-21383] [S-21384] What the ping card writes, from what its probes say (<see cref="PingHour"/>). Each line is a list of
/// wordings, longest first: the card draws the first that fits whole. The host stands in the title and is never said here.
/// </summary>
internal static class PingWords
{
    /// <summary>
    /// [S-21382] The line under the latency. Answering: the word, then what was lost ("Quick, none lost"); with losses the loss
    /// comes first ("3 lost, quick"), a quick line that loses answers being no quick line. Silent: for how long. Before the
    /// first probe is back: that it is asked.
    /// </summary>
    /// <param name="spans">The span in words, longest first ("in the last hour", "in 1 h"), where the line says it itself; none where another part of the card does.</param>
    public static IReadOnlyList<string> Context(Locale locale, PingHour hour, params IReadOnlyList<string> spans)
    {
        ArgumentNullException.ThrowIfNull(hour);
        ArgumentNullException.ThrowIfNull(spans);
        switch (hour.Status)
        {
            case PingStatus.Checking:
                return [PingStats.StatusText(locale, PingStatus.Checking)];
            case PingStatus.Offline:
                return Time(locale, hour.SilentFor) is { } time
                    ? [PingStr.Ping_NoAnswerFor.Format(locale, ("time", time)), PingStr.Ping_SilentFor.Format(locale, ("time", time))]
                    : [PingStr.Ping_NoAnswer.Text(locale)];
            default:
                return hour.Lost > 0 ? Lost(locale, hour, spans) : NoneLost(locale, hour, spans);
        }
    }

    /// <summary>[S-21383] The span's slowest answer: "Slowest 38 ms in the last hour", then without the span; none without an answer.</summary>
    public static IReadOnlyList<string> Slowest(Locale locale, PingHour hour, params IReadOnlyList<string> spans)
    {
        ArgumentNullException.ThrowIfNull(hour);
        ArgumentNullException.ThrowIfNull(spans);
        if (hour.Stats.Max is not { } slowest)
        {
            return [];
        }

        var time = Formatting.Latency(locale, slowest);
        return [.. spans.Select(span => PingStr.Ping_SlowestIn.Format(locale, ("time", time), ("span", span))), PingStr.Ping_Slowest.Format(locale, ("time", time))];
    }

    /// <summary>[S-21383] The slowest answer over the graph, with when it was: "Slowest 38 ms at 10:33", then without it.</summary>
    /// <param name="now">The newest point's moment.</param>
    public static IReadOnlyList<string> SlowestAt(Locale locale, PingHour hour, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(hour);
        if (hour.Stats.Max is not { } slowest || hour.SlowestAgo is not { } ago)
        {
            return [];
        }

        var time = Formatting.Latency(locale, slowest);
        var clock = LocaleFormat.Time(locale, (now - ago).ToLocalTime().DateTime, HourCycle.Locale);
        return [PingStr.Ping_SlowestAt.Format(locale, ("time", time), ("clock", clock)), PingStr.Ping_Slowest.Format(locale, ("time", time))];
    }

    /// <summary>
    /// [S-21384] The rows in the order a larger card adds them: the average over the span, the fastest answer, how much it varies
    /// (the jitter), how many were answered. What there is no answer for has no row.
    /// </summary>
    /// <param name="over">The span alone in words: "last hour".</param>
    /// <param name="narrow">Whether the rows are too narrow for the whole names: "Average" for "Average, last hour".</param>
    public static IReadOnlyList<FactRow> Facts(Locale locale, PingHour hour, string over, bool narrow = false)
    {
        ArgumentNullException.ThrowIfNull(hour);
        var facts = new List<FactRow>(4);
        if (hour.Stats.Average is { } average)
        {
            facts.Add(new FactRow(narrow ? PingStr.Ping_Facts_AverageShort.Text(locale) : PingStr.Ping_Facts_AverageOver.Format(locale, ("span", over)), FactValue.Figure(Formatting.Latency(locale, average))));
        }

        if (hour.Stats.Min is { } fastest)
        {
            facts.Add(new FactRow(PingStr.Ping_Facts_Fastest.Text(locale), FactValue.Figure(Formatting.Latency(locale, fastest))));
        }

        if (hour.Stats.Jitter is { } jitter)
        {
            facts.Add(new FactRow(PingStr.Ping_Facts_VariesBy.Text(locale), FactValue.Figure(Swing(locale, jitter))));
        }

        if (hour.Stats.Sent > 0)
        {
            var answered = LocaleFormat.Integer(locale, hour.Stats.Answered);
            var text = PingStr.Ping_Facts_AnsweredOf.Format(locale, ("answered", answered), ("sent", LocaleFormat.Integer(locale, hour.Stats.Sent)));
            facts.Add(new FactRow(PingStr.Ping_Facts_Answered.Text(locale), FactValue.Of(text, answered)));
        }

        return facts;
    }

    private static IReadOnlyList<string> NoneLost(Locale locale, PingHour hour, IReadOnlyList<string> spans)
    {
        if (hour.Pace is not { } pace)
        {
            return [.. spans.Select(span => PingStr.Ping_NoneLostIn.Format(locale, ("span", span))), PingStr.Ping_NoneLost.Text(locale)];
        }

        var word = Word(pace).Text(locale);
        return
        [
            .. spans.Select(span => PingStr.Ping_PaceNoneLostIn.Format(locale, ("pace", word), ("span", span))),
            PingStr.Ping_PaceNoneLost.Format(locale, ("pace", word)),
            word,
        ];
    }

    private static IReadOnlyList<string> Lost(Locale locale, PingHour hour, IReadOnlyList<string> spans)
    {
        var count = LocaleFormat.Integer(locale, hour.Lost);
        var bare = PingStr.Ping_Lost.Format(locale, ("count", count));
        if (hour.Pace is not { } pace)
        {
            return [.. spans.Select(span => PingStr.Ping_LostIn.Format(locale, ("count", count), ("span", span))), bare];
        }

        var word = After(pace).Text(locale);
        return
        [
            .. spans.Select(span => PingStr.Ping_LostInPace.Format(locale, ("count", count), ("span", span), ("pace", word))),
            PingStr.Ping_LostPace.Format(locale, ("count", count), ("pace", word)),
            bare,
        ];
    }

    /// <summary>The word at a line's start.</summary>
    private static PingStr Word(PingPace pace) => pace switch
    {
        PingPace.Quick => PingStr.Ping_Pace_Quick,
        PingPace.Fine => PingStr.Ping_Pace_Fine,
        PingPace.Slow => PingStr.Ping_Pace_Slow,
        PingPace.VerySlow => PingStr.Ping_Pace_VerySlow,
        _ => throw new ArgumentOutOfRangeException(nameof(pace), pace, "no such pace"),
    };

    /// <summary>The word after a comma.</summary>
    private static PingStr After(PingPace pace) => pace switch
    {
        PingPace.Quick => PingStr.Ping_Pace_QuickAfter,
        PingPace.Fine => PingStr.Ping_Pace_FineAfter,
        PingPace.Slow => PingStr.Ping_Pace_SlowAfter,
        PingPace.VerySlow => PingStr.Ping_Pace_VerySlowAfter,
        _ => throw new ArgumentOutOfRangeException(nameof(pace), pace, "no such pace"),
    };

    /// <summary>A silence in whole minutes, an hour the most that is held; null under one minute.</summary>
    private static string? Time(Locale locale, TimeSpan silence) => (int)silence.TotalMinutes switch
    {
        < 1 => null,
        >= 60 => PingStr.Ping_Hour.Text(locale),
        var minutes => PingStr.Ping_Minutes.Format(locale, ("count", LocaleFormat.Integer(locale, minutes))),
    };

    /// <summary>A jitter: with a decimal under 10 ms, where the whole number would be most of it.</summary>
    private static string Swing(Locale locale, double ms)
        => ms < 9.95 ? Strings.Format(locale, Str.WidgetsB_Units_Milliseconds, ("value", LocaleFormat.Number(locale, ms, 1))) : Formatting.Latency(locale, ms);
}
