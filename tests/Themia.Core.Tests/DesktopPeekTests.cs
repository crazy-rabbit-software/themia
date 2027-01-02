using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-25085]..[S-25089] The desktop called up over the open windows.</summary>
public sealed class DesktopPeekTests
{
    private const nint Word = 11;
    private const nint Browser = 12;
    private const nint Surface = 1;

    private static DesktopPeek Up(bool byKey = true, nint before = Word)
    {
        var peek = new DesktopPeek();
        peek.Begin(before, byKey, now: 1000);
        return peek;
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(DesktopPeek.HoldMs - 1, false)]
    [InlineData(DesktopPeek.HoldMs, true)]
    [InlineData(60_000, true)]
    public void S25086_a_short_press_leaves_it_up_and_a_held_key_takes_it_away_when_let_go(long held, bool ends)
    {
        var peek = Up();
        Assert.True(peek.KeyDown);
        Assert.Equal(ends, peek.LetGo(1000 + held));
        Assert.False(peek.KeyDown);

        // Only the press that called it up counts: nothing is held any more.
        Assert.False(peek.LetGo(1000 + held + 60_000));
    }

    [Fact]
    public void S25086_called_up_from_the_menu_no_key_is_held()
    {
        var peek = Up(byKey: false, before: 0);
        Assert.False(peek.LetGo(1_000_000));
        Assert.True(peek.Up);
    }

    [Fact]
    public void S25088_an_apps_window_or_windows_desktop_in_front_ends_it_and_the_taskbar_start_and_our_own_do_not()
    {
        var peek = Up();
        Assert.False(peek.Front(Surface, PeekFront.Own));
        Assert.False(peek.Front(30, PeekFront.Shell));
        Assert.False(peek.Front(0, PeekFront.Nobody));
        Assert.True(peek.Front(Browser, PeekFront.Other));
    }

    [Fact]
    public void S25088_the_window_before_ends_it_only_once_it_had_lost_the_keyboard()
    {
        var peek = Up();

        // Windows refused the keyboard: Word is still in front, and the desktop stays up over it.
        Assert.False(peek.Front(Word, PeekFront.Other));
        Assert.True(Up().Front(Browser, PeekFront.Other));

        // It had it, and the user went back to Word by the taskbar or Alt+Tab.
        Assert.False(peek.Front(Surface, PeekFront.Own));
        Assert.False(peek.Front(30, PeekFront.Shell));
        Assert.True(peek.Front(Word, PeekFront.Other));
    }

    [Fact]
    public void S25088_nothing_in_front_matters_while_it_is_not_up()
    {
        var peek = Up();
        peek.End();
        Assert.Equal((false, false, (nint)0), (peek.Up, peek.KeyDown, peek.Before));
        Assert.False(peek.Front(Browser, PeekFront.Other));
        Assert.False(peek.LetGo(1_000_000));
    }

    [Fact]
    public void S25088_the_keyboard_goes_back_unless_another_window_has_it_or_is_about_to()
        => Assert.Equal(
            [PeekEnd.Key, PeekEnd.Escape, PeekEnd.Beside, PeekEnd.Menu, PeekEnd.System],
            Enum.GetValues<PeekEnd>().Where(DesktopPeek.GivesBack));

