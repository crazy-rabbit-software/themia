using System.Text.RegularExpressions;
using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Ping.Tests;

/// <summary>[S-21382]..[S-21384] [S-21386] What the ping card writes, every line a list of wordings from long to short.</summary>
public sealed class PingWordsTests
{
    private static readonly DateTimeOffset Now = new(new DateTime(2026, 12, 23, 10, 34, 0, DateTimeKind.Local));

    private static SeriesPoint Lost => new(0, Missed: true);

    private static PingHour Read(params SeriesPoint[] points) => PingHour.Read(points, 720, TimeSpan.FromSeconds(5));

    private static SeriesPoint[] Answers(int count, double ms) => [.. Enumerable.Repeat(new SeriesPoint(ms), count)];

    /// <summary>An hour full of <paramref name="points"/> at its end, 12 ms before them.</summary>
    private static MeterSpan Span(params SeriesPoint[] points)
    {
        double[] all = [.. Enumerable.Repeat(12.0, 720 - points.Length), .. points.Select(p => p.Answer ?? double.NaN)];
        var track = new MeterSpanTrack(3600, 5);
        track.Take(all, all.Length);
        return track.Read();
    }

    private static IEnumerable<string> Said(IEnumerable<MeterWording> wordings) => wordings.Select(w => w.Text.Replace('\u202f', ' '));

    /// <summary>A text without its figures, its unit's size, its pace and its time.</summary>
    private static string Blank(string text)
        => Regex.Replace(Regex.Replace(text.Replace('\u202f', ' '), "Very slow|Quick|Fine|Slow(?!est)|very slow|quick|fine|slow(?!est)", "pace"), @"now$|at \d+:\d+( [AP]M)?|(\d+[hm] ?)+|[\d.,]+s?(?=\W|$)|(?<= )m?s\b", "#");

    /// <summary>A host that answers in <paramref name="ms"/>, <paramref name="lost"/> of them lost after the first, silent for <paramref name="silent"/> probes.</summary>
    private static MeterFacts Card(double ms, int lost = 0, int silent = 0)
    {
        SeriesPoint[] points = [.. Answers(1, ms), .. Enumerable.Repeat(Lost, lost), .. Answers(719 - lost - silent, ms), .. Enumerable.Repeat(Lost, silent)];
        SeriesPoint[] hour = [.. points.TakeLast(720)];
        var reading = silent > 0 ? new MeterReading(0, "--", false, Value: 0) : new MeterReading(0.1, Formatting.Latency(Locale.En, ms), true, Value: ms);
        return PingMeter.Say(Locale.En, "Ping (1.1.1.1)", reading, Span(hour), Read(points), Span(hour).Missed(hour, 720), Now);
    }

    [Fact]
    public void S21386_a_card_of_a_size_is_one_form_whatever_the_latency() => MeterWalk.OneForm(Blank, Card(3), Card(38), Card(888), Card(1240));

    /// <summary>"1.2" beside a bare "12" of milliseconds would read as the quickest line there is.</summary>
    [Fact]
    public void S21383_seconds_never_stand_without_their_unit()
    {
        static double Ruler(string text, MeterStep step) => text.Length * (step == MeterStep.Least ? 4.5 : step <= MeterStep.CaptionStrong ? 6 : 8);
        for (var width = 20; width <= 100; width += 10)
        {
            for (var height = 20; height <= 200; height += 10)
            {
                string Drawn(double ms) => string.Join(" | ", MeterLayout.Fit(Card(ms), new MeterRoom(width, height, 0, true), Ruler).Parts.OfType<MeterText>().Select(t => string.Concat(t.Runs.Select(r => r.Text)))).Replace('\u202f', ' ');
                Assert.Matches(@"1\.2 ?s\b|1\.2 \| s\b", Drawn(1240));
                Assert.DoesNotMatch(@"12 ?s\b", Drawn(12));
            }
        }

        Assert.Equal(["1.2s", null, null], new[] { 1240, 888, double.NaN }.Select(ms => new PingMeter().Figure(ms).Least));
    }

    [Fact]
    public void S21386_a_card_of_a_size_is_one_form_however_many_were_lost() => MeterWalk.OneForm(Blank, Card(3, lost: 1), Card(38, lost: 88), Card(888, lost: 600));

