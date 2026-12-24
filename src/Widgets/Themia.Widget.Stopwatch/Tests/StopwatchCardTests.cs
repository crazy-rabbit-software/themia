using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Cards;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.Stopwatch.Tests;

/// <summary>[S-4601] [S-4603] [S-21555]..[S-21557] What the stopwatch's card says in every state, and its laps' table.</summary>
public sealed class StopwatchCardTests
{
    private static readonly TimeSpan T0 = TimeSpan.FromSeconds(1000);

    private static readonly double[] Laps = [62.4, 68.1, 59.7, 64.9, 61.3];

    private static StopwatchState Lapped(IEnumerable<double> laps)
    {
        var (state, at) = (StopwatchState.Start(T0), T0);
        foreach (var lap in laps)
        {
            at += TimeSpan.FromSeconds(lap);
            state = state.Lap(at);
        }

        return state;
    }

    private static readonly TimeSpan Now = T0 + TimeSpan.FromSeconds(Laps.Sum() + 31);

    private static TimeShown Shown(StopwatchState state, TimeSpan now) => StopwatchCard.Shown(Locale.En, new StopwatchConfig(), state, now, () => { }, () => { }, () => { });

    private static TimeRoom Room(double width, double height) => new(width - 24, width, height, false);

    [Fact]
    public void S21555_a_new_card_is_300_by_130_with_its_title_bar_and_less_where_that_is_hidden()
    {
        Assert.Equal(new SizeDip(300, 130), StopwatchCard.Sizing(new StopwatchConfig()).Natural);
        Assert.Equal(new SizeDip(300, 100), StopwatchCard.Sizing(new StopwatchConfig { Head = new HeadConfig { Place = HeadPlace.Hidden } }).Natural);
    }

    [Fact]
    public void S21555_running_it_says_the_total_the_lap_under_way_and_the_average()
    {
        var shown = Shown(Lapped(Laps), Now);
        Assert.Equal(("Stopwatch", "Total", null), (shown.Name, shown.ShortName, shown.LineName));
        Assert.Equal(("5:47", "88:88", false), (shown.Figure, shown.Widest, shown.Dim));
        Assert.Equal(["Lap 6, 0:31", "Lap 6"], shown.Context);
        Assert.Null(shown.LineContext);
        Assert.Equal([new TimeFact("Lap 6", "0:31"), new TimeFact("Average lap", "1:03.2")], shown.Facts);
        Assert.Equal(("5′", "5:47"), (shown.Tiny.Text, shown.Short.Text));
        Assert.Equal(string.Empty, StopwatchCard.Aside(Locale.En, Lapped(Laps)));
    }

    [Fact]
    public void S21555_paused_it_shows_tenths_and_says_so()
    {
        var state = Lapped(Laps).Pause(Now);
        var shown = Shown(state, Now + TimeSpan.FromHours(3));
        Assert.Equal(("5:47.4", "88:88.8", true), (shown.Figure, shown.Widest, shown.Dim));
        Assert.Equal(["Paused, lap 6, 0:31.0", "Paused, lap 6", "Paused"], shown.Context);
        Assert.Equal("paused", StopwatchCard.Aside(Locale.En, state));

        // Beside its button a narrow tile calls it the total, as the smaller forms do; a state is no name.
        Assert.Equal("Total", shown.ShortName);
        var fresh = Shown(StopwatchState.Start(T0).Pause(Now), Now);
        Assert.Equal(("Total", "Paused"), (fresh.ShortName, Assert.Single(fresh.Context)));
        Assert.Equal("Paused", fresh.Strip!(Room(300, 130))!.Says);
        Assert.Equal(string.Empty, StopwatchCard.Aside(Locale.En, StopwatchState.Start(T0).Pause(Now)));
        Assert.Equal(["Paused"], fresh.RowContext!);
        Assert.Equal(["Paused"], fresh.LineContext!);
    }

    [Fact]
    public void S21555_idle_or_without_a_lap_it_says_there_is_none_and_has_no_facts()
    {
        foreach (var state in new[] { StopwatchState.None, StopwatchState.Start(T0) })
        {
            var shown = Shown(state, T0 + TimeSpan.FromSeconds(3));
            Assert.Equal(["No laps yet"], shown.Context);
            Assert.Empty(shown.Facts);
            Assert.Null(shown.Rows);
            Assert.Equal("No laps yet", shown.Strip!(Room(300, 130))!.Says);
        }

        Assert.Equal(["Ready"], Shown(StopwatchState.None, T0).RowContext!);
    }

