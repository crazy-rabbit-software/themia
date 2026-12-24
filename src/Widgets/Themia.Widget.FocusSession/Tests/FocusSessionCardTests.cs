using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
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
        return FocusSessionCard.Shown(Locale.En, config, FocusSessionPlan.Of(config, snapshot, Start.AddMinutes(12).AddSeconds(18)), TimeZoneInfo.Utc, () => { });
    }

    [Fact]
    public void S21575_a_new_card_is_300_by_130_with_its_title_bar_and_has_no_style()
    {
        Assert.Equal(new SizeDip(300, 130), FocusSessionCard.Sizing(new FocusSessionConfig()).Natural);
        Assert.False(typeof(IStyled).IsAssignableFrom(typeof(FocusSessionConfig)));
        Assert.Equal(HeadPlace.Bottom, ((FocusSessionConfig)new FocusSessionConfig { Head = new HeadConfig { Place = HeadPlace.Bottom } }.Clone()).Head.Place);
    }

    [Fact]
    public void S21575_running_it_shows_what_is_left_and_one_button_that_ends_it()
    {
        var shown = Shown(Running(ToggleReading.Of(true)));
        Assert.Equal(("Focus session", "17:42", "88:88", false), (shown.Name, shown.Figure, shown.Widest, shown.Dim));
        Assert.Equal(("17′", "17:42", "Focus"), (shown.Tiny.Text, shown.Short.Text, shown.Line.Subject.Text));
        var button = Assert.Single(shown.Actions);
        Assert.Equal(("End", "End session", false), (button.Word, button.Name, button.Main));
        Assert.Equal(0.41, Assert.Single(shown.Foot).Filled, 6);
        Assert.Null(shown.ContextWarning);
    }

    [Fact]
    public void S21575_at_rest_it_shows_its_length_and_starts()
    {
        var shown = Shown(Idle, new FocusSessionConfig { Minutes = 90 });
        Assert.Equal(("1:30:00", "8:88:88", true), (shown.Figure, shown.Widest, shown.Dim));
        Assert.Equal(("Start", false), (Assert.Single(shown.Actions).Word, shown.Actions[0].Main));
        Assert.Empty(shown.Foot);
        Assert.All(shown.Strip!(new TimeRoom(276, 300, 130, false))!.Segments, s => Assert.Equal(TimeTone.Ahead, s.Tone));
    }

    [Fact]
    public void S21572_do_not_disturb_refused_is_a_warning_at_the_line_and_at_its_fact()
    {
        var shown = Shown(Running(ToggleReading.Blocked(ToggleBlock.NoSwitch)));
        Assert.Equal(Glyphs.Warning, shown.ContextWarning);
        Assert.Equal([null, Glyphs.Warning], shown.Facts.Select(f => f.Warning));
        Assert.Equal("Off", shown.Facts[1].Value);

        // The least card with a title bar has room for one line: it says the refusal, as the tile does, never the end alone.
        var least = TimeFrameLayout.Lay(shown, 200, 100, new TimeMeasures(TimerWalk.Wide, Barred: true, Band: 30));
        Assert.Contains(least.Texts, t => t.Text.EndsWith("not muted", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(least.Texts, t => t.Text == Glyphs.Warning);

        // Switched off by the person it is no fault, and before the start it is not known.
        Assert.Null(Shown(Running(ToggleReading.Of(false))).ContextWarning);
        Assert.Null(Shown(Idle).ContextWarning);
    }

    [Fact]
    public void S21572_with_the_setting_off_no_form_says_a_word_of_do_not_disturb()
    {
        var plain = Running(ToggleReading.Of(true)) with { WantsQuiet = false };
        foreach (var shown in new[] { Shown(plain), Shown(Idle, new FocusSessionConfig { DoNotDisturb = false }) })
        {
            Assert.Single(shown.Facts);
            Assert.Null(shown.ContextWarning);
            Assert.Null(shown.RowContext);
            Assert.Null(shown.LineContext);
            var said = shown.Context.Concat(shown.Facts.SelectMany(f => new[] { f.Label, f.Value })).Append(shown.Tooltip);
            Assert.DoesNotContain(said, s => s.Contains("disturb", StringComparison.OrdinalIgnoreCase) || s.Contains("muted", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void S21573_the_strip_is_full_where_it_is_over_and_fills_in_the_current_block()
    {
        var strip = Shown(Running(ToggleReading.Of(true))).Strip!(new TimeRoom(276, 300, 130, false))!;
        Assert.Equal([TimeTone.Past, TimeTone.Past, TimeTone.Now, TimeTone.Ahead, TimeTone.Ahead, TimeTone.Ahead], strip.Segments.Select(s => s.Tone));
        Assert.Equal(TimeLabelsAt.Edges, strip.Labels[0].At);
        Assert.Equal(TimeLabelsAt.Ends, strip.Labels[^1].At);
    }

    [Fact]
    public void S21574_windows_own_session_is_one_sentence_with_no_figure_and_no_button()
    {
        var shown = Shown(Idle with { WindowsFocus = true });
        Assert.Equal("A Windows focus session is on", shown.Says);
        Assert.Equal(string.Empty, shown.Figure);
        Assert.Empty(shown.Actions);
        Assert.Null(shown.Strip);
        Assert.Equal("On", shown.Mini.Figure.Text);
        Assert.Equal((Glyphs.Bullseye, true), (shown.Tiny.Text, shown.Tiny.Glyph));
    }

    [Fact]
    public void S21575_from_300_by_130_the_card_always_has_its_facts_and_its_strip()
    {
        foreach (var shown in new[] { Shown(Running(ToggleReading.Of(true))), Shown(Running(ToggleReading.Of(true), 90)), Shown(Idle), Shown(Idle, new FocusSessionConfig { DoNotDisturb = false }) })
        {
            for (var width = 300; width <= 800; width += 10)
            {
                for (var height = 130; height <= 800; height += 10)
                {
                    var plan = TimeFrameLayout.Lay(shown, width, height - 30, new TimeMeasures((text, size, strong) => text.Sum(c => char.IsLetterOrDigit(c) ? strong ? 0.56 : 0.52 : 0.28) * size, Barred: true, Band: 30));
                    Assert.Contains(plan.Texts, t => t.Part == TimePart.FactValue);
                    Assert.True(plan.Bars.Any(b => b.Part == TimePart.Strip), $"no strip at {width}x{height}");
                }
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S21576_the_box_alone_decides_the_form_whatever_the_session_does(bool hidden)
    {
        // The line at the foot is the time gone: at rest there is none.
        var foot = Shown(Running(ToggleReading.Of(true))).Foot;
        var moves = TimerWalk.Moves(hidden, new[] { ("running", Running(ToggleReading.Of(true))), ("at rest", Idle), ("switched off", Running(ToggleReading.Of(false))), ("refused", Running(ToggleReading.Blocked(ToggleBlock.NoSwitch))) }.Select(p => (p.Item1, Of(Shown(p.Item2)))).ToList());
        Assert.True(moves.Count == 0, $"{moves.Count}: {string.Join("; ", moves.Take(12))}");

        Func<int, int, TimeShown> Of(TimeShown shown) => (_, _) => shown with { Foot = foot };
    }

    public static TheoryData<string> States => ["idle", "running", "long", "do not disturb left alone", "do not disturb refused", "by Windows"];

    [Theory]
    [MemberData(nameof(States))]
    public void S21576_a_larger_card_never_says_less_and_no_text_is_cut(string state)
    {
        var alone = new FocusSessionConfig { DoNotDisturb = false };
        var shown = state switch
        {
            "idle" => Shown(Idle),
            "running" => Shown(Running(ToggleReading.Of(true))),
            "long" => Shown(Running(ToggleReading.Of(true), 90)),
            "do not disturb left alone" => Shown(Running(ToggleReading.Of(true)), alone),
            "do not disturb refused" => Shown(Running(ToggleReading.Blocked(ToggleBlock.NoSwitch))),
            _ => Shown(Idle with { WindowsFocus = true }),
        };

        IReadOnlyList<string> faults = [.. TimerWalk.Faults(shown), .. TimerWalk.Shortened(shown), .. TimerWalk.Shortened(shown, bare: true)];
        Assert.True(faults.Count == 0, $"{faults.Count}: {string.Join("; ", faults.Take(12))}");
    }
}