    [Fact]
    public void S21386_a_card_of_a_size_is_one_form_however_long_the_silence() => MeterWalk.OneForm(Blank, Card(12, silent: 14), Card(12, silent: 140), Card(888, silent: 700));

    [Fact]
    public void S21386_a_larger_card_says_all_a_smaller_one_does()
    {
        (string, string[]) slowest = ("the slowest answer", ["Slowest"]), span = ("the span", ["ast hour"]);
        MeterWalk.NeverLess(Card(12) with { LegendStart = "Last hour" }, ("the latency", ["12"]), ("its unit", [" ms"]), ("the word", ["Quick"]), ("the losses", ["none lost"]), slowest, span);
        MeterWalk.NeverLess(Card(12, lost: 88) with { LegendStart = "Last hour" }, ("the latency", ["12"]), ("its unit", [" ms"]), ("the word", ["quick"]), ("the losses", ["88 lost"]), slowest, span);
        MeterWalk.NeverLess(Card(12, silent: 36) with { LegendStart = "Last hour" }, ("the state", ["--", "Offline"]), ("its word", ["Offline", "No answer"]), ("how long", ["or 3m"]), slowest, span);
    }

    [Fact]
    public void S21382_a_good_line_says_its_word_and_that_nothing_was_lost()
    {
        var hour = Read(Answers(20, 12));
        Assert.Equal(["Quick, none lost", "Quick"], Said(PingWords.Context(Locale.En, hour)));
        Assert.Equal("Very slow", Said(PingWords.Context(Locale.En, Read(Answers(20, 400)))).Last());
    }

    [Fact]
    public void S21382_with_losses_the_loss_is_said_first()
    {
        var hour = Read([Lost, Lost, Lost, .. Answers(12, 60)]);
        Assert.Equal(["3 lost, pace fine", "3 lost"], Said(PingWords.Context(Locale.En, hour)));
        Assert.Equal(["3 lost"], Said(Card(60, lost: 3).SmallContexts));
        Assert.Empty(Card(60).SmallContexts);
    }

