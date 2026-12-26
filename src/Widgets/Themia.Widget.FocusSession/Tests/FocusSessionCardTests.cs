using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.FocusSession.Tests;

/// <summary>[S-21575] What the focus session's card says in every state.</summary>
public sealed class FocusSessionCardTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 23, 10, 30, 0, TimeSpan.Zero);

    private static readonly FocusSnapshot Idle = new(FocusSessionState.Idle, ToggleReading.Pending, false, false);

    private static FocusSnapshot Running(ToggleReading quiet, int minutes = 30) => new(new FocusSessionState(Start, Start.AddMinutes(minutes)), quiet, true, false);

    private static TimeShown Shown(FocusSnapshot snapshot, FocusSessionConfig? config = null)
    {
        config ??= new FocusSessionConfig();
        return FocusSessionCard.Shown(Locale.En, FocusSessionPlan.Of(config, snapshot, Start.AddMinutes(12).AddSeconds(18)), TimeZoneInfo.Utc, () => { });
    }

    [Fact]
    public void S21575_running_it_shows_what_is_left_the_time_gone_and_one_button_that_ends_it()
    {
        var shown = Shown(Running(ToggleReading.Of(true)));
        Assert.Equal(["Focus session", "Focus"], shown.Names);
        Assert.Equal(("17:42", "88:88", ColourRole.TextPrimary), (shown.Figure, shown.Widest, shown.Role));
        Assert.Equal(["17:42", "17\u2032"], shown.Short);
        var button = Assert.Single(shown.Actions);
        Assert.Equal((Glyphs.Stop, "End session", true), (button.Glyph, button.Name, button.Main));
        Assert.Equal(0.41, Assert.Single(shown.Bar!.Blocks).Filled, 6);
        Assert.Null(shown.Warning);
        Assert.False(typeof(IStyled).IsAssignableFrom(typeof(FocusSessionConfig)));
    }

    [Fact]
    public void S21575_at_rest_it_shows_its_length_and_starts()
    {
        var shown = Shown(Idle, new FocusSessionConfig { Minutes = 90 });
        Assert.Equal(("1:30:00", "8:88:88", ColourRole.TextSecondary), (shown.Figure, shown.Widest, shown.Role));
        Assert.Equal((Glyphs.Play, "Start"), (Assert.Single(shown.Actions).Glyph, shown.Actions[0].Name));
        Assert.Equal(0, Assert.Single(shown.Bar!.Blocks).Filled);
    }

    [Fact]
    public void S21575_the_title_bar_says_when_it_ends_and_the_body_is_the_bar_alone()
    {
        Assert.Equal(2, Shown(Idle).Asides.Count);
        Assert.StartsWith("Would end ", Shown(Idle).Asides[0], StringComparison.Ordinal);
        Assert.Equal(TimeSlot.Bar, Assert.Single(TimerWalk.Fit(Shown(Idle).UnderBar, 300, 130)).Slot);
    }

    [Fact]
    public void S23304_start_and_end_belong_in_the_title_bar_and_nothing_of_windows_own_session_does()
    {
        Assert.Equal(Glyphs.Play, Assert.Single(Shown(Idle).BarActions).Glyph);
        Assert.Equal(Glyphs.Stop, Assert.Single(Shown(Running(ToggleReading.Of(true))).BarActions).Glyph);
        Assert.Empty(Shown(Idle with { WindowsFocus = true }).BarActions);
    }

    [Fact]
    public void S21572_do_not_disturb_refused_is_a_warning_at_the_line_and_nothing_else_is()
    {
        var shown = Shown(Running(ToggleReading.Blocked(ToggleBlock.NoSwitch)));
        Assert.Equal((Glyphs.Warning, "Not muted"), (shown.Warning, shown.Line[^1]));
        Assert.Contains(TimerWalk.Fit(shown, 200, 130, hidden: true), s => s.Slot == TimeSlot.Warning);

        // Switched off by the person it is no fault, and before the start it is not known.
        Assert.Null(Shown(Running(ToggleReading.Of(false))).Warning);
        Assert.Null(Shown(Idle).Warning);
    }

    [Fact]
    public void S21574_windows_own_session_is_one_sentence_with_no_figure_and_no_button()
    {
        var shown = Shown(Idle with { WindowsFocus = true });
        Assert.Equal(["A Windows focus session is on", "On in Windows"], shown.Line);
        Assert.Equal(string.Empty, shown.Figure);
        Assert.Empty(shown.Actions);
        Assert.Null(shown.Bar);
    }

    private static (string, TimeShown)[] States() =>
    [
        ("running", Shown(Running(ToggleReading.Of(true)))),
        ("at rest", Shown(Idle)),
        ("switched off", Shown(Running(ToggleReading.Of(false)))),
        ("refused", Shown(Running(ToggleReading.Blocked(ToggleBlock.NoSwitch)))),
        ("long", Shown(Running(ToggleReading.Of(true), 90))),
        ("by Windows", Shown(Idle with { WindowsFocus = true })),
    ];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S21576_the_box_alone_decides_what_stands_whatever_the_session_does(bool hidden)
    {
        var moves = TimerWalk.Moves(hidden, States()[..4]);
        Assert.True(moves.Count == 0, $"{moves.Count}: {string.Join("; ", moves.Take(12))}");
    }

    [Fact]
    public void S21576_every_state_is_whole_at_every_size_and_a_larger_card_never_says_less()
    {
        foreach (var (state, shown) in States())
        {
            var faults = TimerWalk.Faults(shown);
            Assert.True(faults.Count == 0, $"{state}, {faults.Count}: {string.Join("; ", faults.Take(12))}");
        }
    }
}
