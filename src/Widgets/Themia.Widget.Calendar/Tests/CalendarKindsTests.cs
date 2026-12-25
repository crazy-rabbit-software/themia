using Themia.Core.Model;
using Themia.Core.Office;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>
/// [S-17685] [S-17686] [S-19200] [S-19201] The calendars by timespan (owner, 2026-12-08: "there should be different calendar widgets for the
/// different timespans, one should be for the day, week, month, and also for the year."): each kind shows its span's days,
/// and the day lists its events in their order.
/// </summary>
public sealed class CalendarKindsTests
{
    [Fact]
    public void S17685_the_week_is_its_seven_days_from_its_first_day_or_from_today()
    {
        var today = new DateOnly(2026, 12, 9); // a Wednesday
        var week = new CalendarPeriod(WeekStartDay.Monday, CalendarPeriod.WeekDefaultDays, WeekFirstDay.Week);
        Assert.Equal((new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13)), CalendarRules.ViewRange(CalendarStyle.Week, today, today, week));
        var rolling = week with { WeekFrom = WeekFirstDay.Today };
        Assert.Equal((today, today.AddDays(6)), CalendarRules.ViewRange(CalendarStyle.Week, today, today, rolling));
        Assert.Equal((today, today), CalendarRules.ViewRange(CalendarStyle.Day, today, today, week));

