using Microsoft.UI.Xaml;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Items;

namespace Themia.Widget.Fence;

/// <summary>
/// [S-20844] The forms a small fence takes (<see cref="FenceForms"/>), as the host counts them for the icons it lays: its items'
/// small icons where no whole icon box stands ([S-20849], <see cref="MarksView"/>), and the fence as one item where those say too
/// little (<see cref="ItemFace"/>, an empty one its message).
/// </summary>
internal sealed partial class FenceView
{
    private readonly BarHold _hold = new();
    private FenceForm _form = FenceForm.Titled;
    private ItemFace? _face;
    private MessageView? _message;
    private MarksView? _marks;

    /// <summary>The title bar's height as it stands now: none where it is hidden or has no room.</summary>
    private double Bar => FenceForms.HasBar(_form) ? Cells.Title : 0;

    /// <summary>Whether there is a title bar to rename in and to ask beside.</summary>
    private bool HasBar => FenceForms.HasBar(_form) && _config.Head.Place != HeadPlace.Hidden;

    /// <summary>[S-20844] [S-20841] The form of the fence's box now; its title bar stays while it is rolled up into it or opens again.</summary>
    private FenceForm FormNow()
    {
        if (!(ActualWidth > 0) || !(ActualHeight > 0))
        {
            return _form;
        }

        var cells = Cells;
        var form = FenceForms.Fit(_config, ActualWidth, ActualHeight, cells.Title, cells.Box);
        return _hold.Holds(_config.Head, room: FenceForms.HasBar(form)) ? FenceForm.Titled : form;
    }

    /// <summary>Stand the parts of <see cref="FormNow"/>: the title bar as the config has it or not at all, and the one item in place of both.</summary>
    private void Stand()
    {
        _form = FormNow();

        // [S-20217] Edge to edge over items' cards alone: a form without icon boxes is one card, and its bar has that card's insets.
        _frame.Apart = Apart && FenceForms.HoldsIcons(_form);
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

        // The bar's insets and what it leaves out are its card's width's; its height is the display's title rows.
        if (ActualWidth > 0 && ActualHeight > 0)
        {
            _frame.Size(new WidgetArea(ActualWidth, ActualHeight));
            _frame.Band = Cells.Title;
        }

        var small = _form is FenceForm.Marks or FenceForm.Strip or FenceForm.Alone;
        _frame.Visibility = small ? Visibility.Collapsed : Visibility.Visible;
        var items = FenceForms.HoldsIcons(_form) ? [] : MarkItems();
        var count = Searches || _fixture.On ? items.Count : _previewed ?? _config.Items.Count;
        ShowMarks(items, count);
        if (small && count == 0)
        {
            if (_message is null)
            {
                Children.Add(_message = new MessageView { Margin = default });
            }

            _message.Show(StatusKind.Empty, FenceModule.Glyph, _empty.Text);
        }
        else
        {
            _message?.Hide();
        }

        if (_form != FenceForm.Alone || count == 0)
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

    /// <summary>The items a small form draws itself, those the title bar's search finds.</summary>
    private List<DesktopItem> MarkItems()
        => HeadSearch.Filter(Searches || _fixture.On ? ShownItems() : [.. _config.Items.Select(_host.DesktopItems.Find).OfType<DesktopItem>()], Head.Query, item => [item.Name]) is var found ? [.. found] : [];

    /// <summary>[S-20849] The items' icons under the title bar, alone, or in one line with the fence's name and count.</summary>
    private void ShowMarks(List<DesktopItem> items, int count)
    {
        if (_form is not (FenceForm.TitledMarks or FenceForm.Marks or FenceForm.Strip) || items.Count == 0 || RollUps.IsUp(_config))
        {
            if (_marks is not null)
            {
                _marks.Visibility = Visibility.Collapsed;
            }

            return;
        }

        if (_marks is null)
        {
            Children.Add(_marks = new MarksView());
        }

        _marks.Visibility = Visibility.Visible;
        _marks.Open = Acts && !Searches ? i => _host.DesktopItems.Open(items[i].Key) : null;
        _marks.Show([.. items.Select(i => i.Name)], i => OverviewIcon(items[i], FamilyShape.Icon), string.Join('|', items.Select(i => i.Key)));
        var titled = _form == FenceForm.TitledMarks;
        var foot = titled && _config.Head.Place == HeadPlace.Bottom;
        _marks.Margin = titled ? new Thickness(0, foot ? 0 : Bar, 0, foot ? Bar : 0) : default;
        if (_form == FenceForm.Strip)
        {
            _marks.Strip(HeadLayout.Title(_config.Name, FenceStr.Fence_Label.Text()), LocaleFormat.Integer(count), ActualWidth, ActualHeight);
        }
        else
        {
            var grid = ItemGrids.Of(this);
            _marks.Cells(ActualWidth, Math.Max(1, ActualHeight - Bar), grid.Whole(FamilyShape.Row1), titled, grid.Raster);
        }
    }
}
