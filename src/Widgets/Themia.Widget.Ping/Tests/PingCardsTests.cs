using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.Ping.Tests;

/// <summary>[S-22340]..[S-22347] What each ping fact says, from its probes.</summary>
public sealed class PingCardsTests
{
    private static readonly string[] Keys = ["average", "minimum", "maximum", "jitter", "loss", "answered"];

    /// <summary>Probes at <paramref name="ms"/>, null one lost.</summary>
    private static SeriesPoint[] Points(params double?[] ms) => [.. ms.Select(m => m is { } answer ? new SeriesPoint(answer) : new SeriesPoint(0, Missed: true))];

    /// <summary>Answers from <paramref name="ms"/> to a half more, so no two statistics of them read alike.</summary>
    private static SeriesPoint[] Steady(int count, double ms = 12) => [.. Enumerable.Range(0, count).Select(i => new SeriesPoint(ms * (1 + (Swing[i % 4] / 12))))];

    private static readonly double[] Swing = [6, 0, 4, 2];

    private static FactCard Card(string key, IReadOnlyList<SeriesPoint> points, int window = 60, string host = "1.1.1.1", Locale locale = Locale.En)
        => PingCards.Of(locale, key, new PingRead(host, window, points, points.Count));

    private static string Said(FactCard card) => string.Join(", ", card.Context.Select(c => c.Ways[0]));

    [Fact]
    public void S22340_before_a_probe_is_back_it_reads_and_a_time_nobody_asked_in_is_no_lost_probe()
    {
        Assert.All(Keys, key => Assert.Equal("Reading…", Card(key, []).Off!.Single().Ways[0]));

        // The PC slept: a gap in the series, not an unanswered ping.
        var slept = Card("loss", [.. Steady(20), .. Enumerable.Repeat(new SeriesPoint(double.NaN), 20), .. Steady(20)]);
        Assert.Equal(("0%", "40 of 40 answered"), (slept.Figures[0].Text, slept.Note!.Ways[0]));
    }

    [Fact]
    public void S22340_each_statistic_of_the_window_and_what_judges_it()
    {
        var points = Points([.. Enumerable.Repeat<double?>(500, 60), .. Enumerable.Range(0, 60).Select(i => (double?)(i == 30 ? 37 : 12))]);
        Assert.Equal(["12 ms", "12 ms", "37 ms", "0.8 ms", "0%", "60 of 60"], Keys.Select(k => Card(k, points).Figures[0].Text));
        Assert.Equal("Quick, last 5m, 1.1.1.1", Said(Card("average", points)));
        Assert.Equal("average 12 ms, last 5m, 1.1.1.1", Said(Card("maximum", points)));
        Assert.Equal("Steady, last 5m, 1.1.1.1", Said(Card("jitter", points)));
    }

    [Theory]
    [InlineData(30.4, "Quick")]
    [InlineData(30.6, "Fine")]
    [InlineData(80, "Fine")]
    [InlineData(81, "Slow")]
    [InlineData(151, "Very slow")]
    public void S22340_an_average_has_the_ping_meter_s_word_by_the_number_it_writes(double ms, string word)
    {
        var card = Card("average", Points(ms, ms));
        Assert.Equal((word, (ColourRole?)null), (card.Level!.Word, card.Level.Colour));
    }

    [Theory]
    [InlineData(9.94, "9.9 ms", "Steady")]
    [InlineData(9.96, "10 ms", "Uneven")]
    [InlineData(30, "30 ms", "Unsteady")]
    public void S22340_a_jitter_and_its_word_never_disagree(double swing, string figure, string word)
    {
        var card = Card("jitter", Points(50, 50 + swing, 50));
        Assert.Equal((figure, word), (card.Figures[0].Text, card.Level!.Word));
    }

    [Fact]
    public void S22341_a_host_that_does_not_answer_is_never_called_quick()
    {
        Assert.All(Keys.Take(4), key => Assert.Equal(["1.1.1.1 does not answer", "no answer"], Card(key, Points(null, null)).Off!.Single().Ways));

        // One lost probe is chance; two at the end are a host gone silent.
        Assert.Equal("Quick", Card("average", Points(12, 12, null)).Context[0].Ways[0]);
        var gone = Card("average", Points(12, 12, null, null));
        Assert.Equal(("no answer now", (FactLevel?)null), (gone.Context[0].Ways[0], gone.Level));

        // One answer varies from nothing: it reads while more can come, and says so when the window is full.
        Assert.Equal("Reading…", Card("jitter", Points(12)).Off!.Single().Ways[0]);
        Assert.Equal("only one answer", Card("jitter", Points(null, null, null, null, 12), window: 5).Off!.Single().Ways[0]);
    }

    [Theory]
    [InlineData(10, "last 50s", "50s")]
    [InlineData(11, "last 55s", "55s")]
    [InlineData(12, "last 1m", "1m")]
    [InlineData(30, "last 2m", "2m")]
    [InlineData(300, "last 25m", "25m")]
    public void S22342_the_span_is_what_the_probes_cover_never_more(int probes, string said, string brief)
    {
        var card = Card("jitter", Steady(probes), window: 300);
        Assert.Equal([said, brief], card.Context[1].Ways);
    }

