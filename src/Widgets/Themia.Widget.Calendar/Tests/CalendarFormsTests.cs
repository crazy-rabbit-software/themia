using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-20820]..[S-20826] What the calendars show at every size, and what they say when nothing else fits.</summary>
public sealed class CalendarFormsTests
{
    private const double Title = 110;
    private static readonly DateOnly Today = new(2026, 12, 23);
    private static readonly DateTimeOffset Now = new(new DateTime(2026, 12, 23, 10, 15, 0));

    private static readonly CalendarKindConfig[] Kinds =
    [
        new CalendarWidgetConfig(), new CalendarWidgetConfig { Style = MonthStyle.Events }, new CalendarDayConfig(),
        new CalendarDayConfig { Style = DayStyle.Timeline }, new CalendarWeekConfig(), new CalendarStripConfig(), new CalendarYearConfig(),
        new CalendarAgendaConfig(),
    ];

    private static CalendarShape Of(CalendarKindConfig config, double width, double height) => CalendarForms.Of(config, width, height, Title);

    [Fact]
    public void S20820_a_new_card_is_the_whole_face_and_the_smallest_the_headline()
    {
        foreach (var config in Kinds)
        {
            var natural = CalendarSizing.Sizing(config).Natural;
            Assert.Equal((CalendarForm.Headed, true, true), (Of(config, natural.Width, natural.Height).Form, Of(config, natural.Width, natural.Height).Arrows, Of(config, natural.Width, natural.Height).Search));
            Assert.All(new[] { (20, 20), (80, 20), (20, 80), (60, 60), (100, 30), (30, 400) }, box => Assert.Equal(CalendarForm.Headline, Of(config, box.Item1, box.Item2).Form));
        }
    }

    [Theory]
    [InlineData(110, 100, CalendarForm.Bare)]
    [InlineData(300, 100, CalendarForm.Bare)]
    [InlineData(240, 120, CalendarForm.Bare)]
    [InlineData(300, 146, CalendarForm.Headed)]
    [InlineData(160, 60, CalendarForm.WeekRow)]
    [InlineData(600, 20, CalendarForm.WeekRow)]
    [InlineData(104, 60, CalendarForm.Headline)]
    public void S20820_the_month_in_a_box(double width, double height, CalendarForm form)
        => Assert.Equal(form, Of(new CalendarWidgetConfig(), width, height).Form);

    [Fact]
    public void S20820_growing_a_card_never_takes_a_form_back()
    {
        foreach (var config in Kinds)
        {
            for (var length = 20; length <= 900; length += 5)
            {
                foreach (var other in new[] { 20, 60, 100, 160, 300, 800 })
                {
                    var (wide, wider) = (Of(config, length, other), Of(config, length + 5, other));
                    var (tall, taller) = (Of(config, other, length), Of(config, other, length + 5));
                    Assert.True(wider.Form <= wide.Form && taller.Form <= tall.Form, $"{config.GetType().Name} {length} with {other}");
                    Assert.True((wider.Arrows || !wide.Arrows) && (wider.Search || !wide.Search));
                }
            }
        }
    }

    [Fact]
    public void S20823_the_arrows_leave_before_the_search_and_never_as_the_month_changes()
    {
        var needed = CalendarForms.HeadWidth(Title, 3);
        Assert.True(Of(new CalendarWidgetConfig(), needed, 300).Arrows);
        Assert.Equal((false, true), (Of(new CalendarWidgetConfig(), needed - 1, 300).Arrows, Of(new CalendarWidgetConfig(), needed - 1, 300).Search));

        // The widest of the year's months, not the one on screen.
        var widest = CalendarForms.WidestTitle(CalendarStyle.Month, 2026, 7, Locale.En);
        var may = HeroFit.Ems(CalendarRules.Title(CalendarStyle.Month, new DateOnly(2026, 5, 1), Today, new CalendarPeriod(WeekStartDay.Sunday, 7, WeekFirstDay.Week), Locale.En)) * FamilyType.BodyStrong.FontSize;
        Assert.True(widest > may);
    }

