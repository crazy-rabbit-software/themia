using Themia.Core.Diagnostics;
using Themia.Core.Widgets;

namespace Themia.Core.Sync;

/// <summary>
/// [S-23824] One Refresh of every widget shown: each widget asks its own sources as it always does, and while the round runs a
/// source is asked once however many widgets read it, a synced one not at all where it answered seconds ago, and the syncs start
/// their runs when every widget has asked, those in trouble first. No widget knows of the others; a source only asks
/// <see cref="Asks(object, Func{Task})"/> before it reads.
/// <para>On one thread (the UI's), from start to end of <see cref="Run{T}"/>; outside a round every ask goes through.</para>
/// </summary>
public sealed class RefreshRound
{
    /// <summary>A synced source that answered within this is not asked again by a round.</summary>
    public static readonly TimeSpan JustNow = TimeSpan.FromSeconds(10);

    [ThreadStatic]
    private static RefreshRound? _current;

    private readonly HashSet<object> _asked = new(ReferenceEqualityComparer.Instance);
    private readonly List<(object Owner, Action Run)> _then = [];

    /// <summary>What the widget asking now waits for: read once the syncs have started.</summary>
    private List<Func<Task?>> _waits = [];

    private RefreshRound()
    {
    }

    /// <summary>
    /// Let every widget ask its sources, then start the syncs. Each widget comes back with a task that ends when the runs it waits
    /// for have. A widget that throws is told to <paramref name="failed"/> and stops no other.
    /// </summary>
    public static IReadOnlyList<(T Widget, Task Done)> Run<T>(IEnumerable<(T Widget, Action Refresh)> widgets, Action<T, Exception> failed)
    {
        ArgumentNullException.ThrowIfNull(widgets);
        ArgumentNullException.ThrowIfNull(failed);
        if (_current is not null)
        {
            throw new InvalidOperationException("a refresh round is running");
        }

        var round = new RefreshRound();
        var waits = new List<(T Widget, List<Func<Task?>> Waits)>();
        _current = round;
        try
        {
            foreach (var (widget, refresh) in widgets)
            {
                round._waits = [];
                waits.Add((widget, round._waits));
                try
                {
                    refresh();
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    failed(widget, ex);
                }
            }
        }
        finally
        {
            _current = null;
        }

        foreach (var (owner, run) in round._then)
        {
            try
            {
                run();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Log.Error("sync", $"{owner.GetType().Name} could not start its refresh", ex);
            }
        }

        return [.. waits.Select(w => (w.Widget, Task.WhenAll(w.Waits.Select(running => running()).OfType<Task>().Distinct())))];
    }

    /// <summary>
    /// Whether <paramref name="source"/> is to read now: always outside a round, once in one. <paramref name="running"/>: the read
    /// that is out, while one is; the widget asking shows that it is refreshed until it ends.
    /// </summary>
    public static bool Asks(object source, Func<Task?>? running = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (_current is not { } round)
        {
            return true;
        }

        if (running is not null)
        {
            round._waits.Add(running);
        }

        return round._asked.Add(source);
    }

    /// <summary><see cref="Asks(object, Func{Task})"/> for a synced entry: one that answered <see cref="JustNow"/> is left as it is, unless it is in trouble.</summary>
    internal static bool Asks(SyncEntry entry, DateTimeOffset now)
        => Asks(entry, () => entry.Flight) && (_current is null || !(entry.Schedule is { Status: FetchStatus.Ok, LastSuccess: { } at } && at <= now && now - at < JustNow));

    /// <summary><paramref name="run"/> now, or in a round once, when every widget has asked.</summary>
    public static void Then(object owner, Action run)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(run);
        if (_current is not { } round)
        {
            run();
        }
        else if (!round._then.Any(t => ReferenceEquals(t.Owner, owner)))
        {
            round._then.Add((owner, run));
        }
    }
}
