using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.Pomodoro.Tests;

/// <summary>[S-1466] [S-8111] [S-21565] [S-21566] What the pomodoro's card says in every state, and its bar.</summary>
public sealed class PomodoroCardTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);

    private static readonly PomodoroActs Acts = new(() => { }, () => { }, () => { }, () => { }, () => { });

    private static PomodoroPlan Plan(bool running = true, int index = 2, int remaining = 564, int length = 1500, PomodoroConfig? config = null)
        => PomodoroPlan.Of(config ?? new PomodoroConfig(), new PomodoroState(index, remaining), length, running ? Now.AddSeconds(remaining) : null);

    private static TimeShown Shown(PomodoroPlan plan) => PomodoroCard.Shown(Locale.En, plan, TimeZoneInfo.Utc, Acts);

    [Fact]
    public void S1466_the_step_is_picked_from_the_longest_phases_widest_time()
    {
        Assert.Equal("88:88", PomodoroCard.Widest(Plan()));
        Assert.Equal("88:88", PomodoroCard.Widest(Plan(index: 0, remaining: 60, length: 300, config: new PomodoroConfig { Phases = [PomodoroPhaseSpec.Of(PomodoroPhaseKind.ShortBreak)] })));
        Assert.Equal("888:88", PomodoroCard.Widest(Plan(config: new PomodoroConfig { Phases = [PomodoroPhaseSpec.Of(PomodoroPhaseKind.Focus, 120)] }, index: 0)));

        // A nudge past an hour and forty is a longer time too.
        Assert.Equal("888:88", PomodoroCard.Widest(Plan(length: 6000, remaining: 5990)));
    }

    [Fact]
    public void S21566_its_face_has_start_reset_and_skip_and_the_nudges_are_the_menus()
    {
        Assert.Equal(["Start", "Reset", "Skip to the next phase"], Shown(Plan(running: false)).Actions.Select(a => a.Name));
        Assert.Equal([true, false, false], Shown(Plan(running: false)).Actions.Select(a => a.Main));
        Assert.Equal(["Pause", "Skip to the next phase"], Shown(Plan()).BarActions.Select(a => a.Name));
        Assert.Equal(("Pause", true), (Shown(Plan()).Actions[0].Name, Shown(Plan()).Actions[0].Main));
        Assert.Equal([true, true], PomodoroCard.Nudges(Locale.En, Plan(), Acts).Select(a => a.Enabled));
        Assert.Equal([false, true], PomodoroCard.Nudges(Locale.En, Plan(remaining: 200, index: 1, length: 300), Acts).Select(a => a.Enabled));
    }

    [Fact]
    public void S21566_the_title_bar_says_the_phase_its_round_and_the_time_and_a_card_without_one_all_in_its_name()
    {
        var shown = Shown(Plan());
        Assert.Equal(("Focus", "2 of 4", "9:24", ColourRole.TextPrimary), (Assert.Single(shown.Titles!), shown.Aside, shown.Figure, shown.Role));
        Assert.Equal(["Focus 2 of 4", "Focus 2"], shown.Names);
        Assert.Equal(["9:24", "9\u2032"], shown.Short);
        Assert.False(typeof(IStyled).IsAssignableFrom(typeof(PomodoroConfig)));
    }

    [Fact]
    public void S21563_standing_it_says_no_time_of_the_clock_anywhere()
    {
        var shown = Shown(Plan(running: false));
        Assert.DoesNotContain(shown.Line, s => s.Contains(':', StringComparison.Ordinal));
        Assert.Equal(ColourRole.TextSecondary, shown.Role);
    }

    [Fact]
    public void S21565_the_bar_is_the_cycle_breaks_in_a_colour_of_their_own()
    {
        var blocks = Shown(Plan()).Bar!.Blocks;
        Assert.Equal([ColourRole.Accent, ColourRole.Gain, ColourRole.Accent, ColourRole.Gain, ColourRole.Accent, ColourRole.Gain, ColourRole.Accent, ColourRole.Gain], blocks.Select(b => b.Role));
        Assert.Equal([1, 1, 0.624, 0, 0, 0, 0, 0], blocks.Select(b => Math.Round(b.Filled, 3)));

        // Past ones are faded, the one it is in is not; a break to come is told from a focus by its ground.
        Assert.Equal([false, false, true], blocks.Take(3).Select(b => b.Strength == 1));
        Assert.Equal((ColourRole.Track, ColourRole.Gain), (blocks[4].Ground, blocks[5].Ground));
        Assert.True(blocks[5].GroundStrength < blocks[1].Strength);
    }

    private static (string, TimeShown)[] States() =>
    [
        ("focus", Shown(Plan())),
        ("paused", Shown(Plan(running: false))),
        ("ready", Shown(Plan(running: false, index: 0, remaining: 1500))),
        ("break", Shown(Plan(index: 3, remaining: 192, length: 300))),
        ("last", Shown(Plan(index: 7, remaining: 665, length: 900))),
        ("last, once", Shown(Plan(index: 7, remaining: 665, length: 900, config: new PomodoroConfig { Repeat = false }))),
    ];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S21569_the_box_alone_decides_what_stands_whatever_the_phase(bool hidden)
    {
        var moves = TimerWalk.Moves(hidden, States());
        Assert.True(moves.Count == 0, $"{moves.Count}: {string.Join("; ", moves.Take(12))}");
    }

    [Fact]
    public void S21568_every_state_is_whole_at_every_size_and_a_larger_card_never_says_less()
    {
        foreach (var (state, shown) in States())
        {
            var faults = TimerWalk.Faults(shown);
            Assert.True(faults.Count == 0, $"{state}, {faults.Count}: {string.Join("; ", faults.Take(12))}");
        }
    }
}
