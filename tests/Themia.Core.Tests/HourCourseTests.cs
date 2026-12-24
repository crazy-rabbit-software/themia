using Themia.Core.Localization;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22360] What a forecast's hours say in one phrase.</summary>
public sealed class HourCourseTests
{
    private static readonly DateTimeOffset Start = new(2026, 3, 4, 21, 0, 0, TimeSpan.FromHours(1));

    private static HourValue[] Hours(params double[] values) => [.. values.Select((v, i) => new HourValue(Start.AddHours(i + 1), v))];

    private static HourTurn Turn(bool rises, int hour, double value, bool turns) => new(rises, new HourValue(Start.AddHours(hour), value), turns);

    [Fact]
    public void S22360_a_rise_ends_at_its_first_highest_hour_over_midnight_too()
        => Assert.Equal(Turn(true, 4, 14, true), HourCourse.Next(9, Hours(10, 11, 13, 14, 14, 13, 12, 8), 2));

    [Fact]
    public void S22360_a_fall_ends_at_its_lowest()
        => Assert.Equal(Turn(false, 3, 5, true), HourCourse.Next(9, Hours(8, 6, 5, 7, 12), 2));

    [Fact]
    public void S22360_a_wobble_under_the_least_step_turns_nothing()
    {
        Assert.Equal(Turn(true, 4, 14, true), HourCourse.Next(9, Hours(11, 10, 12, 14, 10), 2));
        Assert.Null(HourCourse.Next(9, Hours(10, 9, 8, 9, 10), 2));
    }

    [Fact]
    public void S22360_a_course_that_ends_before_it_turns_says_so()
        => Assert.Equal(Turn(false, 3, 1004, false), HourCourse.Next(1012, Hours(1010, 1007, 1004), 1));

    [Fact]
    public void S22360_a_gap_is_passed_over_and_no_hours_say_nothing()
    {
        Assert.Equal(Turn(true, 3, 14, true), HourCourse.Next(9, Hours(11, double.NaN, 14, double.NaN, 10), 2));
        Assert.Null(HourCourse.Next(9, [], 2));
        Assert.Null(HourCourse.Highest(Hours(double.NaN)));
    }

    [Fact]
    public void S22360_the_first_of_equal_hours_is_the_highest_and_the_lowest()
    {
        var hours = Hours(3, 7, 7, 2, 2);
        Assert.Equal(new HourValue(Start.AddHours(2), 7), HourCourse.Highest(hours));
        Assert.Equal(new HourValue(Start.AddHours(4), 2), HourCourse.Lowest(hours));
    }

    [Fact]
    public void S22360_a_level_passed_twice_is_the_first_time()
    {
        var hours = Hours(1, 3, 5, 2, 4);
        Assert.Equal(Start.AddHours(2), HourCourse.When(hours, v => v >= 3));
        Assert.Equal(Start.AddHours(4), HourCourse.When(hours.Skip(2), v => v < 3));
        Assert.Null(HourCourse.When(hours, v => v >= 6));
    }

    [Fact]
    public void S22360_one_hour_is_both_ends_and_a_turn_only_from_the_least_step()
    {
        Assert.Equal(new HourValue(Start.AddHours(1), 12), HourCourse.Highest(Hours(12)));
        Assert.Equal(new HourValue(Start.AddHours(1), 12), HourCourse.Lowest(Hours(12)));
        Assert.Equal(Turn(true, 1, 12, false), HourCourse.Next(9, Hours(12), 2));
        Assert.Null(HourCourse.Next(9, Hours(10), 2));
    }

    [Fact]
    public void S22360_a_flat_course_goes_nowhere()
    {
        var flat = Hours(9, 9, 9, 9);
        Assert.Null(HourCourse.Next(9, flat, 1));
        Assert.Equal(new HourValue(Start.AddHours(1), 9), HourCourse.Highest(flat));
        Assert.Null(HourCourse.When(flat, v => v > 9));
    }

    [Fact]
    public void S22360_the_highest_may_be_the_first_hour_or_the_last()
    {
        Assert.Equal(new HourValue(Start.AddHours(1), 14), HourCourse.Highest(Hours(14, 11, 8)));
        Assert.Equal(Turn(true, 1, 14, true), HourCourse.Next(9, Hours(14, 11, 8), 2));
        Assert.Equal(new HourValue(Start.AddHours(3), 14), HourCourse.Highest(Hours(8, 11, 14)));
        Assert.Equal(Turn(true, 3, 14, false), HourCourse.Next(8, Hours(8, 11, 14), 2));
    }

    [Theory]
    [InlineData(false, "2 AM")]
    [InlineData(true, "02:00")]
    public void S22360_an_hour_it_names_is_said_on_either_clock(bool use24, string said)
    {
        var top = Assert.NotNull(HourCourse.Highest(Hours(1, 2, 3, 4, 9, 4)));
        Assert.Equal(said, LocaleFormat.HourSaid(Locale.En, top.At.Hour, use24).Replace('\u202F', ' '));
    }
}
