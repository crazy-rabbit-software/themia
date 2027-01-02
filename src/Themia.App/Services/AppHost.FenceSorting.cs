using Themia.App.Services.Files;
using Themia.Core.Desktop;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.App.Services;

/// <summary>
/// [S-25000]..[S-25007] The fences' rules, the host's side: the desktop is read with sizes, days and targets while a rule asks for them,
/// again at midnight while one asks for days, and what a fence's page asks of the desktop (<see cref="IFenceSorting"/>). UI thread.
/// </summary>
internal sealed partial class AppHost : IFenceSorting
{
    /// <summary>[S-25003] Runs out at the next midnight, while a collecting fence asks for days.</summary>
    private HeldTimer? _midnight;

    private void StartFenceSorting()
    {
        AppServices.FenceSorting = this;
        StateChanged += FollowFenceRules;
        _command.TimeChanged += OnNewDay;
        _command.Resumed += OnNewDay;
        FollowFenceRules(StateChange.None);
    }

    private void StopFenceSorting()
    {
        AppServices.FenceSorting = null;
        StateChanged -= FollowFenceRules;
        _command.TimeChanged -= OnNewDay;
        _command.Resumed -= OnNewDay;
        _midnight?.Stop();
    }

    /// <summary>What the rules ask for now: read from here on, or no more.</summary>
    private void FollowFenceRules(StateChange change)
    {
        HostDesktopItems.Instance.ReadFacts(DesktopFences.AskFacts(State));
        if (!DesktopFences.AskDays(State))
        {
            _midnight?.Stop();
        }
        else if (_midnight is not { IsRunning: true })
        {
            WaitForMidnight();
        }
    }

    private void WaitForMidnight()
    {
        var now = DateTimeOffset.Now;
        var next = CalendarDays.LocalMidnight(DateOnly.FromDateTime(now.DateTime).AddDays(1), TimeZoneInfo.Local);

        // A second into the day, so that it is the new one; never a loop where the clock is turned back over it.
        (_midnight ??= new HeldTimer(_dispatcher, OnNewDay)).Start(TimeSpan.FromSeconds(Math.Max(60, (next - now).TotalSeconds + 1)));
    }

    /// <summary>[S-25003] A new day, another clock or zone, or the PC woke: the desktop is read again, and its fences collect by the days of now.</summary>
    private void OnNewDay()
    {
        if (DesktopFences.AskDays(State))
        {
            TimeZoneInfo.ClearCachedData();
            HostDesktopItems.Instance.Refresh();
            WaitForMidnight();
        }
    }

    /// <summary>[S-25003] The desktop was read and no icon came or went: one may be larger, older or point elsewhere all the same. No undo step: the desktop changed, not the user.</summary>
    private void CollectByFacts(IReadOnlyList<DesktopItem> listing)
    {
        if (DesktopFences.AskFacts(State) && DesktopFences.WouldCollect(State, listing, ItemOf))
        {
            Mutate(static _ => { }, undo: null);
        }
    }

    private FenceOn? OnOf(IHoldsDesktopItems fence, out ViewState? view)
    {
        foreach (var at in State.Views)
        {
            foreach (var on in DesktopFences.On(at.Arrangement))
            {
                if (ReferenceEquals(on.Fence, fence))
                {
                    view = at;
                    return on;
                }
            }
        }

        view = null;
        return null;
    }

    /// <inheritdoc />
    public (int Matching, int Loose) Count(IHoldsDesktopItems fence)
        => OnOf(fence, out _) is { } on ? DesktopFences.Counted(State, on.Widget.Id, HostDesktopItems.Instance.Items) : default;

    /// <inheritdoc />
    public IReadOnlyList<IHoldsDesktopItems> Order(IHoldsDesktopItems fence) => OnOf(fence, out var view) is not null ? DesktopFences.Sorting(view!) : [];

    /// <inheritdoc />
    public void Reorder(IHoldsDesktopItems fence, int from, int to)
    {
        if (OnOf(fence, out var view) is not null)
        {
            Mutate(_ => DesktopFences.Reorder(view!, from, to));
        }
    }

    /// <inheritdoc />
    public void SortNow(IHoldsDesktopItems fence)
    {
        if (OnOf(fence, out var view) is not { } on)
        {
            return;
        }

        IReadOnlyList<(ViewState From, int Count)> came = [];
        Mutate(
            state =>
            {
                if (FenceLayout(view!) is { } layout)
                {
                    came = DesktopFences.SortNow(state, layout, on.Widget.Id, HostDesktopItems.Instance.Items, FenceIcon);
                }
            },
            undo: UndoAction.Move);
        if (came.Count > 0)
        {
            OfferUndo(Str.Desktop_Fence_Sorted.Format(
                ("name", fence.Title),
                ("count", LocaleFormat.Number(came.Sum(c => c.Count), 0)),
                ("from", string.Join(", ", came.Select(c => $"{c.From.Name} {LocaleFormat.Number(c.Count, 0)}")))));
        }
    }

    /// <inheritdoc />
    public IDisposable Watch(Action read)
    {
        void Heard(IReadOnlyList<DesktopItem> listing, IReadOnlyList<(string Old, string New)> renames) => read();
        HostDesktopItems.Instance.Listed += Heard;
        return new Listening(() => HostDesktopItems.Instance.Listed -= Heard);
    }

    private sealed class Listening(Action end) : IDisposable
    {
        public void Dispose() => end();
    }
}
