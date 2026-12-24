using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.PingFacts.Tests;

/// <summary>[S-22340]..[S-22347] What each ping fact says, from its probes.</summary>
public sealed class PingCardsTests
{
    private static readonly string[] Keys = ["average", "minimum", "maximum", "jitter", "loss", "answered"];

    private static readonly FactReach Whole = FactReach.Of(FactClass.Live, 800, 800);

    /// <summary>Probes at <paramref name="ms"/>, null one lost.</summary>
    private static SeriesPoint[] Points(params double?[] ms) => [.. ms.Select(m => m is { } answer ? new SeriesPoint(answer) : new SeriesPoint(0, Missed: true))];

    /// <summary>Answers from <paramref name="ms"/> to a half more, so no two statistics of them read alike.</summary>
    private static SeriesPoint[] Steady(int count, double ms = 12) => [.. Enumerable.Range(0, count).Select(i => new SeriesPoint(ms * (1 + (Swing[i % 4] / 12))))];

    private static readonly double[] Swing = [6, 0, 4, 2];

    private static FactCard Card(string key, IReadOnlyList<SeriesPoint> points, int window = 60, string host = "1.1.1.1", Locale locale = Locale.En)
        => PingCards.Of(locale, key, new PingRead(host, window, points, points.Count));

    private static string Said(FactCard card) => string.Join(", ", card.Context.Select(c => c.Ways[0]));

    private static IReadOnlyList<string> Rows(FactCard card) => [.. card.Rows.Select(r => $"{r.Row.Name}: {r.Row.Values[0].Text}")];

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

        // Under a graph that writes the span, the context leaves it out.
        Assert.Equal(["Quick", "1.1.1.1"], Card("average", points).ContextTall!.Select(c => c.Ways[0]));
        Assert.Equal(["Latest: 12 ms", "Fastest to slowest: 12 to 37 ms", "Jitter: 0.8 ms"], Rows(Card("average", points)));
        Assert.Equal(["Slowest ping: 37 ms", "Latest: 12 ms", "Jitter: 0.8 ms"], Rows(Card("minimum", points)));
        Assert.Equal(["Fastest ping: 12 ms", "Latest: 12 ms", "Jitter: 0.8 ms"], Rows(Card("maximum", points)));
        Assert.Equal(["Average ping: 12 ms", "Fastest to slowest: 12 to 37 ms"], Rows(Card("jitter", points)));
        Assert.Equal(["Average ping: 12 ms", "Fastest to slowest: 12 to 37 ms", "Jitter: 0.8 ms"], Rows(Card("answered", points)));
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
    [InlineData(10, "last 50s", "50s", "Last 50s of pings")]
    [InlineData(11, "last 55s", "55s", "Last 55s of pings")]
    [InlineData(12, "last 1m", "1m", "Last 1m of pings")]
    [InlineData(30, "last 2m", "2m", "Last 2m of pings")]
    [InlineData(300, "last 25m", "25m", "Last 25m of pings")]
    public void S22342_the_span_is_what_the_probes_cover_never_more(int probes, string said, string brief, string legend)
    {
        var card = Card("jitter", Steady(probes), window: 300);
        Assert.Equal([said, brief], card.Context[1].Ways);
        Assert.Equal(legend, Assert.IsType<FactHistory>(card.Graph).Label);
    }

    [Fact]
    public void S22343_the_graph_is_the_probes_on_their_own_peak_with_the_statistic_dashed()
    {
        var graph = Assert.IsType<FactHistory>(Card("average", Points([.. Enumerable.Repeat<double?>(12, 10), 40, null, .. Enumerable.Repeat<double?>(12, 24)])).Graph);
        Assert.Equal(("Last 3m, average dashed", "Slowest 40 ms", 40.0), (graph.Label, graph.Peak!.Ways[0], graph.Plot.Top));
        Assert.Equal((10 + 34) * 12.0 / 35 + ((40.0 - 120) / 35), graph.Mark!.Value, 6);

        // Before the first probe and where one was lost the line has a gap.
        Assert.Equal((60, 25), (graph.Plot.Span.Means.Count, graph.Plot.Span.Means.Count(double.IsNaN)));
        Assert.Null(graph.Longer);

        // The slowest is its own card's figure: there the graph says when it was.
        Assert.Equal("Slowest 2m ago", Assert.IsType<FactHistory>(Card("maximum", Points([40, .. Enumerable.Repeat<double?>(12, 24)])).Graph).Peak!.Ways[0]);
    }

