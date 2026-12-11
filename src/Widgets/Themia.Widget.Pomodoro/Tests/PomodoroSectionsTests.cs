using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Pomodoro.Tests;

/// <summary>[S-8115] The cycle's one sectioned progress: the sections, their fills and colours, drawn as the gauge's segments ([S-18704]).</summary>
public sealed class PomodoroSectionsTests
{
    private static readonly int[] Classic = PomodoroCycle.Lengths(new PomodoroConfig());
    private static readonly PomodoroPhaseKind[] Kinds = [.. new PomodoroConfig().Phases.Select(p => p.Kind)];

    [Fact]
    public void S8115_a_section_per_phase_its_share_its_length_over_the_cycles()
    {
        var sections = PomodoroSections.Of(Classic, Kinds, 0, 0);

        Assert.Equal(8, sections.Count);
        Assert.Equal(1.0, sections.Sum(s => s.Share), 9);
        Assert.Equal(1500.0 / 7800, sections[0].Share, 9);
        Assert.Equal(300.0 / 7800, sections[1].Share, 9);
        Assert.Equal(900.0 / 7800, sections[7].Share, 9);
    }

    [Fact]
    public void S8115_the_phases_done_are_filled_the_current_by_its_progress_the_rest_empty()
    {
        var sections = PomodoroSections.Of(Classic, Kinds, 2, 0.4);

        Assert.Equal([1, 1, 0.4, 0, 0, 0, 0, 0], sections.Select(s => s.Fill));
    }

    [Fact]
    public void S8115_focus_fills_in_the_accent_a_break_calm()
    {
        var sections = PomodoroSections.Of(Classic, Kinds, 0, 0);

        Assert.Equal(ColourRole.Accent, sections[0].Role);
        Assert.Equal(ColourRole.TextSecondary, sections[1].Role);
        Assert.Equal(ColourRole.TextSecondary, sections[7].Role);
        Assert.NotEqual(ColourRole.Track, PomodoroSections.Role(PomodoroPhaseKind.ShortBreak));
    }

    [Theory]
    [InlineData(-1, 0.0)]
    [InlineData(2, 1.0)]
    [InlineData(double.NaN, 0.0)]
    public void S8115_a_progress_out_of_range_is_held_to_the_section(double progress, double expected)
        => Assert.Equal(expected, PomodoroSections.Of([60, 60], [PomodoroPhaseKind.Focus, PomodoroPhaseKind.ShortBreak], 1, progress)[1].Fill);
}
