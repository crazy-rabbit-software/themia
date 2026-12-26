using Themia.App.Shell.Gallery;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-2711], [S-3606], [S-2054]): every calendar style over the sample
/// day's schedule (<see cref="ShowSampleAsync"/>), so <c>--render widget Calendar --style month
/// --state sample</c> draws what a signed-in calendar would without an account.
/// </summary>
internal sealed partial class CalendarView : IWidgetPreviewState
{
    /// <summary>
    /// <c>sample</c>: the fixture; <c>selected</c>: the day after tomorrow selected on the view
    /// ([S-3620]); <c>linked</c>: another widget's pointer on the design review (the next meeting) ([S-3623]);
    /// <c>days</c>: the style's own range ([S-2719], [S-3636]): the week the next four days from today,
    /// the agenda today and tomorrow; <c>stale</c>: the sample with the Work calendar's last sync failed
    /// (no network), its events held from 20 minutes ago; <c>empty</c>: no event at all; <c>running</c>: an event under way, a second runs into it; <c>whole</c>: [S-24282] more whole-day events than a week has rows for; <c>titles</c>:
    /// the sample as the month's wall calendar ([S-24645]), drawn at that config's sizes; <c>trips</c>: a trip over a week's end, another on two of its days;
    /// <c>full</c>: every day with more than its cell names, long names, a declined one; <c>sixWeeks</c>: August, in six weeks; [S-20232] the head's
    /// <c>search</c> open, <c>searching</c> with words typed, <c>searchClosed</c> typed in and closed again; <c>noAccount</c>: no account offers a calendar.
    /// </summary>
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "selected", "linked", "days", "stale", "empty", "running", "whole", "titles", "trips", "full", "sixWeeks", "search", "searching", "searchClosed", "noAccount"];

    /// <inheritdoc />
    public WidgetConfig? DrawnConfig { get; private set; }

    public async Task ShowPreviewStateAsync(string state)
    {
        if (!PreviewStates.Contains(state, StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        if (string.Equals(state, "titles", StringComparison.OrdinalIgnoreCase) && _config is CalendarWidgetConfig month)
        {
            var titles = (CalendarWidgetConfig)month.Clone();
            titles.Style = MonthStyle.Events;
            _config = titles;
            DrawnConfig = titles;
        }

        if (string.Equals(state, "noAccount", StringComparison.OrdinalIgnoreCase))
        {
            UseData(null);
            await RefreshAsync(force: true).ConfigureAwait(true);
            return;
        }

        if (string.Equals(state, "days", StringComparison.OrdinalIgnoreCase))
        {
            switch (_config.Clone())
            {
                case CalendarWeekDaysConfig week:
                    week.WeekFrom = WeekFirstDay.Today;
                    _config = week;
                    break;

                case CalendarAgendaConfig agenda:
                    agenda.AgendaDays = 2;
                    _config = agenda;
                    break;
            }
        }

        await HoldSampleAsync(
            empty: string.Equals(state, "empty", StringComparison.OrdinalIgnoreCase),
            stale: string.Equals(state, "stale", StringComparison.OrdinalIgnoreCase),
            running: string.Equals(state, "running", StringComparison.OrdinalIgnoreCase)).ConfigureAwait(true);

        if (string.Equals(state, "whole", StringComparison.OrdinalIgnoreCase))
        {
            UseData(new WholeDaysData());
            await RefreshAsync(force: true).ConfigureAwait(true);
        }

        var full = string.Equals(state, "full", StringComparison.OrdinalIgnoreCase);
        if (full || string.Equals(state, "trips", StringComparison.OrdinalIgnoreCase))
        {
            UseData(new BusyMonthData(full));
            await RefreshAsync(force: true).ConfigureAwait(true);
        }

        if (string.Equals(state, "sixWeeks", StringComparison.OrdinalIgnoreCase))
        {
            _anchor = new DateOnly(Today.Year, 8, 1);
            _followToday = false;
            await RefreshAsync(force: true).ConfigureAwait(true);
        }

        if (string.Equals(state, "selected", StringComparison.OrdinalIgnoreCase))
        {
            OnSelectedElsewhere(new Themia.Core.Links.DateLink(Today.AddDays(2)));
        }
        else if (string.Equals(state, "linked", StringComparison.OrdinalIgnoreCase))
        {
            // Another widget's pointer on the sample's next meeting.
            _surface?.Links?.Join().Point([Themia.Core.Links.LinkTie.It(
                Themia.Core.Links.LinkTopics.HoveredEvent, new Themia.Core.Links.EventLink(SampleSchedule.WorkAccount, null, SampleSchedule.NextMeetingId))!]);
        }
        else if (state.StartsWith("search", StringComparison.OrdinalIgnoreCase))
        {
            // Held open without the keys: a render's cards each show their box.
            Head.OpenSearch(string.Equals(state, "search", StringComparison.OrdinalIgnoreCase) ? string.Empty : "design", takeKeys: false);
            if (string.Equals(state, "searchClosed", StringComparison.OrdinalIgnoreCase))
            {
                Head.CloseSearch();
            }
        }
    }

    /// <summary>[S-24282] The sample with a holiday through the week, a fair over two days of it and two more today.</summary>
    private sealed class WholeDaysData : ICalendarData
    {
        private readonly SampleCalendarData _sample = new();

        public event Action? Changed
        {
            add { }
            remove { }
        }

        public async Task<CalendarSlice> LoadAsync(CalendarConfig config, DateOnly first, DateOnly last, bool force, CancellationToken cancellation)
        {
            var slice = await _sample.LoadAsync(config, first, last, force, cancellation).ConfigureAwait(true);
            var today = SampleDay.Today;
            CalendarEvent Whole(string name, int from, int days, int calendar) => CalendarEvent.AllDayEvent(name, name, today.AddDays(from), today.AddDays(from + days))
                with { AccountId = SampleSchedule.Targets[calendar].AccountId, CalendarId = SampleSchedule.Targets[calendar].CalendarId, SourceIndex = calendar };
            return slice with { Events = [.. slice.Events, Whole("Lena away", -3, 9, 1), Whole("Trade fair in Basel", -2, 2, 0), Whole("Invoices due", 0, 1, 0), Whole("Bins", 0, 1, 1)] };
        }
    }

    /// <summary>[S-24643] [S-24646] The sample with trips through the month's third week and, <paramref name="full"/>, several events more on every day of it.</summary>
    private sealed class BusyMonthData(bool full) : ICalendarData
    {
        private readonly SampleCalendarData _sample = new();

        public event Action? Changed
        {
            add { }
            remove { }
        }

        public async Task<CalendarSlice> LoadAsync(CalendarConfig config, DateOnly first, DateOnly last, bool force, CancellationToken cancellation)
        {
            var slice = await _sample.LoadAsync(config, first, last, force, cancellation).ConfigureAwait(true);
            var month = new DateOnly(SampleDay.Today.Year, SampleDay.Today.Month, 1);
            CalendarEvent In(CalendarEvent e, int calendar) => e with { AccountId = SampleSchedule.Targets[calendar].AccountId, CalendarId = SampleSchedule.Targets[calendar].CalendarId, SourceIndex = calendar };
            CalendarEvent Whole(string name, int from, int days, int calendar) => In(CalendarEvent.AllDayEvent(name, name, month.AddDays(from), month.AddDays(from + days)), calendar);
            List<CalendarEvent> more = [Whole("Family in Lucerne", 16, 5, 1), Whole("Office closed", 17, 2, 0)];
            if (full)
            {
                more.Add(Whole("International design systems conference", 7, 4, 0));
                string[] names = ["Quarterly business review with the Northwind team", "Dentist", "Interview: senior product designer", "Parents' evening at school", "Budget", "Physiotherapy", "Architecture board"];
                for (var d = 0; d < 31; d++)
                {
                    for (var i = 0; i < 2 + (d % 4); i++)
                    {
                        var at = SampleDay.At(month.AddDays(d), new TimeOnly(8 + (i * 2), 0), TimeZoneInfo.Local);
                        more.Add(In(new CalendarEvent { Id = $"full-{d}-{i}", Subject = names[(d + (i * 3)) % names.Length], Start = at, End = at.AddMinutes(60 + (30 * (d % 3))), Declined = i == 1 && d % 5 == 0 }, (d + i) % 2));
                    }
                }
            }

            return slice with { Events = [.. slice.Events, .. more] };
        }
    }
}
