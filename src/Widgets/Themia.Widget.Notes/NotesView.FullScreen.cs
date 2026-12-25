using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Notes;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Notes;

namespace Themia.App.Widgets;

/// <summary>
/// [S-23715] The note over the whole display (<see cref="FullScreen"/>): the card's own text control moves there and back, so it is one text with one
/// undo history, saved as ever, and the card behind it has none to write in. Under a toolbar with the note's name and the picker the text stands
/// in a column in the middle, the display's whole width scrolling it. What was read on the card stands at the top there too, and back.
/// </summary>
internal sealed partial class NotesView
{
    private FullScreen? _full;
    private Grid? _fullRoom;
    private TextBlock? _fullName;
    private TextBlock? _fullUnsaved;
    private Border? _fullPicker;

    /// <summary>Where the text stood on the card and then full screen, so a note nobody scrolled comes back to the very line; null once another note is shown.</summary>
    private (string Text, NotePlace Card, NotePlace? Full)? _came;

    /// <summary>The text is in its other place and not laid out there yet: what it has to show, and whether the keys are its.</summary>
    private (NotePlace At, bool Keys)? _landing;

    private bool IsFullScreen => _full is not null;

    private void EnterFullScreen()
    {
        if (_detached || IsFullScreen || !Editable || !IsLoaded || XamlRoot is null || _surface is not { } surface)
        {
            return;
        }

        // The note, not what a search found; and its control, which a small card never made.
        Head.CloseSearch();
        Head.EndRename(null);
        var stood = ShowsText;
        ShowsText = true;
        BuildEditor();
        if (!_editor.Made)
        {
            Log.Warn(Scope, "the note's text could not be made; it does not go full screen");
            UpdateBody();
            return;
        }

        var box = _editor.Box;
        var place = stood && box.ActualHeight > 0 ? _editor.Place() : default;
        _came = (_editor.Text, place, null);
        _landing = (place, true);
        _frame.Body.Children.Remove(box);

        _fullName = Family.Text(FamilyType.BodyStrong);
        _fullName.MaxWidth = NoteForms.Widest / 2;
        _fullName.VerticalAlignment = VerticalAlignment.Center;
        _fullUnsaved = Family.Text(FamilyType.Caption, ColourRole.Caution);
        _fullUnsaved.VerticalAlignment = VerticalAlignment.Center;
        _fullPicker = ToolLine.Tool(Family.Glyph(Glyphs.ChevronDown), FamilyShape.LineButton, NotesStr.WidgetsC_Notes_ChooseNote.Text(), OnPickerClick);
        var tools = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = FamilySpace.S1,
            Padding = new Thickness(FamilySpace.S2, 0, 0, 0),
            Children = { _fullName, _fullPicker, _fullUnsaved },
        };

        _fullRoom = new Grid { Children = { box }, Margin = new Thickness(0, 0, 0, FamilySpace.S6) };
        _fullRoom.SizeChanged += (_, _) => PadText();
        _full = FullScreen.Open(this, surface, tools, _fullRoom, OnLeavingFullScreen, OnLeftFullScreen);
        StandHead();
        Lay();
    }

    private void OnLeavingFullScreen()
    {
        if (_landing is null)
        {
            var now = _editor.Place();
            _landing = (_came is { Full: { } full } came ? NotePlace.Back(came.Card, full, now, came.Text == _editor.Text) : now, _editor.Box.FocusState != FocusState.Unfocused);
        }
    }

    private void OnLeftFullScreen(bool keepsKeys)
    {
        var box = _editor.Box;
        _fullRoom?.Children.Clear();
        (_full, _fullRoom, _fullName, _fullUnsaved, _fullPicker, _came) = (null, null, null, null, null, null);
        _landing = _landing is { } landing && !_detached ? (landing.At, landing.Keys && keepsKeys) : null;
        _editorFocused = false;
        _frame.Add(box);
        StandHead();
        Lay();
        Flush();
        UpdateKeyboard();
    }

    /// <summary>The text is laid out where it came to: it shows what it did where it was, with the caret where it was.</summary>
    private void Land()
    {
        if (_landing is not { } landing || !ShowsText)
        {
            _landing = null;
            return;
        }

        _landing = null;
        PadText();
        _editor.Stand(landing.At);
        if (landing.Keys)
        {
            _editor.Box.Focus(FocusState.Programmatic);
        }

        if (_came is { } came && IsFullScreen)
        {
            _editor.Box.UpdateLayout();
            _came = came with { Full = _editor.Place() };
        }
    }

    /// <summary>The toolbar's words: the note's name, and that it was not saved.</summary>
    private void TellFullScreen()
    {
        if (_fullName is not { } name || _fullUnsaved is not { } unsaved || _fullPicker is not { } picker)
        {
            return;
        }

        name.Text = Head.Title;
        unsaved.Text = _unsaved;
        unsaved.Visibility = Seen(_unsaved.Length > 0);
        ToolLine.Retip(picker, NotesStr.WidgetsC_Notes_ChooseNote.Text());
    }
}
