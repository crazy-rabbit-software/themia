using Themia.Core.Model;

namespace Themia.Core.Widgets;

/// <summary>[S-21564] Where a phase of the cycle stands.</summary>
public enum PhaseStand
{
    Done = 0,
    Now = 1,
    Ahead = 2,
}

/// <summary>
/// [S-21560]..[S-21564] What a pomodoro's place in its cycle means: the round, when the phase ends, what comes next. The times on the clock are the running timer's alone: one that stands has none, as each second would move them.
/// </summary>
/// <param name="Index">The phase it is in.</param>
/// <param name="Remaining">Its seconds left.</param>
/// <param name="Length">Its length in seconds as it runs now, a nudge included.</param>
/// <param name="Ends">[S-21561] While it runs, when the phase ends; null otherwise.</param>
/// <param name="Phases">Every phase, in order.</param>
/// <param name="Repeats">Whether the cycle starts again after its last phase.</param>
public sealed record PomodoroPlan(int Index, int Remaining, int Length, DateTimeOffset? Ends, IReadOnlyList<PomodoroPhaseSpec> Phases, bool Repeats)
{
    /// <summary>[S-21561] How far a new reading of the end may lie from the one held before it is taken for another end.</summary>
    public static readonly TimeSpan Slack = TimeSpan.FromSeconds(2);

    public static PomodoroPlan Of(PomodoroConfig config, PomodoroState state, int length, DateTimeOffset? ends)
    {
        ArgumentNullException.ThrowIfNull(config);
        var phases = PomodoroCycle.Phases(config);
        return new PomodoroPlan(PomodoroCycle.Normalise(state.Index, phases.Count), Math.Max(0, state.RemainingSeconds), Math.Max(1, length), ends, phases, config.Repeat);
    }

    /// <summary>
    /// [S-21561] When a phase with <paramref name="remaining"/> seconds left ends, seen at <paramref name="now"/>. The tick
    /// falls a little early or late, so <paramref name="held"/> stands while it is within <see cref="Slack"/>: the minute
    /// shown never flickers between two. After the PC slept, or a nudge, it is another end.
    /// </summary>
    public static DateTimeOffset End(DateTimeOffset? held, DateTimeOffset now, int remaining)
    {
        var read = now + TimeSpan.FromSeconds(Math.Max(0, remaining));
        return held is { } end && (end - read).Duration() < Slack ? end : read;
    }

    public PomodoroPhaseSpec Current => Phases[Index];

    public bool Running => Ends is not null;

    /// <summary>[S-21563] It stands at a phase not begun: ready, not paused.</summary>
    public bool Ready => !Running && Remaining >= Length;

    /// <summary>[S-21560] The round: which of the cycle's focus phases this is, of how many; null in a break.</summary>
    public (int Number, int Count)? Round => Current.Kind == PomodoroPhaseKind.Focus
        ? (Phases.Take(Index + 1).Count(IsFocus), Phases.Count(IsFocus))
        : null;

    /// <summary>[S-21564] The phase after this one: the cycle's first after its last where it repeats; null where the cycle ends.</summary>
    public PomodoroPhaseSpec? Next => Index + 1 < Phases.Count ? Phases[Index + 1] : Repeats ? Phases[0] : null;

    /// <summary>[S-21565] The bar: a section a phase, as long as the phase; the one it is in as long as it runs now.</summary>
    public IReadOnlyList<PomodoroSection> Sections()
        => PomodoroSections.Of([.. Phases.Select((phase, i) => i == Index ? Length : PomodoroCycle.Seconds(phase))], Index, PomodoroCycle.Progress(new PomodoroState(Index, Remaining), Length));

    private static bool IsFocus(PomodoroPhaseSpec phase) => phase.Kind == PomodoroPhaseKind.Focus;
}
