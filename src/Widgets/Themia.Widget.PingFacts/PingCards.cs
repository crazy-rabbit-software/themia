using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.PingFacts;

/// <summary>[S-22340] What a ping fact is said from: the host and the prober's points, the oldest first.</summary>
/// <param name="Host">Who is asked.</param>
/// <param name="Window">How many probes the statistic covers.</param>
/// <param name="Points">The newest points held: the window's at least, up to the hour's for a card that shows it.</param>
/// <param name="Added">How many points the series ever had.</param>
internal sealed record PingRead(string Host, int Window, IReadOnlyList<SeriesPoint> Points, long Added);

/// <summary>
/// [S-22340]..[S-22347] What each ping fact says on the one card: its statistic, the word or the loss that judges it, the time it covers, its
/// probes as a line or as ticks, and the statistics beside it. Pure.
/// </summary>
internal static class PingCards
{
    /// <summary>The probes in a minute and in an hour.</summary>
    private const int Minute = 60 / SystemCadence.PingSeconds, Hour = 60 * Minute;

    /// <summary>[S-22341] How many probes in a row, the newest among them, make a host that does not answer now: one alone is chance.</summary>
    private const int Silent = 2;

    /// <summary>The least a graph's top stands for, in ms, as the ping meter's.</summary>
    private const double Floor = 1;

    /// <summary>[S-22347] The widest an answer is written: in whole milliseconds; from a second on it is shorter ("1.4 s").</summary>
    private const double Widest = 888;

    /// <summary>The probes a line 60 wide has room for.</summary>
    private const int Small = 60;

    /// <summary>How many points a card asks for.</summary>
    public static int Wanted(string key, int window, FactReach reach)
        => reach.Wide || (reach.Other && key is "loss" or "answered") ? Math.Max(window, Hour) : window;

    public static FactCard Of(Locale locale, string key, PingRead read)
    {
        ArgumentNullException.ThrowIfNull(read);
        var window = Newest(read.Points, read.Window);
        var probes = Probed(window);
        var stats = Stats(probes);
        FactCard Unread(params IReadOnlyList<FactWords> why) => FactCard.Unread(FactClass.Live, Names(locale, key), Tags(locale, key), why);
        if (stats.Sent == 0)
        {
            return Unread(Str.Facts_Reading.In(locale));
        }

        if (key is "loss" or "answered")
        {
            return Losses(locale, key, read, window, probes, stats);
        }

        if (stats.Answered == 0)
        {
            return Unread(new FactWords(PingFactsStr.PingFacts_Card_HostSilent.Format(locale, ("host", read.Host)), PingFactsStr.PingFacts_Card_NoAnswer.Text(locale)));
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
            return Unread(stats.Sent < read.Window ? Str.Facts_Reading.In(locale) : PingFactsStr.PingFacts_Card_OneAnswer.Text(locale));
        }

        var silent = probes.Count >= Silent && probes.TakeLast(Silent).All(p => p.Missed);
        var level = silent ? null : key switch
        {
            "average" => FactLevels.Latency(locale, ms),
            "jitter" => FactLevels.Jitter(locale, Judged(ms)),
            _ => null,
        };

        // The word opens the context by the record's own hand: over a labelled graph the span is the graph's to say.
        FactWords lead = silent ? new FactWords(PingFactsStr.PingFacts_Card_SilentNow.Text(locale), PingFactsStr.PingFacts_Card_NoAnswer.Text(locale))
            : level?.Said ?? Averaged(stats.Average!.Value, Averaged(Widest));
        return new FactCard(FactClass.Live, Names(locale, key), [Figure(locale, key, ms)])
        {
            Tags = Tags(locale, key),
            Dot = key == "jitter" && ms < 9.95 ? FactFigure.Of(LocaleFormat.Number(locale, ms, 1)) with { Held = [FactFigure.Of(LocaleFormat.Integer(locale, (long)Widest))] } : Dot(locale, ms),
            Level = level,
            NoteInContext = false,
            Context = [lead, Span(locale, window.Count), read.Host],
            ContextTall = [lead, read.Host],

            // A fastest or a slowest without its time says nothing: that comes before the average.
            Tile = key is "minimum" or "maximum" && !silent ? [Span(locale, window.Count), lead, read.Host] : null,
            SmallPicture = new FactProbes([.. probes.TakeLast(Small).Select(p => p.Answer ?? double.NaN)], Math.Max(Floor, probes.TakeLast(Small).Max(p => p.Answer) ?? Floor)),
            Graph = Graph(locale, key, ms, read, window, stats),
            Rows = Rows(locale, key, stats),
        };

        FactWords Averaged(double average, params IReadOnlyList<FactWords> held)
            => new(PingFactsStr.PingFacts_Card_Average.Format(locale, ("time", Formatting.Latency(locale, average))), PingFactsStr.PingFacts_Card_AverageShort.Format(locale, ("time", Formatting.Latency(locale, average)))) { Held = held };
    }

