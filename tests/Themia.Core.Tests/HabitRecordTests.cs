using Themia.Core.Habits;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21930]..[S-21932] A habit list's log read once: the shares, the comparison with the window before, the least done, the shades.</summary>
public sealed class HabitRecordTests
{
    private static readonly HabitCadence Daily = new(HabitPeriod.Daily);
    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;
    private static readonly HabitBucket Today = HabitPeriods.At(new DateTimeOffset(2026, 10, 14, 12, 0, 0, TimeSpan.Zero), Daily, Utc);

    private static Habit Habit(string id, params IEnumerable<int> ago)
        => new(id, id, [.. ago.Select(d => HabitPeriods.At(Today.Start.AddDays(-d).AddHours(12), Daily, Utc).Key)]);

    private static HabitRecord Of(params Habit[] habits) => HabitRecord.Of(habits, Today, Daily, Utc);

    [Fact]
    public void S21930_the_periods_run_back_from_the_current_one()
    {
        var record = Of(Habit("a", 0, 2), Habit("b", 0));
        Assert.Equal(["2026-10-14", "2026-10-13", "2026-10-12"], record.Periods.Take(3).Select(p => p.Key));
        Assert.Equal((2, 0, 1), (record.DoneAt(0), record.DoneAt(1), record.DoneAt(2)));
        Assert.False(record.Done(0, HabitRecord.MostPeriods));
        Assert.Equal((1, 1), (record.Runs[0], record.Bests[0]));
    }

    [Fact]
    public void S21930_a_share_is_over_what_there_is_data_for()
    {
        // Twelve days old: nine of its twenty-four squares are done.
        var young = Of(Habit("a", 0, 1, 2, 3, 4, 5, 11), Habit("b", 0, 1));
        Assert.Equal((12, 12), (young.Since, young.Held(30)));
        Assert.Equal(38, young.Percent());
        Assert.Equal(HabitTrend.None, young.Trend);

        // Nothing logged: today alone, none of it.
        var none = Of(Habit("a"));
        Assert.Equal((0, 1, 0), (none.Since, none.Held(30), none.Percent()));
        Assert.Equal(0, Of().Percent());
    }

    [Fact]
    public void S21930_a_window_is_compared_only_with_a_whole_one_before()
    {
        var even = Enumerable.Range(0, 60).Where(d => d % 2 == 0);
        var same = Of(Habit("a", even.Append(59)));
        Assert.Equal((60, 50, 53, HabitTrend.Other), (same.Since, same.Percent(), same.Before, same.Trend));
        Assert.Equal(HabitTrend.Same, Of(Habit("a", even.Append(61))).Trend);
        Assert.Null(Of(Habit("a", Enumerable.Range(0, 59))).Before);
        Assert.Equal(HabitTrend.Same, Of(Habit("a", Enumerable.Range(0, 60))).Trend);
    }

    [Fact]
    public void S21931_the_least_done_first_and_of_two_alike_the_lists_first()
    {
        var record = Of(Habit("a", 0, 1, 2), Habit("b", 0), Habit("c", 1), Habit("d", 0, 1));
        Assert.Equal([1, 2, 3, 0], record.LeastFirst);

        // Past a month too: a year is counted over the whole of it.
        var year = Of(Habit("a", Enumerable.Range(0, 200)));
        Assert.Equal((200, 100), (year.DoneIn(0, 365), year.Percent(0, 365)));
        Assert.Equal((365, 52, 12, 0, 0), (HabitRecord.Year(HabitPeriod.Daily), HabitRecord.Year(HabitPeriod.Weekly), HabitRecord.Year(HabitPeriod.Monthly), HabitRecord.Year(HabitPeriod.Hourly), HabitRecord.Year(HabitPeriod.Custom)));
    }

    [Theory]
    [InlineData(0, 5, 0)]
    [InlineData(1, 5, 1)]
    [InlineData(2, 5, 1)]
    [InlineData(3, 5, 2)]
    [InlineData(1, 2, 2)]
    [InlineData(3, 4, 3)]
    [InlineData(4, 5, 3)]
    [InlineData(5, 5, 4)]
    [InlineData(7, 5, 4)]
    [InlineData(1, 1, 4)]
    [InlineData(3, 0, 0)]
    public void S21932_five_shades_from_the_share_done(int done, int count, int shade) => Assert.Equal(shade, HabitShades.Of(done, count));

    /// <summary>"3/10" was cut to "3..." on a card 20 wide: the figure is smaller there, by its widest wording, or not there at all.</summary>
    [Theory]
    [InlineData(18, 12.0)]
    [InlineData(24, 9.0)]
    [InlineData(25, null)]
    public void S21930_the_figure_alone_stands_whole_or_not_at_all(double widest, double? size)
        => Assert.Equal(size, HabitFigure.Step(new TypeStep(12, 16, false), widest, 18)?.FontSize);

    /// <summary>"Habits 59%" stood on 13.3 in a card 100 wide: between Body and Caption there is no size.</summary>
    [Theory]
    [InlineData(76, 14.0)]
    [InlineData(80, 12.0)]
    [InlineData(100, 10.64)]
    public void S21930_a_figure_too_wide_for_its_step_stands_on_caption_or_under_it(double widest, double size)
        => Assert.Equal(size, HabitFigure.Step(FamilyType.Body, widest, 76)!.Value.FontSize, 2);

    /// <summary>[S-21932] The filled shades are the family's one step of the accent, taken again and again; the first is told apart from none by being filled.</summary>
    [Fact]
    public void S21932_the_shades_rise_to_the_whole_accent_by_the_familys_step()
    {
        var strengths = HabitShades.Strengths;
        Assert.Equal(5, strengths.Count);
        Assert.Equal((0.0, FamilyShape.SecondShade, 1.0), (strengths[0], strengths[2], strengths[4]));
        Assert.True(strengths[1] >= 0.25);
        Assert.All(Enumerable.Range(1, 4), k => Assert.True(strengths[k] - strengths[k - 1] >= 0.14));
    }

    /// <summary>[S-21933] What leaves as a card narrows: the span first, then the subject, never the figure.</summary>
    [Fact]
    public void S21933_the_span_leaves_first_then_the_subject_the_figure_never()
    {
        var texts = new HabitTexts(82, 122, 37, 32);
        HabitSays Low(double width) => HabitLines.Of(width, 20, texts).Says;
        Assert.Equal((HabitSays.Figure, HabitSays.Named, HabitSays.Named, HabitSays.Phrase), (Low(40), Low(80), Low(140), Low(150)));

        var small = HabitLines.Of(60, 60, texts);
        Assert.True(small.Says == HabitSays.Figure && small.Subject.Width > 0 && small.Span.Width > 0);
        Assert.True(HabitLines.Of(120, 60, texts) is { Says: HabitSays.Named, Span.Width: > 0 });
        Assert.Equal((44.0, 30.0), (HabitLines.Over(120, texts), HabitLines.Over(200, texts)));
    }
}
