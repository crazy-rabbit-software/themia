using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Settings;

/// <summary>[S-24967] [S-24970] [S-24971] [S-25086] General's Desktop: what the clicks on the desktop do, and the key that calls it up.</summary>
public static partial class SettingsMenu
{
    /// <summary>The Desktop lines: how many clicks open an item, the key that shows the desktop over the windows, then the double-click on the empty desktop and, where it opens something, what.</summary>
    private static IEnumerable<SettingsLine> Desktop(ISettingsMenuHost host)
    {
        var preferences = host.State.Preferences;
        void Change(Action<AppPreferences> change) => host.Mutate(s => change(s.Preferences), relayout: false);

        yield return new SettingsHeading(Keys.Desktop, Str.WidgetsC_Location_Desktop.Text());

        SettingsRadio Opens(OpenItemsWith with, string text)
            => new($"{Keys.OpenItems}/{with}", text, preferences.OpenItems == with, () => Change(p => p.OpenItems = with));
        var (one, two) = (Str.Items_OpenWith_Single.Text(), Str.Items_OpenWith_Double.Text());
        yield return new SettingsChoice(Keys.OpenItems, Str.Items_OpenWith.Text(), Glyphs.Open,
        [
            Opens(OpenItemsWith.Windows, FollowWindows(host.WindowsOpensOnOneClick ? one : two)),
            Opens(OpenItemsWith.SingleClick, one),
            Opens(OpenItemsWith.DoubleClick, two),
        ])
        {
            Look = ChoiceLook.List,
        };

        SettingsRadio Calls(PeekKey key)
            => new($"{Keys.PeekKey}/{key}", PeekKeys.Chord(key) is { } chord ? KeyChordText.Format(chord) : Str.Toggle_Off.Text(), preferences.PeekKey == key, () => Change(p => p.PeekKey = key));
        yield return new SettingsChoice(Keys.PeekKey, Str.Peek_Key.Text(), Glyphs.Keyboard, [.. Enum.GetValues<PeekKey>().Select(Calls)])
        {
            Look = ChoiceLook.List,
        };
        if (host.PeekKeyTaken)
        {
            yield return new SettingsNote(Keys.PeekKey + "/taken", Str.Peek_Taken.Text()) { Critical = true };
        }

        SettingsRadio Does(DesktopDoubleClick does, Str text)
            => new($"{Keys.DoubleClick}/{does}", text.Text(), preferences.DesktopDoubleClick == does, () => Change(p => p.DesktopDoubleClick = does));
        yield return new SettingsChoice(Keys.DoubleClick, Str.Desktop_Click_Empty.Text(), Glyphs.Mouse,
        [
            Does(DesktopDoubleClick.HideEverything, Str.Desktop_Click_HideEverything),
            Does(DesktopDoubleClick.HideIcons, Str.Desktop_Click_HideIcons),
            Does(DesktopDoubleClick.Open, Str.Desktop_Click_Open),
            Does(DesktopDoubleClick.Nothing, Str.Desktop_Click_Nothing),
        ]);

        if (preferences.DesktopDoubleClick != DesktopDoubleClick.Open)
        {
            yield break;
        }

        void Target(string typed) => Change(p => p.DesktopOpens = typed.Trim());
        yield return new SettingsAsk(Keys.DoubleClickOpens, Str.WidgetsC_Shortcuts_LayoutEditor_Opens.Text(), null, Str.Desktop_Click_Target.Text(), preferences.DesktopOpens, TargetRefusal, Target)
        {
            AllowEmpty = true,
            Browse = chosen => host.Browse(folder: false, chosen),
        };
        yield return new SettingsCommand(Keys.DoubleClickOpens + "/folder", Str.Desktop_Click_Folder.Text(), null, () => host.Browse(folder: true, Target));
        if (LaunchTargets.IsProgram(preferences.DesktopOpens))
        {
            yield return new SettingsAsk(Keys.DoubleClickArguments, Str.Desktop_Click_Arguments.Text(), null, Str.Shell_Accounts_Optional.Text(), preferences.DesktopOpensWith,
                typed => LaunchTargets.ArgumentsRefusal(typed) is var refusal and not LaunchRefusal.None ? LaunchTargets.RefusalMessage(refusal) : null,
                typed => Change(p => p.DesktopOpensWith = typed.Trim()))
            {
                AllowEmpty = true,
            };
        }
    }

    /// <summary>[S-24970] Why <paramref name="typed"/> cannot be opened by the double-click; null when it can, or for nothing typed.</summary>
    private static string? TargetRefusal(string typed)
        => string.IsNullOrWhiteSpace(typed) || LaunchTargets.Classify(typed) is not { IsValid: false } refused ? null : LaunchTargets.RefusalMessage(refused.Refusal);
}
