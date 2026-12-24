using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Pomodoro.Tests;

/// <summary>[S-8115] The cycle's one sectioned progress: the sections, their fills and where each stands.</summary>
public sealed class PomodoroSectionsTests
{
    private static readonly int[] Classic = PomodoroCycle.Lengths(new PomodoroConfig());

    [Fact]
    public void S8115_a_section_per_phase_its_share_its_length_over_the_cycles()
    {
        var sections = PomodoroSections.Of(Classic, 0, 0);

        Assert.Equal(8, sections.Count);
        Assert.Equal(1.0, sections.Sum(s => s.Share), 9);
        Assert.Equal(1500.0 / 7800, sections[0].Share, 9);
        Assert.Equal(300.0 / 7800, sections[1].Share, 9);
        Assert.Equal(900.0 / 7800, sections[7].Share, 9);
    }

    [Fact]
    public void S8115_the_phases_done_are_filled_the_current_by_its_progress_the_rest_empty()
    {
        var sections = PomodoroSections.Of(Classic, 2, 0.4);

        Assert.Equal([1, 1, 0.4, 0, 0, 0, 0, 0], sections.Select(s => s.Fill));
        Assert.Equal([PhaseStand.Done, PhaseStand.Done, PhaseStand.Now, PhaseStand.Ahead], sections.Take(4).Select(s => s.Stand));
    }

    [Theory]
    [InlineData(-1, 0.0)]
    [InlineData(2, 1.0)]
    [InlineData(double.NaN, 0.0)]
    public void S8115_a_progress_out_of_range_is_held_to_the_section(double progress, double expected)
        => Assert.Equal(expected, PomodoroSections.Of([60, 60], 1, progress)[1].Fill);
}