    [Theory]
    [InlineData(3599, "59:59", "88:88")]
    [InlineData(3723, "1:02:03", "8:88:88")]
    [InlineData(37000, "10:16:40", "88:88:88")]
    public void S4603_the_step_is_picked_from_the_widest_text_of_its_form(int seconds, string figure, string widest)
    {
        var shown = Shown(StopwatchState.Start(T0), T0 + TimeSpan.FromSeconds(seconds));
        Assert.Equal((figure, widest), (shown.Figure, shown.Widest));

        // From an hour no tenth, stopped too.
        var stopped = Shown(StopwatchState.Start(T0).Pause(T0 + TimeSpan.FromSeconds(seconds + 0.4)), T0);
        Assert.Equal(seconds < 3600 ? figure + ".4" : figure, stopped.Figure);
    }

    [Fact]
    public void S4601_start_lap_and_reset_keep_their_place_and_are_greyed_where_they_do_nothing()
    {
        static (string, bool, bool)[] Of(StopwatchState state) => [.. StopwatchCard.Actions(Locale.En, state, () => { }, () => { }, () => { }).Select(a => (a.Name, a.Enabled, a.Main))];

        Assert.Equal([("Start", true, true), ("Lap", false, false), ("Reset", false, false)], Of(StopwatchState.None));
        Assert.Equal([("Pause", true, false), ("Lap", true, false), ("Reset", true, false)], Of(StopwatchState.Start(T0)));
        Assert.Equal([("Resume", true, true), ("Lap", false, false), ("Reset", true, false)], Of(StopwatchState.Start(T0).Pause(Now)));
    }

    [Theory]
    [InlineData(300, 130, false)]
    [InlineData(300, 190, false)]
    [InlineData(300, 200, true)]
    [InlineData(200, 240, true)]
    [InlineData(640, 130, true)]
    public void S21556_the_table_takes_the_strips_place_where_the_card_has_the_height(double width, double height, bool table)
    {
        var plan = Laid(Shown(Lapped(Laps), Now), width, height, barred: true);
        Assert.Equal((table, !table), (plan.Rows is not null, plan.Bars.Any(b => b.Part == TimePart.Strip)));
    }

    private static TimePlan Laid(TimeShown shown, double width, double height, bool barred)
        => TimeFrameLayout.Lay(shown, width, height - (barred ? 30 : 0), new TimeMeasures((text, size, strong) => text.Sum(c => char.IsLetterOrDigit(c) ? strong ? 0.55 : 0.5 : 0.22) * size, Barred: barred, Band: barred ? 30 : 0));

    [Fact]
    public void S21556_in_a_card_of_any_size_the_laps_stand_as_the_strip_or_the_table_and_never_go_again()
    {
        foreach (var (state, now) in new[] { (Lapped(Laps), Now), (Lapped(Laps).Pause(Now), Now), (Lapped([1200, 1300, 1400]), T0 + TimeSpan.FromSeconds(4000)) })
        {
            var shown = Shown(state, now);
            for (var width = 20; width <= 800; width += 10)
            {
                for (var height = 20; height <= 800; height += 10)
                {
                    var barred = width >= 200 && height >= 130;
                    var plan = Laid(shown, width, height, barred);
                    if (width >= 300 && height >= 130)
                    {
                        Assert.True(plan.Rows is not null || plan.Bars.Any(b => b.Part == TimePart.Strip), $"no laps at {width}x{height}");
                        Assert.Contains(plan.Texts, t => t.Part == TimePart.FactValue);
                    }
                }
            }
        }
    }

    [Fact]
    public void S21557_the_table_reads_newest_first_with_time_and_total()
    {
        var rows = StopwatchCard.Rows(Locale.En, Lapped(Laps), Now, 276);
        Assert.Equal(["Lap 6", "Lap 5", "Lap 4", "Lap 3", "Lap 2", "Lap 1"], rows.Select(r => r.Cells[0].Text));

        // The one under way counts in whole seconds, the taken ones keep their tenth.
        Assert.Equal(["0:31", "1:01.3"], rows.Take(2).Select(r => r.Cells[2].Text));
        Assert.Equal(["5:47", "5:16.4"], rows.Take(2).Select(r => r.Cells[3].Text));
        Assert.Equal([false, true], rows.Take(2).Select(r => r.Cells[1].Past));
        Assert.Equal(1, rows[4].Cells[1].Share);
        Assert.All(rows, r => Assert.Equal(string.Empty, r.Cells[0].Note));
        Assert.Equal(["", "", "", "fastest", "slowest", ""], StopwatchCard.Rows(Locale.En, Lapped(Laps), Now, 340).Select(r => r.Cells[0].Note));
    }

    [Fact]
    public void S21557_every_row_has_a_cell_a_column_and_a_narrow_table_the_number_the_bar_and_the_time()
    {
        foreach (var width in new[] { 176.0, 235, 236, 339, 340, 776 })
        {
            var columns = StopwatchCard.Columns(Locale.En, width);
            Assert.Equal(width < 236 ? 3 : 4, columns.Count);
            Assert.All(StopwatchCard.Rows(Locale.En, Lapped(Laps), Now, width), r => Assert.Equal(columns.Count, r.Cells.Count));
        }

        Assert.Equal("6", StopwatchCard.Rows(Locale.En, Lapped(Laps), Now, 176)[0].Cells[0].Text);
        Assert.Equal(["Lap", "", "Time", "Total"], StopwatchCard.Columns(Locale.En, 276).Select(c => c.Heading));
    }

