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
/// [S-21721] [S-21722] How the note stands in its card (<see cref="NoteForms"/>): read under its title bar, its first words in a small card, and
/// the text to write in while the user does.
/// </summary>
internal sealed partial class NotesView
{
    private readonly BarHold _hold = new();
    private readonly NoteReadView _reader = new();
    private readonly NoteSmallView _small = new() { Visibility = Visibility.Collapsed };
    private readonly TextRuler _ruler = new();
    private NoteForm _form = NoteForm.Page;
    private WidgetArea? _area;
    private bool _bare;

    /// <summary>[S-21722] The user clicked the note's words: its text stands until the keys leave it.</summary>
    private bool _writing;

    /// <summary>The words that say the note was not saved, empty while it is.</summary>
    private string _unsaved = string.Empty;

    /// <summary>The card has no room for the note under a bar: it says its words alone.</summary>
    private bool Small => _form is not (NoteForm.Page or NoteForm.Writing);

    /// <summary>The title bar stands, wherever the user has it.</summary>
    private bool Barred => _form == NoteForm.Page && _config.Head.Place != HeadPlace.Hidden;

    /// <summary>The name that stands over the note, so its first heading need not say it again; null where none does.</summary>
    private string? NameOver => Barred || Small ? ShownName : null;

    // ---- the text's insets ------------------------------------------------------------------------------

    private (double Side, double Top) TextInset => NoteForms.PageInset(_config.Head, Barred, _bare);

    /// <summary>What stands over the text to write in: the page's top, and what keeps the clicked line where it was ([S-21722]).</summary>
    private double TextTop => TextInset.Top + _drop;

    /// <summary>What stands under the last whole line at least.</summary>
    private static double TextFoot => 0;

    /// <summary>What stands after the text: the inset, what is past its widest, and the room of the not-saved mark where no title bar has it.</summary>
    private double TextEnd
    {
        get
        {
            var side = TextInset.Side;
            var past = _area is { } area ? Math.Max(0, area.Width - (2 * side) - NoteForms.Widest) : 0;
            return side + Math.Max(past, _form == NoteForm.Writing && _unsaved.Length > 0 ? FamilyShape.Icon + FamilySpace.S1 : 0);
        }
    }

    /// <summary>The title bar as the config has it, or none in a card too small for it; the text's insets follow it.</summary>
    private void StandHead()
    {
        if (_area is { } area)
        {
            var form = NoteForms.Fit(_config.Head, area.Width, area.Height);
            _tools.NameGivesWayFirst = NoteForms.NameCut(area.Width, _bare, _ruler.Wide(Head.Title, FamilyType.BodyStrong));
            _form = _hold.Holds(_config.Head, room: form == NoteForm.Page) ? NoteForm.Page : form != NoteForm.Page && _writing ? NoteForm.Writing : form;
        }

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

        var padding = new Thickness(TextInset.Side, TextTop, TextEnd, _editor.Box.Padding.Bottom);
        if (_editor.Box.Padding != padding)
        {
            _editor.Box.Padding = padding;
            FitLinesSoon();
        }
    }

    // ---- read -------------------------------------------------------------------------------------------