    /// <summary>[S-22344] Packet loss and the pings answered: the ticks stand only where one was lost; nothing lost is said in words.</summary>
    private static FactCard Losses(Locale locale, string key, PingRead read, IReadOnlyList<SeriesPoint> window, List<SeriesPoint> probes, PingWindowStats stats)
    {
        var lost = stats.Sent - stats.Answered;
        var loss = key == "loss";

        // The most it can count is every probe of a full window.
        var (of, most) = (Of(stats.Answered, stats.Sent), Of(read.Window, read.Window));
        FactWords all = new(Said(most), PingFactsStr.PingFacts_Card_AllAnswered.Text(locale), PingFactsStr.PingFacts_Card_NoneLost.Text(locale));
        FactWords answered = new(Said(of), of) { Held = [new FactWords(Said(most), most)] };
        var ticks = lost == 0 ? null : Ticks(locale, window, probes, read);
        return new FactCard(FactClass.Live, Names(locale, key), [FactFigure.Read(loss ? Formatting.Percent(locale, stats.Loss!.Value) : of) with { Held = [FactFigure.Read(loss ? Formatting.Percent(locale, 1) : most)] }])
        {
            Tags = Tags(locale, key),
            Kind = loss ? FigureKind.Number : FigureKind.Text,
            Dot = loss ? null : FactFigure.Of(LocaleFormat.Integer(locale, stats.Answered)) with { Held = [FactFigure.Of(LocaleFormat.Integer(locale, read.Window))] },
            Level = FactLevels.Loss(locale, lost, stats.Sent),
            Note = lost > 0 ? null
                : loss ? new FactWords(answered.Ways[0], PingFactsStr.PingFacts_Card_AllAnswered.Text(locale), PingFactsStr.PingFacts_Card_NoneLost.Text(locale)) { Held = [all] }
                : PingFactsStr.PingFacts_Card_NoneLost.Text(locale),
            Context = [.. loss && lost > 0 ? [answered] : Array.Empty<FactWords>(), Span(locale, window.Count), read.Host],
            Stack = lost == 0 ? [Span(locale, window.Count), read.Host] : null,
            ContextTall = [.. loss && lost > 0 ? [answered] : Array.Empty<FactWords>(), read.Host],
            SmallPicture = ticks,
            Picture = ticks,
            Rows = Rows(locale, key, stats),
        };

        string Of(int count, int sent) => PingFactsStr.Details_Ping_AnsweredOf.Format(locale, ("answered", LocaleFormat.Integer(locale, count)), ("sent", LocaleFormat.Integer(locale, sent)));
        string Said(string counted) => PingFactsStr.PingFacts_Card_Answered.Format(locale, ("count", counted));
    }

