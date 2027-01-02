using Themia.Core.Model;

namespace Themia.Core.Shell;

/// <summary>[S-25086] What each <see cref="PeekKey"/> is pressed and registered with: the one table.</summary>
public static class PeekKeys
{
    /// <summary>
    /// The keys as they are written. None is in Microsoft's list of Windows' own shortcuts (read 2027-01-02) but Ctrl+Alt+D, which
    /// Magnifier takes only while it runs; F12 is left out because Windows keeps it for debuggers.
    /// </summary>
    public static KeyChord? Chord(PeekKey key) => key switch
    {
        PeekKey.WinShiftW => new(ChordModifiers.Win | ChordModifiers.Shift, ChordKey.W),
        PeekKey.WinShiftD => new(ChordModifiers.Win | ChordModifiers.Shift, ChordKey.D),
        PeekKey.WinCtrlW => new(ChordModifiers.Win | ChordModifiers.Ctrl, ChordKey.W),
        PeekKey.WinF9 => new(ChordModifiers.Win, ChordKey.F9),
        PeekKey.CtrlAltD => new(ChordModifiers.Ctrl | ChordModifiers.Alt, ChordKey.D),
        _ => null,
    };

    /// <summary>What <c>RegisterHotKey</c> is given for it; null for none.</summary>
    public static HotkeyBinding? Binding(PeekKey key)
    {
        if (Chord(key) is not { } chord)
        {
            return null;
        }

        var modifiers = HotkeyModifiers.NoRepeat;
        foreach (var (from, to) in new[]
        {
            (ChordModifiers.Win, HotkeyModifiers.Win), (ChordModifiers.Ctrl, HotkeyModifiers.Control),
            (ChordModifiers.Alt, HotkeyModifiers.Alt), (ChordModifiers.Shift, HotkeyModifiers.Shift),
        })
        {
            modifiers |= chord.Modifiers.HasFlag(from) ? to : HotkeyModifiers.None;
        }

        // VK_A.. are the letters' own codes, VK_F1 is 0x70.
        var code = chord.Key >= ChordKey.F1 ? 0x70u + (uint)(chord.Key - ChordKey.F1) : 'A' + (uint)chord.Key;
        return new HotkeyBinding(ShellHotkey.Peek, modifiers, code, KeyChordText.Format(chord, Localization.Locale.En));
    }
}

/// <summary>[S-25088] Whose window is in front while the desktop is up.</summary>
public enum PeekFront
{
    /// <summary>None, as in the moment between two.</summary>
    Nobody = 0,

    /// <summary>One of Themia's: a surface, its menu, a question it asks.</summary>
    Own = 1,

    /// <summary>The shell's, over everything: the taskbar, Start, Search, Alt+Tab.</summary>
    Shell = 2,

    /// <summary>An app's, or the desktop Windows shows (Win+D).</summary>
    Other = 3,
}

/// <summary>[S-25088] Why the desktop goes back under the windows.</summary>
public enum PeekEnd
{
    /// <summary>The key again, or let go after it was held.</summary>
    Key = 0,

    Escape = 1,

    /// <summary>A click beside the widgets.</summary>
    Beside = 2,

    /// <summary>The line in the desktop's menu.</summary>
    Menu = 3,

    /// <summary>Something was opened from it.</summary>
    Opened = 4,

    /// <summary>Another window came to the front.</summary>
    OtherWindow = 5,

    EditMode = 6,

    /// <summary>A display came, went or changed, or went dark; the session was locked; the PC slept; Explorer restarted.</summary>
    System = 7,
}

/// <summary>
/// [S-25085]..[S-25088] The desktop called up over the open windows, as a pure state: when a press shows it, when letting go or another
/// window in front ends it, and whether the keyboard goes back. It holds no clock: every step is told the time.
/// </summary>
public sealed class DesktopPeek
{
    /// <summary>A key held this long shows the desktop only until it is let go; a shorter press leaves it up.</summary>
    public const long HoldMs = 400;

    /// <summary>How much of the ground over the windows is the theme's own: what is written in either theme's ink reads on it over any window.</summary>
    public const double GroundOpacity = 0.8;

    private long _pressedAt;
    private bool _oursWasInFront;

    public bool Up { get; private set; }

    /// <summary>The key that called it up is still down.</summary>
    public bool KeyDown { get; private set; }

    /// <summary>The window that had the keyboard before, or 0: one of Themia's own had it.</summary>
    public nint Before { get; private set; }

    /// <summary>It comes up. <paramref name="byKey"/>: the key is down now.</summary>
    public void Begin(nint before, bool byKey, long now)
    {
        (Up, KeyDown, Before, _pressedAt, _oursWasInFront) = (true, byKey, before, now, false);
    }

    /// <summary>The key is up. True when it was held, so the desktop goes with it.</summary>
    public bool LetGo(long now)
    {
        var held = Up && KeyDown && now - _pressedAt >= HoldMs;
        KeyDown = false;
        return held;
    }

    /// <summary>
    /// <paramref name="window"/> is in front. True when that ends it: an app's window, or Windows' own desktop. The window that was in
    /// front before does not while it never lost the keyboard (Windows can refuse it to Themia); once it did, coming back to it does.
    /// </summary>
    public bool Front(nint window, PeekFront whose)
    {
        if (!Up)
        {
            return false;
        }

        _oursWasInFront |= whose == PeekFront.Own;
        return whose == PeekFront.Other && (_oursWasInFront || window != Before);
    }

    public void End() => (Up, KeyDown, Before) = (false, false, 0);

    /// <summary>Whether the keyboard goes back to the window before: not where another has it, or is about to.</summary>
    public static bool GivesBack(PeekEnd why) => why is not (PeekEnd.Opened or PeekEnd.OtherWindow or PeekEnd.EditMode);
}
