using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.FocusSession.Tests;

/// <summary>[S-21570]..[S-21574] What the card says of a session: its end, do not disturb, Windows' own.</summary>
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
        Assert.Equal([$"Ends {Eleven}", "Until 11:00"], FocusSessionWords.Context(Locale.En, plan, TimeZoneInfo.Utc));
    }

    [Fact]
    public void S21571_at_rest_it_says_when_it_would_end()
    {
        var end = LocaleFormat.Time(Locale.En, Now.AddMinutes(30).DateTime);
        Assert.Equal([$"Would end {end}", "Until 11:12"], FocusSessionWords.Context(Locale.En, Idle(), TimeZoneInfo.Utc));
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
        Assert.Equal($"Ends {Eleven}", FocusSessionWords.Context(Locale.En, Running(ToggleReading.Of(false)), TimeZoneInfo.Utc)[0]);
    }

    [Fact]
    public void S21574_windows_own_session_has_its_sentence_and_no_time_and_themias_goes_first()
    {
        var plan = Idle(windows: true);
        Assert.True(plan.ByWindows);
        Assert.Equal(["A Windows focus session is on", "On in Windows"], FocusSessionWords.Context(Locale.En, plan, TimeZoneInfo.Utc));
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
