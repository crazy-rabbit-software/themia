using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Pomodoro.Tests;

/// <summary>[S-21560]..[S-21565] The round, the times on the clock, what comes next, the phase list, the strip, and the words for them.</summary>
public sealed class PomodoroPlanTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 18, TimeSpan.Zero);

    /// <summary>The design's sample: the second focus of the classic cycle, 9:24 left of 25 minutes.</summary>
    private static PomodoroPlan Sample(bool running = true, PomodoroConfig? config = null, int index = 2, int remaining = 564, int length = 1500)
        => PomodoroPlan.Of(config ?? new PomodoroConfig(), new PomodoroState(index, remaining), length, running ? Now.AddSeconds(remaining) : null);

    private static string Time(DateTimeOffset at) => LocaleFormat.Time(Locale.En, at.DateTime);

    [Fact]
    public void S21560_a_focus_phase_says_its_round_among_the_focus_phases_a_break_its_name()
    {
        Assert.Equal((2, 4), Sample().Round);
        Assert.Equal("Focus", PomodoroWords.Name(Locale.En, Sample()));
        Assert.Equal("2 of 4", PomodoroWords.Round(Locale.En, Sample()));
        Assert.Equal(["Focus 2 of 4", "Focus 2"], PomodoroWords.Names(Locale.En, Sample()));

        var rest = Sample(index: 3, remaining: 190, length: 300);
        Assert.Null(rest.Round);
        Assert.Equal(string.Empty, PomodoroWords.Round(Locale.En, rest));
        Assert.Equal(["Short break", "Break"], PomodoroWords.Names(Locale.En, rest));
    }

    [Fact]
    public void S21560_a_name_of_the_persons_own_stands_where_the_kinds_does()
    {
        var config = new PomodoroConfig
        {
            Phases = [new() { Kind = PomodoroPhaseKind.Focus, Name = "Write", Minutes = 25 }, new() { Kind = PomodoroPhaseKind.ShortBreak, Name = "Tea", Minutes = 5 }],
        };

        // One round only still says so: "Write" and a figure alone could be the focus session.
        Assert.Equal(["Write 1 of 1", "Write 1"], PomodoroWords.Names(Locale.En, Sample(config: config, index: 0)));
        Assert.Equal(["Tea"], PomodoroWords.Names(Locale.En, Sample(config: config, index: 1, remaining: 60, length: 300)));
        Assert.Equal("Tea at", PomodoroWords.Context(Locale.En, Sample(config: config, index: 0), TimeZoneInfo.Utc)[0][..6]);
        Assert.Equal("Paused, then Tea", PomodoroWords.Context(Locale.En, Sample(false, config, 0), TimeZoneInfo.Utc)[0]);
    }

    [Fact]
    public void S21561_running_it_says_when_the_phase_and_the_cycle_end()
    {
        var plan = Sample();
        Assert.Equal(new TimeSpan(1, 24, 24), plan.CycleLeft);
        Assert.Equal(Now + plan.CycleLeft, plan.CycleEnds);
        var (ends, cycle) = (Time(Now.AddSeconds(564)), Time(Now + plan.CycleLeft));
        Assert.Contains(":51", ends, StringComparison.Ordinal);
        Assert.Equal([$"Short break at {ends}", $"Break at {ends}", $"to {ends}"], PomodoroWords.Context(Locale.En, plan, TimeZoneInfo.Utc));
        Assert.Equal([("Ends", ends), ("Next", "Short break")], PomodoroWords.Facts(Locale.En, plan, TimeZoneInfo.Utc));
        Assert.Equal("1h 24m left in the cycle", PomodoroWords.CycleLeft(Locale.En, plan));
        Assert.Equal($"ends {cycle}", PomodoroWords.CycleEnds(Locale.En, plan, TimeZoneInfo.Utc));
        Assert.Equal($"Cycle ends {cycle}", PomodoroWords.CycleAlone(Locale.En, plan, TimeZoneInfo.Utc));
    }

    [Theory]
    [InlineData(20, "1m left in the cycle")]
    [InlineData(3000, "50m left in the cycle")]
    [InlineData(7230, "2h left in the cycle")]
    public void S21561_what_is_left_of_the_cycle_in_whole_minutes_never_nought(int seconds, string words)
    {
        var config = new PomodoroConfig { Phases = [PomodoroPhaseSpec.Of(PomodoroPhaseKind.Focus, 180)] };
        Assert.Equal(words, PomodoroWords.CycleLeft(Locale.En, Sample(config: config, index: 0, remaining: seconds, length: 10800)));
    }

    [Fact]
    public void S21561_the_end_holds_still_while_the_ticks_wander_and_moves_after_a_sleep_or_a_nudge()
    {
        var end = PomodoroPlan.End(null, Now, 564);
        Assert.Equal(Now.AddSeconds(564), end);
        Assert.Equal(end, PomodoroPlan.End(end, Now.AddSeconds(10.9), 554));
        Assert.Equal(Now.AddSeconds(664), PomodoroPlan.End(end, Now.AddSeconds(100), 564));
        Assert.Equal(end.AddMinutes(5), PomodoroPlan.End(end, Now, 864));
    }

    [Fact]
    public void S21563_standing_it_shows_no_time_on_the_clock_anywhere()
    {
        var plan = Sample(running: false);
        Assert.False(plan.Ready);
        Assert.Equal(["Paused, then short break", "Paused"], PomodoroWords.Context(Locale.En, plan, TimeZoneInfo.Utc));
        Assert.Equal([("Timer", "Paused"), ("Next", "Short break")], PomodoroWords.Facts(Locale.En, plan, TimeZoneInfo.Utc));
        Assert.Null(plan.CycleEnds);
        Assert.Equal(string.Empty, PomodoroWords.CycleEnds(Locale.En, plan, TimeZoneInfo.Utc));
        Assert.Equal(PomodoroWords.CycleLeft(Locale.En, plan), PomodoroWords.CycleAlone(Locale.En, plan, TimeZoneInfo.Utc));
        Assert.All(plan.All(), p => Assert.Null(p.Starts));

        // A phase not begun is ready, not paused.
        Assert.Equal(["Ready, then short break", "Ready"], PomodoroWords.Context(Locale.En, Sample(false, index: 0, remaining: 1500), TimeZoneInfo.Utc));
    }

    [Fact]
    public void S21562_after_the_last_phase_comes_the_first_again_or_nothing()
    {
        var repeats = Sample(index: 7, remaining: 60, length: 900);
        Assert.Equal(("Next", "Focus"), PomodoroWords.Facts(Locale.En, repeats, TimeZoneInfo.Utc)[1]);
        Assert.StartsWith("Focus at ", PomodoroWords.Context(Locale.En, repeats, TimeZoneInfo.Utc)[0], StringComparison.Ordinal);
        Assert.Empty(repeats.After());

        var once = Sample(config: new PomodoroConfig { Repeat = false }, index: 7, remaining: 60, length: 900);
        Assert.Null(once.Next);
        Assert.Equal(("Next", "Done"), PomodoroWords.Facts(Locale.En, once, TimeZoneInfo.Utc)[1]);
        Assert.StartsWith("Done at ", PomodoroWords.Context(Locale.En, once, TimeZoneInfo.Utc)[0], StringComparison.Ordinal);
        Assert.Equal("Paused, last phase", PomodoroWords.Context(Locale.En, once with { Ends = null }, TimeZoneInfo.Utc)[0]);
    }

    [Fact]
    public void S21562_the_phases_ahead_start_where_the_one_before_ends()
    {
        var all = Sample().All();
        Assert.Equal([PhaseStand.Done, PhaseStand.Done, PhaseStand.Now], all.Take(3).Select(p => p.Stand));
        Assert.Equal([null, null, null, Now.AddSeconds(564), Now.AddSeconds(864)], all.Take(5).Select(p => p.Starts));
        Assert.Equal("25m", PomodoroWords.Minutes(Locale.En, all[4]));
        Assert.Equal(all[^1].Starts!.Value.AddMinutes(15), Sample().CycleEnds);
    }

    [Fact]
    public void S21562_the_list_starts_after_the_next_phase()
        => Assert.Equal([4, 5, 6, 7], Sample().After().Select(p => p.Index));

    [Fact]
    public void S21565_the_strip_is_the_cycle_the_current_phase_as_long_as_it_runs_now()
    {
        var strip = Sample().Sections();
        Assert.Equal([1, 1, 1 - (564.0 / 1500), 0], strip.Take(4).Select(s => Math.Round(s.Fill, 6)));

        // [S-8111] Nudged five minutes longer: its section grows, what is gone of it stays.
        var nudged = Sample(remaining: 864, length: 1800).Sections();
        Assert.True(nudged[2].Share > strip[2].Share);
        Assert.Equal(strip[2].Fill * strip[2].Share * 7800, nudged[2].Fill * nudged[2].Share * 8100, 6);
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21561_a_length_is_the_apps_one_wording_in_every_language(Locale locale)
    {
        var plan = PomodoroPlan.Of(new PomodoroConfig(), new PomodoroState(2, 564), 1500, null);
        Assert.Equal(Formatting.Duration(locale, TimeSpan.FromMinutes(25)), PomodoroWords.Minutes(locale, plan.All()[2]));
        Assert.Contains(Formatting.Duration(locale, TimeSpan.FromMinutes((long)plan.CycleLeft.TotalMinutes)), PomodoroWords.CycleLeft(locale, plan), StringComparison.Ordinal);
    }
}