    /// <summary>The window a tick a probe, and where more is held the hour a tick a minute, lost where one of its probes was.</summary>
    private static FactTicks Ticks(Locale locale, IReadOnlyList<SeriesPoint> window, List<SeriesPoint> probes, PingRead read)
    {
        FactWords now = LocaleFormat.Relative(locale, TimeSpan.Zero);
        FactTicks? longer = null;
        var hour = Newest(read.Points, Hour);
        if (hour.Count >= window.Count + Minute)
        {
            var minutes = new List<bool>();
            for (var end = hour.Count; end > 0; end -= Minute)
            {
                minutes.Insert(0, hour.Skip(Math.Max(0, end - Minute)).Take(Math.Min(Minute, end)).Any(p => p.Missed));
            }

            longer = new FactTicks(minutes, Ago(locale, hour.Count), now);
        }

        return new FactTicks([.. probes.Select(p => p.Missed)], Ago(locale, window.Count), now) { Longer = longer };
    }

    /// <summary>[S-22343] The probes over the window with the statistic dashed; on a wide card the hour, whose label says the time the statistic covers.</summary>
    private static FactHistory Graph(Locale locale, string key, double ms, PingRead read, IReadOnlyList<SeriesPoint> window, PingWindowStats stats)
    {
        var dashed = key switch
        {
            "average" => PingFactsStr.PingFacts_Card_AverageDashed,
            "minimum" => PingFactsStr.PingFacts_Card_FastestDashed,
            "maximum" => PingFactsStr.PingFacts_Card_SlowestDashed,
            _ => (PingFactsStr?)null,
        };
        var hourly = key switch
        {
            "average" => PingFactsStr.PingFacts_Card_HourAverage,
            "minimum" => PingFactsStr.PingFacts_Card_HourFastest,
            "maximum" => PingFactsStr.PingFacts_Card_HourSlowest,
            _ => PingFactsStr.PingFacts_Card_HourJitter,
        };
        var (span, top) = Drawn(window, read.Window, read.Added);

        // Under a jitter the line is the pings themselves, not how much they vary.
        var label = key == "jitter" ? PingFactsStr.PingFacts_Card_LegendPings.Format(locale, ("length", Length(locale, window.Count))) : Legend(locale, window.Count);

        // The slowest is the figure of its own card, so there the graph says when it was.
        FactWords peak = key == "maximum"
            ? PingFactsStr.PingFacts_Card_SlowestWhen.Format(locale, ("when", span.PeakAgo == TimeSpan.Zero ? LocaleFormat.Relative(locale, TimeSpan.Zero) : Ago(locale, (int)(span.PeakAgo.TotalSeconds / SystemCadence.PingSeconds))))
            : Slowest(locale, stats.Max!.Value);
        var hour = Newest(read.Points, Hour);
        FactHistory? longer = null;
        if (hour.Count >= window.Count + Minute)
        {
            var (all, highest) = Drawn(hour, Hour, read.Added);
            longer = new FactHistory(new MeterPlot(all, highest) { Floor = Floor }, hourly.Format(locale, ("span", Legend(locale, hour.Count)), ("length", Length(locale, window.Count))), Slowest(locale, all.Highest))
            {
                Mark = dashed is null ? null : ms,
            };
        }

        return new FactHistory(new MeterPlot(span, top) { Floor = Floor }, dashed is { } line ? line.Format(locale, ("span", label)) : label, peak)
        {
            Mark = dashed is null ? null : ms,
            Longer = longer,
        };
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
        var span = new MeterSpan(size * SystemCadence.PingSeconds, values, values, added - 1)
        {
            Highest = highest,
            Now = values[^1],
            PeakPart = peak,
            PeakAgo = TimeSpan.FromSeconds((values.Length - 1 - peak) * SystemCadence.PingSeconds),
        };
        return (span, Math.Max(Floor, peak < 0 ? Floor : highest));
    }

