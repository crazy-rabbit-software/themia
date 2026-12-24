using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Timers;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.Pomodoro.Tests;

/// <summary>[S-1466] [S-8111] [S-21562] [S-21566] [S-21567] What the pomodoro's card says in every state, and its list of phases.</summary>
public sealed class PomodoroCardTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);

    private static readonly PomodoroActs Acts = new(() => { }, () => { }, () => { }, () => { }, () => { });

    private static readonly TimeMeasures Measures = new((text, size, strong) => text.Sum(c => char.IsLetterOrDigit(c) ? strong ? 0.55 : 0.5 : 0.22) * size, Barred: true, Band: 30);

    private static PomodoroPlan Plan(bool running = true, int index = 2, int remaining = 564, int length = 1500, PomodoroConfig? config = null)
        => PomodoroPlan.Of(config ?? new PomodoroConfig(), new PomodoroState(index, remaining), length, running ? Now.AddSeconds(remaining) : null);

    private static TimeShown Shown(PomodoroPlan plan) => PomodoroCard.Shown(Locale.En, plan, TimeZoneInfo.Utc, Acts);

    private static TimeRowsPlan Under(double width) => new(new GraphBox(12, 100, width, 90), 3, 0);

    [Fact]
    public void S21566_a_new_card_is_300_by_130_with_its_title_bar_and_has_no_style()
    {
        Assert.Equal(new SizeDip(300, 130), PomodoroCard.Sizing(new PomodoroConfig()).Natural);
        Assert.False(typeof(IStyled).IsAssignableFrom(typeof(PomodoroConfig)));
    }

    [Fact]
    public void S21566_it_says_its_round_wherever_it_says_its_name()
    {
        var shown = Shown(Plan());
        Assert.Equal(("Focus 2 of 4", "Focus 2", "Focus 2"), (shown.Name, shown.ShortName, shown.LineName));
        Assert.Equal(("Focus 2", "9:24", "9′"), (shown.Mini.Subject.Text, shown.Mini.Figure.Text, shown.Tiny.Text));

        // The least line has no room for the round beside the time.
        Assert.Equal(("Focus", "9:24"), (shown.Line.Subject.Text, shown.Line.Figure.Text));
        Assert.Equal(("9:24", false), (shown.Figure, shown.Dim));
        Assert.StartsWith("to ", Assert.Single(shown.LineContext!), StringComparison.Ordinal);
    }

    [Fact]
    public void S21563_standing_it_says_no_time_of_the_clock_anywhere()
    {
        var plan = Plan(running: false);
        var shown = Shown(plan);
        var said = shown.Context.Concat(shown.LineContext!).Concat(shown.Facts.Select(f => f.Value)).Concat(shown.Strip!(new TimeRoom(276, 300, 130, false))!.Labels.SelectMany(l => l.Labels).Select(l => l.Text));
        Assert.DoesNotContain(said, s => s.Contains(':', StringComparison.Ordinal));
        Assert.True(shown.Dim);
        Assert.Equal(["Paused"], shown.LineContext!);

        // Nor in its list, which then has no column for it.
        var (columns, rows) = PomodoroCard.List(Locale.En, plan, TimeZoneInfo.Utc, Under(276));
        Assert.Equal(2, columns.Count);
        Assert.Equal(["Focus", "25m"], rows[0].Cells.Select(c => c.Text));
    }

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
        Assert.Equal(("Pause", false), (Shown(Plan()).Actions[0].Name, Shown(Plan()).Actions[0].Main));
        Assert.Equal([true, true], PomodoroCard.Nudges(Locale.En, Plan(), Acts).Select(a => a.Enabled));
        Assert.Equal([false, true], PomodoroCard.Nudges(Locale.En, Plan(remaining: 200, index: 1, length: 300), Acts).Select(a => a.Enabled));
    }

    [Fact]
    public void S21562_the_list_has_what_comes_after_the_next_phase()
    {
        var (columns, rows) = PomodoroCard.List(Locale.En, Plan(), TimeZoneInfo.Utc, Under(276));
        Assert.Equal(3, columns.Count);
        Assert.Equal(["Focus", "Short break", "Focus", "Long break"], rows.Select(r => r.Cells[1].Text));
        Assert.Equal(LocaleFormat.Time(Locale.En, Now.AddSeconds(564 + 300).DateTime), rows[0].Cells[0].Text);
        Assert.All(rows, r => Assert.Equal(RowTone.Normal, r.Tone));

        // A narrow card leaves the lengths out.
        Assert.Equal(2, PomodoroCard.List(Locale.En, Plan(), TimeZoneInfo.Utc, Under(200)).Columns.Count);
    }

    [Fact]
    public void S21562_the_list_is_the_same_in_every_form_only_its_count_in_sight_differs()
    {
        var plan = Plan();
        var shown = Shown(plan);
        List<bool> columns = [];
        foreach (var (width, height) in new[] { (400, 400), (800, 200), (800, 800), (200, 800) })
        {
            var laid = TimeFrameLayout.Lay(shown, width, height - 30, Measures);
            var room = Assert.NotNull(laid.Rows);
            Assert.InRange(room.Count, 1, 4);
            columns.Add(laid.Columns);
            var rows = PomodoroCard.List(Locale.En, plan, TimeZoneInfo.Utc, room).Rows;
            Assert.Equal(["Focus", "Short break", "Focus", "Long break"], rows.Select(r => r.Cells[1].Text));
            Assert.All(rows, r => Assert.Contains(':', r.Cells[0].Text));
        }

        Assert.Equal([false, true, true, false], columns);
    }

    [Theory]
    [InlineData(5, 1)]
    [InlineData(6, 0)]
    [InlineData(7, 0)]
    public void S21564_with_nothing_after_the_next_phase_there_is_no_list_nor_a_column_for_it(int index, int rows)
    {
        var plan = Plan(index: index, remaining: 100, length: 300);
        Assert.Equal(rows, plan.After().Count);
        Assert.Equal(rows > 0, Shown(plan).Rows is not null);
        Assert.Equal(rows > 0, TimeFrameLayout.Lay(Shown(plan), 800, 370, Measures).Columns);
    }

    [Fact]
    public void S21567_every_row_has_a_cell_a_column()
    {
        foreach (var plan in new[] { Plan(), Plan(running: false), Plan(index: 7, remaining: 665, length: 900), Plan(running: false, index: 0, remaining: 1500) })
        {
            foreach (var room in new[] { Under(276), Under(200) })
            {
                var (columns, rows) = PomodoroCard.List(Locale.En, plan, TimeZoneInfo.Utc, room);
                Assert.All(rows, r => Assert.Equal(columns.Count, r.Cells.Count));
            }
        }
    }

    [Fact]
    public void S21567_from_300_by_130_the_card_always_has_its_facts_and_its_strip()
    {
        foreach (var shown in new[] { Shown(Plan()), Shown(Plan(running: false)), Shown(Plan(index: 7, remaining: 665, length: 900)) })
        {
            for (var width = 300; width <= 800; width += 10)
            {
                for (var height = 130; height <= 800; height += 10)
                {
                    var plan = TimeFrameLayout.Lay(shown, width, height - 30, Measures);
                    Assert.Contains(plan.Texts, t => t.Part == TimePart.FactValue);
                    Assert.True(plan.Bars.Any(b => b.Part == TimePart.Strip), $"no strip at {width}x{height}");
                }
            }
        }
    }

    [Fact]
    public void S21569_without_its_title_bar_every_card_says_the_phase_and_its_round()
    {
        var faults = new List<string>();
        foreach (var plan in new[] { Plan(), Plan(running: false), Plan(running: false, index: 0, remaining: 1500), Plan(index: 3, remaining: 192, length: 300), Plan(index: 7, remaining: 665, length: 900) })
        {
            var shown = PomodoroCard.Shown(Locale.En, plan, TimeZoneInfo.Utc, Acts, titled: false);
            for (var width = 200; width <= 800; width += 10)
            {
                for (var height = 130; height <= 800; height += 10)
                {
                    var laid = TimeFrameLayout.Lay(shown, width, height, new TimeMeasures(TimerWalk.Wide));
                    if (!laid.Texts.Any(t => t.Text == shown.Name))
                    {
                        faults.Add($"{shown.Name} {width}x{height}: {string.Join(", ", laid.Texts.Select(t => t.Text))}");
                    }
                }
            }
        }

        Assert.True(faults.Count == 0, $"{faults.Count}: {string.Join("; ", faults.Take(12))}");
        Assert.Equal("Ends", Shown(Plan()).Facts[0].Label);
    }

    [Fact]
    public void S21519_with_its_title_bar_hidden_a_card_130_high_has_its_facts_beside_its_figure_and_its_strip()
    {
        foreach (var plan in new[] { Plan(), Plan(running: false), Plan(index: 3, remaining: 192, length: 300) })
        {
            var laid = TimeFrameLayout.Lay(PomodoroCard.Shown(Locale.En, plan, TimeZoneInfo.Utc, Acts, titled: false), 560, 130, new TimeMeasures(TimerWalk.Wide));
            var values = laid.Texts.Where(t => t.Part == TimePart.FactValue).ToList();
            Assert.Equal(2, values.Count);
            Assert.True(values.TrueForAll(t => t.Box.X > laid.Figure.X + laid.Figure.Width));
            Assert.Contains(laid.Bars, b => b.Part == TimePart.Strip);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S21569_the_box_alone_decides_the_form_whatever_the_phase(bool hidden)
    {
        Func<int, int, TimeShown> Of(PomodoroPlan plan)
        {
            var (titled, untitled) = (Shown(plan), PomodoroCard.Shown(Locale.En, plan, TimeZoneInfo.Utc, Acts, titled: false));
            return (width, height) => PomodoroCard.Titled(!hidden, width, height) ? titled : untitled;
        }

        var moves = TimerWalk.Moves(hidden, ("focus", Of(Plan())), ("paused", Of(Plan(running: false))), ("ready", Of(Plan(running: false, index: 0, remaining: 1500))), ("break", Of(Plan(index: 3, remaining: 192, length: 300))));

        // The cycle's last phase has no list ([S-21564]), running and paused alike.
        moves = [.. moves, .. TimerWalk.Moves(hidden, ("long break", Of(Plan(index: 7, remaining: 665, length: 900))), ("long break, paused", Of(Plan(running: false, index: 7, remaining: 665, length: 900))))];
        Assert.True(moves.Count == 0, $"{moves.Count}: {string.Join("; ", moves.Take(12))}");
    }

    [Theory]
    [InlineData(200, 130, false)]
    [InlineData(200, 129.6, false)]
    [InlineData(199.6, 130, false)]
    [InlineData(200, 120, true)]
    [InlineData(190, 130, true)]
    public void S21569_a_height_rounded_to_the_displays_pixels_is_still_the_cards(double width, double height, bool titled)
    {
        Assert.Equal(titled, PomodoroCard.Titled(bar: false, width, height));
        Assert.True(PomodoroCard.Titled(bar: true, width, height));
    }

    public static TheoryData<string> States => ["focus", "ready", "paused", "break", "last", "last, once"];

    [Theory]
    [MemberData(nameof(States))]
    public void S21568_a_larger_card_never_says_less_and_no_text_is_cut(string state)
    {
        var plan = state switch
        {
            "focus" => Plan(),
            "ready" => Plan(running: false, index: 0, remaining: 1500),
            "paused" => Plan(running: false),
            "break" => Plan(index: 3, remaining: 192, length: 300),
            "last" => Plan(index: 7, remaining: 665, length: 900),
            _ => Plan(index: 7, remaining: 665, length: 900, config: new PomodoroConfig { Repeat = false }),
        };

        var shown = Shown(plan);
        IReadOnlyList<string> faults = [.. TimerWalk.Faults(shown), .. TimerWalk.Shortened(shown), .. TimerWalk.Shortened(shown, bare: true)];
        Assert.True(faults.Count == 0, $"{faults.Count}: {string.Join("; ", faults.Take(12))}");
    }
}
