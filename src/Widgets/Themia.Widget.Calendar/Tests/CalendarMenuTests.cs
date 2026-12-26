using Themia.App.Services.Accounts;
using Themia.App.Services.Office;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Settings;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Sdk.Schedule;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-7513] The calendar's options on its page ([S-3719]): what each kind offers on the Layout tab, and what a line does.</summary>
public sealed class CalendarMenuTests
{
    private int _saves;

    /// <summary>A Microsoft account (calendars and contacts) and a CalDAV one (a calendar alone).</summary>
    private static readonly IReadOnlyList<AccountInfo> Accounts =
    [
        new("work", HostProviders.Microsoft, "work@example.com", "Work", null, null, null),
        new("dav", HostProviders.CalDav, "dav@example.com", "Dav", null, "https://dav.example.com/", null),
    ];

    private WidgetMenuLines Build(CalendarKindConfig config, IOfficeSource? office = null)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        CalendarMenu.Lines(lines, config, office ?? new Office(Accounts));
        return lines;
    }

    /// <summary>The accounts, and no calendar lists yet (the Calendars line says it is looking).</summary>
    private sealed class Office(IReadOnlyList<AccountInfo> accounts) : IOfficeSource
    {
        public event Action? Changed { add { } remove { } }

        public IReadOnlyList<AccountInfo> Accounts(FeatureId feature) => accounts;

        public Task<Synced<IReadOnlyList<CalendarEvent>>> EventsAsync(CalendarTarget target, DateTimeOffset from, DateTimeOffset to, bool force, CancellationToken cancellation)
            => throw new NotSupportedException();

        public Task<Synced<IReadOnlyList<CalendarInfo>>> CalendarsAsync(string accountId, bool force, CancellationToken cancellation)
            => new TaskCompletionSource<Synced<IReadOnlyList<CalendarInfo>>>().Task;

        public Task<Synced<IReadOnlyList<Birthday>>> BirthdaysAsync(string accountId, bool force, CancellationToken cancellation)
            => throw new NotSupportedException();

        public Task<Synced<IReadOnlyList<Contact>>> ContactsAsync(string accountId, int max, bool force, CancellationToken cancellation)
            => throw new NotSupportedException();

        public Task<Synced<byte[]>> PhotoAsync(Contact person, CancellationToken cancellation) => throw new NotSupportedException();
    }

    private static SettingsLine Line(IEnumerable<SettingsLine> lines, string text) => Assert.Single(lines, l => l.Text == text);

    private static string Range => CalendarStr.WidgetsA_Calendar_Settings_AgendaRange_Label.Text();

    [Fact]
    public void S7513_a_month_and_a_year_follow_the_start_of_the_week_without_a_link()
    {
        foreach (var config in new CalendarKindConfig[] { new CalendarWidgetConfig(), new CalendarYearConfig() })
        {
            var lines = Build(config);
            Assert.DoesNotContain(lines.StyleLines.Concat(lines.Lines), l => l.Text == Str.Calendar_WeekStart_Label.Text());
        }
    }

    [Fact]
    public void S17684_a_month_offers_no_line_of_its_own_its_looks_are_styles_and_a_year_its_day_numbers()
    {
        // [S-17684] Month or Events is the Style picker's, [S-14410] how many events a day lists the card's: no line.
        Assert.Empty(Build(new CalendarWidgetConfig()).StyleLines);
        Assert.Empty(Build(new CalendarWidgetConfig { Style = MonthStyle.Events }).StyleLines);
        var config = new CalendarYearConfig();
        // [S-19003] The day numbers are its one part: the switch alone, no card round it.
        var line = Assert.Single(Build(config).StyleLines);
        Assert.Equal(CalendarStr.Calendar_YearNumbers.Text(), line.Text);
        line.Action!();
        Assert.True(config.DrawsNumbers);
    }

    [Fact]
    public void S19200_S20045_S22914_the_weeks_offer_their_first_day_the_agenda_its_range_and_count_the_day_its_online_meetings()
    {
        Assert.Equal(
            [CalendarStr.WidgetsA_Calendar_Settings_WeekFrom_Label.Text()],
            Build(new CalendarStripConfig()).StyleLines.Select(l => l.Text));
        Assert.Equal(
            [CalendarStr.WidgetsA_Calendar_Settings_WeekFrom_Label.Text(), CalendarStr.Calendar_ShownDays.Text(), CalendarStr.Calendar_Hours_From.Text(), CalendarStr.Calendar_Hours_To.Text()],
            Build(new CalendarWeekConfig()).StyleLines.Select(l => l.Text));
        Assert.Empty(Build(new CalendarDayConfig()).StyleLines);
        Assert.Contains(Build(new CalendarDayConfig()).Lines, l => l.Text == CalendarStr.Calendar_Day_JoinOnly_Label.Text());
        Assert.Equal(
            [Range, CalendarStr.Calendar_AgendaEvents_Label.Text()],
            Build(new CalendarAgendaConfig()).StyleLines.Select(l => l.Text));
    }

    [Fact]
    public void S7513_the_first_level_is_the_accounts_with_their_calendars_then_after_a_divider_birthdays()
    {
        var lines = Build(new CalendarWidgetConfig());

        Assert.Equal(
            [Str.WidgetUi_AccountsLabel.Text(), string.Empty, Str.Calendar_ShowBirthdays_Label.Text()],
            lines.Lines.Select(l => l.IsSeparator ? string.Empty : l.Text));
    }

    [Fact]
    public void S7513_birthdays_are_offered_while_a_chosen_account_has_contacts_and_not_for_a_caldav_calendar_alone()
    {
        var birthdays = Str.Calendar_ShowBirthdays_Label.Text();

        Assert.Contains(Build(new CalendarWidgetConfig { AccountIds = ["work"] }).Lines, l => l.Text == birthdays);
        Assert.DoesNotContain(Build(new CalendarWidgetConfig { AccountIds = ["dav"] }).Lines, l => l.Text == birthdays);
        Assert.DoesNotContain(Build(new CalendarWidgetConfig(), new Office([])).Lines, l => l.Text == birthdays);
        Assert.DoesNotContain(Build(new CalendarWidgetConfig { AccountIds = ["dav"] }).Lines, l => l.IsSeparator);
    }

    [Fact]
    public void S20387_the_agendas_reach_is_a_slider_from_today_to_a_year()
    {
        var config = new CalendarAgendaConfig { AgendaDays = 7 };
        var range = Assert.IsType<SettingsSteps>(Line(Build(config).StyleLines, Range));

        Assert.Equal([.. CalendarPeriod.AgendaDayPresets.Skip(2).Select(d => CalendarStr.WidgetsA_Calendar_Settings_AgendaRange_Days.Plural(d))], range.Stops.Skip(2).Select(s => s.Text));
        Assert.Equal(CalendarStr.WidgetsA_Calendar_Settings_AgendaRange_Days.Plural(7), range.Value);
        range.Stops[range.At].Pick();
        Assert.Equal(0, _saves);

        range.Stops[0].Pick();
        Assert.Equal((1, 1), (config.AgendaDays, _saves));
    }

    [Fact]
    public void S22925_S24012_the_weeks_day_starts_and_ends_at_a_time_picked_on_the_dial()
    {
        var config = new CalendarWeekConfig();
        SettingsMoment Starts() => Assert.IsType<SettingsMoment>(Line(Build(config).StyleLines, CalendarStr.Calendar_Hours_From.Text()));
        SettingsMoment Ends() => Assert.IsType<SettingsMoment>(Line(Build(config).StyleLines, CalendarStr.Calendar_Hours_To.Text()));

        Assert.Equal((MomentParts.Time, 15, new TimeOnly(8, 0)), (Starts().Parts, Starts().Step, Starts().Time));
        Assert.Equal((MomentParts.Time, 15, TimeOnly.MinValue), (Ends().Parts, Ends().Step, Ends().Time));
        Starts().Set(null, new TimeOnly(6, 30));
        Ends().Set(null, new TimeOnly(18, 0));
        Assert.Equal((new DayHours(new TimeOnly(6, 30), new TimeOnly(18, 0)), 2), (config.Hours, _saves));

        // A start past the end: the end is an hour later.
        Starts().Set(null, new TimeOnly(20, 0));
        Assert.Equal(new DayHours(new TimeOnly(20, 0), new TimeOnly(21, 0)), config.Hours);
    }

    [Fact]
    public void S24012_six_in_the_evening_picked_by_way_of_six_in_the_morning_leaves_the_start_alone()
    {
        var config = new CalendarWeekConfig();
        string? kept = null;
        void Pick(string row, TimeOnly time)
        {
            var line = Assert.IsType<SettingsMoment>(Line(Build(config).StyleLines, row));
            kept = line.Span!.Pick(kept, () => line.Set(null, time));
        }

        var (starts, ends) = (CalendarStr.Calendar_Hours_From.Text(), CalendarStr.Calendar_Hours_To.Text());
        Pick(ends, new TimeOnly(6, 0));
        Assert.Equal(new TimeOnly(5, 0), config.Hours.Starts);
        Pick(ends, new TimeOnly(18, 0));
        Assert.Equal(new DayHours(new TimeOnly(8, 0), new TimeOnly(18, 0)), config.Hours);

        // And the start back from the afternoon.
        kept = null;
        Pick(starts, new TimeOnly(13, 0));
        Pick(starts, new TimeOnly(21, 0));
        Pick(starts, new TimeOnly(9, 0));
        Assert.Equal(new DayHours(new TimeOnly(9, 0), new TimeOnly(18, 0)), config.Hours);

        // The other end set elsewhere since is where it was set.
        config.Hours = config.Hours.Ending(new TimeOnly(16, 0));
        Pick(starts, new TimeOnly(10, 0));
        Assert.Equal(new DayHours(new TimeOnly(10, 0), new TimeOnly(16, 0)), config.Hours);
    }

    [Fact]
    public void S22926_the_weeks_days_are_a_switch_each_and_the_last_one_stays_on()
    {
        var config = new CalendarWeekConfig { Days = ["mon", "tue"] };
        IReadOnlyList<SettingsLine> Days() => Line(Build(config).StyleLines, CalendarStr.Calendar_ShownDays.Text()).Children!;
        Assert.Equal(7, Days().Count);
        void Press(DayOfWeek day) => Line(Days(), LocaleFormat.WeekdayName(Strings.Current, day, NameWidth.Wide)).Action!();
        Press(DayOfWeek.Monday);
        Press(DayOfWeek.Tuesday);
        Assert.Equal(["tue"], config.Days);
    }

    [Fact]
    public void S7513_birthdays_turn_off_and_save()
    {
        var config = new CalendarWidgetConfig();
        Line(Build(config).Lines, Str.Calendar_ShowBirthdays_Label.Text()).Action!();

        Assert.False(config.ShowBirthdays);
        Assert.Equal(1, _saves);
    }
}
