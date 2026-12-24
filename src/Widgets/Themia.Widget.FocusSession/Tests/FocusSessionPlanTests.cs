using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.FocusSession.Tests;

/// <summary>[S-21570]..[S-21574] What the card says of a session: its end, do not disturb, the strip, Windows' own.</summary>
public sealed class FocusSessionPlanTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 23, 10, 30, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset Now = Start.AddMinutes(12).AddSeconds(18);

    private static readonly string Eleven = LocaleFormat.Time(Locale.En, Start.AddMinutes(30).DateTime);

    private static FocusSessionPlan Running(ToggleReading quiet, bool wants = true, int minutes = 30)
        => FocusSessionPlan.Of(new FocusSessionConfig { Minutes = 90 }, new FocusSnapshot(new FocusSessionState(Start, Start.AddMinutes(minutes)), quiet, wants, false), Now);

    private static FocusSessionPlan Idle(bool quiet = true, bool? windows = false, int minutes = 30)
        => FocusSessionPlan.Of(new FocusSessionConfig { Minutes = minutes, DoNotDisturb = quiet }, new FocusSnapshot(FocusSessionState.Idle, ToggleReading.Pending, false, windows), Now);

    [Fact]
    public void S21571_running_it_says_its_end_and_its_length_is_its_own_not_the_cards()
    {
        var plan = Running(ToggleReading.Of(true));
        Assert.Equal(TimeSpan.FromMinutes(30), plan.Length);
        Assert.Equal(new TimeSpan(0, 17, 42), plan.Left);
        Assert.Equal([$"Until {Eleven}, do not disturb on", $"Until {Eleven}", $"to {Eleven}"], FocusSessionWords.Context(Locale.En, plan, TimeZoneInfo.Utc));
        Assert.Equal([("Ends", Eleven), ("Do not disturb", "On")], FocusSessionWords.Facts(Locale.En, plan, TimeZoneInfo.Utc));
    }

    [Fact]
    public void S21571_at_rest_it_says_when_it_would_end()
    {
        var end = LocaleFormat.Time(Locale.En, Now.AddMinutes(30).DateTime);
        Assert.Equal([$"Would end {end}", $"to {end}"], FocusSessionWords.Context(Locale.En, Idle(), TimeZoneInfo.Utc));
        Assert.Equal([("Would end", end), ("Do not disturb", "Turns on")], FocusSessionWords.Facts(Locale.En, Idle(), TimeZoneInfo.Utc));
    }

    [Fact]
    public void S21572_do_not_disturb_is_what_windows_says_it_is()
    {
        Assert.Equal(FocusQuiet.On, Running(ToggleReading.Of(true)).Quiet);
        Assert.Equal(FocusQuiet.Off, Running(ToggleReading.Of(false)).Quiet);
        Assert.Equal(FocusQuiet.TurnsOn, Running(ToggleReading.Pending).Quiet);
        Assert.Equal(FocusQuiet.Refused, Running(ToggleReading.Blocked(ToggleBlock.NoSwitch)).Quiet);
        Assert.Equal(FocusQuiet.Unchanged, Running(ToggleReading.Pending, wants: false).Quiet);

        // Refused, it says so before the end; the person switching it off is no fault of anything.
        Assert.Equal([$"Until {Eleven}, not muted", "Not muted"], FocusSessionWords.Context(Locale.En, Running(ToggleReading.Blocked(ToggleBlock.NoSwitch)), TimeZoneInfo.Utc));
        Assert.Equal($"Until {Eleven}", FocusSessionWords.Context(Locale.En, Running(ToggleReading.Of(false)), TimeZoneInfo.Utc)[0]);
    }

    [Theory]
    [InlineData(5, 1, 5)]
    [InlineData(60, 12, 5)]
    [InlineData(65, 7, 10)]
    [InlineData(120, 12, 10)]
    [InlineData(125, 5, 30)]
    [InlineData(240, 8, 30)]
    public void S21573_blocks_of_five_ten_above_an_hour_thirty_above_two(int minutes, int blocks, int each)
    {
        var plan = Idle(minutes: minutes);
        Assert.Equal(TimeSpan.FromMinutes(each), plan.Block);
        Assert.Equal(blocks, plan.Blocks().Count);
        Assert.Equal(1, plan.Blocks().Sum(b => b.Share), 9);
        Assert.All(plan.Blocks(), b => Assert.Equal((0, false), (b.Fill, b.Now)));
    }

    [Fact]
    public void S21573_the_blocks_gone_are_full_the_current_by_its_part()
    {
        var blocks = Running(ToggleReading.Of(true)).Blocks();
        Assert.Equal([1, 1, 0.46, 0, 0, 0], blocks.Select(b => Math.Round(b.Fill, 6)));
        Assert.Equal(2, Assert.Single(blocks.Select((b, i) => (b.Now, i)), b => b.Now).i);
    }

    private static string[] Ways(int minutes, double width) => [.. Running(ToggleReading.Of(true), minutes: minutes).Edges(Locale.En, TimeZoneInfo.Utc, width).Select(way => string.Join(' ', way))];

    [Fact]
    public void S21573_a_time_at_every_second_edge_at_every_one_from_370_on_and_the_two_ends_last()
    {
        Assert.Equal(["10:30 10:40 10:50 11:00", "10:30 10:45 11:00", "10:30 11:00"], Ways(30, 276));
        Assert.Equal("10:30 10:35 10:40 10:45 10:50 10:55 11:00", Ways(30, 376)[0]);
    }

    [Fact]
    public void S21573_an_odd_count_names_every_edge_and_a_length_the_blocks_do_not_divide_its_ends()
    {
        Assert.Equal(["10:30 10:35 10:40 10:45 10:50 10:55", "10:30 10:55"], Ways(25, 276));
        Assert.Equal(["10:30 11:35"], Ways(65, 776));
        Assert.Equal(["10:30 10:35"], Ways(5, 776));
    }

    [Fact]
    public void S21574_windows_own_session_has_its_sentence_and_no_time_and_themias_goes_first()
    {
        var plan = Idle(windows: true);
        Assert.True(plan.ByWindows);
        Assert.Equal(["A Windows focus session is on"], FocusSessionWords.Context(Locale.En, plan, TimeZoneInfo.Utc));
        Assert.Empty(FocusSessionWords.Facts(Locale.En, plan, TimeZoneInfo.Utc));
        Assert.False(Idle(windows: null).ByWindows);
        Assert.False(FocusSessionPlan.Of(new FocusSessionConfig(), new FocusSnapshot(new FocusSessionState(Start, Start.AddMinutes(30)), ToggleReading.Pending, false, true), Now).ByWindows);
    }

    [Fact]
    public void S21575_it_ticks_by_the_second_only_while_it_runs()
    {
        Assert.Equal(TimeSpan.FromSeconds(1), Running(ToggleReading.Of(true)).Pace);
        Assert.Equal(TimeSpan.FromMinutes(1), Idle().Pace);
        Assert.Null((Idle() with { ByWindows = true }).Pace);
    }
}
