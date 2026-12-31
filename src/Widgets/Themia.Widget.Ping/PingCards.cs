using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.Ping;

/// <summary>[S-22340] What a ping fact is said from: the host and the prober's points, the oldest first.</summary>
/// <param name="Host">Who is asked.</param>
/// <param name="Window">How many probes the statistic covers.</param>
/// <param name="Points">The newest points held.</param>
/// <param name="Added">How many points the series ever had.</param>
internal sealed record PingRead(string Host, int Window, IReadOnlyList<SeriesPoint> Points, long Added);

/// <summary>
/// [S-22340]..[S-22347] What each ping fact says on the one card: its statistic, the word or the loss that judges it, the time it covers and
/// its probes as a graph. Pure.
/// </summary>
internal static class PingCards
{
    /// <summary>[S-22341] How many probes in a row, the newest among them, make a host that does not answer now: one alone is chance.</summary>
    private const int Silent = 2;

    /// <summary>The least a graph's top stands for, in ms, as the ping meter's.</summary>
    private const double Floor = 1;

    /// <summary>[S-22347] The widest an answer is written: in whole milliseconds; from a second on it is shorter ("1.4 s").</summary>
    private const double Widest = 888;

    public static FactCard Of(Locale locale, string key, PingRead read)
    {
        ArgumentNullException.ThrowIfNull(read);
        var window = Newest(read.Points, read.Window);
        var probes = Probed(window);
        var stats = Stats(probes);
        FactCard Unread(params IReadOnlyList<FactWords> why) => FactCard.Unread(Names(locale, key), Tags(locale, key), why);
        if (stats.Sent == 0)
        {
            return Unread(Str.Facts_Reading.In(locale));
        }

        if (key is "loss" or "answered")
        {
            return Losses(locale, key, read, window, stats);
        }

        if (stats.Answered == 0)
        {
            return Unread(new FactWords(PingStr.PingFacts_Card_HostSilent.Format(locale, ("host", read.Host)), PingStr.PingFacts_Card_NoAnswer.Text(locale)));
        }

        var value = key switch
        {
            "average" => stats.Average,
            "minimum" => stats.Min,
            "maximum" => stats.Max,
            "jitter" => stats.Jitter,
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "no such ping fact"),
        };
        if (value is not { } ms)
        {
            // One answer has nothing to differ from: more come while the window fills, a lossy host has no more.
            return Unread(stats.Sent < read.Window ? Str.Facts_Reading.In(locale) : PingStr.PingFacts_Card_OneAnswer.Text(locale));
        }

        var silent = probes.Count >= Silent && probes.TakeLast(Silent).All(p => p.Missed);
        var level = silent ? null : key switch
        {
            "average" => FactLevels.Latency(locale, ms),
            "jitter" => FactLevels.Jitter(locale, Judged(ms)),
            _ => null,
        };

        FactWords lead = silent ? new FactWords(PingStr.PingFacts_Card_SilentNow.Text(locale), PingStr.PingFacts_Card_NoAnswer.Text(locale))
            : level?.Said ?? Averaged(stats.Average!.Value, Averaged(Widest));
        return new FactCard(Names(locale, key), [Figure(locale, key, ms)])
        {
            Tags = Tags(locale, key),
            Level = level,
            Context = [lead, Span(locale, window.Count), read.Host],
            Graph = Graph(read, window),
        };