    /// <summary>The note's words as the card has room for them.</summary>
    private void Read()
    {
        var lines = NoteReading.Of(_editor.Text, NameOver);
        var hint = NotesStr.Notes_Placeholder.Text();
        if (Small)
        {
            _small.Show(_form, NoteSaid.Of(NameOver ?? string.Empty, lines, _unsaved.Length > 0, hint), _bare, _unsaved);
            return;
        }

        var bar = Barred && _area is { } card ? HeadLayout.Height(card.Grid(), _config.Head.Place) : 0;
        var low = _area is { } area && NoteForms.Low(area.Height - bar);
        var open = low ? NoteReading.Open(lines) : [];

        // A low card has room for what is still to do; a note with nothing to do shows its lines there too.
        _reader.Show(open.Count > 0 ? open : lines, _editor.Text.Length, open.Count > 0, hint, TextInset, (_area?.Width ?? 0, _area?.Height ?? 0));
    }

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
                words => NoteForms.Holds(area.Width, _bare, _ruler.Wide(Head.Title, FamilyType.BodyStrong), _ruler.Wide(words, FamilyType.Caption), buttons: unsaved ? 2 : 3))
            : string.Empty;
        Head.Phrase = ItemFact.Of(phrase, unsaved ? ColourRole.Caution : ColourRole.TextSecondary);

        // [S-21721] A small card has the mark in the count's place.
        _status.Show(unsaved && phrase.Length == 0 && !Small ? [_unsaved] : [], busy: false, false);
    }

    private DateTimeOffset Now => _state == NoteState.Unbound ? SampleDay.Now : DateTimeOffset.Now;

    private DateTimeOffset? WrittenAt
        => NotePhrase.Written(_state == NoteState.Unbound ? PictureNotes[0].UpdatedAt : _pool?.Find(_shownId)?.UpdatedAt ?? 0);

    // ---- ticked -----------------------------------------------------------------------------------------

    /// <summary>[S-21722] A task's ring was clicked: that line is written, at once, and nothing else changes.</summary>
    private void OnTicked(int line)
    {
        if (_detached || !Editable || !_editor.Tick(line))
        {
            return;
        }

        Flush();
        Lay();
    }

    // ---- written in -------------------------------------------------------------------------------------

    /// <summary>What the text to write in scrolls by, or stands lower by, so the clicked line is where it was read; and the line, until that is done.</summary>
    private double _lead, _drop;
    private (int Line, double Baseline)? _clicked;
    private bool _leading;

    private void OnPicked(int at, int line, double baseline) => Write(at, (line, baseline));

    /// <summary>A click on the words of a small card opens the text to write in, in a card that holds a line of it.</summary>
    private void OnSmallTapped(object sender, TappedRoutedEventArgs args)
    {
        if (_area is { } area && area.Width >= NoteForms.WriteLeast.Width && area.Height >= NoteForms.WriteLeast.Height)
        {
            args.Handled = true;
            Write(_editor.Text.Length, null);
        }
    }

    /// <summary>[S-21722] The text to write in stands in the note's place, the caret at <paramref name="at"/>, the clicked line with its baseline as it was read.</summary>
    private void Write(int at, (int Line, double Baseline)? clicked)
    {
        if (_detached || !Editable || Finding)
        {
            return;
        }

        OpenText(at, clicked);
        DispatcherQueue.TryEnqueue(() =>
        {
            if (!_detached && !_editor.Box.Focus(FocusState.Pointer))
            {
                StopWriting();
            }
        });
    }

    private void OpenText(int at, (int Line, double Baseline)? clicked)
    {
        if (!_editor.Made)
        {
            BuildEditor();
        }

        _writing = true;
        (_lead, _drop) = (0, 0);
        StandHead();
        UpdateBody();
        _editor.Shown();
        _editor.PlaceCaret(at);
        _clicked = clicked;
        FitLinesSoon();
    }

    /// <summary>Once the text is laid out: how far its clicked line stands from where it was read.</summary>
    private void StandLine()
    {
        if (_clicked is not { } clicked || _editor.BaselineOf(clicked.Line) is not { } baseline)
        {
            return;
        }

        _clicked = null;
        var off = Math.Round(TextTop + baseline - clicked.Baseline);
        (_lead, _drop) = (Math.Max(0, off), Math.Max(0, -off));
        _leading = _lead > 0;
        PadText();
    }

    /// <summary>The text scrolls by its lead once it can; scrolled back up by the user, it has none any more.</summary>
    private void ScrollToLead()
    {
        if (!_leading || _editor.Scroller is not { } scroll)
        {
            return;
        }

        _leading = false;
        scroll.UpdateLayout();
        scroll.ChangeView(null, _lead, null, disableAnimation: true);
        scroll.ViewChanged -= OnTextScrolled;
        scroll.ViewChanged += OnTextScrolled;
    }

    private void OnTextScrolled(object? sender, ScrollViewerViewChangedEventArgs args)
    {
        if (!args.IsIntermediate && _lead > 0 && !_leading && sender is ScrollViewer scroll && scroll.VerticalOffset < _lead - 1)
        {
            _lead = 0;
            FitLinesSoon();
        }
    }

    /// <summary>The text's menu closed and the keys did not come back to the text.</summary>
    private void OnMenuLeft() => DispatcherQueue.TryEnqueue(() =>
    {
        if (!_detached && !_editorFocused && !_editor.InMenu)
        {
            StopWriting();
        }
    });

    /// <summary>[S-21722] The note to read again, the caret's line where it was written.</summary>
    private void StopWriting()
    {
        if (!_writing)
        {
            return;
        }

        var line = _editor.Caret.Line;
        var baseline = _editor.BaselineOf(line) - _editor.Scroller?.VerticalOffset + TextTop;
        _writing = false;
        (_lead, _drop, _clicked, _leading) = (0, 0, null, false);
        StandHead();
        UpdateBody();
        if (baseline is { } stood && !Small && !_detached)
        {
            _reader.Bring(line, stood);
        }
    }
}