    [Fact]
    public void S22343_a_wide_card_draws_the_hour_and_says_what_time_the_statistic_covers()
    {
        var graph = Assert.IsType<FactHistory>(Card("average", Points([.. Enumerable.Repeat<double?>(90, 660), .. Enumerable.Repeat<double?>(12, 60)])).Graph);
        var hour = Assert.IsType<FactHistory>(graph.Longer);
        Assert.Equal(("Last hour, 5m average dashed", "Slowest 90 ms", 12.0), (hour.Label, hour.Peak!.Ways[0], hour.Mark!.Value));
        var jitter = Assert.IsType<FactHistory>(Card("jitter", Points([.. Enumerable.Repeat<double?>(90, 660), .. Enumerable.Repeat<double?>(12, 60)])).Graph!.Longer);
        Assert.Equal(("Last hour of pings, jitter over 5m", (double?)null), (jitter.Label, jitter.Mark));
        Assert.Equal((60, 720, 720), (PingCards.Wanted("average", 60, FactReach.Of(FactClass.Live, 300, 400)), PingCards.Wanted("average", 60, Whole), PingCards.Wanted("loss", 60, FactReach.Of(FactClass.Live, 300, 200))));
    }

    [Theory]
    [InlineData("average")]
    [InlineData("minimum")]
    [InlineData("maximum")]
    [InlineData("jitter")]
    public void S22342_a_row_and_a_wide_card_both_say_what_time_the_figure_covers(string key)
    {
        // The card drops from a row what a wider one does not say, so the hour's label has to name the window.
        var card = Card(key, Points([.. Enumerable.Range(0, 720).Select(i => (double?)(12 + (i % 5)))]));
        Assert.All(new (double, double)[] { (300, 60), (300, 130), (560, 200), (800, 400) }, box => Assert.Contains(FactPlans.Texts(FactPlans.Of(card, box.Item1, box.Item2)), t => t.Contains("5m", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("minimum", "Min")]
    [InlineData("maximum", "Max")]
    [InlineData("answered", "OK")]
    public void S22340_a_figure_80_by_20_has_a_name(string key, string name)
    {
        var card = Card(key, Steady(60));
        Assert.Equal(name, card.Tags[^1]);
        Assert.Contains(FactPlans.Texts(FactPlans.Of(card, 80, 20)), t => card.Tags.Contains(t));
    }

    [Theory]
    [InlineData("minimum")]
    [InlineData("maximum")]
    public void S22342_a_small_card_says_when_a_fastest_was_before_what_the_average_is(string key)
        => Assert.All(new (double, double)[] { (110, 100), (160, 60) }, box => Assert.Contains(FactPlans.Texts(FactPlans.Of(Card(key, Steady(720)), box.Item1, box.Item2)), t => t.Contains("5m", StringComparison.Ordinal)));

    [Fact]
    public void S22344_a_loss_of_none_says_over_what_on_a_narrow_card_too()
        => Assert.Equal(["Loss", "0%", "Last 5m", "1.1.1.1"], FactPlans.Texts(FactPlans.Of(Card("loss", Steady(60)), 60, 160)));

    [Fact]
    public void S22344_nothing_lost_draws_nothing_and_says_so()
    {
        var (loss, answered) = (Card("loss", Steady(60)), Card("answered", Steady(60)));
        Assert.Equal(["60 of 60 answered", "all answered", "none lost"], loss.Note!.Ways);
        Assert.Equal("none lost", answered.Note!.Ways[0]);
        Assert.All(new[] { loss, answered }, c => Assert.Equal((null, null, null), (c.Picture, c.SmallPicture, c.Level)));
    }

    [Fact]
    public void S22344_a_loss_is_ticks_in_its_colour_the_window_s_and_the_hour_s_by_the_minute()
    {
        var points = Steady(720);
        foreach (var i in new[] { 0, 700, 710, 715 })
        {
            points[i] = new SeriesPoint(0, Missed: true);
        }

        var card = Card("loss", points);
        Assert.Equal(("5%", "3 lost", ColourRole.Critical), (card.Figures[0].Text, card.Level!.Word, card.Level.Colour));
        Assert.Equal("57 of 60 answered, last 5m, 1.1.1.1", Said(card));
        var ticks = Assert.IsType<FactTicks>(card.Picture);
        Assert.Equal((60, 3, "5m ago", "now"), (ticks.Lost.Count, ticks.Lost.Count(l => l), ticks.Left.Ways[0], ticks.Right.Ways[0]));
        Assert.Equal([0, 58, 59], ticks.Longer!.Lost.Select((l, i) => l ? i : -1).Where(i => i >= 0));
        Assert.Equal((60, "1h ago"), (ticks.Longer.Lost.Count, ticks.Longer.Left.Ways[0]));

        Assert.Equal(ColourRole.Caution, Card("answered", [.. Steady(59), .. Points([null])]).Level!.Colour);
        Assert.Equal("0 of 60", Card("answered", Points(new double?[60])).Figures[0].Text);
        
        // Among the rows a loss comes before the range and the jitter.
        Assert.Equal("5%", Rows(Card("average", points))[1].Split(": ")[1]);
    }

    [Fact]
    public void S22346_the_least_card_never_writes_a_second_as_milliseconds()
    {
        Assert.Equal("13", Card("average", Points(12.6, 12.6)).Dot!.Text);
        Assert.Equal("2 s", Card("average", Points(1600, 1600)).Dot!.Text);

        // Most of a small jitter is behind its point.
        Assert.Equal("2.5", Card("jitter", Points(10, 12.5)).Dot!.Text);
    }

    [Fact]
    public void S22347_every_card_holds_in_every_box_and_state()
    {
        var losing = Steady(720);
        losing[700] = new SeriesPoint(0, Missed: true);
        IReadOnlyList<SeriesPoint>[] states = [[], Steady(3), Steady(60), Steady(720), losing, Points(new double?[60]), Steady(720, 1400)];
        // German has the longest words: over the state that says the most it is walked in every box, the rest at the forms' turns.
        Assert.All(states, points => Assert.All(Keys, key => FactPlans.Hold(Card(key, points), turns: true)));
        Assert.All(Keys, key => FactPlans.Hold(Card(key, losing, locale: Locale.De)));
        FactPlans.Hold(Card("average", Steady(720), host: "a-very-long-host-name-of-a-server.in-some-region.example.com"), turns: true);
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
        => FactPlans.Same(
            Undashed(Card(key, Swinging(1, 9))),
            Undashed(Card(key, Swinging(200, 888))),
            text => System.Text.RegularExpressions.Regex.Replace(text, "[0-9]+([.][0-9]+)?|Quick|Very slow|Steady|Unsteady", "#"));

    /// <summary>The dash stands at the figure's height on the plot: it is the value.</summary>
    private static FactCard Undashed(FactCard card) => card.Graph is FactHistory graph ? card with { Graph = graph with { Mark = null, Longer = graph.Longer is FactHistory hour ? hour with { Mark = null } : null } } : card;

    private static SeriesPoint[] Swinging(double low, double high) => [.. Enumerable.Range(0, 59).Select(i => new SeriesPoint(i % 2 == 0 ? low : high)), new SeriesPoint((low + high) * 0.4)];
}