    /// <summary>[S-22345] The statistics beside the card's own, in one order; a loss only where there is one.</summary>
    private static List<FactLine> Rows(Locale locale, string key, PingWindowStats stats)
    {
        var rows = new List<FactLine>();
        void Add(PingFactsStr name, double? ms, params IReadOnlyList<string> shorter)
        {
            if (ms is { } read)
            {
                // Two statistics may read alike: each still stands.
                rows.Add(FactLine.Of(name.Text(locale), Formatting.Latency(locale, read), shorter) with { Keeps = true, Held = Formatting.Latency(locale, Widest) });
            }
        }

        // The other end of the range comes first: over a graph its peak says the same.
        if (key == "minimum")
        {
            Add(PingFactsStr.PingFacts_PingMaximum_Label, stats.Max, PingFactsStr.PingFacts_Card_TagSlowest.Text(locale));
        }
        else if (key == "maximum")
        {
            Add(PingFactsStr.PingFacts_PingMinimum_Label, stats.Min, PingFactsStr.PingFacts_Card_TagFastest.Text(locale));
        }

        if (key is "average" or "minimum" or "maximum")
        {
            Add(PingFactsStr.PingFacts_Card_Latest, stats.Last);
        }
        else
        {
            Add(PingFactsStr.PingFacts_PingAverage_Label, stats.Average, PingFactsStr.Details_Ping_Average.Text(locale), PingFactsStr.PingFacts_Card_RowAverage.Text(locale));
        }

        if (stats.Sent > stats.Answered && key is not ("loss" or "answered"))
        {
            rows.Add(FactLine.Of(PingFactsStr.Details_Ping_Loss.Text(locale), Formatting.Percent(locale, stats.Loss!.Value)) with { Held = Formatting.Percent(locale, 1) });
        }

        if (key is not ("minimum" or "maximum") && stats is { Min: { } min, Max: { } max })
        {
            rows.Add(Range(locale, min, max));
        }

        if (stats.Jitter is { } jitter && key != "jitter")
        {
            rows.Add(FactLine.Of(PingFactsStr.Details_Ping_Jitter.Text(locale), Swing(locale, jitter)) with { Keeps = true, Held = Formatting.Latency(locale, Widest) });
        }

        return rows;
    }

    /// <summary>"10 to 37 ms": the unit once where both have the same.</summary>
    private static FactLine Range(Locale locale, double min, double max)
    {
        var (low, high) = (Formatting.Latency(locale, min), Formatting.Latency(locale, max));
        var (a, b) = (ReadoutRules.Split(low), ReadoutRules.Split(high));
        var first = a.Unit == b.Unit ? a.Value : low;
        var said = low == high ? high : PingFactsStr.PingFacts_Card_Range.Format(locale, ("low", first), ("high", high));
        return new FactLine(new FactRow(PingFactsStr.PingFacts_Card_FastestToSlowest.Text(locale), FactValue.Of(said, a.Value, b.Value)) { Shorter = [PingFactsStr.PingFacts_Card_RangeName.Text(locale)] })
        {
            Held = PingFactsStr.PingFacts_Card_Range.Format(locale, ("low", ReadoutRules.Split(Formatting.Latency(locale, Widest)).Value), ("high", Formatting.Latency(locale, Widest))),
        };
    }

    // ---- words ------------------------------------------------------------------------------------------------

    private static FactFigure Figure(Locale locale, string key, double ms) => FactFigure.Read(key == "jitter" ? Swing(locale, ms) : Formatting.Latency(locale, ms)) with { Held = [FactFigure.Read(Formatting.Latency(locale, Widest))] };

    /// <summary>A jitter as the ping meter writes it: with a decimal under 10 ms, where the whole number would be most of it.</summary>
    private static string Swing(Locale locale, double ms)
        => ms < 9.95 ? Str.WidgetsB_Units_Milliseconds.In(locale, ("value", LocaleFormat.Number(locale, ms, 1))) : Formatting.Latency(locale, ms);

    /// <summary>The jitter its word is taken from: "9.9 ms" is still under 10.</summary>
    private static double Judged(double ms) => ms < 9.95 ? Math.Floor(ms) : ms;

