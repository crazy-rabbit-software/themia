namespace Themia.Core.Widgets;

/// <summary>[S-8115] One phase's section of the cycle's strip: its share of the cycle, how much of it is filled, where it stands (its tone).</summary>
public readonly record struct PomodoroSection(double Share, double Fill, PhaseStand Stand);

/// <summary>
/// [S-8115] [S-21565] The cycle's one sectioned progress (owner, 2026-11-20: "the progress bar should be a sectioned one that
/// shows all the phases in one progress bar sectioned"): a section per phase, its length its share of the cycle; the phases
/// done filled and quiet, the current one filling with its progress in the full accent, the ones to come the track.
/// </summary>
public static class PomodoroSections
{
    /// <summary>
    /// [S-8115] The sections of a cycle whose phases run <paramref name="lengths"/> seconds, at phase <paramref name="current"/>
    /// with <paramref name="progress"/> (0..1) of it gone.
    /// </summary>
    public static IReadOnlyList<PomodoroSection> Of(IReadOnlyList<int> lengths, int current, double progress)
    {
        ArgumentNullException.ThrowIfNull(lengths);
        if (lengths.Count == 0)
        {
            return [];
        }

        var total = lengths.Sum(l => (double)Math.Max(0, l));
        var at = PomodoroCycle.Normalise(current, lengths.Count);
        var share = double.IsFinite(progress) ? Math.Clamp(progress, 0, 1) : 0;
        return
        [
            .. lengths.Select((length, i) => new PomodoroSection(
                total > 0 ? Math.Max(0, length) / total : 1.0 / lengths.Count,
                i < at ? 1 : i == at ? share : 0,
                i < at ? PhaseStand.Done : i == at ? PhaseStand.Now : PhaseStand.Ahead)),
        ];
    }
}
