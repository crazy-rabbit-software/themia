using Themia.App.Services.Office;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Parts;

namespace Themia.Widget.Calendar;

/// <summary>
/// [S-7513] The calendar's options, all on its page ([S-3719]): on the Layout tab only what the
/// kind uses ([S-3601], [S-6070]: the week's first column and length, the agenda's range and
/// length); then Appearance ([S-3723]), every calendar widget's accounts and calendars with their
/// colours ([S-561], the SDK's <see cref="OfficeMenuLines"/>) and, after a divider, birthdays while
/// a chosen account has contacts ([S-575]). The week start is every widget's regional setting
/// ([S-3770]): a style laid out in weeks (month, week, year) links to it on the Layout tab ([S-3749]),
/// never sets its own. It has no settings page.
/// </summary>
internal static class CalendarMenu
{
    /// <param name="office">The host's office source (<see cref="SettingsHost.Office"/>), null before it has started.</param>
    public static void Lines(WidgetMenuLines menu, CalendarKindConfig calendar, IOfficeSource? office)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(calendar);

        foreach (var setting in calendar.ShownSettings)
        {
            menu.StyleLines.AddRange(StyleLines(menu, calendar, setting));
        }

        // [S-11542] [S-19003] The year's part, its day numbers (or squares; how large is the card's).
        if (calendar is CalendarYearConfig year)
        {
            PartLines.Add<CalendarYearPart, CalendarYearParts>(menu, year);
        }

        menu.Lines.Add(OfficeMenuLines.CalendarAccounts(menu, calendar, office));

        // [S-22914] The day's own filter: what the Meetings widget showed.
        if (calendar is CalendarDayConfig day)
        {
            menu.Lines.Add(menu.Toggle(Glyphs.Meeting, CalendarStr.Calendar_Day_JoinOnly_Label.Text(), day.JoinOnly, on => day.JoinOnly = on));
        }

        // [S-575] What the view shows besides the events, apart from where they come from; only
        // while a chosen account has the contacts the birthdays are read from.
        if (OfficeMenuLines.Birthdays(menu, calendar, office) is { } birthdays)
        {
            menu.Lines.Add(SettingsLine.Separator);
            menu.Lines.Add(birthdays);
        }
    }

    /// <summary>[S-3601] A kind's own lines for one setting: what it shows and so how large it is ([S-11540]..[S-11546], [S-17683]).</summary>
    private static IEnumerable<SettingsLine> StyleLines(WidgetMenuLines menu, CalendarKindConfig config, CalendarSetting setting) => (setting, config) switch
    {
        // [S-3637] Where the week's days start (the week's and the week strip's).
        (CalendarSetting.WeekFrom, CalendarWeekDaysConfig week) =>
        [
            menu.Choice(Glyphs.Calendar, CalendarStr.WidgetsA_Calendar_Settings_WeekFrom_Label.Text(),
                [
                    (WeekFirstDay.Week, CalendarStr.WidgetsA_Calendar_Settings_WeekFrom_WeekStart.Format(("day", CalendarText.WeekdayName(CalendarDays.FirstDay(week.EffectiveWeekStart))))),
                    (WeekFirstDay.Today, Str.Common_Today.Text()),
                ],
                week.WeekFrom, value => week.WeekFrom = value),
        ],

        // [S-22926] Which days of the week it shows, a switch each from the week's first; the last one stays on.
        (CalendarSetting.ShownDays, CalendarWeekConfig week) => [ShownDays(menu, week)],

        // [S-22925] When its days start and end, each on the clock dial.
        (CalendarSetting.DayHours, CalendarWeekConfig week) => DayLines(menu, week),

        (CalendarSetting.AgendaRange, CalendarAgendaConfig agenda) => [AgendaRange(menu, agenda)],

        // [S-571] How many entries the agenda lists.
        (CalendarSetting.AgendaCount, CalendarAgendaConfig agenda) => [KitMenuLines.Count(menu, Glyphs.DateAndTime, CalendarStr.Calendar_AgendaEvents_Label.Text(), agenda.EffectiveAgendaCount, 1, 100, 1, value => agenda.AgendaCount = value)],

        _ => [],
    };

    private static SettingsLine ShownDays(WidgetMenuLines menu, CalendarWeekConfig week)
    {
        var locale = Strings.Current;
        var lines = AlarmDays.From(CalendarDays.FirstDay(week.EffectiveWeekStart)).Select(SettingsLine (day) =>
            menu.Toggle(null, LocaleFormat.WeekdayName(locale, day, NameWidth.Wide), AlarmDays.Has(week.ShownDays, day), on =>
            {
                week.ShownDays = on ? week.ShownDays | AlarmDays.Bit(day) : week.ShownDays & ~AlarmDays.Bit(day);
                menu.Outdate();
            }));
        return WidgetMenuLines.Submenu(Glyphs.ColumnsLayout, CalendarStr.Calendar_ShownDays.Text(), [.. lines], value: AlarmWords.Days(locale, week.ShownDays));
    }

    /// <summary>[S-22925] [S-24012] One end may take the other along, so the other line is said again.</summary>
    private static SettingsLine[] DayLines(WidgetMenuLines menu, CalendarWeekConfig week)
    {
        // The ends as they stand, not as a day: an end put back is no day with the other until the pick that follows.
        DayHours Held() => new(week.DayStarts, week.DayEnds);

        void Set(DayHours hours)
        {
            week.Hours = hours;
            menu.Outdate();
        }

        var (from, to) = menu.Span(
            (Glyphs.Sun, CalendarStr.Calendar_Hours_From.Text()), (Glyphs.Moon, CalendarStr.Calendar_Hours_To.Text()),
            () => (week.DayStarts, week.DayEnds),
            time => Set(Held().Starting(time)), time => Set(Held().Ending(time)),
            (starts, ends) => (week.DayStarts, week.DayEnds) = (starts, ends), DayHours.Step);
        return [from, to];
    }

    /// <summary>[S-3636] [S-20387] How far ahead the agenda looks, from today to a year: the slider with the steps ([S-20122]).</summary>
    private static SettingsLine AgendaRange(WidgetMenuLines menu, CalendarAgendaConfig agenda)
        => menu.Steps(Glyphs.Calendar, CalendarStr.WidgetsA_Calendar_Settings_AgendaRange_Label.Text(),
            [.. CalendarPeriod.AgendaDayPresets.Select(days => (days, DaysText(days)))], agenda.EffectiveAgendaDays, days => agenda.AgendaDays = days);

    private static string DaysText(int days) => days switch
    {
        1 => Str.Common_Today.Text(),
        2 => CalendarStr.WidgetsA_Calendar_Settings_AgendaRange_TodayTomorrow.Text(),
        _ => CalendarStr.WidgetsA_Calendar_Settings_AgendaRange_Days.Plural(days),
    };
}
