using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.Alarm.Tests;

/// <summary>[S-21520] [S-21521] What an alarm says on the timers' card: its next ring and how long that is, its week, off, ringing, snoozed.</summary>
public sealed class AlarmShownTests
{
    private static readonly TimeZoneInfo Berlin = TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time");

    /// <summary>Wednesday 23 December 2026, 10:42 in Berlin.</summary>
    private static readonly DateTime Now = Utc(2026, 12, 23, 10, 42);

    private static readonly AlarmActs Acts = new(() => { }, () => { }, () => { });

    private static DateTime Utc(int year, int month, int day, int hour, int minute) => TimeZoneInfo.ConvertTimeToUtc(new DateTime(year, month, day, hour, minute, 0), Berlin);

    private static AlarmConfig WakeUp(bool on = true, string time = "06:45", params string[] days)
        => new() { Time = time, Days = days.Length > 0 ? days : ["mon", "tue", "wed", "thu", "fri"], On = on, Label = "Wake up" };

    private static AlarmConfig Once(string time) => new() { Time = time, On = true };

    private static TimeShown Shown(AlarmConfig config, AlarmStatus status, DateTime? at = null, Locale locale = Locale.En)
        => AlarmShown.Of(locale, config, status, at ?? Now, Berlin, DayOfWeek.Monday, Acts);

    private static TimeShown Set(AlarmConfig config, DateTime? at = null)
        => Shown(config, new AlarmStatus(AlarmPhase.Set, AlarmSchedule.Next(config.Plan, at ?? Now, Berlin)), at);

    private static IEnumerable<(string, TimeShown)> States() =>
    [
        ("set", Set(WakeUp())),
        ("once", Set(Once("06:45"))),
        ("off", Shown(WakeUp(on: false), new AlarmStatus(AlarmPhase.Off))),
        ("ringing", Shown(WakeUp(), new AlarmStatus(AlarmPhase.Ringing))),
        ("snoozed", Shown(WakeUp(), new AlarmStatus(AlarmPhase.Snoozed, Until: Now.AddMinutes(8)))),
    ];

    [Fact]
    public void S21520_it_says_when_it_rings_next_and_how_long_that_is_across_midnight()
    {
        var shown = Set(WakeUp());
        Assert.Equal(["Tomorrow, in 20h 3m", "Thu, in 20h 3m", "in 20h 3m"], shown.Line);
        Assert.Equal(("Wake up", "6:45 AM", "6:45"), (Assert.Single(shown.Names), shown.Figure, Assert.Single(shown.Short)));
        Assert.True(Assert.Single(shown.Actions).On);
    }

    [Theory]
    [InlineData("11:00", "Today, in 18m")]
    [InlineData("10:43", "Today, in 1m")]
    [InlineData("10:42", "Tomorrow, in 1d")]
    [InlineData("10:00", "Tomorrow, in 23h 18m")]
    [InlineData("12:42", "Today, in 2h")]
    public void S21520_a_time_already_past_today_is_tomorrows(string time, string said) => Assert.Equal(said, Set(Once(time)).Line[0]);

    [Fact]
    public void S21520_a_ring_days_away_says_its_weekday() => Assert.Equal("Monday, in 4d 20h", Set(WakeUp(days: "mon")).Line[0]);

    [Fact]
    public void S21520_a_night_the_clock_changes_is_as_long_as_it_is()
    {
        // 28 March 2027: summer time takes the hour from two to three; 31 October gives it twice.
        Assert.Equal("Tomorrow, in 8h", Set(Once("07:00"), Utc(2027, 3, 27, 22, 0)).Line[0]);
        Assert.Equal("Tomorrow, in 10h", Set(Once("07:00"), Utc(2027, 10, 30, 22, 0)).Line[0]);
    }

    /// <summary>The week as marks: the next ring, another day it rings on, one it does not.</summary>
    private static string Week(TimeShown shown) => string.Concat(shown.Bar!.Blocks.Select(b => b.Filled == 0 ? '.' : b.Role != ColourRole.Accent ? 'o' : b.Strength < 1 ? '+' : '#'));

    [Fact]
    public void S21521_the_week_starts_where_the_regions_does_and_marks_the_next_ring()
    {
        Assert.Equal("+++#+..", Week(Set(WakeUp())));
        Assert.Equal(".+++#+.", Week(new TimeShown { Names = ["x"], Bar = AlarmShown.Week(Locale.En, AlarmDays.Weekdays, DayOfWeek.Sunday, DayOfWeek.Thursday, off: false) }));
        var names = Set(WakeUp()).Bar!.Labels;
        Assert.Equal(["Mo", "Tu", "We", "Th", "Fr", "Sa", "Su"], names[0].Select(n => n.Text));
        Assert.Equal("MTWTFSS", string.Concat(names[1].Select(n => n.Text)));
        Assert.Equal(3, names[0].ToList().FindIndex(n => n.Strong));
        Assert.Single(names[0], n => n.Strong);
    }

