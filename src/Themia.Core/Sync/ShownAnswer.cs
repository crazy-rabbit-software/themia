using Themia.App.Services.Web;
using Themia.Core.Widgets;

namespace Themia.Core.Sync;

/// <summary>[S-2663] [S-23823] What a widget draws of one answer of the background sync: the value, and whether it is told that the last attempt failed.</summary>
public static class ShownAnswer
{
    /// <summary>
    /// The newest good answer. <paramref name="last"/>'s failure is told with it only once it is older than the freshness rule
    /// allows (<see cref="FetchState.IsStale"/>) and the failure is no passing one (<see cref="SyncSchedule.Passing"/>), or at once
    /// where only the user can mend it. With nothing held, a passing failure is still loading, but no network at all is said.
    /// Null when nothing was ever held and nothing was asked yet.
    /// </summary>
    public static Fetched<T>? Of<T>(Fetched<T>? last, Fetched<T>? held, SyncSchedule schedule, DateTimeOffset now)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(schedule);
        if (last is { Value: not null } || (last is null && held is not null))
        {
            return last ?? held;
        }

        if (last is null)
        {
            return null;
        }

        if (held is null)
        {
            return schedule.Passing && last.Status != FetchStatus.Offline ? last with { Status = FetchStatus.Loading } : last;
        }

        var told = !FetchState.IsRetryable(last.Status) || (!schedule.Passing && FetchState.IsStale(held.At, now, schedule.Interval));
        return told ? held.Stale(last.Status, last.Detail, last.RetryAt) : held;
    }
}
