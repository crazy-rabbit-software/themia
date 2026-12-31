using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// Desktop integration and suspend (WP3, [S-920..S-939]): game mode's decision, the desktop-icons
/// switch, autostart for both registrations, and the click clean-up rules.
/// </summary>
public sealed class DesktopIntegrationTests
{
    /// <summary>Two displays side by side, the second of another size.</summary>
    private static readonly DeviceRect Left = new(0, 0, 2560, 1440), Right = new(2560, 0, 1920, 1080);

    private static readonly DeviceRect LeftWork = Left with { Height = 1392 };

    /// <summary>The desktop window, over every display and under everything at rest.</summary>
    private static readonly ScreenWindow Desktop = new(new DeviceRect(0, 0, 4480, 1440)) { DesktopLayer = true };

    /// <summary>An app covering a display: a game (exclusive or borderless), a browser's video, a slide show.</summary>
    private static ScreenWindow Full(DeviceRect display) => new(display);

    private static bool Covered(DeviceRect display, params ScreenWindow[] topDown) => GameMode.AppOver(display, topDown) >= 0;

    // ---- Game mode -------------------------------------------------------------------------

    [Fact]
    public void S920_a_full_screen_app_pauses_the_display_it_covers()
    {
        Assert.True(Covered(Left, Full(Left), Desktop));
        Assert.Equal(1, GameMode.AppOver(Left, [new ScreenWindow(new DeviceRect(10, 10, 400, 300)), Full(Left), Desktop]));

        // A few pixels past the edges, as some borderless games go.
        Assert.True(Covered(Left, new ScreenWindow(new DeviceRect(-1, -1, 2562, 1442)), Desktop));
    }

    [Fact]
    public void S24871_issue_120_a_screenshot_tools_picker_over_the_display_pauses_nothing()
    {
        Assert.False(Covered(Left, Full(Left) with { Capture = true }, Desktop));

        // A game under it goes on covering the display.
        Assert.True(Covered(Left, Full(Left) with { Capture = true }, Full(Left), Desktop));

        Assert.True(GameMode.IsCaptureProgram(@"C:\Program Files\WindowsApps\Microsoft.ScreenSketch_11\SnippingTool\snippingtool.exe"));
        Assert.True(GameMode.IsCaptureProgram("ShareX.exe"));
        Assert.False(GameMode.IsCaptureProgram(@"C:\ShareX.exe\game.exe"));
        Assert.False(GameMode.IsCaptureProgram(null));
    }

    [Fact]
    public void S23640_a_video_on_one_display_leaves_the_widgets_on_the_other_running()
    {
        // It was one answer for every display: a film on the right one took the widgets off the left one.
        ScreenWindow[] windows = [Full(Right), Desktop];
        Assert.True(Covered(Right, windows));
        Assert.False(Covered(Left, windows));
    }

    [Fact]
    public void S23640_working_on_another_display_does_not_end_the_pause_under_the_video()
    {
        // The regression: judged by the window in front, a click on the left display's editor brought every widget back
        // under the film still playing on the right one.
        ScreenWindow[] windows = [new(LeftWork), Full(Right), Desktop];
        Assert.True(Covered(Right, windows));
        Assert.False(Covered(Left, windows));

        // One of Themia's own surfaces clicked on the left display: the same.
        Assert.True(Covered(Right, [new ScreenWindow(Left) { Own = true }, Full(Right), Desktop]));
    }

    [Fact]
    public void S23640_one_window_over_every_display_pauses_them_all()
    {
        ScreenWindow[] windows = [Full(new DeviceRect(0, 0, 4480, 1440)), Desktop];
        Assert.True(Covered(Left, windows));
        Assert.True(Covered(Right, windows));
    }

    [Fact]
    public void S920_a_maximised_window_or_an_ordinary_one_pauses_nothing()
    {
        Assert.False(Covered(Left, new ScreenWindow(LeftWork), Desktop));

        // Where no taskbar holds a strip, a maximised window covers the whole display.
        Assert.False(Covered(Left, Full(Left) with { MaximizedWithCaption = true }, Desktop));
    }

    [Fact]
    public void S920_a_minimised_or_cloaked_app_covers_nothing()
        => Assert.False(Covered(Left, Full(Left) with { Hidden = true }, Desktop));

    [Fact]
    public void S920_the_desktop_the_shell_and_an_overlay_are_no_apps()
    {
        Assert.False(Covered(Left, Desktop));
        Assert.False(Covered(Left, Full(Left) with { Shell = true }, Desktop));
        Assert.False(Covered(Left, Full(Left) with { Overlay = true }, Desktop));
    }

