using Microsoft.UI.Xaml;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Items;

namespace Themia.Widget.Fence;

/// <summary>
/// [S-20844] The forms a small fence takes (<see cref="FenceForms"/>), as the host counts them for the icons it lays: the title bar
/// giving way to one icon box, and the fence as one item where it holds none (<see cref="ItemFace"/>, an empty one its message).
/// </summary>
internal sealed partial class FenceView
{
    private readonly BarHold _hold = new();
    private FenceForm _form = FenceForm.Titled;
    private ItemFace? _face;
    private MessageView? _message;

    /// <summary>The title bar's height as it stands now: none where it is hidden or has given way.</summary>
    private double Bar => _form == FenceForm.Titled ? Cells.Title : 0;

    /// <summary>Whether there is a title bar to rename in and to ask beside.</summary>
    private bool HasBar => _form == FenceForm.Titled && _config.Head.Place != HeadPlace.Hidden;

    /// <summary>[S-20844] [S-20841] The form of the fence's box now; its title bar stays while it is rolled up into it or opens again.</summary>
    private FenceForm FormNow()
    {
        if (!(ActualWidth > 0) || !(ActualHeight > 0))
        {
            return _form;
        }

        var cells = Cells;
        var form = FenceForms.Fit(_config, ActualWidth, ActualHeight, cells.Title, cells.Box);
        return _hold.Holds(_config.Head, room: form == FenceForm.Titled) ? FenceForm.Titled : form;
    }

    /// <summary>Stand the parts of <see cref="FormNow"/>: the title bar as the config has it or not at all, and the one item in place of both.</summary>
    private void Stand()
    {
        _form = FormNow();
        if (HasBar || _config.Head.Place == HeadPlace.Hidden)
        {
            _frame.Show(_config.Head);
        }
        else
        {
            var hidden = _config.Head.Clone();
            hidden.Place = HeadPlace.Hidden;
            _frame.Show(hidden);
        }

        var alone = _form == FenceForm.Alone;
        _frame.Visibility = alone ? Visibility.Collapsed : Visibility.Visible;
        if (!alone)
        {
            _message?.Hide();
            if (_face is not null)
            {
                _face.Visibility = Visibility.Collapsed;
            }

            return;
        }

        var count = Searches || _fixture.On ? ShownItems().Count : _previewed ?? _config.Items.Count;
        if (count == 0)
        {
            if (_message is null)
            {
                Children.Add(_message = new MessageView { Margin = default });
            }

            _message.Show(StatusKind.Empty, FenceModule.Glyph, _empty.Text);
            if (_face is not null)
            {
                _face.Visibility = Visibility.Collapsed;
            }

            return;
        }

        _message?.Hide();
        if (_face is null)
        {
            _face = new ItemFace(_host);
            _face.List.Arrangement = ItemStyle.List;
            _face.List.Alone = true;

            // The fence owns the card's top edge: there is no inset over it to take back.
            _face.List.Margin = default;
            Children.Add(_face);
        }

        _face.Visibility = Visibility.Visible;
        _face.Show(
            new Item("fence", HeadLayout.Title(_config.Name, FenceStr.Fence_Label.Text()), new ItemLead(FenceModule.Glyph), End: ItemEnd.Reading(LocaleFormat.Integer(count), string.Empty)),
            new ItemDraw([], default));
        _face.Size(new WidgetArea(ActualWidth, Math.Max(1, ActualHeight - FamilySpace.Inset)));
    }
}
