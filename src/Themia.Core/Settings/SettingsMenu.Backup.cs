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

    /// <summary>[S-24989] The backups there are, the newest first.</summary>
    IReadOnlyList<LayoutBackup> Kept { get; }

    /// <summary>[S-24989] Save one now.</summary>
    void BackUpNow();

    /// <summary>[S-24988] Ask in Windows' dialog whether to restore <paramref name="backup"/>; only its answer does.</summary>
    void AskRestore(LayoutBackup backup);
}

/// <summary>
/// [S-3575]..[S-3578] [S-24374] Data, the General tab's last section, after Karpo's settings › Back up and reset
/// (karpo-app, docs/widgets.md §339): the settings' row with Import, Export and
/// Reset at its end, then Uninstall Themia…; Reset and the uninstall are asked first in Windows' dialog.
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
        var busy = outcomes.Busy(Keys.BackupExport) || outcomes.Busy(Keys.BackupImport) || outcomes.Busy(Keys.BackupReset) || outcomes.Busy(Keys.Backups);

        SettingsCommand Button(string key, string act, string does, Action run) => new(key + "/run", act, null, run) { Caption = does, Disabled = busy };

        var lines = new List<SettingsLine>
        {
            // [S-3575] One row for the file. [S-3578] Reset's button only asks, in Windows' dialog (<see cref="ResetQuestion"/>), as Uninstall's does.
            new SettingsReading(Keys.BackupFile, Str.Common_Settings.Text(), Glyphs.Settings, null)
            {
                Caption = Str.SettingsMenu_ExportHolds.Text(),
                Beside =
                [
                    Button(Keys.BackupImport, Str.Common_Import.Text(), Str.SettingsMenu_ImportSettings.Text(), backup.Import),
                    Button(Keys.BackupExport, Str.SettingsPages_General_Export.Text(), Str.SettingsMenu_ExportSettings.Text(), backup.Export),
                    Button(Keys.BackupReset, Str.SettingsMenu_Reset.Text(), Str.SettingsMenu_ResetAll.Text(), backup.AskReset),
                ],
            },
            OutcomeNote(outcomes, Keys.BackupImport),
            OutcomeNote(outcomes, Keys.BackupExport),
            OutcomeNote(outcomes, Keys.BackupReset),
            Backups(backup, outcomes, busy),
            new SettingsSeparator(Keys.Uninstall + "/-"),
            Uninstall(host),
        };

        return new SettingsSubmenu(Keys.Backup, Str.SettingsPages_General_Data.Text(), null, lines);
    }

    /// <summary>
    /// [S-24989] The backups' row: opened, Back up now, then every backup with its day, time and reason and Restore at its end,
    /// which asks first (<see cref="RestoreQuestion"/>). How a save or a restore went stands over the list, in sight however long it is.
    /// </summary>
    private static SettingsSubmenu Backups(IBackupMenuHost backup, SettingsOutcomes outcomes, bool busy)
    {
        var kept = backup.Kept;
        var lines = new List<SettingsLine>
        {
            new SettingsReading(Keys.Backups + "/now", Str.Backups_About.Text(), null, null)
            {
                Beside = [new SettingsCommand(Keys.Backups + "/now/run", Str.Backups_Now.Text(), null, backup.BackUpNow) { Disabled = busy }],
            },
            OutcomeNote(outcomes, Keys.Backups),
        };
        lines.AddRange(kept.Select(one =>
        {
            // The file's own name: no rename and no language changes it.
            var key = Keys.Backups + "/" + Path.GetFileName(one.Path);
            return new SettingsReading(key, When(one), null, null)
            {
                Caption = Why(one.Reason),
                Beside = [new SettingsCommand(key + "/run", Str.Backups_Restore.Text(), null, () => backup.AskRestore(one)) { Caption = Str.Backups_RestoreTitle.Text(), Disabled = busy }],
            };
        }));
        return new SettingsSubmenu(Keys.Backups, Str.Backups_Title.Text(), Glyphs.History, lines)
        {
            Inline = true,
            Value = LocaleFormat.Integer(Strings.Current, kept.Count),
        };
    }

    /// <summary>A backup's day and time as the language writes them.</summary>
    private static string When(LayoutBackup backup)
        => LocaleFormat.Date(Strings.Current, backup.At, DateStyle.Medium) + " · " + LocaleFormat.Time(Strings.Current, backup.At);

    private static string Why(BackupReason reason) => (reason switch
    {
        BackupReason.Daily => Str.Backups_ReasonDaily,
        BackupReason.Asked => Str.Backups_ReasonAsked,
        BackupReason.Import => Str.Backups_ReasonImport,
        BackupReason.Reset => Str.Backups_ReasonReset,
        BackupReason.Upgrade => Str.Backups_ReasonUpgrade,
        BackupReason.Restore => Str.Backups_ReasonRestore,
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "not a reason"),
    }).Text();

    /// <summary>[S-24988] What Windows' dialog asks before a restore: the backup's moment, that what is there now is saved first, then what changes.</summary>
    public static SettingsConfirm RestoreQuestion(LayoutBackup backup, IReadOnlyList<string> changes, Action restore)
    {
        ArgumentNullException.ThrowIfNull(backup);
        ArgumentNullException.ThrowIfNull(changes);
        ArgumentNullException.ThrowIfNull(restore);

        var detail = new StringBuilder(When(backup)).Append("\n\n").Append(Str.Backups_RestoreBody.Text()).Append("\n\n");
        return new SettingsConfirm(Str.Backups_RestoreTitle.Text(), Str.Backups_Restore.Text(), restore, WhatChanges(detail, changes));
    }

    /// <summary>[S-3578] What Windows' dialog asks before a reset: the question, what goes and where it is kept, and the button that does it.</summary>
    public static SettingsConfirm ResetQuestion(string stateName, Action reset)
        => new(Str.Shell_About_ResetConfirm.Text(), Str.SettingsMenu_Reset.Text(), reset, Str.Shell_About_ResetBody.Format(("file", stateName)), Danger: true);

    /// <summary>
    /// [S-3577] [S-496] The question an import asks in Windows' dialog before anything changes: that the settings there are now
    /// are replaced, then what changes, a line each ("Nothing" when the file holds what is there now), cut at
    /// <see cref="PreviewLines"/> with "and N more". Import does it; Cancel leaves everything as it was.
    /// </summary>
    /// <param name="old">[S-24717] What a file of Themia 1 cannot bring is said before what changes: nobody should find out afterwards.</param>
    public static SettingsConfirm ImportQuestion(IReadOnlyList<string> changes, Action import, ThemiaOneData? old = null)
    {
        ArgumentNullException.ThrowIfNull(changes);
        ArgumentNullException.ThrowIfNull(import);

        var detail = new StringBuilder(Str.SettingsMenu_ImportReplaces.Text()).Append("\n\n");
        if (old is not null)
        {
            detail.AppendJoin('\n', LeftOut(old)).Append("\n\n");
        }

        return new SettingsConfirm(Str.Shell_About_ImportConfirm.Text(), Str.Common_Import.Text(), import, WhatChanges(detail, changes));
    }

    /// <summary>[S-3577] <paramref name="detail"/>, then what changes, a line each, cut at <see cref="PreviewLines"/>.</summary>
    private static string WhatChanges(StringBuilder detail, IReadOnlyList<string> changes)
    {
        detail.Append(Str.Shell_About_WhatChanges.Text());
        foreach (var line in changes.Count > 0 ? changes.Take(PreviewLines) : [Str.Shell_About_NoChanges.Text()])
        {
            detail.Append("\n• ").Append(line);
        }

        if (changes.Count > PreviewLines)
        {
            detail.Append('\n').Append(Str.Shell_About_AndMore.Plural(changes.Count - PreviewLines));
        }

        return detail.ToString();
    }

    /// <summary>[S-24717] What does not come over with a file of Themia 1, a sentence each: the accounts always, the rest where the file had it.</summary>
    private static IEnumerable<string> LeftOut(ThemiaOneData old)
    {
        yield return Str.SettingsMenu_Themia1Accounts.Text();
        if (old.Missing.Count > 0)
        {
            yield return Str.SettingsMenu_Themia1Missing.Format(("names", string.Join(Str.Shell_Transfer_ListSeparator.Text(), old.Missing.Select(Name))));
        }

        if (old.NotesLost)
        {
            yield return Str.SettingsMenu_Themia1Notes.Text();
        }

        if (old.HabitsLost)
        {
            yield return Str.SettingsMenu_Themia1Habits.Text();
        }

        static string Name(ThemiaOneMissing widget) => (widget switch
        {
            ThemiaOneMissing.GitHub => Str.SettingsMenu_Themia1GitHub,
            ThemiaOneMissing.ClaudeUsage => Str.SettingsMenu_Themia1ClaudeUsage,
            ThemiaOneMissing.WebElement => Str.SettingsMenu_Themia1WebElement,
            ThemiaOneMissing.Calculator => Str.SettingsMenu_Themia1Calculator,
            ThemiaOneMissing.ColorSwatch => Str.SettingsMenu_Themia1ColorSwatch,
            ThemiaOneMissing.MoodTracker => Str.SettingsMenu_Themia1MoodTracker,
            ThemiaOneMissing.WebSearch => Str.SettingsMenu_Themia1WebSearch,
            ThemiaOneMissing.OneDrive => Str.SettingsMenu_Themia1OneDrive,
            _ => Str.SettingsMenu_Themia1Other,
        }).Text();
    }
}
