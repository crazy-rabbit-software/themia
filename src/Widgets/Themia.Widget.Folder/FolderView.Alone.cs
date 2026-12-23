using Microsoft.UI.Xaml;
using Themia.App.Services.Files;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.Folder;

namespace Themia.App.Widgets;

/// <summary>
/// [S-20842] The forms a small card takes: the head giving way to the files, and the list as one item
/// (<see cref="ItemFace"/>) where the card holds none of them.
/// </summary>
internal partial class FolderView
{
    private readonly BarHold _hold = new();
    private ItemFace? _face;

    /// <summary>[S-20842] [S-20841] The form of the card's size: the whole list while the head is all of it, or opens again.</summary>
    private FolderForm FormNow()
    {
        var form = FolderLayout.FormOf(_area, _config);
        return _hold.Holds(_config.Head, room: form <= FolderForm.Titled) ? FolderForm.Whole : form;
    }

    /// <summary>Stand the head as the config has it, or not at all while the card's content needs its room; a search it held is let go with it.</summary>
    private void StandHead(bool stands)
    {
        if (stands || _config.Head.Place == HeadPlace.Hidden)
        {
            _frame.Show(_config.Head);
            return;
        }

        var hidden = _config.Head.Clone();
        hidden.Place = HeadPlace.Hidden;
        if (Head.Searching || _search.Length > 0)
        {
            Head.CloseSearch();
            _search = string.Empty;
            _itemsKey = string.Empty;
        }

        _frame.Show(hidden);
    }

    /// <summary>Whether the list is drawn as one item now.</summary>
    private bool IsAlone => _plan is { Form: FolderForm.Alone };

    /// <summary>Show the list as one item, or the list again (<paramref name="alone"/> false).</summary>
    private void ShowAlone(bool alone)
    {
        _frame.Visibility = alone ? Visibility.Collapsed : Visibility.Visible;
        if (!alone)
        {
            if (_face is not null)
            {
                _face.Visibility = Visibility.Collapsed;
            }

            return;
        }

        if (_face is null)
        {
            _face = new ItemFace(_widgetHost);
            _face.List.Arrangement = ItemStyle.List;
            _face.List.Alone = true;
            _face.List.Lead = (_, side) => _headline is { } entry ? HeadlineIcon(entry, side) : null;
            Children.Add(_face);
        }

        _face.Visibility = Visibility.Visible;
        _headline = _source.Headline;
        var newest = _headline is { IsDirectory: false } file;

        // The newest file's icon says more than the first letters of its name: a card too narrow for those has the icon alone.
        // A click on the newest file opens it; a list's own is the card's ([S-2031]).
        _face.List.Opened = newest && _headline is { } opens ? _ => _source.Open(opens) : null;
        var item = newest && _headline is { } shown
            ? new Item(shown.FullPath, _area.Width < OneSize.BarLeast ? string.Empty : FileNamesDisplay(shown), new ItemLead(Glyphs.File, Key: shown.FullPath))
            : new Item(
                "list",
                _source.Title,
                new ItemLead(_headline is null ? Glyphs.Search : Glyphs.Folder, Key: _headline?.FullPath),
                End: ItemEnd.Reading(LocaleFormat.Integer(_total), string.Empty));
        _face.Show(item, new ItemDraw([], default));
        _face.Size(_area);
    }

    /// <summary>What the one item's picture is of: the folder, the newest file; null for a list that is neither.</summary>
    private FolderEntry? _headline;

    /// <summary>Its icon, large enough for a card that draws the item several times its size.</summary>
    private IconSlot HeadlineIcon(FolderEntry entry, double side)
    {
        var icon = IconBox(entry, side);
        _ = icon.LoadAsync(() => _widgetHost.FileIcons.IconAsync(entry, IconPixels(side * 4)));
        return icon;
    }
}
