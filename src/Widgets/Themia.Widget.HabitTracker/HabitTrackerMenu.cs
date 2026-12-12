using Themia.App.Widgets;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Parts;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.HabitTracker;
using Themia.Sdk.Parts;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-1429] The Habits widget's options, all on its page ([S-3719]): under Style its parts (the run and the history dots,
/// [S-11531]), the run's words while the run shows and the lines; then Appearance ([S-3723]), and in groups apart which
/// list it shows (and the lists themselves, the habit widgets' one <see cref="HabitMenuLines"/>), how often its boxes
/// clear, and the data folder where the lists have a file. It has no settings page.
/// <para>
/// The habits themselves are added, renamed, moved and deleted <i>in the widget</i>, where the user
/// is looking at them ([S-1425]); a second editor here would be a parallel path to the same data.
/// The menu owns the lists (the device-wide pool every Habits widget picks from, the host's, read
/// through <see cref="SettingsHost.Habits"/>) and the widget's own options.
/// </para>
/// </summary>
internal static class HabitTrackerMenu
{
    /// <param name="pool">The habit lists on this PC, or null where the host has none to offer.</param>
    /// <param name="openFolder">Opens the folder a file is in, in Explorer ([S-1430]: the host's launcher).</param>
    public static void Lines(WidgetMenuLines menu, HabitTrackerConfig config, IHabitLists? pool, Action<string?> openFolder)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(openFolder);

        // [S-19003] [S-11531] Its parts, the run and the history dots, in the Details card.
        PartLines.Add<HabitTrackerPart, HabitTrackerParts>(menu, config);

        if (config.Offers(HabitsSetting.RunWords))
        {
            // [S-11531] "12 days" rather than "12".
            menu.StyleLines.Add(menu.Toggle(null, HabitTrackerStr.HabitTracker_RunWords.Text(), config.RunWords, on => config.RunWords = on));
        }

        // [S-11531] The rate (and the best run) as each row's second line.
        menu.StyleLines.Add(menu.Choice(null, Str.Kit_Lines.Text(), [(1, Str.Kit_LinesOne.Text()), (2, Str.Kit_LinesTwo.Text())], Math.Clamp(config.Lines, 1, 2), v => config.Lines = v));

        // [S-11530] The habits shown (the height follows).
        menu.Lines.Add(KitMenuLines.Count(menu, null, Str.Kit_Rows.Text(), HabitSizing.ClampRows(config.Rows), HabitSizing.MinRows, HabitSizing.MaxRows, 1, v => config.Rows = v));
        menu.Lines.Add(HabitMenuLines.Lists(menu, config.ListId, id => config.ListId = id, pool));

        // How often the boxes clear, apart from which list they are ([S-1422], [S-6074]).
        HabitMenuLines.Cadence(menu, config.Cadence, value => config.Period = value, minutes => config.CustomMinutes = minutes);

        // [S-1430] The way to the file itself, for a backup or another program: the habits are kept
        // in plain JSON beside the settings file, a folder nobody finds on their own. Lists without a
        // file (no pool, or one kept in memory) have no folder to open, so the line is not there.
        if (pool?.FilePath is { } file)
        {
            menu.Lines.Add(SettingsLine.Separator);
            menu.Lines.Add(WidgetMenuLines.Submenu(Glyphs.Folder, HabitTrackerStr.WidgetsB_Settings_Habits_DataFolder_Label.Text(),
            [
                WidgetMenuLines.Note(HabitTrackerStr.WidgetsB_Settings_Habits_DataFolder_Desc.Text()),
                new SettingsCommand(Str.Folder_OpenInExplorer.Text(), Str.Folder_OpenInExplorer.Text(), Glyphs.FolderOpen, () => openFolder(file)),
            ]));
        }
    }
}
