using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Core.Tests;
using Xunit;

namespace Themia.Widget.Countdown.Tests;

/// <summary>
/// The countdown's config, its target's words and the pickers' values; what it says of the time left is <see cref="CountdownShownTests"/>.
/// </summary>
public class CountdownFormatterTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);

    // -----------------------------------------------------------------------------------------
    // [S-6036] one target per widget
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void S6036_a_new_countdown_has_no_target_and_asks_to_be_set_up()
    {
        var config = (CountdownConfig)WidgetConfig.CreateDefault(new WidgetId("countdown"));

        Assert.Null(config.Target);
        Assert.Equal(string.Empty, config.Label);
        Assert.Equal(CountdownFormat.Auto, config.Format);
        Assert.True(WidgetSetup.Needed(config, FeatureSet.None));
    }

    [Fact]
    public void S6036_setting_the_target_starts_its_progress_from_now()
    {
        var config = new CountdownConfig();
        config.Retarget(new DateTimeOffset(2026, 12, 24, 18, 0, 0, TimeSpan.FromHours(1)), Now);

        Assert.Equal(new DateTimeOffset(2026, 12, 24, 17, 0, 0, TimeSpan.Zero), config.Target);
        Assert.Equal(TimeSpan.Zero, config.Target!.Value.Offset);
        Assert.Equal(Now, config.Created);
        Assert.Equal(0, CountdownShown.Progress(config, Now));
        Assert.False(WidgetSetup.Needed(config, FeatureSet.None));
    }

    [Fact]
    public void S6036_the_target_round_trips_through_the_file_and_a_clone()
    {
        var config = (CountdownConfig)ConfigJson.Read("countdown", """
            { "kind": "countdown", "label": "Launch", "target": "2026-12-24T17:00:00+00:00",
              "format": 3, "created": "2026-10-01T08:00:00+00:00" }
            """);

        Assert.Equal("Launch", config.Label);
        Assert.Equal(new DateTimeOffset(2026, 12, 24, 17, 0, 0, TimeSpan.Zero), config.Target);
        Assert.Equal(CountdownFormat.DaysHoursMinutesSeconds, config.Format);

        var copy = (CountdownConfig)config.Clone();
        Assert.Equal((config.Label, config.Target, config.Format, config.Created), (copy.Label, copy.Target, copy.Format, copy.Created));

        // Not set yet: reading it back is still not set.
        Assert.Null(((CountdownConfig)ConfigJson.Read("countdown", """{ "kind": "countdown" }""")).Target);
    }

    [Fact]
    public void S6036_a_hand_edited_file_is_repaired_loudly()
    {
        var config = new CountdownConfig { Format = (CountdownFormat)9, Label = "  Trip\nto Rome  " + new string('x', 80) };
        var repairs = config.Repair();

        Assert.Equal(2, repairs.Count);
        Assert.Equal(CountdownFormat.Auto, config.Format);
        Assert.StartsWith("Trip to Rome", config.Label, StringComparison.Ordinal);
        Assert.True(config.Label.Length <= CountdownConfig.MostLabel);
        Assert.Empty(config.Repair());
        Assert.Empty(new CountdownConfig().Repair());
    }

    [Fact]
    public void C05_the_tooltip_spells_the_whole_instant_out()
        => Assert.Equal("Monday, June 15, 2026 at 12:00 PM", CountdownFormatter.FullTargetLabel(Now, TimeZoneInfo.Utc, Locale.En));

    // -----------------------------------------------------------------------------------------
    // [C-53]/[C-55] editing the target
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void C53_a_target_round_trips_through_the_pickers()
    {
        var east = TimeZoneInfo.CreateCustomTimeZone("Test/East", TimeSpan.FromHours(3), "East", "East");
        var target = new DateTimeOffset(2026, 6, 15, 22, 30, 0, TimeSpan.Zero);

        var date = CountdownFormatter.LocalDate(target, east);
        var time = CountdownFormatter.LocalTimeOfDay(target, east);

        Assert.Equal(new TimeSpan(1, 30, 0), time);
        Assert.Equal(target, CountdownFormatter.CombineLocal(date, time, east));
    }

    [Fact]
    public void C55_a_cleared_date_leaves_the_target_alone_instead_of_retargeting_to_now()
    {
        // Regression for the original's bug: clearing the field wrote `new Date()` back, silently
        // moving the timer to the current instant and refilling the field mid-edit.
        Assert.Null(CountdownFormatter.CombineLocal(null, TimeSpan.FromHours(9), TimeZoneInfo.Utc));
        Assert.Null(CountdownFormatter.CombineLocal(Now, null, TimeZoneInfo.Utc));
        Assert.Null(CountdownFormatter.CombineLocal(null, null, TimeZoneInfo.Utc));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(24)]
    [InlineData(48)]
    public void C55_an_unusable_time_of_day_is_null_not_a_guess(int hours)
        => Assert.Null(CountdownFormatter.CombineLocal(Now, TimeSpan.FromHours(hours), TimeZoneInfo.Utc));

    [Fact]
    public void C55_a_local_time_that_does_not_exist_is_null_not_a_guess()
    {
        // The hour a spring-forward skips. Writing "02:30" back as 01:30 or 03:30 would be the
        // widget picking a target the user did not.
        var zone = SpringForwardZone();
        var day = new DateTimeOffset(new DateTime(2026, 3, 29), TimeSpan.FromHours(1));

        Assert.Null(CountdownFormatter.CombineLocal(day, new TimeSpan(2, 30, 0), zone));

        // The hour either side of the gap is ordinary and must still work.
        Assert.NotNull(CountdownFormatter.CombineLocal(day, new TimeSpan(1, 30, 0), zone));
        Assert.NotNull(CountdownFormatter.CombineLocal(day, new TimeSpan(3, 30, 0), zone));
    }

    /// <summary>
    /// A zone built here rather than looked up by id: the registry's zone table is not this test's
    /// subject, and a lookup would make the test depend on the machine it runs on.
    /// </summary>
    private static TimeZoneInfo SpringForwardZone()
    {
        var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            DateTime.MinValue.Date,
            DateTime.MaxValue.Date,
            TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 29),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 3, 0, 0), 10, 25));

        return TimeZoneInfo.CreateCustomTimeZone(
            "Test/SpringForward",
            TimeSpan.FromHours(1),
            "Spring Forward",
            "Spring Forward Standard",
            "Spring Forward Daylight",
            [rule]);
    }
}
