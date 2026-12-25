using Themia.App.Shell.Gallery;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Samples;

namespace Themia.Widget.Meeting;

/// <summary>
/// Debug renders only ([S-1917], [S-2711], [S-2054]): <c>sample</c> (<see cref="ShowSampleAsync"/>); <c>soon</c> three minutes before the design
/// review, Join in the accent; <c>running</c> it under way (11:20); <c>tomorrow</c> the evening, the next one another
/// day's; <c>far</c> an hour and forty minutes before it; <c>later</c> the next one days away; <c>long</c> a title of many words, <c>untitled</c> none,
/// <c>overlap</c> a second meeting that begins while it runs; <c>none</c> a calendar with nothing coming; <c>nolink</c> the sample with no join link anywhere, so no Join ([S-2592]); <c>nonotes</c>, <c>noplace</c> and <c>longnotes</c> it without either and with many;
/// <c>allday</c> only whole days coming; <c>bare</c> the review with neither link, place, organiser nor notes; <c>stale</c> a sync that failed over what is held; <c>loading</c> the first answer still out;
/// <c>failed</c> no answer and nothing held.
/// </summary>
internal sealed partial class MeetingView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "soon", "running", "far", "tomorrow", "later", "long", "untitled", "overlap", "none", "nolink", "nonotes", "noplace", "allday", "longnotes", "bare", "stale", "loading", "failed"];

    public async Task ShowPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "sample":
                await ShowSampleAsync().ConfigureAwait(true);
                return;
            case "soon":
                await ShowCalendarAsync(SampleDay.TodayAt(new TimeOnly(10, 57)), empty: false).ConfigureAwait(true);
                return;
            case "running":
                await ShowCalendarAsync(SampleDay.TodayAt(new TimeOnly(11, 20)), empty: false).ConfigureAwait(true);
                return;
            case "tomorrow":
                await ShowCalendarAsync(SampleDay.TodayAt(new TimeOnly(18, 0)), empty: false).ConfigureAwait(true);
                return;
            case "far":
                await ShowCalendarAsync(SampleDay.TodayAt(new TimeOnly(9, 20)), empty: false).ConfigureAwait(true);
                return;
            case "later":
                await ShowNextAsync(static e => e, days: 5).ConfigureAwait(true);
                return;
            case "long":
                await ShowNextAsync(static e => e with { Subject = "Design review of the new onboarding with the product, research and support teams, second round" }).ConfigureAwait(true);
                return;
            case "untitled":
                await ShowNextAsync(static e => e with { Subject = string.Empty }).ConfigureAwait(true);
                return;
            case "overlap":
                await ShowCalendarAsync(SampleDay.Now, empty: false).ConfigureAwait(true);
                _feed.Events = [.. _feed.Events.Select(e => e.Subject == "Lunch with Lena" ? e with { Start = e.Start.AddMinutes(-60) } : e)];
                Render();
                return;
            case "none":
                await ShowCalendarAsync(SampleDay.Now, empty: true).ConfigureAwait(true);
                return;
            case "nolink":
                await ShowCalendarAsync(SampleDay.Now, empty: false).ConfigureAwait(true);
                _feed.Events = [.. _feed.Events.Select(e => e with { JoinUrl = null })];
                Render();
                return;
            case "nonotes":
                await ShowNextAsync(static e => e with { Notes = null }).ConfigureAwait(true);
                return;
            case "noplace":
                await ShowNextAsync(static e => e with { Location = null }).ConfigureAwait(true);
                return;
            case "longnotes":
                await ShowNextAsync(static e => e with { Notes = string.Join('\n', Enumerable.Repeat(SampleSchedule.NextMeetingNotes, 4)) }).ConfigureAwait(true);
                return;
            case "allday":
                await ShowCalendarAsync(SampleDay.Now, empty: false).ConfigureAwait(true);
                _feed.Events = [.. _feed.Events.Where(static e => e.AllDay)];
                Render();
                return;
            case "bare":
                await ShowCalendarAsync(SampleDay.Now, empty: false).ConfigureAwait(true);
                _feed.Events = [.. _feed.Events.Select(e => e with { JoinUrl = null, Location = null, Organizer = null, Notes = null })];
                Render();
                return;
            case "stale":
                _clock = () => SampleDay.Now;
                _feed.Clock = _clock;
                _feed.Use(new SampleCalendarData(stale: true));
                await _feed.RefreshAsync(force: true).ConfigureAwait(true);
                return;
            case "loading":
                _shown = null;
                Show(MeetingWords.Waiting(FetchState.Message(Strings.Current, FetchStatus.Loading)));
                return;
            case "failed":
                _feed.Use(new NoAnswer());
                await _feed.RefreshAsync(force: true).ConfigureAwait(true);
                return;
        }
    }

    /// <summary>The sample day with its next meeting <paramref name="changed"/>; with <paramref name="days"/> only what is that far off.</summary>
    private async Task ShowNextAsync(Func<CalendarEvent, CalendarEvent> changed, int days = 0)
    {
        await ShowCalendarAsync(SampleDay.Now, empty: false).ConfigureAwait(true);
        _feed.Events = [.. _feed.Events.Where(e => days == 0 || e.Start >= SampleDay.Now.AddDays(days)).Select(e => e.Subject == SampleSchedule.NextMeetingSubject ? changed(e) : e)];
        Render();
    }
}

/// <summary>Debug renders only: a calendar that could not be reached, with nothing held.</summary>
internal sealed class NoAnswer : ICalendarData
{
    public event Action? Changed
    {
        add { }
        remove { }
    }

    public Task<CalendarSlice> LoadAsync(CalendarConfig config, DateOnly first, DateOnly last, bool force, CancellationToken cancellation)
        => Task.FromResult(new CalendarSlice(CalendarSliceState.Asked, [], [], SampleSchedule.Targets, SampleSchedule.Providers, SampleSchedule.Labels, [(SampleSchedule.WorkAccount, FetchStatus.Offline, null)], false));
}
