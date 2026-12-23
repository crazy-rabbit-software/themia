using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Ping.Tests;

/// <summary>[S-21382] [S-21383] [S-21384] What the ping card writes, every line a list of wordings from long to short.</summary>
public sealed class PingWordsTests
{
    private static readonly string[] Spans = ["in the last hour", "in 1 h"];

    private static SeriesPoint Lost => new(0, Missed: true);

    private static PingHour Read(params SeriesPoint[] points) => PingHour.Read(points, 720, TimeSpan.FromSeconds(5));

    private static SeriesPoint[] Answers(int count, double ms) => [.. Enumerable.Repeat(new SeriesPoint(ms), count)];

    [Fact]
    public void S21382_a_good_line_says_its_word_and_that_nothing_was_lost()
    {
        var hour = Read(Answers(20, 12));
        Assert.Equal(["Quick, none lost", "Quick"], PingWords.Context(Locale.En, hour));
        Assert.Equal(["Quick, none lost in the last hour", "Quick, none lost in 1 h", "Quick, none lost", "Quick"], PingWords.Context(Locale.En, hour, Spans));
        Assert.Equal("Very slow", PingWords.Context(Locale.En, Read(Answers(20, 400)))[^1]);
    }

    [Fact]
    public void S21382_with_losses_the_loss_is_said_first()
    {
        var hour = Read([Lost, Lost, Lost, .. Answers(12, 60)]);
        Assert.Equal(["3 lost, fine", "3 lost"], PingWords.Context(Locale.En, hour));
        Assert.Equal(["3 lost in the last hour, fine", "3 lost in 1 h, fine", "3 lost, fine", "3 lost"], PingWords.Context(Locale.En, hour, Spans));
    }

    [Fact]
    public void S21382_no_answer_is_a_state_of_its_own_with_how_long()
    {
        Assert.Equal(["No answer for 3 min", "For 3 min"], PingWords.Context(Locale.En, Read([.. Answers(4, 12), .. Enumerable.Repeat(Lost, 36)]), Spans));
        Assert.Equal(["No answer"], PingWords.Context(Locale.En, Read(new(12), Lost)));
        Assert.Equal(["No answer for 1 h", "For 1 h"], PingWords.Context(Locale.En, Read([.. Enumerable.Repeat(Lost, 720)])));
    }

    [Fact]
    public void S21382_before_the_first_probe_is_back_it_says_so()
        => Assert.Equal(["Checking…"], PingWords.Context(Locale.En, Read(), Spans));

    [Fact]
    public void S21382_an_hour_with_no_answer_in_its_last_minute_has_no_word()
    {
        // Awake again: the last minute is a gap, the newest probe an answer from before it.
        var hour = Read([.. Answers(5, 12), .. Enumerable.Repeat(new SeriesPoint(double.NaN), 12)]);
        Assert.Equal(["None lost in the last hour", "None lost in 1 h", "None lost"], PingWords.Context(Locale.En, hour, Spans));
    }

    [Fact]
    public void S21383_the_slowest_answer_with_its_span_or_its_time()
    {
        var hour = Read([new(12), new(38.3), .. Answers(12, 12)]);
        Assert.Equal(["Slowest 38 ms in the last hour", "Slowest 38 ms in 1 h", "Slowest 38 ms"], PingWords.Slowest(Locale.En, hour, Spans));

        var now = new DateTimeOffset(new DateTime(2026, 12, 23, 10, 34, 0, DateTimeKind.Local));
        Assert.Equal(["Slowest 38 ms at 10:33 AM", "Slowest 38 ms"], PingWords.SlowestAt(Locale.En, hour, now).Select(t => t.Replace('\u202f', ' ')));

        Assert.Empty(PingWords.Slowest(Locale.En, Read(Lost), Spans));
        Assert.Empty(PingWords.SlowestAt(Locale.En, Read(Lost), now));
    }

    [Fact]
    public void S21384_the_rows_in_their_order_and_only_what_is_known()
    {
        var facts = PingWords.Facts(Locale.En, Read(new(10), new(11.3), Lost, new(12.6)), "last hour");
        Assert.Equal([("Average, last hour", "11 ms"), ("Fastest", "10 ms"), ("Varies by", "1.3 ms"), ("Answered", "3 of 4")], facts.Select(f => (f.Name, f.Values.Single().Text)));
        Assert.Equal("Average", PingWords.Facts(Locale.En, Read(Answers(1, 10)), "last hour", narrow: true)[0].Name);

        Assert.Equal(["Answered"], PingWords.Facts(Locale.En, Read(Lost), "last hour").Select(f => f.Name));
        Assert.Empty(PingWords.Facts(Locale.En, Read(), "last hour"));
    }
}
