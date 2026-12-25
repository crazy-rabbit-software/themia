using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Notes;
using Themia.Core.Widgets;
using Themia.Core.Shell;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Windows.System;
using Themia.Widget.Notes;

namespace Themia.App.Widgets;

/// <summary>
/// [S-1364] [S-20236] Choosing, creating, renaming and deleting notes from the widget itself: the head's picker (every note, New
/// note), its "…" (Rename…, Delete note…) and its search ([S-20237]). The widget never lists the notes beside the text; it
/// shows the one note. They act on the device-wide pool, so a note renamed or deleted here is renamed or
/// deleted for every widget showing it; only which note this widget shows is its own.
/// </summary>
internal sealed partial class NotesView
{
    /// <summary>[S-14268] A picture's note name (its sample's), with no pool to read one from.</summary>
    private string? _pictureName;

    /// <summary>[S-20235] The shown note's name, the kind's words for a blank one, or "Choose a note" while none is shown.</summary>
    private void UpdateTitle()
    {
        var title = ShownName;
        Head.Title = NoteMenus.Title(title, title is not null, NotesStr.Notes_NamePlaceholder.Text(), NotesStr.WidgetsC_Notes_ChooseNote.Text());

        // [S-14268] A picture of the note shows the head as it stands on the desktop; its buttons open nothing.
        _tools.Want(_picker, _pool is not null || _state == NoteState.Unbound);
    }

    /// <summary>[S-20297] Rolled up: how many notes this PC keeps (a picture's, its own).</summary>
    private void UpdateOverview()
        => Head.Overview(Glyphs.Note, _state == NoteState.Unbound ? PictureNotes.Length : _pool?.Notes.Count, static n => NotesStr.Notes_Head_Count.Plural(n));

    /// <summary>The shown note's name as it is kept; null while none is shown.</summary>
    private string? ShownName => _state switch
    {
        NoteState.Ready or NoteState.Unreadable => _pool?.Find(_shownId)?.Title,
        NoteState.Unbound => _pictureName,
        _ => null,
    };

    // -----------------------------------------------------------------------------------------
    // The picker
    // -----------------------------------------------------------------------------------------

    private void OnPickerClick()
    {
        if (_pool is null || _detached)
        {
            // A picture's picker opens nothing: there is no pool behind it.
            return;
        }

        OpenPicker(_pool.Notes, _shownId);
    }

    /// <summary>[S-1364] [S-20236] The picker's menu under it: every note with when it was written (the shown one checked), then New note.</summary>
    private void OpenPicker(IReadOnlyList<NoteMeta> notes, string? shownId)
    {
        var now = Now;
        var entries = new List<ItemMenuEntry>();
        foreach (var pick in NoteMenus.Picker(notes, shownId, NotesStr.Notes_NamePlaceholder.Text(), NotesStr.Notes_NewNote.Text(), at => NotePhrase.Written(at) is { } written ? NotePhrase.When(Strings.Current, written, now) : null))
        {
            if (pick.Id is { } id)
            {
                entries.Add(new ItemMenuEntry(null, pick.Title, () => Pick(id), Checked: pick.Shown, Detail: pick.Written));
            }
            else
            {
                entries.Add(ItemMenuEntry.Separator);
                entries.Add(new ItemMenuEntry(Glyphs.Add, pick.Title, NewNote));
            }
        }

        // A small card has no bar: the menu stands at what it says.
        ItemMenu.Open(_fullPicker is { } full ? full : Barred && _picker.Visibility == Visibility.Visible ? _picker : this, entries);
    }

    /// <summary>
    /// [S-20236] Rename the shown note in the head, in its name's own place (root [S-18802]; a double-click on the name does
    /// it too): Enter or leaving it keeps the words, Escape takes them back.
    /// </summary>
    private void Rename()
    {
        if (ShownName is not { } name || _state == NoteState.Unreadable)
        {
            return;
        }

        var id = _shownId;
        Head.Rename(name, kept =>
        {
            if (kept is not null && !_detached && id is not null && _pool?.Find(id) is not null)
            {
                _pool.Rename(id, HeadLayout.CleanTitle(kept, string.Empty));
            }
        }, takeKeys: _pool is not null);
    }

    // -----------------------------------------------------------------------------------------
    // The search ([S-20237])
    // -----------------------------------------------------------------------------------------

    /// <summary>[S-20237] The notes the head's search found, on the row item base: the name over a line of the text round the find.</summary>
    private readonly ItemList _found;

    private static readonly ItemPart[] FoundParts = [ItemPart.Title, ItemPart.Subtitle];