        // The week start is the regional setting's: from Sunday the same Wednesday's week is the 6th to the 12th.
        var sunday = week with { WeekStart = WeekStartDay.Sunday };
        Assert.Equal((new DateOnly(2026, 12, 6), new DateOnly(2026, 12, 12)), CalendarRules.ViewRange(CalendarStyle.Week, today, today, sunday));
        Assert.Equal(7, new CalendarWeekConfig().Period.Days);
    }

    [Fact]
    public void S17684_the_month_shows_its_weeks_from_the_week_start()
    {
        var today = new DateOnly(2026, 12, 9);
        foreach (var start in new[] { WeekStartDay.Monday, WeekStartDay.Sunday })
        {
            var (from, to) = CalendarRules.ViewRange(CalendarStyle.Month, today, today, new CalendarPeriod(start));
            Assert.Equal(start == WeekStartDay.Monday ? DayOfWeek.Monday : DayOfWeek.Sunday, from.DayOfWeek);
            Assert.True(from <= new DateOnly(2026, 12, 1) && to >= new DateOnly(2026, 12, 31), $"{start}: {from}..{to}");
        }
    }

    [Fact]
    public void S17687_the_year_is_its_twelve_months()
    {
        var today = new DateOnly(2026, 12, 9);
        var period = new CalendarYearConfig().Period;
        Assert.Equal((new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31)), CalendarRules.ViewRange(CalendarStyle.Year, today, today, period));
        Assert.Equal(CalendarStyle.Year, new CalendarYearConfig().Layout);
    }

    [Fact]
    public void S17688_the_agenda_is_a_kind_of_its_own_over_its_range()
    {
        var agenda = new CalendarAgendaConfig { AgendaDays = 3 };
        Assert.Equal(CalendarStyle.Agenda, agenda.Layout);
        Assert.Equal(3, agenda.Period.AgendaLength);
    }

    [Fact]
    public void S17689_the_week_planner_is_gone_and_the_week_is_the_calendars()
    {
        Assert.False(Themia.Sdk.ModuleCatalog.TryGet(new Themia.Sdk.WidgetId("weekPlanner"), out _));
        Assert.True(Themia.Sdk.ModuleCatalog.TryGet(new Themia.Sdk.WidgetId("calendarWeek"), out _));
    }

    [Fact]
    public void S19200_the_week_strip_is_a_kind_of_its_own_over_the_weeks_seven_days()
    {
        var descriptor = new CalendarStripModule().Descriptor;
        Assert.Equal(new Themia.Sdk.WidgetId("calendarStrip"), descriptor.Id);
        Assert.Equal(typeof(CalendarStripConfig), descriptor.ConfigType);
        Assert.True(Themia.Sdk.ModuleCatalog.TryGet(descriptor.Id, out _));

        // It reads, pages and links as the week (the same span, the selected date published and followed).
        var strip = Assert.IsType<CalendarStripConfig>(descriptor.CreateDefault());
        Assert.Equal(CalendarStyle.Week, strip.Layout);
        Assert.Equal(7, strip.Period.Days);
        Assert.Equal([CalendarSetting.WeekFrom], strip.ShownSettings);
        Assert.Equal(new CalendarWeekModule().Descriptor.Links.Publishes, descriptor.Links.Publishes);
        Assert.Equal(new CalendarWeekModule().Descriptor.Links.Follows, descriptor.Links.Follows);
        Assert.Contains(Themia.Core.Links.LinkTopicId.SelectedDate, descriptor.Links.Publishes);
        Assert.Contains(Themia.Core.Links.LinkTopicId.SelectedDate, descriptor.Links.Follows);

        Assert.Equal(new Themia.Sdk.SizeDip(300, 130), descriptor.Sizing(strip).Natural);
    }

    [Fact]
    public void S22910_S22921_the_week_has_names_or_is_blocks_and_the_day_is_a_bar_or_a_timeline()
    {
        var module = new CalendarWeekModule().Descriptor;
        Assert.Equal((WeekStyle.Hours, new DayHours(8, 24)), (new CalendarWeekConfig().Style, new CalendarWeekConfig().Hours));
        var week = new CalendarWeekConfig { Style = WeekStyle.Blocks, FromHour = 6, ToHour = 20, Days = ["mon", "tue"] };
        var copy = Assert.IsType<CalendarWeekConfig>(week.Clone());
        Assert.Equal((WeekStyle.Blocks, new DayHours(6, 20), 0b110), (copy.Style, copy.Hours, copy.ShownDays));
        week.ShownDays = 0; // the last day stays
        Assert.Equal(0b110, week.ShownDays);
        week.ShownDays = Themia.Core.Widgets.AlarmDays.Every;
        Assert.Null(week.Days);
        Assert.Equal([CalendarSetting.WeekFrom, CalendarSetting.ShownDays, CalendarSetting.DayHours], week.ShownSettings);
        Assert.Equal((new Themia.Sdk.SizeDip(770, 430), new Themia.Sdk.SizeDip(300, 230)), (module.Sizing(new CalendarWeekConfig()).Natural, module.Sizing(week).Natural));
        Assert.False(typeof(Themia.Core.Widgets.IStyled).IsAssignableFrom(typeof(CalendarStripConfig)));

        var day = new CalendarDayModule().Descriptor;
        Assert.Equal(DayStyle.Bar, new CalendarDayConfig().Style);
        Assert.Equal(new Themia.Sdk.SizeDip(300, 130), day.Sizing(new CalendarDayConfig()).Natural);
        Assert.Equal(new Themia.Sdk.SizeDip(300, 340), day.Sizing(new CalendarDayConfig { Style = DayStyle.Timeline }).Natural);
    }

    [Theory]
    [InlineData("meetings")]
    [InlineData("upNext")]
    public void S22915_a_placed_list_of_meetings_becomes_the_days_timeline(string old)
    {
        var day = Assert.IsType<CalendarDayConfig>(Themia.Core.Tests.ConfigJson.Read(old, $$"""{ "kind": "{{old}}", "accountIds": ["a"] }"""));
        Assert.Equal((DayStyle.Timeline, "a"), (day.Style, day.AccountIds.Single()));
        Assert.Empty(day.Repair());
    }

    [Fact]
    public void S17686_the_days_list_has_its_all_day_events_first_then_by_start()
    {
        var day = new DateOnly(2026, 12, 9);
        CalendarEvent At(string id, int hour) => new()
        {
            Id = id,
            Subject = id,
            Start = new DateTimeOffset(day.ToDateTime(new TimeOnly(hour, 0)), TimeSpan.Zero),
            End = new DateTimeOffset(day.ToDateTime(new TimeOnly(hour, 30)), TimeSpan.Zero),
        };

        var items = CalendarRules.DayItems([At("late", 16), CalendarEvent.AllDayEvent("trip", "trip", day, day.AddDays(1)), At("early", 9)], [], day, TimeZoneInfo.Utc);
        Assert.Equal(["trip", "early", "late"], items.Select(i => i.Event!.Id));
    }
}
