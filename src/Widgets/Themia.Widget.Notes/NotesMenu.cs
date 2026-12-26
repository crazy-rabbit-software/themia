using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Widget.Notes;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-1349] The Notes widget's options, all on its page ([S-3719]): Appearance
/// ([S-3723]), which note it shows (picked from the notes kept on this PC, which can be made, renamed
/// and deleted there), and apart from it clearing the note where one is shown. The note is drawn in the
/// family's steps, at the text size every widget follows ([S-6700]); it has no size of its own. It has
/// no settings page.
/// <para>
/// The notes are device-wide (the host's pool, read through <see cref="SettingsHost.Notes"/>):
/// renaming or deleting one does it for every widget showing it. Only the choice of note and the look
/// are this widget's. Each line writes straight to the live config or the pool.
/// </para>
/// </summary>
internal static class NotesMenu
{
    /// <param name="pool">The notes on this PC, or null where the host has none to offer.</param>
    /// <param name="now">For each note's last-written age.</param>
    public static void Lines(WidgetMenuLines menu, NotesConfig config, INotes? pool, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        menu.Lines.Add(DocumentMenuLines.Of(menu, Glyphs.Note, Words(), pool, config.NoteId, id => config.NoteId = id));

        // [S-130] Empties the note's text for good (there is no undo, no bin, no second copy), so it
        // asks first; greyed while there is nothing to clear. The note itself stays, with its title.
        // Not there while the widget shows no note (none kept on this PC, or the one shown was
        // deleted): there is no note it could ever clear ([S-6070]).
        if (pool is null || pool.Find(config.NoteId) is null)
        {
            return;
        }

        var hasText = pool.Read(config.NoteId).Text.Length > 0;
        menu.Lines.Add(SettingsLine.Separator);
        menu.Lines.Add(menu.Confirm(Glyphs.Clear, NotesStr.WidgetsC_Notes_Settings_Clear_Label.Text(),
            NotesStr.WidgetsC_Notes_Settings_Clear_ConfirmBody.Text(), Str.Common_Clear.Text(),
            () =>
            {
                if (config.NoteId is { } id)
                {
                    pool.Write(id, string.Empty);
                }
            }, danger: true, disabled: !hasText) with
        {
            Why = hasText ? null : NotesStr.WidgetsC_Notes_Settings_Clear_Nothing.Text(),
        });
    }

    private static DocumentWords Words() => new(
        NotesStr.WidgetsC_Notes_Settings_Note.Text(),
        NotesStr.WidgetsC_Notes_Unavailable.Text(),
        NotesStr.WidgetsC_Notes_Settings_ShownDeleted.Text(),
        NotesStr.WidgetsC_Notes_Settings_NoNotes.Text(),
        NotesStr.Notes_NamePlaceholder.Text(),
        NotesStr.Notes_NewNote.Text(),
        NotesStr.Notes_NewName.Text(),
        NotesStr.Notes_DeleteTitle.Text(),
        NotesStr.WidgetsC_Notes_DeleteConfirmTitle.Text(),
        static name => NotesStr.WidgetsC_Notes_DeleteConfirmBody.Format(("name", name)));
}