    [Fact]
    public void S922_themias_own_surface_over_its_display_pauses_nothing()
        => Assert.False(Covered(Left, Full(Left) with { Own = true }, Desktop));

    [Fact]
    public void S924_start_alt_tab_and_windows_over_a_game_keep_the_pause()
    {
        Assert.True(Covered(Left, Full(Left) with { Shell = true }, Full(Left), Desktop));
        Assert.True(Covered(Left, new ScreenWindow(LeftWork), Full(Left), Desktop));
    }

    [Fact]
    public void S926_show_desktop_over_a_game_ends_the_pause()
        => Assert.False(Covered(Left, Desktop, Full(Left)));

    [Fact]
    public void S24261_a_paused_display_says_so_only_where_its_desktop_is_in_sight()
    {
        Assert.Equal(PauseSign.None, GameMode.Sign(presenting: false, covered: true, seeThrough: false));
        Assert.Equal(PauseSign.None, GameMode.Sign(presenting: true, covered: true, seeThrough: false));
        Assert.Equal(PauseSign.FullScreen, GameMode.Sign(presenting: false, covered: true, seeThrough: true));
        Assert.Equal(PauseSign.Presenting, GameMode.Sign(presenting: true, covered: false, seeThrough: false));
        Assert.Equal(PauseSign.None, GameMode.Sign(presenting: false, covered: false, seeThrough: false));
    }

    [Fact]
    public void S921_S925_the_switch_decides_first_and_presentation_settings_pause_every_display()
    {
        Assert.False(GameMode.Paused(enabled: false, presenting: true, covered: true));
        Assert.True(GameMode.Paused(enabled: true, presenting: false, covered: true));
        Assert.True(GameMode.Paused(enabled: true, presenting: true, covered: false));
        Assert.False(GameMode.Paused(enabled: true, presenting: false, covered: false));
    }

    [Theory]
    [InlineData(UserNotificationState.PresentationMode, false, true)]
    [InlineData(UserNotificationState.Busy, true, false)]
    [InlineData(UserNotificationState.RunningD3DFullScreen, true, false)]
    [InlineData(UserNotificationState.AcceptsNotifications, true, false)]
    [InlineData(UserNotificationState.Unknown, true, false)]
    [InlineData(UserNotificationState.NotPresent, true, true)]
    [InlineData(UserNotificationState.NotPresent, false, false)]
    public void S923_S925_presenting_is_the_presentation_settings_alone_and_the_lock_screen_holds_it(UserNotificationState state, bool before, bool presenting)
        => Assert.Equal(presenting, GameMode.Presenting(state, before));

    [Fact]
    public void S23642_the_window_on_top_of_each_display_is_the_one_listened_to()
    {
        ScreenWindow[] windows = [Full(Left) with { Shell = true }, new(new DeviceRect(100, 100, 800, 600)), new(LeftWork), new(new DeviceRect(2600, 50, 500, 500)), Desktop];
        Assert.Equal(1, GameMode.FrontApp(Left, windows));
        Assert.Equal(3, GameMode.FrontApp(Right, windows));
        Assert.Equal(0, GameMode.FrontApp(Right, [Desktop, windows[3]]));
    }

    [Theory]
    [InlineData(0, UserNotificationState.Unknown)]
    [InlineData(1, UserNotificationState.NotPresent)]
    [InlineData(3, UserNotificationState.RunningD3DFullScreen)]
    [InlineData(7, UserNotificationState.App)]
    [InlineData(8, UserNotificationState.Unknown)]
    [InlineData(-1, UserNotificationState.Unknown)]
    public void S923_raw_states_outside_the_known_set_read_as_unknown(int raw, UserNotificationState expected)
        => Assert.Equal(expected, GameMode.FromRaw(raw));

    [Fact]
    public void S20083_each_pause_is_written_once_when_it_begins_and_once_when_it_ends()
    {
        var lines = new List<string>();
        var log = new PauseLog(lines.Add);

        log.Ended(PauseReason.FullScreen, "never began");
        log.Began(PauseReason.FullScreen, "Busy");
        log.Began(PauseReason.FullScreen, "Busy again");
        log.Began(PauseReason.Cloaked, "left", "a");
        log.Began(PauseReason.Cloaked, "right", "b");
        log.Ended(PauseReason.Cloaked, "left back", "a");
        log.Ended(PauseReason.FullScreen, "free");
        log.Ended(PauseReason.FullScreen, "free again");

        Assert.Equal(
        [
            "pause began: FullScreen: Busy",
            "pause began: Cloaked: left",
            "pause began: Cloaked: right",
            "pause ended: Cloaked: left back",
            "pause ended: FullScreen: free",
        ], lines);
    }

