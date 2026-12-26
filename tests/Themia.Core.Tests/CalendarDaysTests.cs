using System.Text.Json.Nodes;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// The days a week calendar and an agenda cover ([S-2719], [S-3636], [S-3637]), wrapped titles ([S-2717]) and the
/// day's span bars ([S-2718]), against a fixed Sunday.
/// </summary>
public sealed class CalendarDaysTests
{
    private static readonly DateOnly Today = new(2026, 10, 4); // a Sunday

    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

    private static CalendarPeriod Next(int days) => new(WeekStartDay.Monday, days, WeekFirstDay.Today);

    private static CalendarPeriod FromWeekStart(int days) => new(WeekStartDay.Monday, days, WeekFirstDay.Week);

    // ---- [S-2719] the week calendar's days ---------------------------------------------------------

    [Fact]
    public void S2719_a_whole_week_from_the_week_start_is_the_week_holding_the_anchor_wherever_it_is()
    {
        for (var offset = -60; offset <= 60; offset++)
        {
            var anchor = Today.AddDays(offset);
            foreach (var start in new[] { WeekStartDay.Monday, WeekStartDay.Sunday, WeekStartDay.Saturday })
            {
                var first = CalendarDays.StartOfWeek(anchor, start);
                Assert.Equal((first, first.AddDays(6)), CalendarRules.ViewRange(CalendarStyle.Week, anchor, Today, start));
            }
        }
    }

    [Fact]
    public void S2719_the_next_days_start_today_and_page_by_their_own_length()
    {
        Assert.Equal((Today, Today.AddDays(3)), CalendarRules.ViewRange(CalendarStyle.Week, Today, Today, Next(4)));

        var forward = CalendarRules.Step(CalendarStyle.Week, Today, 1, Next(4));
        Assert.Equal((Today.AddDays(4), Today.AddDays(7)), CalendarRules.ViewRange(CalendarStyle.Week, forward, Today, Next(4)));

        var back = CalendarRules.Step(CalendarStyle.Week, Today, -1, Next(4));
        Assert.Equal((Today.AddDays(-4), Today.AddDays(-1)), CalendarRules.ViewRange(CalendarStyle.Week, back, Today, Next(4)));

        Assert.True(CalendarRules.InView(CalendarStyle.Week, Today, Today, Next(4), Today));
        Assert.False(CalendarRules.InView(CalendarStyle.Week, forward, Today, Next(4), Today));
    }

    [Fact]
    public void S2719_a_day_selected_inside_the_period_on_screen_keeps_it_there()
    {
        // [S-3621] The anchor becomes the selected day; the period holding it is the same one.
        var range = CalendarRules.ViewRange(CalendarStyle.Week, Today, Today, Next(5));
        var selected = CalendarShare.AnchorFor(CalendarStyle.Week, Today, Today.AddDays(3));
        Assert.Equal(range, CalendarRules.ViewRange(CalendarStyle.Week, selected, Today, Next(5)));

        // One past it is the next period, which starts right after this one.
        Assert.Equal((Today.AddDays(5), Today.AddDays(9)), CalendarRules.ViewRange(CalendarStyle.Week, Today.AddDays(5), Today, Next(5)));
    }

    [Fact]
    public void S2719_a_working_week_from_the_week_start_steps_monday_to_monday()
    {
        var monday = new DateOnly(2026, 9, 28);
        Assert.Equal((monday, monday.AddDays(4)), CalendarRules.ViewRange(CalendarStyle.Week, Today, Today, FromWeekStart(5)));
        Assert.Equal(7, CalendarRules.WeekStep(FromWeekStart(5)));
        Assert.Equal("Sep 28 – Oct 2", CalendarRules.Title(CalendarStyle.Week, Today, Today, FromWeekStart(5), Locale.En));

        // The weekend is in no period: a Saturday anchor shows its own working week.
        Assert.Equal((monday, monday.AddDays(4)), CalendarRules.ViewRange(CalendarStyle.Week, new DateOnly(2026, 10, 3), Today, FromWeekStart(5)));
    }

