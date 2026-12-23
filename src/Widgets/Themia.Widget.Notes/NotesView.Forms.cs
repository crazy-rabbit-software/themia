using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Notes;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;

namespace Themia.App.Widgets;

/// <summary>[S-20847] The forms a small note takes (<see cref="NoteForms"/>): the text without its title bar, then its first line as one item.</summary>
internal sealed partial class NotesView
{
    private readonly BarHold _hold = new();
    private NoteForm _form = NoteForm.Titled;
    private WidgetArea? _area;
    private ItemFace? _face;

    /// <summary>What stands over the text now.</summary>
    private double TextTop => NoteForms.TopOf(_config.Head, _form == NoteForm.Titled);

    /// <summary>The title bar as the config has it, or none while the card's text needs its room; the text's top follows it.</summary>
    private void StandHead()
    {
        if (_area is { } area)
        {
            var form = NoteForms.Fit(_config.Head, area.Width, area.Height);
            _tools.NameGivesWayFirst = area.Width >= NoteForms.ButtonsLeast;
            _form = _hold.Holds(_config.Head, room: form == NoteForm.Titled) ? NoteForm.Titled : form;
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

        var padding = _editor.Box.Padding;
        if (Math.Abs(padding.Top - TextTop) > 0.01)
        {
            _editor.Box.Padding = new Thickness(FamilySpace.Inset, TextTop, FamilySpace.Inset, padding.Bottom);
            FitLinesSoon();
        }
    }

    /// <summary>The first line as one item where the card holds no line of the text; an empty note and one that cannot be shown keep their message.</summary>
    private void ShowAlone(bool alone)
    {
        _frame.Visibility = alone ? Visibility.Collapsed : Visibility.Visible;
        if (!alone || _area is not { } area)
        {
            if (_face is not null)
            {
                _face.Visibility = Visibility.Collapsed;
            }

            return;
        }

        if (_face is null)
        {
            _face = new ItemFace(_host);
            _face.List.Arrangement = ItemStyle.List;
            _face.List.Alone = true;

            // The note owns the card's top edge: there is no inset over it to take back.
            _face.List.Margin = default;
            Children.Add(_face);
        }

        _face.Visibility = Visibility.Visible;
        _face.Show(new Item("note", NoteSearch.FirstLine(_editor.Text), new ItemLead(Glyphs.Note)), new ItemDraw([], default));

        // A face takes the area of a view under the card's top inset.
        _face.Size(area with { Height = Math.Max(1, area.Height - FamilySpace.Inset) });
    }
}
