using System.Text;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Storage;

namespace Themia.Core.Settings;

/// <summary>
/// [S-3575] What General's Data section does to the settings file: Windows' Save and Open dialogs over
/// the display whose menu it is, the reset. How each ended is said under its line
/// (<see cref="ISettingsMenuHost.Outcomes"/>); an import (<see cref="SettingsMenu.ImportQuestion"/>) and a reset
/// (<see cref="SettingsMenu.ResetQuestion"/>) are asked first in Windows' dialog.
/// </summary>
public interface IBackupMenuHost
{
    /// <summary>[S-494] Save the settings to a file picked in Windows' Save dialog.</summary>
    void Export();

    /// <summary>[S-495]..[S-497] Pick a file, read it, ask what it changes, and only on Import take it.</summary>
    void Import();

    /// <summary>[S-3578] Ask in Windows' dialog whether to reset; only its answer does ([S-892]: a fresh profile, the settings there are now kept beside the file).</summary>
    void AskReset();
}

/// <summary>
/// [S-3575]..[S-3578] [S-24374] Data, the General tab's last section, after Karpo's settings › Back up and reset
/// (karpo-app, docs/widgets.md §339): Export settings, Import settings, each its button at its
/// row's end, then Reset all settings… and Uninstall Themia…, each asked first in Windows' dialog.
/// </summary>
public static partial class SettingsMenu
{
    /// <summary>[S-3577] How many changes an import's question lists before "and N more".</summary>
    public const int PreviewLines = 6;

    /// <summary>[S-3575] Data: what is kept and where, the settings file, the uninstall last.</summary>
    public static SettingsSubmenu Data(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        var backup = host.Backup;
        var outcomes = host.Outcomes;

        // [S-3576] While Windows' dialog is up, nothing else of the file is started.
        var busy = outcomes.Busy(Keys.BackupExport) || outcomes.Busy(Keys.BackupImport) || outcomes.Busy(Keys.BackupReset);

        // [S-20313] A row that says what it is about, its button at its end, how it went under it.
        static SettingsReading Row(string key, string text, string glyph, string act, Action run, bool disabled = false)
            => new(key, text, glyph, null) { Beside = new SettingsCommand(key + "/run", act, null, run) { Disabled = disabled } };

        var lines = new List<SettingsLine>
        {
            // [S-24269] What the user asks of any app before the rest of the section, and it must stay true: `DataNoteTests` holds the code to it.
            new SettingsNote(Keys.Backup + "/local", Str.SettingsMenu_DataLocal.Text()),
            new SettingsSeparator(Keys.Backup + "/-local"),
            Row(Keys.BackupExport, Str.SettingsMenu_ExportSettings.Text(), Glyphs.Export, Str.SettingsPages_General_Export.Text(), backup.Export, busy) with { Caption = Str.SettingsMenu_ExportHolds.Text() },
            OutcomeNote(outcomes, Keys.BackupExport),
            new SettingsSeparator(Keys.Backup + "/-import"),
            Row(Keys.BackupImport, Str.SettingsMenu_ImportSettings.Text(), Glyphs.Import, Str.Common_Import.Text(), backup.Import, busy),
            OutcomeNote(outcomes, Keys.BackupImport),
            new SettingsSeparator(Keys.Backup + "/-reset"),

            // [S-3578] Its button only asks, in Windows' dialog (<see cref="ResetQuestion"/>), as Uninstall's does.
            Row(Keys.BackupReset, Str.SettingsMenu_ResetAll.Text(), Glyphs.Reset, Str.SettingsMenu_Reset.Text(), backup.AskReset, busy),
            OutcomeNote(outcomes, Keys.BackupReset),
            new SettingsSeparator(Keys.Uninstall + "/-"),
            Uninstall(host),
        };

        return new SettingsSubmenu(Keys.Backup, Str.SettingsPages_General_Data.Text(), null, lines);
    }

    /// <summary>[S-3578] What Windows' dialog asks before a reset: the question, what goes and where it is kept, and the button that does it.</summary>
    public static SettingsConfirm ResetQuestion(string stateName, Action reset)
        => new(Str.Shell_About_ResetConfirm.Text(), Str.SettingsMenu_Reset.Text(), reset, Str.Shell_About_ResetBody.Format(("file", stateName)), Danger: true);

    /// <summary>
    /// [S-3577] [S-496] The question an import asks in Windows' dialog before anything changes: that the settings there are now
    /// are replaced, then what changes, a line each ("Nothing" when the file holds what is there now), cut at
    /// <see cref="PreviewLines"/> with "and N more". Import does it; Cancel leaves everything as it was.
    /// </summary>
    public static SettingsConfirm ImportQuestion(IReadOnlyList<string> changes, Action import)
    {
        ArgumentNullException.ThrowIfNull(changes);
        ArgumentNullException.ThrowIfNull(import);

        var detail = new StringBuilder(Str.SettingsMenu_ImportReplaces.Text()).Append("\n\n").Append(Str.Shell_About_WhatChanges.Text());
        foreach (var line in changes.Count > 0 ? changes.Take(PreviewLines) : [Str.Shell_About_NoChanges.Text()])
        {
            detail.Append("\n• ").Append(line);
        }

        if (changes.Count > PreviewLines)
        {
            detail.Append('\n').Append(Str.Shell_About_AndMore.Plural(changes.Count - PreviewLines));
        }

        return new SettingsConfirm(Str.Shell_About_ImportConfirm.Text(), Str.Common_Import.Text(), import, detail.ToString());
    }
}