    [Fact]
    public void S20824_a_narrow_week_shows_fewer_whole_days_and_then_its_strip()
    {
        Assert.Equal(7, Of(new CalendarWeekConfig(), 400, 400).Days);
        var narrow = Of(new CalendarWeekConfig(), 200, 800);
        Assert.Equal((CalendarFaceKind.Week, 3), (narrow.Face, narrow.Days));
        Assert.Equal(CalendarFaceKind.Strip, Of(new CalendarWeekConfig(), 120, 240).Face);
        Assert.Equal(CalendarFaceKind.Strip, Of(new CalendarWeekConfig(), 400, 130).Face);
        for (var width = 170; width < 900; width++)
        {
            Assert.True(CalendarForms.WeekDays(width + 1) >= CalendarForms.WeekDays(width), $"{width}");
            Assert.True(CalendarForms.WeekGutter(width) + (CalendarForms.WeekDays(width) * CalendarForms.LeastDay) <= width + LayoutMath.Tolerance);
        }
    }

    [Theory]
    [InlineData(160, 60, WeekRowForm.Marked)]
    [InlineData(600, 20, WeekRowForm.Beside)]
    [InlineData(200, 20, WeekRowForm.Number)]
    public void S20821_the_week_as_one_row(double width, double height, WeekRowForm form)
    {
        var (row, scale) = CalendarForms.WeekRow(width, height);
        Assert.Equal(form, row);
        Assert.True(CalendarForms.RowNumber.FontSize * scale >= ScaleFloor.Text - LayoutMath.Tolerance);
    }

    [Theory]
    [InlineData(12, 4, 1)]
    [InlineData(3, 3, 10)]
    [InlineData(1, 1, 12)]
    [InlineData(4, 2, 9)]
    [InlineData(10, 5, 3)]
    public void S20825_a_year_in_a_small_card_shows_the_lines_that_hold_todays_month(int shown, int across, int first)
    {
        Assert.Equal(first, CalendarSizing.YearFrom(shown, across, 12));
        for (var month = 1; month <= 12; month++)
        {
            var from = CalendarSizing.YearFrom(shown, across, month);
            Assert.InRange(month, from, from + shown - 1);
        }
    }

    // ---- the headline ([S-20826]) -----------------------------------------------------------------------

    private static CalendarEvent At(string subject, DateOnly day, int hour, bool allDay = false) => new()
    {
        Id = subject,
        Subject = subject,
        AllDay = allDay,
        Start = new DateTimeOffset(day.ToDateTime(new TimeOnly(hour, 0))),
        End = new DateTimeOffset(day.ToDateTime(new TimeOnly(hour, 0))).AddHours(allDay ? 24 : 1),
    };

    private static CalendarHeadlineItem? Next(params CalendarEvent[] events)
    {
        var days = Enumerable.Range(0, 3).Select(i => Today.AddDays(i)).Select(day => (day, CalendarRules.DayItems(events, [], day, TimeZoneInfo.Local)));
        return CalendarHeadline.Next(Locale.En, days, Today, Now);
    }

    [Fact]
    public void S20826_the_next_event_is_the_first_timed_one_not_over_else_the_days_all_day_one()
    {
        var next = Next(At("Fair", Today, 0, allDay: true), At("Standup", Today, 9), At("Review", Today, 11))!;
        Assert.Equal(("Review", "11:00", "Review"), (next.Event!.Subject, next.Item.Title, next.Item.Subtitle));
        Assert.Equal("Fair", Next(At("Fair", Today, 0, allDay: true), At("Standup", Today, 9))!.Event!.Subject);
        Assert.Equal("Thu 14:00", Next(At("Standup", Today, 9), At("Call", Today.AddDays(1), 14))!.Item.Title);
        Assert.Null(Next(At("Standup", Today, 9)));
    }

    [Fact]
    public void S20827_a_failed_sync_leads_the_headline_and_its_tooltip_says_it()
    {
        var item = CalendarHeadline.Date(Locale.En, Today).Item;
        Assert.Same(item, CalendarHeadline.WithProblems(item, []));
        var stale = CalendarHeadline.WithProblems(item, ["Work: No network"]);
        Assert.Equal(ColourRole.Caution, stale.Lead!.Role);
        Assert.EndsWith("Work: No network", stale.Tooltip);
        Assert.Equal((item.Title, item.End), (stale.Title, stale.End));
    }

    [Fact]
    public void S20826_a_card_too_narrow_for_the_time_says_the_date()
    {
        var date = CalendarHeadline.Date(Locale.En, Today);
        var next = Next(At("Review", Today, 11));
        Assert.Same(date, CalendarHeadline.Fitting(next, date, 20));
        Assert.Same(next, CalendarHeadline.Fitting(next, date, 40));
        Assert.Same(date, CalendarHeadline.Fitting(null, date, 400));
        Assert.Same(date, CalendarHeadline.Fitting(Next(At("Call", Today.AddDays(1), 14)), date, 40));
    }
}
