using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21230] [S-21231] The one rule for how long the air stays as it is and what follows, whoever says it.</summary>
public sealed class AirOutlookTests
{
    /// <summary>Wednesday 23 December 2026, 10:42, at a place on UTC.</summary>
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);

    /// <summary>The hours from the one before the one under way: <paramref name="runs"/> of an index and its count.</summary>
    private static AirHours Hours(params (double Index, int Count)[] runs)
    {
        var at = new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);
        return new AirHours([.. runs.SelectMany(r => Enumerable.Repeat(r.Index, r.Count)).Select((v, i) => new AirHour(at.AddHours(i)) { EuropeanAqi = v, UsAqi = v * 2.5 })]);
    }

    private static AirOutlook Look(double index, AirHours? hours, DateTimeOffset? now = null, AirQualityScale scale = AirQualityScale.European)
        => AirOutlook.Of(scale, index, hours, now ?? Now, TimeZoneInfo.Utc);

    [Fact]
    public void S21230_fair_air_ends_at_the_first_worse_hour_bad_air_at_the_first_better_one()
    {
        // 9:00 Wednesday + 57 hours: Friday 18:00.
        var fair = Look(25, Hours((25, 57), (46, 4), (30, 40)));
        Assert.Equal((new DateTime(2026, 12, 25, 18, 0, 0), AirBand.Third, true), (fair.Until, fair.Next, fair.Brief));
        Assert.Equal(new AirPoint(new DateTime(2026, 12, 25, 18, 0, 0), 46), fair.Highest);
        Assert.Equal([25, 25, 46, 30], fair.Days.Select(d => d.Worst));

        var bad = Look(72, Hours((72, 4), (90, 4), (50, 30), (72, 20)));
        Assert.Equal((new DateTime(2026, 12, 23, 17, 0, 0), AirBand.Third), (bad.Until, bad.Next));
    }

    [Theory]
    [InlineData(37, null, false)]
    [InlineData(38, "2026-12-24", false)]
    [InlineData(98, "2026-12-26", false)]
    [InlineData(168, "2026-12-29", false)]
    [InlineData(170, "2026-12-29", true)]
    public void S21230_unchanged_hours_reach_the_last_day_whose_night_they_hold(int count, string? through, bool week)
    {
        var air = Look(25, Hours((25, count)));
        Assert.Null(air.Until);
        Assert.Equal((through is null ? null : DateOnly.Parse(through, System.Globalization.CultureInfo.InvariantCulture), week), (air.Through, air.Week));
    }

    [Fact]
    public void S21230_a_dip_to_better_air_does_not_end_fine_air()
        => Assert.Equal(new DateTime(2026, 12, 23, 23, 0, 0), Look(25, Hours((25, 5), (12, 5), (25, 4), (55, 60))).Until);

    [Theory]
    [InlineData(6, 25, true)]   // six hours, then fair again
    [InlineData(7, 25, false)]  // longer than a few
    [InlineData(3, 70, false)]  // short, but poor straight after it: "for a few hours" would hide that
    public void S21230_a_few_hours_is_at_most_six_with_nothing_worse_after_them(int hours, double after, bool brief)
        => Assert.Equal(brief, Look(25, Hours((25, 10), (46, hours), (after, 20))).Brief);

    [Fact]
    public void S21230_a_spell_the_hours_do_not_see_the_end_of_is_not_called_short()
        => Assert.False(Look(25, Hours((25, 10), (46, 3))).Brief);

    [Fact]
    public void S21230_the_hour_under_way_is_the_readings_and_past_hours_say_nothing()
    {
        // The forecast had 55 for the hour under way and for those before it; the reading says 25.
        var air = Look(25, Hours((55, 2), (25, 90)));
        Assert.Null(air.Until);
        Assert.Equal((new DateTime(2026, 12, 23, 10, 0, 0), 25), (air.Hours[0].At, air.Hours[0].Index));

        // An old answer whose last hours are past holds nothing about the days ahead.
        Assert.Empty(Look(25, Hours((25, 40)), Now.AddDays(4)).Hours);
    }

    [Fact]
    public void S21230_an_hour_without_the_index_is_skipped()
    {
        var hours = Hours((25, 10), (46, 3), (25, 80)).Hours.Select((h, i) => i == 11 ? h with { EuropeanAqi = null } : h);
        Assert.True(Look(25, new AirHours([.. hours])).Brief);
    }
}