    [Fact]
    public void S25086_every_key_is_registered_as_it_is_written_and_off_takes_none()
    {
        Assert.Equal(PeekKey.WinShiftW, new AppPreferences().PeekKey);
        Assert.Null(PeekKeys.Binding(PeekKey.Off));
        Assert.Null(PeekKeys.Chord(PeekKey.Off));

        string Said(PeekKey key) => PeekKeys.Binding(key) is { Hotkey: ShellHotkey.Peek } b ? $"{b.Keys} {b.Modifiers & ~HotkeyModifiers.NoRepeat} {b.VirtualKey:X}" : "none";
        Assert.Equal("Win+Shift+W Shift, Win 57", Said(PeekKey.WinShiftW));
        Assert.Equal("Win+Shift+D Shift, Win 44", Said(PeekKey.WinShiftD));
        Assert.Equal("Win+Ctrl+W Control, Win 57", Said(PeekKey.WinCtrlW));
        Assert.Equal("Win+F9 Win 78", Said(PeekKey.WinF9));
        Assert.Equal("Ctrl+Alt+D Alt, Control 44", Said(PeekKey.CtrlAltD));
        Assert.Equal("Win+Umschalt+W", KeyChordText.Format(PeekKeys.Chord(PeekKey.WinShiftW)!.Value, Locale.De));

        var all = Enum.GetValues<PeekKey>().Where(k => k != PeekKey.Off).Select(k => PeekKeys.Binding(k)!.Value).ToList();
        Assert.All(all, b => Assert.True(b.Modifiers.HasFlag(HotkeyModifiers.NoRepeat)));
        Assert.Equal(all.Count, all.Concat(ShellHotkeys.All).Select(b => (b.Modifiers, b.VirtualKey)).Distinct().Count() - ShellHotkeys.All.Count);
    }

    [Fact]
    public void S25086_a_key_that_names_none_is_the_default_again_and_an_import_says_the_change()
    {
        var preferences = new AppPreferences { PeekKey = (PeekKey)99 };
        Assert.Single(preferences.Repair());
        Assert.Equal(PeekKey.WinShiftW, preferences.PeekKey);

        var incoming = AppState.CreateDefault();
        incoming.Preferences.PeekKey = PeekKey.Off;
        Assert.Contains(SettingsTransfer.Compare(Locale.En, AppState.CreateDefault(), incoming),
            line => line.Contains("Show the desktop over windows", StringComparison.Ordinal) && line.Contains("Win+Shift+W", StringComparison.Ordinal) && line.Contains("Off", StringComparison.Ordinal));
    }

    [Fact]
    public void S25085_the_desktops_menu_shows_it_over_the_windows_or_puts_it_back()
    {
        var rest = DesktopBackground.Menu(new DesktopBackgroundFacts(false, false)).Select(l => l.Command).ToList();
        var up = DesktopBackground.Menu(new DesktopBackgroundFacts(false, false, Peeking: true)).Select(l => l.Command).ToList();

        Assert.Equal(DesktopMenuCommand.EditMode, rest[rest.IndexOf(DesktopMenuCommand.Peek) + 1]);
        Assert.Equal(rest.Select(c => c == DesktopMenuCommand.Peek ? DesktopMenuCommand.EndPeek : c), up);
    }

    // ---- [S-25087] where the surfaces go ---------------------------------------------------------

    private static readonly DeviceRect Work = new(0, 0, 1920, 1080);

    private static PeekWindow Bar(double top, double height, bool topmost = true) => new(new DeviceRect(0, top, 1920, height), topmost, Taskbar: true);

    private static PeekWindow App(bool topmost = true) => new(Work, topmost, Taskbar: false);

    [Fact]
    public void S25087_the_surface_goes_over_everything_but_under_a_taskbar_that_hides_itself_on_its_display()
    {
        Assert.Equal(-1, ZOrderPolicy.PeekUnder(Work, []));
        Assert.Equal(-1, ZOrderPolicy.PeekUnder(Work, [App(), App()]));

        // It hides itself: two rows of pixels at the edge, which must stay over the surface to be found.
        Assert.Equal(1, ZOrderPolicy.PeekUnder(Work, [App(), Bar(1078, 48), App()]));

        // It has its own strip, outside the work area, or it is another display's.
        Assert.Equal(-1, ZOrderPolicy.PeekUnder(Work with { Height = 1032 }, [Bar(1032, 48)]));
        Assert.Equal(-1, ZOrderPolicy.PeekUnder(Work, [Bar(1078, 48) with { Rect = new DeviceRect(1920, 1078, 1920, 48) }]));
    }

    [Fact]
    public void S25087_a_taskbar_out_of_the_always_on_top_band_never_takes_the_surface_down_with_it()
        => Assert.Equal(-1, ZOrderPolicy.PeekUnder(Work, [App(), Bar(1078, 48, topmost: false)]));
}