    [Fact]
    public void S22343_the_graph_is_the_probes_of_the_window_on_their_own_peak()
    {
        var graph = Assert.IsType<FactHistory>(Card("average", Points([.. Enumerable.Repeat<double?>(12, 10), 40, null, .. Enumerable.Repeat<double?>(12, 24)])).Graph);
        Assert.Equal(40.0, graph.Plot.Top);

        // Before the first probe and where one was lost the line has a gap.
        Assert.Equal((60, 25), (graph.Plot.Span.Means.Count, graph.Plot.Span.Means.Count(double.IsNaN)));
    }

    [Theory]
    [InlineData("average")]
    [InlineData("minimum")]
    [InlineData("maximum")]
    [InlineData("jitter")]
    public void S24121_a_ping_facts_bars_are_its_probes_and_move_on_with_each(string key)
    {
        // The card drew an empty field: its span had no readings. A slow probe keeps the scale as it is.
        double[] Bars(int added)
        {
            var points = Points([.. Enumerable.Range(added - 60, 60).Select(i => (double?)(i == 195 ? 90 : 10 + (i * 37 % 41)))]);
            var facts = new MeterFacts("Ping", new MeterWord("12", "ms")) { Plot = Assert.IsType<FactHistory>(PingCards.Of(Locale.En, key, new PingRead("1.1.1.1", 60, points, added)).Graph).Plot };
            return [.. MeterBars.Of(facts, 300, 180).Select(b => b.Top)];
        }

        var last = Bars(200);
        Assert.True(last.Length > 20);
        for (var added = 201; added < 210; added++)
        {
            var now = Bars(added);
            Assert.Equal(last.Skip(1), now.SkipLast(1));
            last = now;
        }
    }

    [Theory]
    [InlineData("minimum", "Min")]
    [InlineData("maximum", "Max")]
    [InlineData("answered", "OK")]
    public void S22340_a_figure_80_by_20_has_a_name(string key, string name)
    {
        Assert.Equal(name, Card(key, Steady(60)).Tags[^1]);
    }

    [Fact]
    public void S22344_nothing_lost_draws_nothing_and_says_so()
    {
        var (loss, answered) = (Card("loss", Steady(60)), Card("answered", Steady(60)));
        Assert.Equal(["60 of 60 answered", "all answered", "none lost"], loss.Note!.Ways);
        Assert.Equal("none lost", answered.Note!.Ways[0]);
        Assert.All(new[] { loss, answered }, c => Assert.Equal((null, null, null), (c.Picture, c.Graph, c.Level)));
    }

    [Fact]
    public void S22344_a_loss_is_counted_over_the_window_and_has_its_colour()
    {
        var points = Steady(720);
        foreach (var i in new[] { 0, 700, 710, 715 })
        {
            points[i] = new SeriesPoint(0, Missed: true);
        }

        var card = Card("loss", points);
        Assert.Equal(("5%", "3 lost", ColourRole.Critical), (card.Figures[0].Text, card.Level!.Word, card.Level.Colour));
        Assert.Equal("57 of 60 answered, last 5m, 1.1.1.1", Said(card));

        Assert.Equal(ColourRole.Caution, Card("answered", [.. Steady(59), .. Points([null])]).Level!.Colour);
        Assert.Equal("0 of 60", Card("answered", Points(new double?[60])).Figures[0].Text);
    }

    [Fact]
    public void S22347_every_card_holds_in_every_box_and_state()
    {
        var losing = Steady(720);
        losing[700] = new SeriesPoint(0, Missed: true);
        IReadOnlyList<SeriesPoint>[] states = [[], Steady(3), Steady(60), Steady(720), losing, Points(new double?[60]), Steady(720, 1400)];
        Assert.All(states, points => Assert.All(Keys, key => MeterWalk.Sweep(Card(key, points))));
        Assert.All(Keys, key => MeterWalk.Sweep(Card(key, losing, locale: Locale.De)));
        MeterWalk.Sweep(Card("average", Steady(720), host: "a-very-long-host-name-of-a-server.in-some-region.example.com"));
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S22347_its_numbers_are_the_app_s(Locale locale)
    {
        var points = Points(1200, 1300, null, 1250);
        Assert.Equal(Formatting.Latency(locale, 1250), Card("average", points, locale: locale).Figures[0].Text);
        Assert.Equal(Formatting.Percent(locale, 0.25), Card("loss", points, locale: locale).Figures[0].Text);
    }

    [Theory]
    [InlineData("average")]
    [InlineData("minimum")]
    [InlineData("maximum")]
    [InlineData("jitter")]
    [InlineData("answered")]
    public void S22347_a_card_keeps_its_parts_from_a_short_answer_to_the_widest(string key)
        => MeterWalk.Same(
            Card(key, Swinging(1, 9)),
            Card(key, Swinging(200, 888)),
            text => System.Text.RegularExpressions.Regex.Replace(text, "[0-9]+([.][0-9]+)?|Quick|Very slow|Steady|Unsteady", "#"));

    private static SeriesPoint[] Swinging(double low, double high) => [.. Enumerable.Range(0, 59).Select(i => new SeriesPoint(i % 2 == 0 ? low : high)), new SeriesPoint((low + high) * 0.4)];
}
