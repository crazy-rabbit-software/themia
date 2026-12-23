using Themia.App.Shell.Gallery;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Samples;

namespace Themia.Widget.Meetings;

/// <summary>
/// Debug renders only ([S-1917], [S-2711], [S-2054]): <c>sample</c> (<see cref="ShowSampleAsync"/>); <c>soon</c> three minutes before the design
/// review, Join in the accent; <c>running</c> it under way (11:20, its bar how far it has run); <c>tomorrow</c> the evening, the next one another
/// day's; <c>none</c> a calendar with nothing coming; <c>nolink</c> the sample with no join link anywhere, so no Join ([S-2592]); <c>bare</c> the
/// review with neither link, place nor organiser; <c>stale</c> a sync that failed over what is held; <c>loading</c> the first answer still out;
/// <c>failed</c> no answer and nothing held.
/// </summary>
internal sealed partial class MeetingView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "soon", "running", "tomorrow", "none", "nolink", "bare", "stale", "loading", "failed"];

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
            case "none":
                await ShowCalendarAsync(SampleDay.Now, empty: true).ConfigureAwait(true);
                return;
            case "nolink":
                await ShowCalendarAsync(SampleDay.Now, empty: false).ConfigureAwait(true);
                _feed.Events = [.. _feed.Events.Select(e => e with { JoinUrl = null })];
                Render();
                return;
            case "bare":
                await ShowCalendarAsync(SampleDay.Now, empty: false).ConfigureAwait(true);
                _feed.Events = [.. _feed.Events.Select(e => e with { JoinUrl = null, Location = null, Organizer = null })];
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
                _face.Join = null;
                _face.Show(MeetingWords.Waiting(FetchState.Message(Strings.Current, FetchStatus.Loading)));
                return;
            case "failed":
                _feed.Use(new NoAnswer());
                await _feed.RefreshAsync(force: true).ConfigureAwait(true);
                return;
        }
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

/// <summary>
/// Debug renders only: <c>sample</c> (<see cref="ShowSampleAsync"/>); <c>running</c> at 11:20, the design review under way;
/// <c>none</c> a calendar with nothing coming.
/// </summary>
internal sealed partial class MeetingsView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "search", "searching", "searchClosed", "running", "none"];

    public async Task ShowPreviewStateAsync(string state)
    {
        if (state is "search" or "searching" or "searchClosed")
        {
            // [S-13950] The head's search over the sample: open and empty, typed in, closed again; nothing takes the keys.
            await ShowCalendarAsync(SampleDay.Now, empty: false).ConfigureAwait(true);
            _frame.Head.OpenSearch(state == "search" ? string.Empty : "re", takeKeys: false);
            if (state == "searchClosed")
            {
                _frame.Head.CloseSearch();
            }

            return;
        }

        await (state switch
        {
            "sample" => ShowSampleAsync(),
            "running" => ShowCalendarAsync(SampleDay.TodayAt(new TimeOnly(11, 20)), empty: false),
            "none" => ShowCalendarAsync(SampleDay.Now, empty: true),
            _ => Task.CompletedTask,
        }).ConfigureAwait(true);
    }
}