    [Fact]
    public void S21521_one_that_rings_once_has_its_one_day_and_a_snoozed_one_the_day_it_rings_again()
    {
        Assert.Equal("...#...", Week(Set(Once("06:45"))));
        Assert.Equal("++#++..", Week(Shown(WakeUp(), new AlarmStatus(AlarmPhase.Snoozed, Until: Now.AddMinutes(8)))));
    }

    [Fact]
    public void S21520_switched_off_no_next_ring_is_made_up()
    {
        var shown = Shown(WakeUp(on: false), new AlarmStatus(AlarmPhase.Off));
        Assert.Equal(ColourRole.TextSecondary, shown.Role);
        Assert.Equal(["Off, weekdays when on", "Off"], shown.Line);
        Assert.Equal("ooooo..", Week(shown));
        Assert.False(Assert.Single(shown.Actions).On);
        Assert.Equal(["Off, Mon when on", "Off"], Shown(WakeUp(false, "06:45", "mon"), new AlarmStatus(AlarmPhase.Off)).Line);
        Assert.Equal(["Off"], Shown(new AlarmConfig(), new AlarmStatus(AlarmPhase.Off)).Line);
    }

    [Fact]
    public void S23303_its_switch_belongs_in_the_title_bar_and_what_answers_a_ring_in_the_card()
    {
        Assert.All(States().Where(s => s.Item1 is "set" or "once" or "off"), s => Assert.NotNull(Assert.Single(s.Item2.BarActions).On));
        Assert.All(States().Where(s => s.Item1 is "ringing"), s => Assert.Empty(s.Item2.BarActions));
        Assert.All(States().Where(s => s.Item1 is "snoozed"), s => Assert.Null(Assert.Single(s.Item2.BarActions).On));
    }

    [Fact]
    public void S21520_ringing_its_two_answers_are_the_card()
    {
        var shown = Shown(WakeUp(), new AlarmStatus(AlarmPhase.Ringing), Utc(2026, 12, 24, 6, 46));
        Assert.Equal(["Snooze", "Dismiss"], shown.Answers.Select(a => a.Word));
        Assert.Equal(("Snooze 10m", true), (shown.Answers[0].LongWord, shown.Answers[0].Main));
        Assert.Empty(shown.Actions);
        Assert.Null(shown.Bar);
        Assert.Equal(ColourRole.Caution, shown.Role);
    }

    [Fact]
    public void S21520_snoozed_its_figure_is_when_it_rings_again()
    {
        var at = Utc(2026, 12, 24, 6, 47);
        var shown = Shown(WakeUp(), new AlarmStatus(AlarmPhase.Snoozed, Until: at.AddMinutes(8)), at);
        Assert.Equal("6:55 AM", shown.Figure);
        Assert.Equal(["Snoozed, first rang 6:45 AM", "Snoozed"], shown.Line);
        Assert.Equal(("Dismiss", true), (Assert.Single(shown.Actions).Name, shown.Actions[0].Main));
    }

    [Fact]
    public void S21520_every_state_is_whole_at_every_size_and_a_larger_card_never_says_less()
    {
        foreach (var (state, shown) in States())
        {
            var faults = TimerWalk.Faults(shown);
            Assert.True(faults.Count == 0, $"{state}, {faults.Count}: {string.Join("; ", faults.Take(12))}");
        }
    }

    [Fact]
    public void S21520_it_has_one_design_and_keeps_where_its_title_bar_stands()
    {
        Assert.False(typeof(IStyled).IsAssignableFrom(typeof(AlarmConfig)));
        Assert.Equal(new SizeDip(300, 100), new AlarmModule().Descriptor.Sizing(new AlarmConfig()).Natural);
        var config = new AlarmConfig();
        config.Head.Place = HeadPlace.Hidden;
        Assert.Equal(HeadPlace.Hidden, ((AlarmConfig)config.Clone()).Head.Place);
    }

    [Fact]
    public void S4628_a_24_hour_time_is_all_figure()
    {
        Assert.Equal("06:45", Shown(WakeUp(), new AlarmStatus(AlarmPhase.Off), locale: Locale.De).Figure);
        Assert.Equal("6:45 AM", Shown(WakeUp(), new AlarmStatus(AlarmPhase.Off)).Figure);
    }

}
