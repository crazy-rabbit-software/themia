using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Xunit;
using Themia.Sdk.Bases.Head;

namespace Themia.Widget.Alarm.Tests;

/// <summary>[S-21520] [S-21521] [S-21522] What an alarm says on the timers' frame: its next ring and how long that is, its week, the rings after it, off, ringing, snoozed.</summary>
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

    private static readonly TimeRoom Room = new(276, 300, 400, false);

    [Fact]
    public void S21520_it_says_when_it_rings_next_and_how_long_that_is_across_midnight()
    {
        var shown = Set(WakeUp());
        Assert.Equal(["Tomorrow, in 20h 3m", "in 20h 3m", "in 20h"], shown.Context);
        Assert.Equal([new TimeFact("Rings", "Tomorrow"), new TimeFact("In", "20h 3m")], shown.Facts);
        Assert.Equal(("Thu", "6:45"), (shown.Line.Subject.Text, shown.Line.Figure.Text));
        Assert.Equal("Wake up", shown.Name);
        Assert.True(Assert.Single(shown.Actions).On);
    }

    [Theory]
    [InlineData("11:00", "Today", "18m")]
    [InlineData("10:43", "Today", "1m")]
    [InlineData("10:42", "Tomorrow", "1d")]
    [InlineData("10:00", "Tomorrow", "23h 18m")]
    [InlineData("12:42", "Today", "2h")]
    public void S21520_a_time_already_past_today_is_tomorrows(string time, string day, string length)
        => Assert.Equal([new TimeFact("Rings", day), new TimeFact("In", length)], Set(Once(time)).Facts);

    [Fact]
    public void S21520_a_ring_days_away_says_its_weekday()
        => Assert.Equal([new TimeFact("Rings", "Monday"), new TimeFact("In", "4d 20h")], Set(WakeUp(days: "mon")).Facts);

    [Fact]
    public void S21520_a_night_the_clock_changes_is_as_long_as_it_is()
    {
        // 28 March 2027: summer time takes the hour from two to three; 31 October gives it twice.
        Assert.Equal("8h", Set(Once("07:00"), Utc(2027, 3, 27, 22, 0)).Facts[1].Value);
        Assert.Equal("10h", Set(Once("07:00"), Utc(2027, 10, 30, 22, 0)).Facts[1].Value);
    }

    [Fact]
    public void S21521_the_week_starts_where_the_regions_does_and_marks_the_next_ring()
    {
        var days = AlarmDays.Weekdays;
        Assert.Equal([TimeTone.Past, TimeTone.Past, TimeTone.Past, TimeTone.Now, TimeTone.Past, TimeTone.Ahead, TimeTone.Ahead],
            AlarmShown.Segments(days, DayOfWeek.Monday, DayOfWeek.Thursday, off: false).Select(s => s.Tone));
        Assert.Equal([TimeTone.Ahead, TimeTone.Off, TimeTone.Off, TimeTone.Off, TimeTone.Off, TimeTone.Off, TimeTone.Ahead],
            AlarmShown.Segments(days, DayOfWeek.Sunday, null, off: true).Select(s => s.Tone));
        var labels = Set(WakeUp()).Strip!(Room)!.Labels[0].Labels;
        Assert.Equal(["Mo", "Tu", "We", "Th", "Fr", "Sa", "Su"], labels.Select(l => l.Text));
        Assert.Equal(ColourRole.TextPrimary, labels[3].Role);
        Assert.Equal(ColourRole.TextTertiary, labels[6].Role);
    }

    [Fact]
    public void S21522_then_come_the_rings_after_the_next()
    {
        var rows = Set(WakeUp()).Rows!(Room)!;
        Assert.Equal(AlarmShown.MostThen, rows.Facts.Count);
        Assert.Equal(("Then Fri, Dec 25", "in 2 days"), (rows.Facts[0].Name, rows.Facts[0].Values[0].Text));
        Assert.Equal(("Then Mon, Dec 28", "in 5 days"), (rows.Facts[1].Name, rows.Facts[1].Values[0].Text));
        Assert.Equal("Then", rows.Heading);
        Assert.Equal("Friday, Dec 25", rows.Under![0].Name);
        Assert.Equal("Fri, Dec 25", Set(WakeUp()).Rows!(Room with { Width = 200 })!.Under![0].Name);

        // Today's still to come: the one after it is tomorrow's.
        Assert.Equal("Tomorrow", Set(WakeUp(time: "11:00")).Rows!(Room)!.Facts[0].Values[0].Text);
    }

    [Fact]
    public void S21522_an_alarm_that_rings_once_says_so_and_lists_nothing()
    {
        var shown = Set(Once("06:45"));
        Assert.Equal("Rings once, does not repeat", shown.Strip!(Room)!.Says);
        Assert.Null(shown.Rows);
        Assert.Empty(AlarmShown.After(Once("06:45").Plan, Now, Berlin));
    }

    [Fact]
    public void S21520_switched_off_no_next_ring_is_made_up()
    {
        var shown = Shown(WakeUp(on: false), new AlarmStatus(AlarmPhase.Off));
        Assert.True(shown.Dim);
        Assert.Equal(["Off, weekdays when on", "Off"], shown.Context);
        Assert.Equal([new TimeFact("Alarm", "Off"), new TimeFact("Repeats", "Weekdays")], shown.Facts);
        Assert.Null(shown.Rows);
        Assert.False(Assert.Single(shown.Actions).On);
        Assert.Equal(["Off, Mon when on", "Off"], Shown(WakeUp(false, "06:45", "mon"), new AlarmStatus(AlarmPhase.Off)).Context);
        Assert.Equal(new TimeFact("Repeats", "Once"), Shown(new AlarmConfig(), new AlarmStatus(AlarmPhase.Off)).Facts[1]);
    }

    [Fact]
    public void S21520_ringing_it_asks_to_be_snoozed_or_dismissed_and_says_when_it_stops()
    {
        var shown = Shown(WakeUp(), new AlarmStatus(AlarmPhase.Ringing), Utc(2026, 12, 24, 6, 46));
        Assert.Equal(["Snooze", "Dismiss"], shown.Answers.Select(a => a.Word));
        Assert.Equal(("Snooze 10m", true), (shown.Answers[0].LongWord, shown.Answers[0].Main));
        Assert.Empty(shown.Actions);
        Assert.Equal([new TimeFact("Now", "Ringing"), new TimeFact("Stops", "6:50 AM")], shown.Facts);
        Assert.Equal(ColourRole.Caution, shown.Tiny.Role);

        // After a snooze its own time says nothing of when this ring stops.
        Assert.Single(Shown(WakeUp(), new AlarmStatus(AlarmPhase.Ringing), Utc(2026, 12, 24, 6, 55)).Facts);
    }

    [Fact]
    public void S21520_snoozed_its_figure_is_when_it_rings_again()
    {
        var at = Utc(2026, 12, 24, 6, 47);
        var shown = Shown(WakeUp(), new AlarmStatus(AlarmPhase.Snoozed, Until: at.AddMinutes(8)), at);
        Assert.Equal("6:55 AM", shown.Figure);
        Assert.Equal(["Snoozed, first rang 6:45 AM", "Snoozed"], shown.Context);
        Assert.Equal([new TimeFact("Again", "in 8m"), new TimeFact("Rang", "6:45 AM")], shown.Facts);
        Assert.Equal("Dismiss", Assert.Single(shown.Answers).Word);
    }

    [Fact]
    public void S4628_a_24_hour_time_is_all_figure()
    {
        Assert.Equal("06:45", Shown(WakeUp(), new AlarmStatus(AlarmPhase.Off), locale: Locale.De).Figure);
        Assert.Equal("6:45 AM", Shown(WakeUp(), new AlarmStatus(AlarmPhase.Off)).Figure);
    }

    [Fact]
    public void S21520_it_has_one_design_and_a_stored_style_is_let_go()
    {
        Assert.False(typeof(IStyled).IsAssignableFrom(typeof(AlarmConfig)));
        Assert.Equal(new SizeDip(300, 130), AlarmShown.Sizing(new HeadConfig()).Natural);
        var config = new AlarmConfig();
        config.Head.Place = HeadPlace.Hidden;
        Assert.Equal(HeadPlace.Hidden, ((AlarmConfig)config.Clone()).Head.Place);
    }
}