    [Fact]
    public void S2719_two_weeks_from_the_week_start_page_by_two_weeks_from_this_one()
    {
        var monday = new DateOnly(2026, 9, 28);
        Assert.Equal(14, CalendarRules.WeekStep(FromWeekStart(14)));
        Assert.Equal((monday, monday.AddDays(13)), CalendarRules.ViewRange(CalendarStyle.Week, Today, Today, FromWeekStart(14)));
        Assert.Equal((monday.AddDays(14), monday.AddDays(27)), CalendarRules.ViewRange(CalendarStyle.Week, monday.AddDays(14), Today, FromWeekStart(14)));
        Assert.Equal((monday.AddDays(-14), monday.AddDays(-1)), CalendarRules.ViewRange(CalendarStyle.Week, monday.AddDays(-1), Today, FromWeekStart(14)));
    }

    [Fact]
    public void S2719_one_day_is_titled_like_a_day_and_steps_a_day()
    {
        Assert.Equal("Sun, Oct 4", CalendarRules.Title(CalendarStyle.Week, Today, Today, Next(1), Locale.En));
        Assert.Equal(Today.AddDays(1), CalendarRules.Step(CalendarStyle.Week, Today, 1, Next(1)));
        Assert.Equal("Oct 4 – Oct 10", CalendarRules.Title(CalendarStyle.Week, Today, Today, Next(7), Locale.En));
    }

    [Fact]
    public void S2719_a_period_holds_its_lengths_inside_their_ranges()
    {
        Assert.Equal(40, new CalendarPeriod(WeekStartDay.Monday, 40).Days); // [S-16452] the strip's days follow its card
        Assert.Equal(CalendarPeriod.StripMostDays, new CalendarPeriod(WeekStartDay.Monday, 1000).Days);
        Assert.Equal(1, new CalendarPeriod(WeekStartDay.Monday, 0).Days);
        Assert.Equal(7, ((CalendarPeriod)WeekStartDay.Sunday).Days);
        Assert.Equal(CalendarPeriod.AgendaDefaultDays, ((CalendarPeriod)WeekStartDay.Sunday).AgendaLength);
        Assert.Equal(365, new CalendarPeriod(WeekStartDay.Monday, AgendaDays: 9999).AgendaLength);
    }

    // ---- [S-3636] the agenda's date range ----------------------------------------------------------

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    [InlineData(7, 6)]
    [InlineData(30, 29)]
    public void S3636_the_agenda_covers_its_days_from_today_wherever_it_is_anchored(int days, int lastOffset)
    {
        var period = new CalendarPeriod(WeekStartDay.Monday, AgendaDays: days);
        Assert.Equal((Today, Today.AddDays(lastOffset)), CalendarRules.ViewRange(CalendarStyle.Agenda, Today.AddDays(-40), Today, period));
    }

    [Fact]
    public void S3636_today_only_lists_nothing_of_tomorrow()
    {
        var at = new DateTimeOffset(2026, 10, 4, 8, 0, 0, TimeSpan.Zero);
        CalendarEvent Meeting(string id, DateTimeOffset start) => new() { Id = id, Subject = id, Start = start, End = start.AddHours(1), AccountId = "a" };
        var events = new[] { Meeting("today", at.AddHours(2)), Meeting("tomorrow", at.AddDays(1)) };

        var (first, last) = CalendarRules.ViewRange(CalendarStyle.Agenda, Today, Today, new CalendarPeriod(WeekStartDay.Monday, AgendaDays: 1));
        var scope = new Themia.Sdk.Schedule.EventScope(at, Utc, Themia.Core.Localization.Locale.En, _ => null, _ => string.Empty);
        var lines = Themia.Sdk.Schedule.EventRows.Lines(events, [], first, last, scope, new Themia.Sdk.Schedule.EventListing(EachDay: true), 100);

        var line = Assert.Single(lines, l => l.IsItem);
        Assert.Equal((Today, "today"), (line.Day, line.Row!.Event!.Id));
    }
}