    [Fact]
    public void S21555_it_has_no_style_and_no_menu_lines_and_its_title_is_the_users_to_change()
    {
        var menu = new WidgetMenuLines(() => { });
        ((IWidgetModule)new StopwatchModule()).MenuLines(menu, new StopwatchConfig());
        Assert.Empty(menu.Lines);
        Assert.Empty(menu.StyleLines);
        var named = StopwatchCard.Shown(Locale.En, new StopwatchConfig { Head = new HeadConfig { Title = "Rowing" } }, StopwatchState.None, T0, () => { }, () => { }, () => { });
        Assert.Equal("Rowing", named.Name);
        Assert.Equal("Rowing", ((StopwatchConfig)new StopwatchConfig { Head = new HeadConfig { Title = "Rowing" } }.Clone()).Head.Title);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S21555_paused_every_card_with_a_line_under_its_figure_says_so(bool hidden)
    {
        var faults = new List<string>();
        var state = Lapped(Laps).Pause(Now);
        var title = TimerWalk.Wide("Stopwatch", 14, true);
        foreach (var paused in new[] { state, StopwatchState.Start(T0).Pause(Now) })
        {
            var aside = StopwatchCard.Aside(Locale.En, paused);
            for (var width = 20; width <= 800; width += 10)
            {
                var titled = !hidden && TimeFrameLayout.BarAside(TimeFrameLayout.BarRoom(width, apart: false, chevron: false), title, TimerWalk.Wide(aside, 14, false), TimeFrameLayout.GlyphsWide(3));
                var shown = StopwatchCard.Shown(Locale.En, new StopwatchConfig(), paused, Now, () => { }, () => { }, () => { }, titled);
                for (var height = 20; height <= 800; height += 10)
                {
                    var barred = !hidden && width >= TimeFrameLayout.PanelWidth && height >= TimeFrameLayout.PanelHeight;
                    var plan = TimeFrameLayout.Lay(shown, width, barred ? height - 30 : height, new TimeMeasures(TimerWalk.Wide, Barred: barred, Band: barred ? 30 : 0));
                    var under = plan.Texts.Any(t => t.Part is TimePart.Context or TimePart.FactValue or TimePart.Sentence or TimePart.StripLabel);
                    if (under && !(barred && titled) && !plan.Texts.Any(t => t.Text.StartsWith("Paused", StringComparison.Ordinal)))
                    {
                        faults.Add($"{width}x{height}");
                    }
                }
            }
        }

        Assert.True(faults.Count == 0, $"{faults.Count}: {string.Join(" ", faults.Take(20))}");
    }

    [Fact]
    public void S21555_paused_the_laps_line_says_so_only_where_the_title_bar_does_not()
    {
        var state = Lapped(Laps).Pause(Now);
        TimeShown At(bool titled) => StopwatchCard.Shown(Locale.En, new StopwatchConfig(), state, Now, () => { }, () => { }, () => { }, titled);
        Assert.Equal([("Paused, lap 6", "0:31.0"), ("Average lap", "1:03.2")], At(false).Facts.Select(f => (f.Label, f.Value)));
        Assert.Equal("Lap 6", At(true).Facts[0].Label);
        Assert.Equal("Lap 6", Shown(Lapped(Laps), Now).Facts[0].Label);
    }

    public static TheoryData<string> States => ["idle", "no laps", "no laps, paused", "laps", "laps, paused", "an hour", "ten hours, paused"];

    [Theory]
    [MemberData(nameof(States))]
    public void S21558_a_larger_card_never_says_less_and_no_text_is_cut(string state)
    {
        var (fresh, lapped) = (StopwatchState.Start(T0), Lapped(Laps));
        var (hour, ten) = (T0 + TimeSpan.FromHours(1.03), T0 + TimeSpan.FromHours(10.4));
        var shown = state switch
        {
            "idle" => Shown(StopwatchState.None, T0),
            "no laps" => Shown(fresh, Now),
            "no laps, paused" => Shown(fresh.Pause(Now), Now),
            "laps" => Shown(lapped, Now),
            "laps, paused" => Shown(lapped.Pause(Now), Now),
            "an hour" => Shown(lapped, hour),
            _ => Shown(lapped.Pause(ten), ten),
        };

        var faults = TimerWalk.Faults(shown);
        Assert.True(faults.Count == 0, $"{faults.Count}: {string.Join("; ", faults.Take(12))}");
    }
}