    [Fact]
    public void S21382_an_hour_with_no_answer_in_its_last_minute_has_no_word()
    {
        // Awake again: the last minute is a gap, the newest probe an answer from before it.
        var hour = Read([.. Answers(5, 12), .. Enumerable.Repeat(new SeriesPoint(double.NaN), 12)]);
        Assert.Equal(["None lost"], Said(PingWords.Context(Locale.En, hour)));
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21382_a_silence_is_as_long_as_the_one_formatter_writes_it(Locale locale)
    {
        var hour = Read([.. Answers(4, 12), .. Enumerable.Repeat(Lost, 36)]);
        Assert.All(PingWords.Silent(locale, hour), w => Assert.Contains(Formatting.Duration(locale, TimeSpan.FromMinutes(3)), w.Text, StringComparison.Ordinal));
        Assert.Equal(["No answer for 3m", "For 3m"], Said(PingWords.Silent(Locale.En, hour)));
        Assert.Equal(["No answer"], Said(PingWords.Silent(Locale.En, Read([.. Answers(4, 12), Lost]))));
    }

    [Fact]
    public void S21384_the_rows_in_their_order_and_only_what_is_known()
    {
        static IEnumerable<(string, string)> Rows(PingHour hour) => PingWords.Rows(Locale.En, hour).Select(r => (r.Fact.Name, r.Fact.Values.Single().Text));
        Assert.Equal([("Average", "11 ms"), ("Fastest", "10 ms"), ("Varies by", "1.3 ms"), ("Answered", "3 of 4")], Rows(Read(Answers(1, 10)[0], new SeriesPoint(11.3), Lost, new SeriesPoint(12.6))));
        Assert.Equal([("Answered", "0 of 1")], Rows(Read([Lost])));
        Assert.Empty(Rows(Read()));
    }

    [Fact]
    public void S21383_S21386_an_answer_is_the_card_with_its_slowest()
    {
        SeriesPoint[] newest = [new(38.3), .. Answers(12, 12)];
        var facts = PingMeter.Say(Locale.En, "Ping (1.1.1.1)", new MeterReading(0.02, "12 ms", true, Value: 12), Span(newest), Read(newest), [], Now);
        Assert.Equal(("Ping (1.1.1.1)", "12", " ms", ColourRole.TextPrimary), (facts.Title, facts.Figure.Value, facts.Figure.Unit, facts.Role));
        Assert.Equal(["Ping"], facts.ShortTitles);
        Assert.Null(facts.Lead);
        Assert.Equal("Quick, none lost", facts.Contexts[0].Text);
        Assert.Null(facts.LegendContexts);
        Assert.Equal(["Slowest 38 ms in the last hour", "Slowest 38 ms in 1h", "Slowest 38 ms"], Said(facts.Asides));
        Assert.True(facts.Asides[^1].OfGraph);
        Assert.Equal([$"Slowest 38 ms at {LocaleFormat.Time(Locale.En, new TimeOnly(10, 33)).Replace('\u202f', ' ')}", "Slowest 38 ms"], Said(facts.LegendEnds));
        Assert.Null(facts.Share);
        Assert.Null(facts.Plot!.Top);
        Assert.False(facts.TwoRowsEarly);
    }

    [Fact]
    public void S21386_no_answer_is_a_state_of_its_own_with_its_graph_and_rows()
    {
        SeriesPoint[] newest = [.. Enumerable.Repeat(Lost, 36)];
        var facts = PingMeter.Say(Locale.En, "Ping (1.1.1.1)", new MeterReading(0, "--", false, Value: 0), Span(newest), Read([.. Answers(100, 12), .. newest]), Span(newest).Missed(newest, 720), Now);
        Assert.Equal(("--", "Offline", ColourRole.Critical, false), (facts.Figure.Value, facts.Lead!.Single().Value, facts.Role, facts.Bare));
        Assert.Equal(["No answer for 3m", "For 3m"], Said(facts.Contexts));
        Assert.Null(facts.LegendContexts);
        Assert.Contains(facts.Rows, r => r.Fact.Values.Single().Text == "100 of 136");
        Assert.Equal("Offline", facts.State);
        Assert.Equal(6, facts.Plot!.Missed!.Count(m => m));

        // Never an answer: the foot's line alone, no slowest.
        var never = PingMeter.Say(Locale.En, "Ping (1.1.1.1)", new MeterReading(0, "--", false, Value: 0), MeterSpan.Empty, Read(newest), [true], Now);
        Assert.NotNull(never.Plot);
        Assert.Empty(never.Asides);
        Assert.Empty(never.LegendEnds);
    }

    /// <summary>The feed goes on showing the last reading of a source that stopped ([S-20968]); a host that does not answer is no such source.</summary>
    [Fact]
    public void S21386_no_answer_is_never_the_last_answer_dimmed()
    {
        var last = new MeterReading(0.1, "12 ms", true, Value: 12);
        foreach (var reason in new[] { Str.Shell_Ping_TimedOut, Str.Shell_Ping_Unreachable, Str.Shell_Ping_UnknownHost, Str.Shell_Ping_NotHost })
        {
            var silent = new MeterReading(0, "--", false, Value: 0, Reason: $"1.1.1.1 · {reason.Text()}");
            Assert.Equal(PingStatus.Offline, PingMeter.StatusOf(silent));
            Assert.Null(MeterStale.Of(silent, last, Span()));
        }
    }

    [Fact]
    public void S21386_before_the_first_probe_is_back_it_reads()
    {
        var facts = new PingMeter().SayMissing(new(MeterReading.Unavailable("x"), [], [], Now));
        Assert.True(facts.Bare);
        Assert.Equal(["Reading…"], Said(facts.Contexts));
    }

    [Fact]
    public void S21386_a_lost_probe_is_a_gap_in_the_graph_and_never_a_nought()
    {
        var meter = new PingMeter();
        Assert.True(double.IsNaN(meter.SpanValue(Lost, 0)));
        Assert.Equal(24, meter.SpanValue(new SeriesPoint(24), 0));
        Assert.Equal("--", meter.Figure(double.NaN).Value);
        Assert.Equal("--", meter.ValueAt(Lost));
    }
}
