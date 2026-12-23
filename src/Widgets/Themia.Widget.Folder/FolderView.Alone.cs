using Microsoft.UI.Xaml;
using Themia.App.Services.Files;
using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.Folder;

namespace Themia.App.Widgets;

/// <summary>
/// [S-20842] The forms a small card takes: the files' icons in one line with the list's name ([S-20849]), and the list as one item
/// (<see cref="ItemFace"/>) where the card holds neither.
/// </summary>
internal partial class FolderView
{
    private readonly BarHold _hold = new();
    private ItemFace? _face;

    /// <summary>[S-20842] [S-20841] The form of the card's size: the whole list while the head is all of it, or opens again.</summary>
    private FolderForm FormNow()
    {
        var form = FolderLayout.FormOf(_card, _config);
        return _hold.Holds(_config.Head, room: FolderForms.HasBar(form)) ? FolderForm.Whole : form;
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

    /// <summary>Whether the list is drawn as one item or one line now, not as files of their own.</summary>
    private bool IsAlone => _plan is { Form: FolderForm.Alone or FolderForm.Strip };

    private MarksView? _strip;

    /// <summary>Show the list as one item or one line, or the list again (<paramref name="alone"/> false).</summary>
    private void ShowAlone(bool alone)
    {
        var strip = alone && _plan is { Form: FolderForm.Strip };
        _frame.Visibility = alone ? Visibility.Collapsed : Visibility.Visible;
        if (_strip is not null)
        {
            _strip.Visibility = strip ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_face is not null)
        {
            _face.Visibility = alone && !strip ? Visibility.Visible : Visibility.Collapsed;
        }

        if (strip)
        {
            ShowStrip();
            return;
        }

        if (!alone)
        {
            return;
        }

        if (_face is null)
        {
            _face = new ItemFace(_widgetHost);
            _face.List.Arrangement = ItemStyle.List;
            _face.List.Alone = true;
            _face.List.Lead = (_, side) => _source.Headline is { } entry ? HeadlineIcon(entry, side) : null;
            Children.Add(_face);
        }

        _face.Show(
            new Item("list", _source.Title, new ItemLead(_source.Glyph, Key: _source.Headline?.FullPath), End: ItemEnd.Reading(_source.Count(_total), string.Empty)),
            new ItemDraw([], default));
        _face.Size(_area);
    }

    /// <summary>[S-20849] The list's name, as many of its files' icons as the line holds, and how many files there are.</summary>
    private void ShowStrip()
    {
        if (_strip is null)
        {
            // The view stands the card's inset under its top edge; one line stands in the middle of all of it.
            Children.Add(_strip = new MarksView { Margin = new Thickness(0, -FamilySpace.Inset, 0, 0) });
        }

        var files = _shown;
        _strip.Open = i => OpenEntry(files[i]);
        _strip.Show([.. files.Select(FileNamesDisplay)], i => OverviewIcon(files[i], FamilyShape.Icon), string.Join('|', files.Take(RenderCap).Select(f => f.FullPath)));
        _strip.Strip(_source.Title, _source.Count(_total), _area.Width, _area.Height + FamilySpace.Inset);
    }

    /// <summary>The folder's icon, large enough for a card that draws the item several times its size.</summary>
    private IconSlot HeadlineIcon(FolderEntry entry, double side)
    {
        var icon = IconBox(entry, side);
        _ = icon.LoadAsync(() => _widgetHost.FileIcons.IconAsync(entry, IconPixels(side * 4)));
        return icon;
    }
}
