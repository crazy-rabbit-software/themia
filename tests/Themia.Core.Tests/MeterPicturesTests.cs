using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.Facts;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22950]..[S-22955] What a meter's card draws for a day, a scale or a month, and when it says it in words instead.</summary>
public sealed class MeterPicturesTests
{
    private static MeterColumns Hours(int count) => new([.. Enumerable.Range(0, count).Select(i => new MeterColumn(i % 5))], 0, 4);

    [Fact]
    public void S22951_the_bars_fill_the_width_apart_from_each_other_and_a_narrow_card_has_fewer_of_more_hours_each()
    {
        for (var width = 20; width <= 800; width++)
        {
            var bars = MeterPictures.Of(Hours(24), width, 80);
            Assert.Contains(bars.Count, new[] { 24, 12, 8, 6, 5, 4 });
            Assert.Equal((0, (double)width), (bars[0].Box.X, bars[^1].Box.X + bars[^1].Box.Width));
            Assert.All(bars.Zip(bars.Skip(1)), p => Assert.True(p.Second.Box.X >= p.First.Box.X + p.First.Box.Width + 1));
            Assert.All(bars, b => Assert.Equal(80, b.Box.Y + b.Box.Height));
        }

        Assert.Equal((12, 24), (MeterPictures.Count(24, 126), MeterPictures.Count(24, 276)));
    }

    [Fact]
    public void S24222_a_longer_time_is_never_the_graph_of_a_shorter_one_however_narrow_the_card()
    {
        // The regression: two days were the bars of one wherever 48 had no room, the later day left out.
        static MeterColumns Of(int hours, bool apart)
        {
            MeterColumn[] bars = [.. Enumerable.Range(0, hours).Select(h => new MeterColumn(20 + (15 * Math.Sin(h / 5.0)) + (h * 0.7)))];
            return apart ? MeterColumns.Apart(bars) : new MeterColumns(bars, 0, 80);
        }

        foreach (var apart in new[] { false, true })
        {
            for (var width = 30; width <= 800; width++)
            {
                var drawn = new[] { 12, 24, 48 }.Select(h => string.Join(';', MeterPictures.Of(Of(h, apart), width, 100).Select(b => $"{b.Box.X} {b.Box.Y}"))).ToList();
                Assert.Equal(3, drawn.Distinct().Count());
                foreach (var type in new[] { ChartType.Area, ChartType.Line })
                {
                    var lines = new[] { 12, 24, 48 }.Select(h => string.Join(';', MeterTraces.Of(Of(h, apart), type, width, 100, true).Lines.SelectMany(l => l.Points))).ToList();
                    Assert.Equal(3, lines.Distinct().Count());
                }
            }
        }
    }

    [Fact]
    public void S24222_hours_that_share_a_bar_are_their_highest_in_its_colour_or_for_a_temperature_their_mean()
    {
        var shared = new MeterColumns([new(1, ColourRole.Sun), new(4, ColourRole.Critical), new(0, Quiet: true), new(double.NaN), new(double.NaN), new(2)], 0, 5).Joined(3);
        Assert.Equal([new MeterColumn(4, ColourRole.Critical), new(0, Quiet: true), new(2)], shared.Bars);
        Assert.Equal([15.0, 30], MeterColumns.Apart([new(10), new(20), new(30)]).Joined(2).Bars.Select(b => b.Value));

        // Room for each: the hours themselves.
        var all = new MeterColumns([new(1), new(2)], 0, 5);
        Assert.Same(all, all.Joined(2));
    }

    [Fact]
    public void S22951_a_dry_step_is_a_stub_an_unknown_one_a_gap_and_nothing_is_drawn_of_a_graph_that_is_awaited()
    {
        var bars = MeterPictures.Of(new MeterColumns([new(0.5), new(0, Quiet: true), new(double.NaN), new(9)], 0, 1), 200, 80);
        Assert.Equal(3, bars.Count);
        Assert.True(bars[1].Box.Height < 5);
        Assert.Equal((ColourRole.TextDisabled, 80), (bars[1].Role, bars[2].Box.Height));
        Assert.Empty(MeterPictures.Of(MeterColumns.Awaited, 200, 80));
    }

    [Fact]
    public void S22951_a_card_without_a_title_bar_says_the_value_while_its_graph_has_nothing_to_draw()
    {
        foreach (var bars in new[] { MeterColumns.Awaited, new MeterColumns([new(double.NaN)], 0, 1) })
        {
            var facts = new MeterFacts("Overcast", new MeterWord("9", " °C")) { Picture = bars };
            foreach (var (width, height, named) in new[] { (20.0, 20.0, true), (60, 60, true), (90, 90, true), (30, 400, true), (300, 130, false) })
            {
                var face = MeterLayout.Fit(facts, new MeterRoom(width, height, 0, named), (text, _) => text.Length * 7);
                Assert.Contains(face.Parts.OfType<MeterText>(), t => t.Runs.Any(r => r.Text == "9"));
            }
        }
    }