    // ---- Desktop icons ---------------------------------------------------------------------

    [Fact]
    public void S5503_a_held_list_shown_again_is_hidden_again_until_the_cap()
    {
        Assert.True(DesktopIconRules.Rehide(holding: true, shown: true, rehidesSoFar: 0));
        Assert.True(DesktopIconRules.Rehide(holding: true, shown: true, rehidesSoFar: DesktopIconRules.MaxRehides - 1));

        // [S-5575] Explorer (or a third party) keeps showing it: Themia stops rather than fight in a loop.
        Assert.False(DesktopIconRules.Rehide(holding: true, shown: true, rehidesSoFar: DesktopIconRules.MaxRehides));

        // A hide event, an unreadable list or a released hold is never answered with a hide.
        Assert.False(DesktopIconRules.Rehide(holding: true, shown: false, rehidesSoFar: 0));
        Assert.False(DesktopIconRules.Rehide(holding: true, shown: null, rehidesSoFar: 0));
        Assert.False(DesktopIconRules.Rehide(holding: false, shown: true, rehidesSoFar: 0));
    }

    [Fact]
    public void S5577_a_press_on_the_desktop_hides_a_held_list_found_shown()
    {
        Assert.True(DesktopIconRules.HideOnReturn(holding: true, shown: true));

        // A hidden list, an unreadable one and a released hold are left alone.
        Assert.False(DesktopIconRules.HideOnReturn(holding: true, shown: false));
        Assert.False(DesktopIconRules.HideOnReturn(holding: true, shown: null));
        Assert.False(DesktopIconRules.HideOnReturn(holding: false, shown: true));
    }

    [Theory]
    [InlineData(null, null, false)]
    [InlineData(0, null, false)]
    [InlineData(1, null, true)]
    [InlineData(0, 1, true)]
    [InlineData(null, 0, false)]
    public void S5504_windows_own_setting_is_hideicons_or_the_nodesktop_policy(int? hideIcons, int? noDesktop, bool hides)
        => Assert.Equal(hides, DesktopIconRules.WindowsHides(hideIcons, noDesktop));

    [Fact]
    public void S5504_restore_shows_only_a_hidden_list_that_windows_itself_shows()
    {
        Assert.True(DesktopIconRules.Restore(shown: false, windowsHides: false));

        // The user hid the icons in Windows: a restore never shows them.
        Assert.False(DesktopIconRules.Restore(shown: false, windowsHides: true));

        // Already shown, or no list to read: nothing to do.
        Assert.False(DesktopIconRules.Restore(shown: true, windowsHides: false));
        Assert.False(DesktopIconRules.Restore(shown: null, windowsHides: false));
    }

    // Regression: the state was read with IsWindowVisible, which is false whenever an ancestor of
    // the list is hidden. Only the list's own bit counts.
    [Theory]
    [InlineData(0x56003A40u, true)]   // the list as read on a live desktop with icons shown
    [InlineData(0x46003A40u, false)]  // the same list, hidden by "Show desktop icons" off
    [InlineData(0x10000000u, true)]
    [InlineData(0u, false)]
    public void S5503_the_state_is_the_icon_lists_own_visible_bit(uint style, bool shown)
        => Assert.Equal(shown, DesktopIconRules.IsShown(style));

    [Fact]
    public void S5503_the_view_under_progman_wins_over_one_under_a_workerw()
    {
        var found = new[]
        {
            new DesktopViewCandidate(UnderProgman: false, OwnedByShell: true, HasList: true),
            new DesktopViewCandidate(UnderProgman: true, OwnedByShell: true, HasList: true),
        };

        Assert.Equal(1, DesktopIconRules.ChooseView(found));
    }

    [Fact]
    public void S5503_a_workerw_view_is_used_when_progman_has_none()
    {
        var found = new[]
        {
            new DesktopViewCandidate(UnderProgman: false, OwnedByShell: true, HasList: true),
            new DesktopViewCandidate(UnderProgman: false, OwnedByShell: true, HasList: true),
        };

        Assert.Equal(0, DesktopIconRules.ChooseView(found));
    }

    [Fact]
    public void S5503_a_view_of_another_process_or_without_its_list_is_never_explorers_desktop()
    {
        Assert.Equal(-1, DesktopIconRules.ChooseView([]));
        Assert.Equal(-1, DesktopIconRules.ChooseView([new DesktopViewCandidate(UnderProgman: true, OwnedByShell: false, HasList: true)]));
        Assert.Equal(-1, DesktopIconRules.ChooseView([new DesktopViewCandidate(UnderProgman: true, OwnedByShell: true, HasList: false)]));
        Assert.Equal(1, DesktopIconRules.ChooseView(
        [
            new DesktopViewCandidate(UnderProgman: true, OwnedByShell: false, HasList: true),
            new DesktopViewCandidate(UnderProgman: false, OwnedByShell: true, HasList: true),
        ]));
    }

