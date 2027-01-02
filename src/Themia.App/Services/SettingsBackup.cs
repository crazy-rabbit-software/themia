using Microsoft.UI;
using Microsoft.Windows.Storage.Pickers;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Core.Storage;

namespace Themia.App.Services;

/// <summary>
/// [S-3575]..[S-3578] What settings › Back up &amp; reset does to the settings file, the About page's flows run
/// from the menu's lines: Windows' Save and Open dialogs (<c>Microsoft.Windows.Storage.Pickers</c>,
/// which take a window id and work unpackaged) owned by the window of the display whose settings it is,
/// the import's question and the reset's in Windows' dialog, the reset.
/// How each ended is said under its line; a dialog cancelled says nothing.
/// </summary>
internal sealed class SettingsBackup(AppHost host, SettingsOutcomes outcomes)
{
    private const string Scope = "settings-file";

    /// <summary>[S-494] Save the whole state to a file picked in Windows' Save dialog, owned by <paramref name="owner"/>.</summary>
    public async void Export(WindowId owner)
    {
        if (Busy)
        {
            return;
        }

        const string row = SettingsMenu.Keys.BackupExport;
        outcomes.Say(row, new MenuOutcome(string.Empty, Busy: true));
        try
        {
            var picker = new FileSavePicker(owner)
            {
                SuggestedFileName = Str.Shell_About_ExportFileName.Format(("date", DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))),
                DefaultFileExtension = ".json",
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
            };
            picker.FileTypeChoices.Add(Str.Shell_About_FileType.Text(), [".json"]);

            if (await picker.PickSaveFileAsync() is not { } picked)
            {
                outcomes.Say(row, null); // ignore: the user cancelled the dialog
                return;
            }

            if (SettingsTransfer.WriteFile(host.State, picked.Path) is { } problem)
            {
                outcomes.Say(row, new MenuOutcome(problem, Failed: true));
                return;
            }

            Log.Info(Scope, $"exported settings to {picked.Path}");
            outcomes.Say(row, new MenuOutcome(Str.SettingsMenu_Exported.Format(("file", Path.GetFileName(picked.Path)))));
        }
        catch (Exception ex)
        {
            // An async void: nothing may escape it. COMException is the usual one: the dialog could not be shown.
            Log.Error(Scope, "export failed", ex);
            outcomes.Say(row, new MenuOutcome(Str.Shell_About_ExportFailed.Text(), Failed: true));
        }
    }

    /// <summary>
    /// [S-495]..[S-497] Pick a file in Windows' Open dialog, read it through the store's own
    /// validation, ask in Windows' dialog what it would change (<see cref="SettingsMenu.ImportQuestion"/>), and only on Import keep the current settings beside the
    /// state file and take it.
    /// </summary>
    public async void Import(WindowId owner)
    {
        if (Busy)
        {
            return;
        }

        const string row = SettingsMenu.Keys.BackupImport;
        outcomes.Say(row, new MenuOutcome(string.Empty, Busy: true));
        try
        {
            var picker = new FileOpenPicker(owner) { SuggestedStartLocation = PickerLocationId.DocumentsLibrary };
            picker.FileTypeFilter.Add(".json");

            if (await picker.PickSingleFileAsync() is not { } picked)
            {
                outcomes.Say(row, null); // ignore: the user cancelled the dialog
                return;
            }

            var read = SettingsTransfer.ReadFile(picked.Path, ThemiaOnePlaces.OfThisPc(host.StatePath));
            if (read.State is not { } incoming)
            {
                outcomes.Say(row, new MenuOutcome(read.Problem ?? Str.Shell_Transfer_Unreadable.Text(), Failed: true));
                return;
            }

            if (read.Repairs.Count > 0)
            {
                Log.Warn(Scope, $"the file to import needed {read.Repairs.Count} repair(s): {string.Join("; ", read.Repairs)}");
            }

            await Ask(row, Win32Interop.GetWindowFromWindowId(owner), SettingsMenu.ImportQuestion(SettingsTransfer.Compare(host.State, incoming), () =>
            {
                if (host.ImportState(incoming, read, BackupReason.Import, out var backup) is { } problem)
                {
                    outcomes.Say(row, new MenuOutcome(problem, Failed: true));
                    return;
                }

                outcomes.Say(row, new MenuOutcome(Str.SettingsMenu_Imported.Format(("backup", backup))));
            }, read.FromThemiaOne)).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "import failed", ex);
            outcomes.Say(row, new MenuOutcome(Str.Shell_About_ImportFailed.Text(), Failed: true));
        }
    }

    /// <summary>[S-3578] Ask in Windows' dialog over <paramref name="owner"/>; Cancel, a closed dialog and one that could not be shown leave everything as it was.</summary>
    public async void AskReset(WindowId owner)
    {
        if (Busy)
        {
            return;
        }

        const string row = SettingsMenu.Keys.BackupReset;
        outcomes.Say(row, new MenuOutcome(string.Empty, Busy: true));
        try
        {
            await Ask(row, Win32Interop.GetWindowFromWindowId(owner), SettingsMenu.ResetQuestion(Path.GetFileName(host.StatePath), Reset)).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            // An async void: nothing may escape it.
            Log.Error(Scope, "reset failed", ex);
            outcomes.Say(row, null);
        }
    }

    /// <summary>[S-3577] [S-3578] <paramref name="question"/> in Windows' dialog over <paramref name="owner"/>, the file's lines greyed meanwhile; done only on its button.</summary>
    private async Task Ask(string row, nint owner, SettingsConfirm question)
    {
        var sure = await ConfirmDialog.OverAsync(owner, question.Question, question.Detail, question.Accept).ConfigureAwait(true);
        outcomes.Say(row, null);
        if (sure)
        {
            question.Done();
        }
    }

    /// <summary>[S-892] Back to a fresh profile, what is there now kept beside the settings file. Already asked.</summary>
    private void Reset()
    {
        const string row = SettingsMenu.Keys.BackupReset;
        if (host.ResetAll(out var backup) is { } problem)
        {
            outcomes.Say(row, new MenuOutcome(problem, Failed: true));
            return;
        }

        outcomes.Say(row, new MenuOutcome(Str.SettingsMenu_ResetDone.Format(("backup", backup))));
    }

    /// <summary>[S-24989] Save a backup of the settings as they are now.</summary>
    public void BackUpNow()
    {
        var problem = host.Backups.Keep(host.State, BackupReason.Asked, out _);
        outcomes.Say(SettingsMenu.Keys.Backups, problem is null ? new MenuOutcome(Str.Backups_Saved.Text()) : new MenuOutcome(problem, Failed: true));
    }

    /// <summary>[S-24988] Read <paramref name="backup"/> as an import is read, ask in Windows' dialog, and only then keep the current settings and take it.</summary>
    public async void AskRestore(WindowId owner, LayoutBackup backup)
    {
        if (Busy)
        {
            return;
        }

        const string row = SettingsMenu.Keys.Backups;
        outcomes.Say(row, new MenuOutcome(string.Empty, Busy: true));
        try
        {
            var read = SettingsTransfer.ReadFile(backup.Path);
            if (read.State is not { } incoming)
            {
                outcomes.Say(row, new MenuOutcome(read.Problem ?? Str.Shell_Transfer_Unreadable.Text(), Failed: true));
                return;
            }

            await Ask(row, Win32Interop.GetWindowFromWindowId(owner), SettingsMenu.RestoreQuestion(backup, SettingsTransfer.Compare(host.State, incoming), () =>
            {
                var problem = host.ImportState(incoming, read, BackupReason.Restore, out _);
                outcomes.Say(row, problem is null ? new MenuOutcome(Str.Backups_Restored.Text()) : new MenuOutcome(problem, Failed: true));
            })).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            // An async void: nothing may escape it.
            Log.Error(Scope, "restoring a backup failed", ex);
            outcomes.Say(row, new MenuOutcome(Str.Shell_About_ImportFailed.Text(), Failed: true));
        }
    }

    /// <summary>[S-3576] One of Windows' dialogs is up: nothing else of the file is started.</summary>
    private bool Busy => outcomes.Busy(SettingsMenu.Keys.BackupExport) || outcomes.Busy(SettingsMenu.Keys.BackupImport) || outcomes.Busy(SettingsMenu.Keys.BackupReset) || outcomes.Busy(SettingsMenu.Keys.Backups);
}
