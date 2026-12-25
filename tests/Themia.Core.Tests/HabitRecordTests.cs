using Themia.Core.Habits;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21930] A habit list's log read once: which periods were done, and the shares.</summary>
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

        // Nothing logged: today alone, none of it.
        var none = Of(Habit("a"));
        Assert.Equal((0, 1, 0), (none.Since, none.Held(30), none.Percent()));
        Assert.Equal(0, Of().Percent());
    }
}
