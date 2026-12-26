using Microsoft.UI.Xaml;
using Themia.Core.Diagnostics;
using Windows.UI.ViewManagement;

namespace Themia.App.Shell.Motion;

/// <summary>
/// [S-24264] The one answer to whether anything of Themia moves: the user's own switch (Appearance, Motion, Animations) and [S-1010]
/// Windows' "Animation effects" (Settings › Accessibility › Visual effects), the desktop's <c>prefers-reduced-motion</c>. Every
/// animation asks here as it is about to start, so either switch holds for the next one with no restart
/// (<c>AnimationGuardTests</c> fails on code that moves something and does not). Windows' own controls: <see cref="StillParts"/>.
/// </summary>
public static class SystemMotion
{
    private const string Scope = "motion";

    private static UISettings? _settings;

    /// <summary>[S-24264] The user's switch, set from the design by the host.</summary>
    public static bool Wanted { get; private set; } = true;

    /// <summary>[S-24265] The switch went off: what is on screen is to stand still from now on.</summary>
    public static event Action? TurnedOff;

    /// <summary>False with either switch off: then nothing moves, no intro plays and no sound of one sounds.</summary>
    public static bool AnimationsEnabled => Wanted && WindowsAllows;

    /// <summary>[S-1010] Windows' switch alone.</summary>
    public static bool WindowsAllows
    {
        get
        {
            try
            {
                _settings ??= new UISettings();
                return _settings.AnimationsEnabled;
            }
            catch (Exception ex)
            {
                // Unknowable is treated as "on": the intro is short, cosmetic and never blocks input,
                // so guessing wrong costs half a second of motion, not a broken desktop.
                Log.Warn(Scope, $"could not read the Windows animation setting; assuming animations are on ({ex.Message})");
                return true;
            }
        }
    }

    /// <summary>Put the user's switch in force. App code only.</summary>
    public static void Want(bool animations)
    {
        var off = Wanted && !animations;
        Wanted = animations;
        if (off)
        {
            TurnedOff?.Invoke();
        }
    }

    /// <summary>Scroll <paramref name="element"/> into sight: gliding, or at once.</summary>
    public static void Reveal(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (AnimationsEnabled)
        {
            element.StartBringIntoView();
        }
        else
        {
            element.StartBringIntoView(new BringIntoViewOptions { AnimationDesired = false });
        }
    }
}
