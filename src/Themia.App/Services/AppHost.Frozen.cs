using System.Diagnostics;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Shell;

namespace Themia.App.Services;

/// <summary>[S-23863] A copy that draws no more saves, goes, and starts again (<see cref="FrozenRestart"/>).</summary>
internal sealed partial class AppHost
{
    private bool _goingFrozen;

    /// <summary>How this copy came up, when it was a frozen one's next; null for every other start.</summary>
    internal static FrozenRestart? Restarted { get; private set; }

    /// <summary>[S-23863] Read the start's arguments and wait for the copy it follows to go: until then that one owns the state and the desktop.</summary>
    internal static void AfterFrozen(IReadOnlyList<string> commandLine)
    {
        Restarted = FrozenRestart.Parse(commandLine);
        if (Restarted is not { } start)
        {
            return;
        }

        try
        {
            using var old = Process.GetProcessById(start.OldProcess);
            if (!old.WaitForExit(TimeSpan.FromSeconds(20)))
            {
                Log.Warn(Scope, "the copy that draws no more is still there after 20 s");
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            // ignore: it has gone already, which is what this waits for.
        }
    }

    /// <summary>[S-23863] No frame is drawn any more, and none will be: start again, or end when that did not help either.</summary>
    private void OnFrozen()
    {
        if (_goingFrozen)
        {
            return;
        }

        _goingFrozen = true;
        var (step, times) = FrozenRestart.Next(Restarted, TimeSpan.FromMilliseconds(Environment.TickCount64) - _began);
        Log.Error(Scope, step switch
        {
            FrozenStep.Again => "Themia draws no more; it saves and starts again",
            FrozenStep.AgainPaused => "Themia draws no more, soon after it started again for that; it starts once more with its widgets paused",
            _ => "Themia draws no more even with its widgets paused; it ends",
        });

        RequestExit(step == FrozenStep.End ? null : () =>
        {
            var info = new ProcessStartInfo(Environment.ProcessPath ?? throw new InvalidOperationException("no executable path")) { UseShellExecute = false };
            foreach (var argument in FrozenRestart.Arguments(Environment.ProcessId, times))
            {
                info.ArgumentList.Add(argument);
            }

            using var next = Process.Start(info);
            return Task.CompletedTask;
        });
    }

    private readonly TimeSpan _began = TimeSpan.FromMilliseconds(Environment.TickCount64);

    private void WatchFrames()
    {
        LayoutRescue.Frozen = OnFrozen;
        Ticker.Passed = LayoutRescue.Check;
    }
}