    private ItemList NewFound(IWidgetHost host) => new(host)
    {
        Margin = default,
        TakesStatus = false,

        // The density the lists with a head start on: two lines, as many notes in sight as they reach.
        Arrangement = ItemStyle.DenseList,
        Visibility = Visibility.Collapsed,
        CanOpen = () => _surface is not { EditMode: true } && _state != NoteState.Unbound,
        Opened = item => OpenFound(item.Id),
    };

    /// <summary>Whether the head's search has words in it: what it found stands in the note's place.</summary>
    private bool Finding => !string.IsNullOrWhiteSpace(Head.Query);

    private void OnSearch(string query)
    {
        if (_detached)
        {
            return;
        }

        // What was just typed in the note is searched too.
        Flush();
        UpdateBody();
        UpdatePhrase();
    }

    /// <summary>
    /// The notes holding the words. The pool keeps every text it has read, so a search reads each note's file once at most
    /// and every further letter looks through texts in memory.
    /// </summary>
    private void ShowFound()
    {
        // A picture of the note looks through its own notes, never through those on this PC.
        var pool = _state == NoteState.Unbound ? null : _pool;
        var found = NoteSearch.Find(pool?.Notes ?? PictureNotes, id => pool is null ? PictureText(id) : TextOf(pool.Read(id)), Head.Query, NotesStr.Notes_NamePlaceholder.Text());
        if (found.Count == 0)
        {
            _found.ShowState(new ItemListState(StatusKind.Empty, Str.Kit_HeadNoMatch.Text()));
            return;
        }

        _found.Show([.. found.Select(f => new Item(f.Id, f.Name, Subtitle: f.Line))], new ItemDraw([], ItemShape.Of(FoundParts, [])), FoundParts);
    }

    private static string? TextOf(NoteRead read) => read.Status == NoteReadStatus.Found ? read.Text : null;

    /// <summary>A note chosen among those found: it opens and the search ends.</summary>
    private void OpenFound(string id)
    {
        Pick(id);
        Head.CloseSearch();
    }

    /// <summary>Enter or Down in the search: the first note found takes the cursor.</summary>
    private void PickFound()
    {
        if (Finding && _found.WantsKeys)
        {
            _found.Point(0);
        }
    }

    /// <summary>[S-20237] The keys are the found notes' list's alone: a note itself takes them through its text.</summary>
    public bool WantsKeys => !_detached && !_frame.TakesNoKeys && Finding && _found.WantsKeys;

    public bool HandleKey(WidgetKey key) => WantsKeys && _found.HandleKey(key);

    // -----------------------------------------------------------------------------------------
    // Commands
    // -----------------------------------------------------------------------------------------

    /// <summary>Show another note in this widget. What was typed goes to the note it was typed in first.</summary>
    private void Pick(string id)
    {
        if (_detached || string.Equals(id, _config.NoteId, StringComparison.Ordinal))
        {
            return;
        }

        Flush();
        _config.NoteId = id;
        _surface?.RequestSave();
        Resolve();
    }

    private void NewNote()
    {
        if (_pool is null || _detached)
        {
            return;
        }

        Pick(_pool.Create(NotesStr.Notes_NewName.Text()));

        if (_state == NoteState.Ready)
        {
            Write();
        }
    }

    /// <summary>
    /// [S-1364] Delete after asking: the text cannot be recovered. Every widget showing the note then
    /// says it was deleted ([S-1347]) — this one too; it is not handed another note.
    /// </summary>
    private async Task DeleteAsync(string id)
    {
        try
        {
            if (_pool?.Find(id) is not { } note)
            {
                return;
            }

            if (await AskToDeleteAsync(note.Title).ConfigureAwait(true) && !_detached)
            {
                if (id == _shownId)
                {
                    // Nothing typed into it may land after the delete.
                    _dirty = false;
                    _saveTimer?.Stop();
                }

                _pool?.Delete(id);
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "could not delete the note", ex);
        }
    }

    /// <summary>
    /// [S-1500] The question beside the head's "…", which is where the delete was chosen; under the widget when the head
    /// has no "…" standing.
    /// </summary>
    private Task<bool> AskToDeleteAsync(string title) => ConfirmDialog.AskAsync(
        _more.XamlRoot is not null && _more.Visibility == Visibility.Visible && _more.ActualWidth > 0 ? _more : this,
        NotesStr.WidgetsC_Notes_DeleteConfirmTitle.Text(),
        Str.Common_Delete.Text(),
        NotesStr.WidgetsC_Notes_DeleteConfirmBody.Format(("name", title)));
}
