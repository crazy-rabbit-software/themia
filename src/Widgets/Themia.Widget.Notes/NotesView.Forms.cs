using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Notes;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Samples;
using Themia.Sdk.WinUI.Cards;
using Themia.Widget.Notes;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21721] [S-23544] How the note stands in its card (<see cref="NoteForms"/>): its text, under its title bar where there is room for one, or
/// what is in it in a small card.
/// </summary>
internal sealed partial class NotesView
{
    private readonly BarHold _hold = new();
    private readonly NoteSmallView _small = new() { Visibility = Visibility.Collapsed };
    private readonly TextRuler _ruler = new();
    private NoteForm _form = NoteForm.Page;
    private WidgetArea? _area;
    private bool _bare;

    /// <summary>The words that say the note was not saved, empty while it is.</summary>
    private string _unsaved = string.Empty;

    /// <summary>The card has no room for the note's lines: it says what is in it.</summary>
    private bool Small => _form is not (NoteForm.Page or NoteForm.Text);

    /// <summary>The title bar stands, wherever the user has it.</summary>
    private bool Barred => _form == NoteForm.Page && _config.Head.Place != HeadPlace.Hidden;

    // ---- the text's insets ------------------------------------------------------------------------------

    private (double Side, double Top) TextInset => NoteForms.PageInset(_config.Head, Barred, _bare);

    /// <summary>What stands after the text: the inset, what is past its widest, and the room of the not-saved mark where no title bar has it.</summary>
    private double TextEnd
    {
        get
        {
            var side = TextInset.Side;
            var past = _area is { } area ? Math.Max(0, area.Width - (2 * side) - NoteForms.Widest) : 0;
            return side + Math.Max(past, _form == NoteForm.Text && _unsaved.Length > 0 ? FamilyShape.Icon + FamilySpace.S1 : 0);
        }
    }

    /// <summary>The title bar as the config has it, or none in a card too small for it; the text's insets follow it.</summary>
    private void StandHead()
    {
        if (_area is { } area)
        {
            var form = NoteForms.Fit(_config.Head, area.Width, area.Height);
            _tools.NameGivesWayFirst = NoteForms.NameCut(area.Width, _bare, HeadForms.IconRoom(_config.Head) + _ruler.Wide(Head.Title, FamilyType.BodyStrong));
            _form = _hold.Holds(_config.Head, room: form == NoteForm.Page) ? NoteForm.Page : form;
        }

        _editor.Narrow = _form == NoteForm.Text && !IsFullScreen;
        if (_form == NoteForm.Page || _config.Head.Place == HeadPlace.Hidden)
        {
            _frame.Show(_config.Head);
        }
        else
        {
            var hidden = _config.Head.Clone();
            hidden.Place = HeadPlace.Hidden;
            if (Finding)
            {
                Head.CloseSearch();
            }

            _frame.Show(hidden);
        }

        PadText();
    }

    private void PadText()
    {
        if (!_editor.Made)
        {
            return;
        }

        var side = _fullRoom is { } room ? NoteForms.FullInset(room.ActualWidth) : 0;
        var padding = _fullRoom is null
            ? new Thickness(TextInset.Side, TextInset.Top, TextEnd, _editor.Box.Padding.Bottom)
            : new Thickness(side, 0, side, _editor.Box.Padding.Bottom);
        if (_editor.Box.Padding != padding)
        {
            _editor.Box.Padding = padding;
            FitLinesSoon();
        }
    }

    // ---- said -------------------------------------------------------------------------------------------

    /// <summary>[S-21721] What is in the note, in a card with no room for its lines.</summary>
    private void Say() => _small.Show(_form, NoteSaid.Of(ShownName ?? string.Empty, NoteReading.Of(_editor.Text, ShownName), _unsaved.Length > 0, NotesStr.Notes_Placeholder.Text()), _bare, _unsaved);

    /// <summary>[S-21723] What the bar says beside the name; the head shows it where the name, it and the buttons all stand whole.</summary>
    private void UpdatePhrase()
    {
        if (_detached)
        {
            return;
        }

        // [S-1362] Not saved: the words in the warning's colour where they stand (the search button gives them its room), else its glyph; never both.
        var unsaved = _unsaved.Length > 0;
        var phrase = _state is NoteState.Ready or NoteState.Unbound && _area is { } area && Barred && !Finding
            ? NotePhrase.Bar(area.Width, NoteReading.Open(NoteReading.Of(_editor.Text)).Count, WrittenAt, Now, unsaved,
                words => NoteForms.Holds(area.Width, _bare, HeadForms.IconRoom(_config.Head) + _ruler.Wide(Head.Title, FamilyType.BodyStrong), _ruler.Wide(words, FamilyType.Caption), Head.Buttons))
            : string.Empty;
        Head.Phrase = ItemFact.Of(phrase, unsaved ? ColourRole.Caution : ColourRole.TextSecondary);

        // [S-21721] A small card has the mark in the count's place.
        TellFullScreen();
        _status.Show(unsaved && phrase.Length == 0 && !Small ? [_unsaved] : [], busy: false, false);
    }

    private DateTimeOffset Now => _state == NoteState.Unbound ? SampleDay.Now : DateTimeOffset.Now;

    private DateTimeOffset? WrittenAt
        => NotePhrase.Written(_state == NoteState.Unbound ? PictureNotes[0].UpdatedAt : _pool?.Find(_shownId)?.UpdatedAt ?? 0);

    /// <summary>The keys in the note's text: a new note is made to be written in.</summary>
    private void Write()
    {
        if (!_detached && ShowsText)
        {
            // After what the new note asked to be laid out.
            DispatcherQueue.TryEnqueue(() =>
            {
                BuildEditor();
                if (!_detached && _editor.Made)
                {
                    _editor.Box.Focus(FocusState.Programmatic);
                }
            });
        }
    }
}
