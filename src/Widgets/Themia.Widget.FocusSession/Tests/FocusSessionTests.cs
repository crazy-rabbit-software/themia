using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.FocusSession.Tests;

/// <summary>[S-11305] [S-18706] The focus session as one item on the bases.</summary>
public sealed class FocusSessionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);

    private static FocusSnapshot Idle => new(FocusSessionState.Idle, ToggleReading.Pending, false, false);

    private static FocusSnapshot Running(bool quiet) => new(new FocusSessionState(Now.AddMinutes(-12), Now.AddMinutes(18)), quiet ? ToggleReading.Of(true) : ToggleReading.Pending, quiet, false);

    [Fact]
    public void S11305_a_session_of_an_hour_or_more_is_sized_for_its_hours()
    {
        Assert.Equal("88:88", FocusSessionLayout.Worst(new FocusSessionConfig { Minutes = 30 }).Value);
        Assert.Equal("8:88:88", FocusSessionLayout.Worst(new FocusSessionConfig { Minutes = 90 }).Value);
        var minutes = FocusSessionLayout.Sizing(new FocusSessionConfig { Minutes = 30 }, Locale.En);
        var hours = FocusSessionLayout.Sizing(new FocusSessionConfig { Minutes = 90 }, Locale.En);
        Assert.True(hours.Natural.Width >= minutes.Natural.Width);
        Assert.Equal(minutes.Natural.Height, hours.Natural.Height);
    }

    [Fact]
    public void S18706_each_style_is_its_bases_card_and_no_ring_setting_is_left()
    {
        Assert.Equal(FocusSessionStyle.Row, new FocusSessionConfig().Style);
        Assert.Equal(60, FocusSessionLayout.Sizing(new FocusSessionConfig(), Locale.En).Natural.Height);
        Assert.Equal(30, FocusSessionLayout.Sizing(new FocusSessionConfig { Style = FocusSessionStyle.Thin }, Locale.En).Natural.Height);
        Assert.Equal(new SizeDip(110, 130), FocusSessionLayout.Sizing(new FocusSessionConfig { Style = FocusSessionStyle.Tile }, Locale.En).Natural);
        Assert.Null(typeof(FocusSessionConfig).GetProperty("Ring"));
        Assert.Null(typeof(FocusSessionConfig).GetProperty("Size"));
        Assert.Equal(FocusSessionStyle.Gauge, ((FocusSessionConfig)new FocusSessionConfig { Style = FocusSessionStyle.Gauge }.Clone()).Style);
    }

    [Fact]
    public void S18706_its_one_control_is_start_or_end_session()
    {
        Assert.Equal("Start", Assert.Single(FocusSessionLayout.ControlsOf(Locale.En, false, () => { })).Name);
        Assert.Equal("End session", Assert.Single(FocusSessionLayout.ControlsOf(Locale.En, true, () => { })).Name);
    }

    [Fact]
    public void S18706_the_item_reads_the_status_the_time_left_and_the_sessions_progress()
    {
        var config = new FocusSessionConfig();
        var idle = FocusSessionLayout.Item(config, Idle, Now, Locale.En, []);
        Assert.Equal("Focus session", idle.Title);
        Assert.Equal("Turns on do not disturb", idle.Subtitle);
        Assert.Equal("30:00", idle.End!.Value);
        Assert.Equal(0, idle.Bar!.To);

        var running = FocusSessionLayout.Item(config, Running(quiet: true), Now, Locale.En, []);
        Assert.Equal("Do not disturb is on", running.Subtitle);
        Assert.Equal("18:00", running.End!.Value);
        Assert.Equal(0.4, running.Bar!.To, 6);
        Assert.Equal(0.4, FocusSessionLayout.Fill(config, Running(quiet: true), Now, Locale.En).Share!.Value, 6);
        Assert.Equal("A Windows focus session is on", FocusSessionLayout.Status(config, Idle with { WindowsFocus = true }, Locale.En));
    }
}
