using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;

namespace Themia.Core.Settings;

/// <summary>
/// [S-3525] General, the General tab's first section: the language, start with Windows and game mode (snap
/// to grid is the edit bar's, [S-2330]; [S-23643] the desktop icons' size and layout are the desktop's own menu's).
/// Start with Windows and game mode show something Windows owns or decides, so the host reads Windows for them rather
/// than trusting what Themia last wrote.
/// </summary>
public static partial class SettingsMenu
{
    /// <summary>[S-3525] The General lines, the language first ([S-24374]), under Start with Windows what holds against it.</summary>
    public static IReadOnlyList<SettingsLine> General(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        var state = host.State;
        var status = host.Startup;

        // [S-935] An unread or unreadable state keeps the stored value rather than claiming "off".
        var startsWithWindows = status is { State: not AutostartState.Unknown } read ? read.WillStart : state.Preferences.RunAtStartup;

        var lines = new List<SettingsLine>
        {
            // [S-24374] First, so that who cannot read the rest finds it.
            Language(host),
            new SettingsToggle(Keys.Startup, Str.Shell_Settings_General_Startup.Text(), Glyphs.StartWithWindows, startsWithWindows, host.SetStartup),
        };

        var (advice, detail) = StartupAdvice(status);
        if (advice is not null)
        {
            lines.Add(new SettingsNote(Keys.Startup + "/advice", advice));
        }

        if (detail is not null)
        {
            lines.Add(new SettingsNote(Keys.Startup + "/detail", detail));
        }

        // [S-920] Game mode, "Paused now" at its end while it is holding the widgets.
        lines.Add(new SettingsToggle(Keys.GameMode, Str.SettingsMenu_GameMode.Text(), Glyphs.Game, state.Preferences.GameModeSuspend,
            on => host.Mutate(s => s.Preferences.GameModeSuspend = on, relayout: false))
        {
            Value = host.Suspended ? Str.Shell_Settings_General_PausedNow.Text() : null,
        });

        // [S-24967] [S-24971] What the clicks on the desktop do, under its own heading.
        lines.AddRange(Desktop(host));
        return lines;
    }

    /// <summary>
    /// [S-935] What to say under Start with Windows: why a change did not take, else that Windows
    /// has Themia turned off, else that a policy decides; and the raw diagnostic under that advice
    /// only, never on its own. Nothing while it is plainly on or off, or not read yet.
    /// </summary>
    public static (string? Advice, string? Detail) StartupAdvice(AutostartStatus? status)
    {
        if (status is null)
        {
            return (null, null);
        }

        var advice = AutostartRules.Advice(status.Problem)
            ?? (status.State == AutostartState.TurnedOffInWindows ? AutostartRules.Advice(AutostartProblem.TurnedOffInWindows) : null)
            ?? (status.IsLocked ? AutostartRules.Advice(AutostartProblem.Policy) : null);

        var detail = advice is not null && status.Detail is { Length: > 0 } raw ? raw : null;
        return (advice, detail);
    }
}
