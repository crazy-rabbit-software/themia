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
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Parts;

namespace Themia.Widget.Calendar;

/// <summary>
/// [S-7513] The calendar's options, all on its page ([S-3719]): under Style only what the
/// style uses ([S-3601], [S-6070]: the week's first column and length, the agenda's range and
/// length); then Appearance ([S-3723]), every calendar widget's accounts and calendars with their
/// colours ([S-561], the SDK's <see cref="OfficeMenuLines"/>) and, after a divider, birthdays while
/// a chosen account has contacts ([S-575]). The week start is every widget's regional setting
/// ([S-3770]): a style laid out in weeks (month, week, year) links to it under Style ([S-3749]),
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

        menu.Lines.AddRange(OfficeMenuLines.CalendarAccounts(menu, calendar, office));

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
        // [S-11540] The agenda's rows and their lines (the kit's rows contract).
        (CalendarSetting.AgendaRows, CalendarAgendaConfig agenda) => KitMenuLines.Rows(menu, agenda),

        // [S-11545] The chosen day's rows under the week strip (the height follows).
        (CalendarSetting.WeekRows, CalendarStripConfig week) => [KitMenuLines.Count(menu, null, Str.Kit_Rows.Text(), CalendarSizing.ClampWeekRows(week.WeekRows), 1, CalendarSizing.MaxWeekRows, 1, v => week.WeekRows = v)],

        // [S-17686] The day's list's rows (the height follows).
        (CalendarSetting.DayRows, CalendarDayConfig day) => [KitMenuLines.Count(menu, null, Str.Kit_Rows.Text(), CalendarSizing.ClampWeekRows(day.Rows), 1, CalendarSizing.MaxWeekRows, 1, v => day.Rows = v)],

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

        (CalendarSetting.AgendaRange, CalendarAgendaConfig agenda) => [AgendaRange(menu, agenda)],

        // [S-571] How many entries the agenda lists.
        (CalendarSetting.AgendaCount, CalendarAgendaConfig agenda) => [KitMenuLines.Count(menu, Glyphs.Count, CalendarStr.Calendar_AgendaEvents_Label.Text(), agenda.EffectiveAgendaCount, 1, 100, 1, value => agenda.AgendaCount = value)],

        _ => [],
    };

    /// <summary>
    /// [S-3636] How far ahead the agenda looks: Today, Today and tomorrow, 3, 7 or 30 days, or
    /// Custom…, which asks for a number of days of its own (1 to 365) and holds the dot while the
    /// range is not one of the others.
    /// </summary>
    private static SettingsLine AgendaRange(WidgetMenuLines menu, CalendarAgendaConfig agenda)
    {
        var text = CalendarStr.WidgetsA_Calendar_Settings_AgendaRange_Label.Text();
        var days = agenda.EffectiveAgendaDays;
        var preset = CalendarPeriod.AgendaDayPresets.Contains(days);

        var lines = new List<SettingsLine>();
        foreach (var option in CalendarPeriod.AgendaDayPresets)
        {
            lines.Add(new SettingsRadio(DaysText(option), DaysText(option), option == days, () =>
            {
                if (option != days)
                {
                    agenda.AgendaDays = option;
                    menu.Save();
                }
            }));
        }

        var custom = CalendarStr.WidgetsA_Calendar_Settings_AgendaRange_Custom.Text();
        // [S-3726] The box says the range in days, as a number line's does in its own unit.
        var reason = Str.Menu_NumberRange.Format(
            ("min", CalendarStr.WidgetsA_Calendar_Settings_AgendaRange_Days.Plural(CalendarPeriod.AgendaMinDays)),
            ("max", CalendarStr.WidgetsA_Calendar_Settings_AgendaRange_Days.Plural(CalendarPeriod.AgendaMaxDays)));
        var ask = WidgetMenuLines.Ask(null, custom + "…", new WidgetTextAsk(
            CalendarStr.WidgetsA_Calendar_Settings_Days_Label.Text(),
            reason,
            Str.Common_Save.Text(),
            typed => Days(typed, out _) ? null : reason,
            typed =>
            {
                if (Days(typed, out var number) && number != days)
                {
                    agenda.AgendaDays = number;
                    menu.Save();
                }
            },
            Initial: LocaleFormat.Integer(days))) with { Holds = !preset, Value = preset ? null : DaysText(days) };

        // [S-3636] Custom… after the presets, in the same picker.
        return new SettingsChoice(text, text, Glyphs.Calendar, [.. lines.OfType<SettingsRadio>()])
        {
            Value = DaysText(days),
            More = [SettingsLine.Separator, ask],
        };
    }

    /// <summary>[S-3636] A typed number of days: 1 to 365, whole.</summary>
    internal static bool Days(string typed, out int days)
        => WidgetMenuLines.ParseNumber(typed, CalendarPeriod.AgendaMinDays, CalendarPeriod.AgendaMaxDays, 1, out days);

    private static string DaysText(int days) => days switch
    {
        1 => Str.Common_Today.Text(),
        2 => CalendarStr.WidgetsA_Calendar_Settings_AgendaRange_TodayTomorrow.Text(),
        _ => CalendarStr.WidgetsA_Calendar_Settings_AgendaRange_Days.Plural(days),
    };
}