    /// <summary>[S-22346] The least card says whole milliseconds, or whole seconds with their unit: never "1.4" for more than a second.</summary>
    private static FactFigure Dot(Locale locale, double ms)
        => ms < 1000 ? FactFigure.Of(LocaleFormat.Integer(locale, (long)Math.Round(ms))) with { Held = [FactFigure.Of(LocaleFormat.Integer(locale, (long)Widest))] }
            : FactFigure.Read(Str.WidgetsB_Units_Seconds.In(locale, ("value", LocaleFormat.Integer(locale, (long)Math.Round(ms / 1000)))));

    private static FactWords Slowest(Locale locale, double ms)
    {
        return new FactWords(At(ms)) { Held = [new FactWords(At(Widest))] };

        string At(double time) => PingFactsStr.PingFacts_Card_Slowest.Format(locale, ("time", Formatting.Latency(locale, time)));
    }

    /// <summary>[S-22342] "last 5m", the time <paramref name="probes"/> cover, what is under the last minute cut; under one "last 50s".</summary>
    private static FactWords Span(Locale locale, int probes)
    {
        var length = Length(locale, probes);
        return new FactWords(PingFactsStr.PingFacts_Card_LastLength.Format(locale, ("length", length)), length);
    }

    /// <summary>The same over a graph: "Last 5m", "Last hour".</summary>
    private static string Legend(Locale locale, int probes)
        => probes >= Hour - Minute ? Str.Readings_LegendHour.In(locale) : PingFactsStr.PingFacts_Card_LegendLength.Format(locale, ("length", Length(locale, probes)));

    private static string Ago(Locale locale, int probes)
        => PingFactsStr.PingFacts_Card_LengthAgo.Format(locale, ("length", probes >= Hour - Minute ? Length(locale, Hour) : Length(locale, probes)));

    private static string Length(Locale locale, int probes) => Formatting.Duration(locale, TimeSpan.FromSeconds(probes * SystemCadence.PingSeconds), 1);

    private static IReadOnlyList<string> Names(Locale locale, string key) => key switch
    {
        "average" => [PingFactsStr.PingFacts_PingAverage_Label.Text(locale)],
        "minimum" => [PingFactsStr.PingFacts_PingMinimum_Label.Text(locale)],
        "maximum" => [PingFactsStr.PingFacts_PingMaximum_Label.Text(locale)],
        "jitter" => [PingFactsStr.PingFacts_PingJitter_Label.Text(locale), PingFactsStr.Details_Ping_Jitter.Text(locale)],
        "loss" => [PingFactsStr.PingFacts_PingLoss_Label.Text(locale)],
        "answered" => [PingFactsStr.PingFacts_PingAnswered_Label.Text(locale), PingFactsStr.Details_Ping_Answered.Text(locale)],
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "no such ping fact"),
    };

    /// <summary>The names of a small card, the shorter one for where the first leaves the figure no room.</summary>
    private static IReadOnlyList<string> Tags(Locale locale, string key) => key switch
    {
        "minimum" => [Tag(locale, key), PingFactsStr.PingFacts_Card_TagLeast.Text(locale)],
        "maximum" => [Tag(locale, key), PingFactsStr.PingFacts_Card_TagMost.Text(locale)],
        "answered" => [Tag(locale, key), PingFactsStr.PingFacts_Card_TagOk.Text(locale)],
        _ => [Tag(locale, key)],
    };

    private static string Tag(Locale locale, string key) => (key switch
    {
        "average" => PingFactsStr.PingFacts_Card_TagAverage,
        "minimum" => PingFactsStr.PingFacts_Card_TagFastest,
        "maximum" => PingFactsStr.PingFacts_Card_TagSlowest,
        "jitter" => PingFactsStr.Details_Ping_Jitter,
        "loss" => PingFactsStr.PingFacts_Card_TagLoss,
        _ => PingFactsStr.PingFacts_Card_TagAnswered,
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
