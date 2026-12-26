using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.Stopwatch.Tests;

/// <summary>[S-4601] [S-4603] [S-21554] [S-21555] What the stopwatch's card says in every state, and its laps' columns.</summary>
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

    private static TimeShown Shown(StopwatchState state, TimeSpan now) => StopwatchCard.Shown(Locale.En, state, now, () => { }, () => { }, () => { });

    private static (int Filled, bool Faded)[] Columns(TimeShown shown) => [.. shown.Bar!.Blocks.Select(b => ((int)Math.Round(b.Filled * 100), b.Strength < 1))];

    [Fact]
    public void S21555_running_it_says_the_total_and_the_lap_under_way()
    {
        var shown = Shown(Lapped(Laps), Now);
        Assert.Equal(("Stopwatch", "5:47", ColourRole.TextPrimary), (Assert.Single(shown.Names), shown.Figure, shown.Role));
        Assert.Equal(["Lap 6, 0:31", "Lap 6"], shown.Line);
        Assert.Equal(["5:47", "5\u2032"], shown.Short);

        // Under ten minutes the digit to come has its room already.
        Assert.Equal("88:88", string.Concat(shown.Held.Select(r => r.Text)));
    }

    [Fact]
    public void S21555_paused_it_shows_tenths_and_says_so()
    {
        var shown = Shown(Lapped(Laps).Pause(Now), Now + TimeSpan.FromHours(3));
        Assert.Equal(("5:47.4", ColourRole.TextSecondary), (shown.Figure, shown.Role));
        Assert.Equal(["Paused, lap 6, 0:31.0", "Paused, lap 6", "Paused"], shown.Line);
        Assert.Equal(["Paused"], Shown(StopwatchState.Start(T0).Pause(Now), Now).Line);
    }

    [Fact]
    public void S21554_a_column_a_lap_as_high_as_it_is_long_the_running_one_bright()
    {
        Assert.Equal([(92, true), (100, true), (88, true), (95, true), (90, true), (46, false)], Columns(Shown(Lapped(Laps), Now)));

        // The last twelve, the first of them on the left.
        var many = Shown(Lapped(Enumerable.Repeat(10.0, 20)), T0 + TimeSpan.FromSeconds(205)).Bar!;
        Assert.Equal((12, 12), (many.Blocks.Count, many.Columns));
        Assert.Equal((0.5, 1.0), (many.Blocks[^1].Filled, many.Blocks[^1].Strength));
    }

    [Fact]
    public void S21554_before_the_first_lap_one_column_grows_for_a_minute_and_an_idle_one_has_none()
    {
        var fresh = StopwatchState.Start(T0);
        Assert.Equal([(50, false)], Columns(Shown(fresh, T0 + TimeSpan.FromSeconds(30))));
        Assert.Equal([(100, false)], Columns(Shown(fresh, T0 + TimeSpan.FromMinutes(9))));
        Assert.Empty(Shown(StopwatchState.None, T0).Bar!.Blocks);
        Assert.Equal(["No laps yet"], Shown(StopwatchState.None, T0).Line);
    }

    [Theory]
    [InlineData(3599, "59:59", "88:88")]
    [InlineData(3723, "1:02:03", "8:88:88")]
    [InlineData(37000, "10:16:40", "88:88:88")]
    public void S4603_from_an_hour_no_tenth(int seconds, string figure, string held)
    {
        var shown = Shown(StopwatchState.Start(T0), T0 + TimeSpan.FromSeconds(seconds));
        Assert.Equal((figure, held), (shown.Figure, string.Concat(shown.Held.Select(r => r.Text))));

        // From an hour no tenth, stopped too.
        var stopped = Shown(StopwatchState.Start(T0).Pause(T0 + TimeSpan.FromSeconds(seconds + 0.4)), T0);
        Assert.Equal(seconds < 3600 ? figure + ".4" : figure, stopped.Figure);
    }

    [Fact]
    public void S4601_start_lap_and_reset_keep_their_place_and_are_greyed_where_they_do_nothing()
    {
        static (string, bool, bool)[] Of(StopwatchState state) => [.. StopwatchCard.Actions(Locale.En, state, () => { }, () => { }, () => { }).Select(a => (a.Name, a.Enabled, a.Main))];

        Assert.Equal([("Start", true, true), ("Lap", false, false), ("Reset", false, false)], Of(StopwatchState.None));
        Assert.Equal([("Pause", true, true), ("Lap", true, false), ("Reset", true, false)], Of(StopwatchState.Start(T0)));
        Assert.Equal([("Resume", true, true), ("Lap", false, false), ("Reset", true, false)], Of(StopwatchState.Start(T0).Pause(Now)));
    }

    [Fact]
    public void S24107_the_title_bar_holds_two_buttons_the_lap_while_it_runs_and_reset_once_it_stands()
    {
        static string[] Held(StopwatchState state) => [.. Shown(state, Now).BarActions.Select(a => a.Name)];

        Assert.Equal(["Start", "Lap"], Held(StopwatchState.None));
        Assert.Equal(["Pause", "Lap"], Held(StopwatchState.Start(T0)));
        Assert.Equal(["Resume", "Reset"], Held(StopwatchState.Start(T0).Pause(Now)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S21559_running_paused_and_past_an_hour_the_card_stands_alike(bool hidden)
    {
        var hour = T0 + TimeSpan.FromHours(1.03);
        var (state, fresh) = (Lapped(Laps), StopwatchState.Start(T0));
        var moves = TimerWalk.Moves(hidden, ("running", Shown(state, Now)), ("paused", Shown(state.Pause(Now), Now)), ("an hour", Shown(state, hour)), ("no laps", Shown(fresh, Now)), ("no laps, paused", Shown(fresh.Pause(Now), Now)));
        moves = [.. moves.Where(m => int.Parse(m[..m.IndexOf('x', StringComparison.Ordinal)], System.Globalization.CultureInfo.InvariantCulture) >= 60)];
        Assert.True(moves.Count == 0, $"{moves.Count}: {string.Join("; ", moves.Take(12))}");
    }

    [Fact]
    public void S21558_every_state_is_whole_at_every_size_and_a_larger_card_never_says_less()
    {
        var (fresh, lapped, ten) = (StopwatchState.Start(T0), Lapped(Laps), T0 + TimeSpan.FromHours(10.4));
        foreach (var shown in new[] { Shown(StopwatchState.None, T0), Shown(fresh, Now), Shown(lapped, Now), Shown(lapped.Pause(Now), Now), Shown(lapped.Pause(ten), ten) })
        {
            var faults = TimerWalk.Faults(shown);
            Assert.True(faults.Count == 0, $"{shown.Figure}, {faults.Count}: {string.Join("; ", faults.Take(12))}");
        }
    }

    [Fact]
    public void S21555_it_has_no_style_and_no_menu_lines_and_its_title_is_the_users_to_change()
    {
        var menu = new WidgetMenuLines(() => { });
        ((IWidgetModule)new StopwatchModule()).MenuLines(menu, new StopwatchConfig());
        Assert.Empty(menu.Lines);
        Assert.Empty(menu.StyleLines);
        Assert.Equal("Rowing", ((StopwatchConfig)new StopwatchConfig { Head = new HeadConfig { Title = "Rowing" } }.Clone()).Head.Title);
    }
}