    // ---- Autostart -------------------------------------------------------------------------

    private const string Exe = @"C:\Program Files\Themia\Themia.exe";

    [Fact]
    public void S933_the_mechanism_follows_package_identity()
    {
        Assert.Equal(AutostartMechanism.StartupTask, AutostartRules.MechanismFor(packaged: true));
        Assert.Equal(AutostartMechanism.RunKey, AutostartRules.MechanismFor(packaged: false));
    }

    [Fact]
    public void S934_the_run_command_quotes_the_path_and_carries_the_flag()
    {
        var command = AutostartRules.RunCommand(Exe);
        Assert.Equal("\"C:\\Program Files\\Themia\\Themia.exe\" --autostart", command);
        Assert.True(AutostartRules.LaunchesThis(command, Exe));
    }

    [Theory]
    [InlineData("\"C:\\Program Files\\Themia\\Themia.exe\"", true)]
    [InlineData("\"c:\\program files\\themia\\THEMIA.EXE\" --autostart", true)]
    [InlineData("\"D:\\Old\\Themia.exe\" --autostart", false)]
    [InlineData("C:\\Program Files\\Themia\\Themia.exe", false)]
    [InlineData("\"C:\\Program Files\\Themia\\Themia.exe", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void S936_a_run_value_counts_only_when_it_launches_this_executable(string? command, bool expected)
        => Assert.Equal(expected, AutostartRules.LaunchesThis(command, Exe));

    [Fact]
    public void S936_an_unquoted_path_without_spaces_still_counts()
        => Assert.True(AutostartRules.LaunchesThis(@"C:\Apps\Themia.exe --autostart", @"C:\Apps\Themia.exe"));

    [Theory]
    [InlineData(null, true)]
    [InlineData(new byte[0], true)]
    [InlineData(new byte[] { 0x02, 0, 0, 0 }, true)]
    [InlineData(new byte[] { 0x06, 0, 0, 0 }, true)]
    [InlineData(new byte[] { 0x03, 0x1A, 0x2B }, false)]
    [InlineData(new byte[] { 0x07, 0 }, false)]
    public void S936_windows_startup_switch_is_the_low_bit_of_the_first_byte(byte[]? record, bool approved)
        => Assert.Equal(approved, AutostartRules.StartupApproved(record));

    [Fact]
    public void S936_enabled_means_it_will_actually_run()
    {
        Assert.Equal(AutostartState.On, AutostartRules.FromRunKey(launchesThis: true, approved: true));
        Assert.Equal(AutostartState.TurnedOffInWindows, AutostartRules.FromRunKey(launchesThis: true, approved: false));
        Assert.Equal(AutostartState.Off, AutostartRules.FromRunKey(launchesThis: false, approved: true));
        Assert.False(new AutostartStatus(AutostartState.TurnedOffInWindows).WillStart);
    }

    [Theory]
    [InlineData(0, AutostartState.Off, false)]
    [InlineData(1, AutostartState.TurnedOffInWindows, false)]
    [InlineData(2, AutostartState.On, true)]
    [InlineData(3, AutostartState.OffByPolicy, false)]
    [InlineData(4, AutostartState.OnByPolicy, true)]
    [InlineData(9, AutostartState.Unknown, false)]
    public void S937_startup_task_states_map_to_what_will_happen(int raw, AutostartState state, bool willStart)
    {
        Assert.Equal(state, AutostartRules.FromStartupTask(raw));
        Assert.Equal(willStart, new AutostartStatus(state).WillStart);
    }

    [Fact]
    public void S937_policy_states_are_locked()
    {
        Assert.True(new AutostartStatus(AutostartState.OffByPolicy).IsLocked);
        Assert.True(new AutostartStatus(AutostartState.OnByPolicy).IsLocked);
        Assert.False(new AutostartStatus(AutostartState.TurnedOffInWindows).IsLocked);
    }

    [Fact]
    public void S935_a_change_that_took_has_no_problem()
    {
        Assert.Equal(AutostartProblem.None, AutostartRules.Outcome(true, AutostartState.On).Problem);
        Assert.Equal(AutostartProblem.None, AutostartRules.Outcome(false, AutostartState.Off).Problem);
        Assert.Equal(AutostartProblem.None, AutostartRules.Outcome(false, AutostartState.TurnedOffInWindows).Problem);
    }

    [Theory]
    [InlineData(true, AutostartState.TurnedOffInWindows, AutostartProblem.TurnedOffInWindows)]
    [InlineData(true, AutostartState.OffByPolicy, AutostartProblem.Policy)]
    [InlineData(false, AutostartState.OnByPolicy, AutostartProblem.Policy)]
    [InlineData(true, AutostartState.Off, AutostartProblem.Failed)]
    [InlineData(true, AutostartState.Unknown, AutostartProblem.Failed)]
    public void S935_a_change_that_did_not_take_says_why(bool wanted, AutostartState reached, AutostartProblem problem)
    {
        var outcome = AutostartRules.Outcome(wanted, reached, "detail");
        Assert.Equal(problem, outcome.Problem);
        Assert.Equal("detail", outcome.Detail);
        Assert.False(string.IsNullOrWhiteSpace(AutostartRules.Advice(Locale.En, outcome.Problem)));
    }

    [Fact]
    public void S935_no_problem_no_advice() => Assert.Null(AutostartRules.Advice(Locale.En, AutostartProblem.None));

    [Fact]
    public void S934_launch_source_from_the_flag_or_the_activation()
    {
        Assert.Equal(LaunchSource.Autostart, AutostartRules.SourceOf([Exe, "--autostart"], startupTaskActivation: false));
        Assert.Equal(LaunchSource.Autostart, AutostartRules.SourceOf([Exe, "--AUTOSTART"], startupTaskActivation: false));
        Assert.Equal(LaunchSource.Autostart, AutostartRules.SourceOf([Exe], startupTaskActivation: true));
        Assert.Equal(LaunchSource.Manual, AutostartRules.SourceOf([Exe], startupTaskActivation: false));

        // The executable's own path is never read as the flag.
        Assert.Equal(LaunchSource.Manual, AutostartRules.SourceOf(["--autostart"], startupTaskActivation: false));
    }

    // ---- Click clean-up --------------------------------------------------------------------

    [Theory]
    [InlineData("Windows.UI.Core.CoreWindow", @"C:\Windows\SystemApps\Microsoft.Windows.StartMenuExperienceHost_cw5n1h2txyewy\StartMenuExperienceHost.exe", true)]
    [InlineData("Windows.UI.Core.CoreWindow", @"C:\Windows\SystemApps\MicrosoftWindows.Client.CBS_cw5n1h2txyewy\SearchHost.exe", true)]
    [InlineData("Windows.UI.Core.CoreWindow", @"C:\Windows\SystemApps\Microsoft.Windows.Search_cw5n1h2txyewy\SearchApp.exe", true)]
    [InlineData("Windows.UI.Core.CoreWindow", @"C:\Program Files\WindowsApps\Microsoft.WindowsCalculator\CalculatorApp.exe", false)]
    [InlineData("Chrome_WidgetWin_1", @"C:\Windows\SystemApps\Microsoft.Windows.StartMenuExperienceHost_cw5n1h2txyewy\StartMenuExperienceHost.exe", false)]
    [InlineData("Windows.UI.Core.CoreWindow", null, false)]
    public void S938_only_start_and_search_get_escape(string windowClass, string? process, bool expected)
        => Assert.Equal(expected, ShellClickRules.IsStartOrSearch(windowClass, process));

    [Theory]
    [InlineData("#32768", null, true)]
    [InlineData("#32768", @"C:\Program Files\Some\app.exe", true)]
    [InlineData("Microsoft.UI.Content.PopupWindowSiteBridge", @"C:\Windows\explorer.exe", true)]
    [InlineData("Xaml_WindowedPopupClass", @"C:\WINDOWS\Explorer.EXE", true)]
    [InlineData("Microsoft.UI.Content.PopupWindowSiteBridge", @"C:\Program Files\Themia\Themia.exe", false)]
    [InlineData("tooltips_class32", @"C:\Windows\explorer.exe", false)]
    public void S938_a_shell_menu_is_classic_or_owned_by_explorer(string windowClass, string? owner, bool expected)
        => Assert.Equal(expected, ShellClickRules.IsShellMenu(windowClass, owner));

    [Theory]
    [InlineData("#32768", true)]
    [InlineData("Microsoft.UI.Content.PopupWindowSiteBridge", true)]
    [InlineData("Button", false)]
    [InlineData(null, false)]
    public void S938_menu_candidates_are_cheap_to_rule_out(string? windowClass, bool expected)
        => Assert.Equal(expected, ShellClickRules.IsMenuCandidate(windowClass));
}
