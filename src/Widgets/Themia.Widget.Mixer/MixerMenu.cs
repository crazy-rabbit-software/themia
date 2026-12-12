using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Parts;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Mixer;
using Themia.Sdk.Parts;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-1235] The mixer's options, all on its page ([S-3719]): Appearance ([S-3723]), the
/// output device ([S-1222], only where there is a choice, [S-1236]), which rows the list holds, what
/// a row shows, and how the keys work, each group behind a divider. It has no settings page.
/// </summary>
internal static class MixerMenu
{
    /// <param name="outputs">The output devices connected (<c>AudioDeviceLine.Outputs(menu)</c>).</param>
    public static void Lines(WidgetMenuLines menu, MixerConfig config, MenuLoaded<IReadOnlyList<AudioDevice>> outputs)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        var lines = menu.Lines;

        // [S-1222] Which device's apps; the default follows Windows.
        if (AudioDeviceLine.Line(menu, outputs, config.DeviceId, config.DeviceName, (id, name) =>
        {
            config.DeviceId = id;
            config.DeviceName = name;
        }) is { } device)
        {
            lines.Add(device);
            lines.Add(SettingsLine.Separator);
        }

        // [S-442] The original request: one slider per app, not one per tab. [S-445] Which apps.
        lines.Add(menu.Toggle(Glyphs.Group, MixerStr.WidgetsB_Settings_Mixer_GroupByApp_Label.Text(), config.GroupByApp, on => config.GroupByApp = on));
        lines.Add(menu.Toggle(Glyphs.Play, MixerStr.Mixer_Cfg_ActiveLabel.Text(), config.OnlyActive, on => config.OnlyActive = on));
        lines.Add(menu.Toggle(Glyphs.Bell, MixerStr.Mixer_Cfg_SystemLabel.Text(), config.ShowSystemSounds, on => config.ShowSystemSounds = on));

        // [S-446] [S-19003] What a row shows: its parts, each app's icon.
        PartLines.Add<MixerPart, MixerParts>(menu, config);
        lines.Add(SettingsLine.Separator);

        // [S-11309] How many rows, and one line or two each; the card follows. [S-11753] A kit list's Rows and Lines, the
        // shared settings' lines.
        lines.Add(WidgetMenuLines.Shared(SharedSettings.ListRows, KitMenuLines.Count(menu, null, Str.Kit_Rows.Text(), MixerLayout.ClampRows(config.Rows), MixerLayout.MinRows, MixerLayout.MaxRows, 1, v => config.Rows = v)));
        lines.Add(WidgetMenuLines.Shared(SharedSettings.ListLines, menu.Choice(null, Str.Kit_Lines.Text(), [(1, Str.Kit_LinesOne.Text()), (2, Str.Kit_LinesTwo.Text())], Math.Clamp(config.Lines, 1, 2), v => config.Lines = v)));

        // [S-1225] The keys are found nowhere else.
        lines.Add(SettingsLine.Separator);
        lines.Add(WidgetMenuLines.Note(MixerStr.WidgetsB_Settings_Mixer_Note.Text()));
    }
}
