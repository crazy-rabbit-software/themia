using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Config;

/// <summary>What a kind calls the documents it shows: a note, a drawing.</summary>
/// <param name="Title">The line's name ("Note").</param>
/// <param name="Unavailable">Said where the host keeps none.</param>
/// <param name="Gone">Said when the one shown was deleted.</param>
/// <param name="Empty">Said while there is none.</param>
/// <param name="Untitled">One without a title.</param>
/// <param name="New">The line that makes one.</param>
/// <param name="NewName">What a new one is called.</param>
/// <param name="Delete">The line that deletes the one shown, its question, and what is lost for one of a name.</param>
public sealed record DocumentWords(
    string Title, string Unavailable, string Gone, string Empty, string Untitled, string New, string NewName, string Delete, string DeleteQuestion, Func<string, string> DeleteBody);

/// <summary>
/// [S-1349] [S-24565] Which document kept on this PC a widget shows, on its page: the notes and the scratchpad's drawings alike. The documents are the
/// host's one pool: renaming or deleting one does it for every widget showing it; only the choice is the widget's.
/// </summary>
public static class DocumentMenuLines
{
    /// <summary>
    /// They as a choice of one, a line when the shown one was deleted, then Rename and Delete for the one shown and one that
    /// makes a new one and shows it. Deleting is always asked first: it cannot be recovered.
    /// </summary>
    /// <param name="pool">The documents, or null where the host has none to offer.</param>
    /// <param name="shownId">The one the widget shows.</param>
    /// <param name="show">Puts another into the widget's config.</param>
    public static SettingsLine Of(WidgetMenuLines menu, string glyph, DocumentWords words, INotes? pool, string? shownId, Action<string> show)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(show);
        if (pool is null)
        {
            return WidgetMenuLines.Submenu(glyph, words.Title, [WidgetMenuLines.Note(words.Unavailable)]);
        }

        string Shown(string title) => string.IsNullOrWhiteSpace(title) ? words.Untitled : title;
        var lines = new List<SettingsLine>();
        var current = pool.Find(shownId);
        if (shownId is not null && current is null)
        {
            lines.Add(WidgetMenuLines.Note(words.Gone));
        }

        foreach (var one in pool.Notes)
        {
            var id = one.Id;
            lines.Add(new SettingsRadio(Shown(one.Title), Shown(one.Title), id == shownId, () =>
            {
                if (id != shownId)
                {
                    show(id);
                    menu.Save();
                }
            }));
        }

        if (pool.Notes.Count == 0)
        {
            lines.Add(WidgetMenuLines.Note(words.Empty));
        }

        lines.Add(SettingsLine.Separator);
        if (current is not null)
        {
            lines.Add(WidgetMenuLines.Ask(Glyphs.Rename, Str.Menu_Rename.Text(), new WidgetTextAsk(
                Str.Common_Rename.Text(),
                words.Untitled,
                Str.Common_Rename.Text(),
                _ => null,
                typed =>
                {
                    if (!string.Equals(typed, current.Title, StringComparison.Ordinal))
                    {
                        pool.Rename(current.Id, typed);
                        menu.Save();
                    }
                },
                Initial: current.Title)));
        }

        lines.Add(menu.Command(Glyphs.Add, words.New, () => show(pool.Create(words.NewName))));

        if (current is not null)
        {
            lines.Add(SettingsLine.Separator);

            // Every widget showing it then says so ([S-1347]) rather than showing another.
            lines.Add(menu.Confirm(Glyphs.Delete, words.Delete, words.DeleteQuestion, Str.Common_Delete.Text(),
                () => pool.Delete(current.Id), danger: true, detail: words.DeleteBody(Shown(current.Title))));
        }

        return WidgetMenuLines.Submenu(glyph, words.Title, lines, value: current is null ? null : Shown(current.Title));
    }
}