    [Fact]
    public void S22951_values_that_hardly_differ_are_drawn_level_and_the_lowest_is_seen()
    {
        static double[] Heights(params double[] values) => [.. MeterPictures.Of(MeterColumns.Apart([.. values.Select(v => new MeterColumn(v))]), 200, 100).Select(p => p.Box.Height)];
        Assert.Equal([30, 100], Heights(-12, 8));
        var level = Heights(9, 9.2);
        Assert.True(level[1] - level[0] < 6);
        Assert.NotEmpty(Heights(double.NaN, 4));
    }

    [Fact]
    public void S22953_the_stretches_of_a_day_fill_the_bar_and_the_mark_stands_free_inside_it()
    {
        foreach (var now in new double?[] { null, 0, 0.42, 1 })
        {
            var strip = new MeterStrip([new(0.3, 0.7, ColourRole.Sun, Faint: true), new(0.33, 0.67, ColourRole.Sun)], now);
            for (var width = 40; width <= 800; width += 7)
            {
                var pieces = MeterPictures.Of(strip, width, 40);
                Assert.All(pieces, p => Assert.True(p.Box.X >= 0 && p.Box.X + p.Box.Width <= width));
                Assert.All(pieces.Zip(pieces.Skip(1)).Take(pieces.Count - (now is null ? 1 : 2)), p => Assert.True(p.Second.Box.X >= p.First.Box.X + p.First.Box.Width));
                if (now is not null)
                {
                    var mark = pieces[^1].Box;
                    Assert.All(pieces.SkipLast(1), p => Assert.True(p.Box.X + p.Box.Width <= mark.X || p.Box.X >= mark.X + mark.Width));
                }
            }
        }
    }

    [Fact]
    public void S22954_the_moons_stand_in_the_box_tonight_first_and_the_turn_last_never_two_for_a_day()
    {
        var month = new MeterMoons(0.02, 0.5);
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 400; height += 10)
            {
                var moons = MeterPictures.Of(month, width, height);
                Assert.Equal(0.02, moons[0].Phase, 6);
                Assert.All(moons, m => Assert.True(m.Box.X >= 0 && m.Box.Y >= 0 && m.Box.X + m.Box.Width <= width && m.Box.Y + m.Box.Height <= height));
                if (moons.Count > 1)
                {
                    Assert.Equal(0.5, moons[^1].Phase, 6);
                }
            }
        }

        Assert.Single(MeterPictures.Of(new MeterMoons(0.5, 0.5), 300, 80));
        Assert.Equal(2, MeterPictures.Of(new MeterMoons(0.47, 0.5), 600, 60).Count);

        // On a high card they stand under each other.
        Assert.True(MeterPictures.Of(month, 100, 260) is { Count: > 1 } high && high.All(m => m.Box.X == high[0].Box.X));
    }

    private static MeterFacts Fact(bool worded) => new("Temperature", new MeterWord("9", " °C")) { Picture = Hours(24), Worded = worded };

    /// <summary>[S-22955] A single value's low and small cards are words, like the PC's; a widget of its own is its graph there.</summary>
    [Fact]
    public void S22955_a_single_value_is_words_on_a_low_and_on_a_small_card()
    {
        foreach (var (width, height) in new[] { (300, 60), (300, 30), (90, 90) })
        {
            Assert.DoesNotContain(MeterWalk.Fit(Fact(worded: true), width, height).Parts, p => p is MeterDrawn);
            Assert.Contains(MeterWalk.Told(Fact(worded: true), width, height), s => s.Contains('9', StringComparison.Ordinal));
        }

        Assert.Contains(MeterWalk.Fit(Fact(worded: false), 90, 90).Parts, p => p is MeterDrawn);
        Assert.Contains(MeterWalk.Fit(Fact(worded: true), 300, 160).Parts, p => p is MeterDrawn);

        // What the bar asks for differs before and after the reading: the card has to stand again when it comes.
        Assert.NotEqual(MeterLayout.Body(300, 60), MeterLayout.Body(300, 60, Fact(worded: true)));
    }

    [Fact]
    public void S22950_a_picture_s_figure_has_its_least_wording_with_or_without_a_detail()
    {
        var facts = new MeterFacts("Rain", new MeterWord("Stops in 45m", Least: "45m")) { Picture = Hours(8) };
        static string[] Ways(MeterFacts f) => [.. MeterLayout.Overview(f).Words.Select(w => string.Concat(w.Select(r => r.Text)))];
        Assert.Equal(["Stops in 45m", "45m"], Ways(facts));
        Assert.Equal(3, Ways(facts with { Detail = new MeterWord("light") }).Length);
    }

    /// <summary>[S-22958] A scale made for the worst day leaves an ordinary one next to nothing: the bars fill the card, but a calm day is no storm.</summary>
    [Fact]
    public void S22958_a_course_fills_its_card_but_for_shares_and_next_to_nothing()
    {
        static FactCourse Course(double most) => new([.. Enumerable.Range(0, 24).Select(i => most * i / 23)], 0, 100);
        Assert.Equal((60, 25, 100), (FactMeter.Columns(Course(60)).High, FactMeter.Columns(Course(3)).High, FactMeter.Columns(Course(60) with { Share = true }).High));
    }
}