        FactWords Averaged(double average, params IReadOnlyList<FactWords> held)
            => new(PingStr.PingFacts_Card_Average.Format(locale, ("time", Formatting.Latency(locale, average))), PingStr.PingFacts_Card_AverageShort.Format(locale, ("time", Formatting.Latency(locale, average)))) { Held = held };
    }

    /// <summary>[S-22344] Packet loss and the pings answered: nothing lost is said in words.</summary>
    private static FactCard Losses(Locale locale, string key, PingRead read, IReadOnlyList<SeriesPoint> window, PingWindowStats stats)
    {
        var lost = stats.Sent - stats.Answered;
        var loss = key == "loss";

        // The most it can count is every probe of a full window.
        var (of, most) = (Of(stats.Answered, stats.Sent), Of(read.Window, read.Window));
        FactWords all = new(Said(most), PingStr.PingFacts_Card_AllAnswered.Text(locale), PingStr.PingFacts_Card_NoneLost.Text(locale));
        FactWords answered = new(Said(of), of) { Held = [new FactWords(Said(most), most)] };
        return new FactCard(Names(locale, key), [FactFigure.Read(loss ? Formatting.Percent(locale, stats.Loss!.Value) : of) with { Held = [FactFigure.Read(loss ? Formatting.Percent(locale, 1) : most)] }])
        {
            Tags = Tags(locale, key),
            Level = FactLevels.Loss(locale, lost, stats.Sent),
            Note = lost > 0 ? null
                : loss ? new FactWords(answered.Ways[0], PingStr.PingFacts_Card_AllAnswered.Text(locale), PingStr.PingFacts_Card_NoneLost.Text(locale)) { Held = [all] }
                : PingStr.PingFacts_Card_NoneLost.Text(locale),
            Context = [.. loss && lost > 0 ? [answered] : Array.Empty<FactWords>(), Span(locale, window.Count), read.Host],
        };

        string Of(int count, int sent) => PingStr.Details_Ping_AnsweredOf.Format(locale, ("answered", LocaleFormat.Integer(locale, count)), ("sent", LocaleFormat.Integer(locale, sent)));
        string Said(string counted) => PingStr.PingFacts_Card_Answered.Format(locale, ("count", counted));
    }

    /// <summary>[S-22343] The probes over the window, up to their slowest.</summary>
    private static FactHistory Graph(PingRead read, IReadOnlyList<SeriesPoint> window)
    {
        var (span, top) = Drawn(window, read.Window, read.Added);
        return new FactHistory(new MeterPlot(span, top) { Floor = Floor });
    }

    /// <summary>The points as a graph's span of <paramref name="size"/>, a probe a part: one lost, not asked or before the first is a gap.</summary>
    private static (MeterSpan Span, double Top) Drawn(IReadOnlyList<SeriesPoint> points, int size, long added)
    {
        var values = Enumerable.Repeat(double.NaN, size - points.Count).Concat(points.Select(p => p.Answer ?? double.NaN)).ToArray();
        var peak = -1;
        for (var i = 0; i < values.Length; i++)
        {
            if (double.IsFinite(values[i]) && (peak < 0 || values[i] >= values[peak]))
            {
                peak = i;
            }
        }

        var highest = peak < 0 ? double.NaN : values[peak];
        var span = new MeterSpan(size * SystemCadence.PeriodSeconds(SystemSource.Ping), values, values, added - 1)
        {
            // [S-24121] What the bars and the line are drawn from, each probe one.
            Readings = values,
            Kept = added,
            Highest = highest,
            Now = values[^1],
            PeakPart = peak,
            PeakAgo = TimeSpan.FromSeconds((values.Length - 1 - peak) * SystemCadence.PeriodSeconds(SystemSource.Ping)),
        };
        return (span, Math.Max(Floor, peak < 0 ? Floor : highest));
    }

    // ---- words ------------------------------------------------------------------------------------------------

    private static FactFigure Figure(Locale locale, string key, double ms) => FactFigure.Read(key == "jitter" ? Swing(locale, ms) : Formatting.Latency(locale, ms)) with { Held = [FactFigure.Read(Formatting.Latency(locale, Widest))] };

    /// <summary>A jitter as the ping meter writes it: with a decimal under 10 ms, where the whole number would be most of it.</summary>
    private static string Swing(Locale locale, double ms)
        => ms < 9.95 ? Str.WidgetsB_Units_Milliseconds.In(locale, ("value", LocaleFormat.Number(locale, ms, 1))) : Formatting.Latency(locale, ms);

    /// <summary>The jitter its word is taken from: "9.9 ms" is still under 10.</summary>
    private static double Judged(double ms) => ms < 9.95 ? Math.Floor(ms) : ms;

    /// <summary>[S-22342] "last 5m", the time <paramref name="probes"/> cover, what is under the last minute cut; under one "last 50s".</summary>
    private static FactWords Span(Locale locale, int probes)
    {
        var length = Length(locale, probes);
        return new FactWords(PingStr.PingFacts_Card_LastLength.Format(locale, ("length", length)), length);
    }

    private static string Length(Locale locale, int probes) => Formatting.Duration(locale, TimeSpan.FromSeconds(probes * SystemCadence.PeriodSeconds(SystemSource.Ping)), 1);

    private static IReadOnlyList<string> Names(Locale locale, string key) => key switch
    {
        "average" => [PingStr.PingFacts_PingAverage_Label.Text(locale)],
        "minimum" => [PingStr.PingFacts_PingMinimum_Label.Text(locale)],
        "maximum" => [PingStr.PingFacts_PingMaximum_Label.Text(locale)],
        "jitter" => [PingStr.PingFacts_PingJitter_Label.Text(locale), PingStr.Details_Ping_Jitter.Text(locale)],
        "loss" => [PingStr.PingFacts_PingLoss_Label.Text(locale)],
        "answered" => [PingStr.PingFacts_PingAnswered_Label.Text(locale), PingStr.Details_Ping_Answered.Text(locale)],
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "no such ping fact"),
    };

    /// <summary>The names of a small card, the shorter one for where the first leaves the figure no room.</summary>
    private static IReadOnlyList<string> Tags(Locale locale, string key) => key switch
    {
        "minimum" => [Tag(locale, key), PingStr.PingFacts_Card_TagLeast.Text(locale)],
        "maximum" => [Tag(locale, key), PingStr.PingFacts_Card_TagMost.Text(locale)],
        "answered" => [Tag(locale, key), PingStr.PingFacts_Card_TagOk.Text(locale)],
        _ => [Tag(locale, key)],
    };

    private static string Tag(Locale locale, string key) => (key switch
    {
        "average" => PingStr.PingFacts_Card_TagAverage,
        "minimum" => PingStr.PingFacts_Card_TagFastest,
        "maximum" => PingStr.PingFacts_Card_TagSlowest,
        "jitter" => PingStr.Details_Ping_Jitter,
        "loss" => PingStr.PingFacts_Card_TagLoss,
        _ => PingStr.PingFacts_Card_TagAnswered,
    }).Text(locale);

    private static string In(this Str text, Locale locale, params StringArg[] args) => Strings.Format(locale, text, args);

    // ---- the probes -------------------------------------------------------------------------------------------

    private static IReadOnlyList<SeriesPoint> Newest(IReadOnlyList<SeriesPoint> points, int count) => [.. points.Skip(Math.Max(0, points.Count - count))];

    /// <summary>The points somebody was asked at: one of a time the PC slept is no lost probe.</summary>
    private static List<SeriesPoint> Probed(IReadOnlyList<SeriesPoint> points) => [.. points.Where(p => p.Missed || double.IsFinite(p.First))];

    private static PingWindowStats Stats(List<SeriesPoint> probes)
    {
        var window = new PingWindow(Math.Max(1, probes.Count));
        foreach (var probe in probes)
        {
            window.Add(probe.Answer);
        }

        return window.Stats();
    }
}
