using Microsoft.UI.Dispatching;
using Themia.Core.Diagnostics;

namespace Themia.App.Services;

/// <summary>
/// [S-23731] A dispatcher timer that somebody holds: it hears its ticks only from <see cref="Start"/> until it ran out or was stopped.
/// <para>
/// A <see cref="DispatcherQueueTimer"/> is no XAML object, so the collector cannot see through it: a view that holds one whose Tick holds the
/// view is a circle that is never collected, stopped or not. Whoever holds this one instead is let go as soon as it stands still: stop it
/// where the view goes (Detach), or let it run out.
/// </para>
/// </summary>
/// <param name="queue">The thread it ticks on.</param>
/// <param name="tick">What it does; it stands still again when this runs, unless it <paramref name="repeats"/>.</param>
public sealed class HeldTimer(DispatcherQueue queue, Action tick, bool repeats = false)
{
    private DispatcherQueueTimer? _timer;

    /// <summary>Whether it is on its way to a tick.</summary>
    public bool IsRunning { get; private set; }

    /// <summary>Tick in <paramref name="time"/>, counted from now; one under way starts again.</summary>
    public void Start(TimeSpan time)
    {
        _timer ??= queue.CreateTimer();
        _timer.IsRepeating = repeats;
        _timer.Interval = time;
        if (!IsRunning)
        {
            IsRunning = true;
            _timer.Tick += OnTick;
        }

        _timer.Start();
    }

    /// <summary>No tick comes any more, and nothing is held.</summary>
    public void Stop()
    {
        if (IsRunning && _timer is not null)
        {
            IsRunning = false;
            _timer.Stop();
            _timer.Tick -= OnTick;
        }
    }

    private void OnTick(DispatcherQueueTimer sender, object args)
    {
        if (!IsRunning)
        {
            return;
        }

        if (!repeats)
        {
            Stop();
        }

        try
        {
            tick();
        }
        catch (Exception ex)
        {
            // Called by the dispatcher: an exception that left here would cross the ABI.
            Log.Error("timer", "what a timer was started for failed", ex);
        }
    }
}
