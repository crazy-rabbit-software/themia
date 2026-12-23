using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Notes;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Widget.Notes;

namespace Themia.App.Widgets;

/// <summary>
/// [S-20847] The forms a small note takes (<see cref="NoteForms"/>): its words to read (<see cref="NoteGlanceView"/>), and the text to
/// write in while the user does.
/// </summary>
internal sealed partial class NotesView
{
    private readonly BarHold _hold = new();
    private NoteForm _form = NoteForm.Titled;
    private WidgetArea? _area;
    private NoteGlanceView? _glance;
    private bool _bare;

    /// <summary>[S-20854] The user clicked the words of a small note: its text stands until the keys leave it.</summary>
    private bool _writing;

    /// <summary>The words that say the note was not saved, empty while it is.</summary>
    private string _unsaved = string.Empty;

    /// <summary>What stands over the text now.</summary>
    private double TextTop => NoteForms.TopOf(_config.Head, _form == NoteForm.Titled);

    /// <summary>What stands after the text: the inset, and the room of the not-saved mark where no title bar has it.</summary>
    private double TextEnd => FamilySpace.Inset + (_form == NoteForm.Text && _unsaved.Length > 0 ? FamilyShape.Icon + FamilySpace.S1 : 0);

    /// <summary>The title bar as the config has it, or none in a card too small for it; the text's insets follow it.</summary>
    private void StandHead()
    {
        if (_area is { } area)
        {
            var form = NoteForms.Fit(_config.Head, area.Width, area.Height);
            _tools.NameGivesWayFirst = area.Width >= NoteForms.ButtonsLeast;
            _form = _hold.Holds(_config.Head, room: form == NoteForm.Titled) ? NoteForm.Titled : form == NoteForm.Glance && _writing ? NoteForm.Text : form;
        }

        if (_form == NoteForm.Titled || _config.Head.Place == HeadPlace.Hidden)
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
        var padding = _editor.Box.Padding;
        if (Math.Abs(padding.Top - TextTop) > 0.01 || Math.Abs(padding.Right - TextEnd) > 0.01)
        {
            _editor.Box.Padding = new Thickness(FamilySpace.Inset, TextTop, TextEnd, padding.Bottom);
            FitLinesSoon();
        }

        var bar = _form == NoteForm.Titled ? HeadLayout.Height(ItemGrids.Of(this), _config.Head.Place) : 0;
        _editor.Room = _area is { } area ? (area.Width - FamilySpace.Inset - TextEnd, area.Height - bar - TextTop - FamilySpace.Inset) : default;
    }

    /// <summary>The note's words where the card is too small to write in; an empty note and one that cannot be shown keep their message.</summary>
    private void ShowGlance(IReadOnlyList<GlanceLine> lines)
    {
        var shown = lines.Count > 0;
        _frame.Visibility = shown ? Visibility.Collapsed : Visibility.Visible;
        if (_glance is not null)
        {
            _glance.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
        }

        if (!shown || _area is not { } area)
        {
            return;
        }

        if (_glance is null)
        {
            _glance = new NoteGlanceView();
            _glance.Tapped += OnGlanceTapped;
            Children.Add(_glance);
        }

        // A Transparent card lays the view over its edges by the text's insets; these words keep to the card, in insets of their own.
        var inset = _bare ? Inset : ContentInset.None;
        _glance.Margin = new Thickness(inset.Side, inset.Top, inset.Side, inset.Foot);
        _glance.Show(lines, _unsaved);
        _glance.Size(area.Width - (2 * inset.Side), area.Height - inset.Top - inset.Foot);
    }

    /// <summary>A click on the words opens the text to write in, in a card that holds a line of it.</summary>
    private void OnGlanceTapped(object sender, TappedRoutedEventArgs args)
    {
        if (_detached || !Editable || _area is not { } area || area.Width < NoteForms.WriteLeast.Width || area.Height < NoteForms.WriteLeast.Height)
        {
            return;
        }

        args.Handled = true;
        _writing = true;
        StandHead();
        UpdateBody();
        DispatcherQueue.TryEnqueue(() =>
        {
            if (!_detached && !_editor.Box.Focus(FocusState.Pointer))
            {
                StopWriting();
            }
        });
    }

    private void StopWriting()
    {
        if (!_writing)
        {
            return;
        }

        _writing = false;
        StandHead();
        UpdateBody();
    }
}
