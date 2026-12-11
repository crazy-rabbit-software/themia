using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-8115] One phase's section of the cycle's progress: its share of the cycle, how much of it is filled, its colour role.</summary>
public readonly record struct PomodoroSection(double Share, double Fill, ColourRole Role);

/// <summary>
/// [S-8115] The cycle's one sectioned progress (owner, 2026-11-20: "the progress bar should be a sectioned one that
/// shows all the phases in one progress bar sectioned"): a section per phase, its length its share of the cycle, a
/// the gauge's gap between two ([S-18704]: its segments); the phases done filled, the current one filling with its progress, the
/// ones to come the track. A focus section fills in the accent, a break's calm (the secondary text's role): the
/// colour says the kind, never a word.
/// </summary>
public static class PomodoroSections
{
    /// <summary>[S-8115] A section's fill role by its phase's kind: focus the accent, a break calm.</summary>
    public static ColourRole Role(PomodoroPhaseKind kind) => kind == PomodoroPhaseKind.Focus ? ColourRole.Accent : ColourRole.TextSecondary;

    /// <summary>
    /// [S-8115] The sections of a cycle whose phases run <paramref name="lengths"/> seconds and are of
    /// <paramref name="kinds"/>, at phase <paramref name="current"/> with <paramref name="progress"/> (0..1) of it gone:
    /// the earlier phases filled, the current one by its progress, the later ones empty.
    /// </summary>
    public static IReadOnlyList<PomodoroSection> Of(IReadOnlyList<int> lengths, IReadOnlyList<PomodoroPhaseKind> kinds, int current, double progress)
    {
        ArgumentNullException.ThrowIfNull(lengths);
        ArgumentNullException.ThrowIfNull(kinds);
        var count = Math.Min(lengths.Count, kinds.Count);
        if (count == 0)
        {
            return [];
        }

        var total = 0.0;
        for (var i = 0; i < count; i++)
        {
            total += Math.Max(0, lengths[i]);
        }

        var at = PomodoroCycle.Normalise(current, count);
        var share = double.IsFinite(progress) ? Math.Clamp(progress, 0, 1) : 0;
        var sections = new PomodoroSection[count];
        for (var i = 0; i < count; i++)
        {
            var part = total > 0 ? Math.Max(0, lengths[i]) / total : 1.0 / count;
            var fill = i < at ? 1 : i == at ? share : 0;
            sections[i] = new PomodoroSection(part, fill, Role(kinds[i]));
        }

        return sections;
    }
}
