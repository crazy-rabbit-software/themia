using Themia.Core.Localization;
using Themia.Sdk.WinUI;
using Themia.Widget.Notes;

namespace Themia.App.Widgets;

/// <summary>
/// [S-24807] The note a new install starts with (owner, 2026-12-30: "on the first view for new installs add a notes widget which
/// shows a very short introduction of how to use themia, (right click menu etc)"): a note as any other, written over or deleted.
/// It names the menus' lines in the menus' own words.
/// </summary>
internal static class NoteIntroduction
{
    /// <summary>The introduction's note in <paramref name="notes"/>: the one there is (after a reset of the settings, which keeps the notes), else a new one.</summary>
    public static string In(INotes notes)
    {
        ArgumentNullException.ThrowIfNull(notes);
        var title = NotesStr.Notes_IntroductionTitle.Text();
        return notes.Notes.FirstOrDefault(note => string.Equals(note.Title, title, StringComparison.Ordinal))?.Id
            ?? notes.Create(title, Text());
    }

    /// <summary>What it says, in the current language.</summary>
    public static string Text() => NotesStr.Notes_Introduction.Format(
        ("addWidget", Str.Shell_Toolbar_AddWidget.Text()),
        ("editMode", Str.Shell_Menu_EditMode.Text()));
}
