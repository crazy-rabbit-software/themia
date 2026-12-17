using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.System;
using Themia.Widget.Tasks;

namespace Themia.App.Widgets;

/// <summary>
/// [S-614] The list picker on the card menu ([S-12481]): the lists to switch to, and Rename list… for the
/// one shown, renamed in the head's title ([S-18850]). An account list is renamed at the provider through the account's
/// queue ([S-2610]); a list on this PC in the pool every widget shares ([S-603]).
/// </summary>
internal sealed partial class TasksView
{
    /// <summary>[S-18850] The head's box (the search or the title's rename) has the keys.</summary>
    private bool _heading;

    /// <summary>
    /// [S-612] [S-12481] The list picker on the card menu: a line per other list to switch to, and Rename
    /// list… for the one shown, while there are lists to pick from.
    /// </summary>
    private IEnumerable<WidgetAction> PickerActions()
        => PickerEntries()
            .Where(e => !e.IsSeparator && e.Checked != true && e.Action is not null)
            .Select(e => new WidgetAction(e.Glyph ?? Glyphs.Task, e.Text, e.Action!));

    private TaskListInfo? ShownList()
        => _feed is { IsToday: false } feed ? feed.Lists?.FirstOrDefault(l => l.Id == feed.ListId) : null;

    private IEnumerable<ItemMenuEntry> PickerEntries()
    {
        var entries = new List<ItemMenuEntry>();
        if (_detached || _service is null)
        {
            return entries;
        }


        if (IsLocal)
        {
            foreach (var list in _local?.Lists ?? [])
            {
                var id = list.Id;
                entries.Add(new ItemMenuEntry(null, Display(list.Name), () => PickLocal(id), Checked: id == _localListId));
            }

            if (_local is { Writable: true } && _local.Find(_localListId) is { } shown)
            {
                entries.Add(ItemMenuEntry.Separator);
                entries.Add(new ItemMenuEntry(Glyphs.Rename, TasksStr.WidgetsC_Tasks_RenameListEllipsis.Text(), () => RenameInHead(shown.Name)));
            }
        }
        else if (_feed is { Lists: { } lists } feed)
        {
            entries.Add(new ItemMenuEntry(null, TasksStr.Todo_TodayList.Text(), () => PickAccountList(TaskRules.TodayListId, string.Empty), Checked: feed.IsToday));

            foreach (var list in lists)
            {
                var (id, name) = (list.Id, list.Name);
                entries.Add(new ItemMenuEntry(null, Display(name), () => PickAccountList(id, name), Checked: !feed.IsToday && id == feed.ListId));
            }

            if (!feed.ReadOnly && TaskRules.CanRename(ShownList()))
            {
                entries.Add(ItemMenuEntry.Separator);
                entries.Add(new ItemMenuEntry(Glyphs.Rename, TasksStr.WidgetsC_Tasks_RenameListEllipsis.Text(), () => RenameInHead(ShownList()?.Name ?? string.Empty)));
            }
        }

        return entries;
    }

    private static string Display(string name) => string.IsNullOrWhiteSpace(name) ? TasksStr.WidgetsC_Tasks_UntitledList.Text() : name;

    /// <summary>Show another account list here, as the settings' list box does: its own order starts empty.</summary>
    private void PickAccountList(string id, string name)
    {
        if (_detached || (id == _config.ListId && id.Length > 0))
        {
            return;
        }

        _config.ListId = id;
        _config.ListName = name;
        _config.TaskOrder = [];
        _surface?.RequestSave();
        Rebind();
    }

    private void PickLocal(string id)
    {
        if (_detached || id == _config.LocalListId)
        {
            return;
        }

        _config.LocalListId = id;
        _surface?.RequestSave();
        Rebind();
    }

    /// <summary>
    /// [S-18850] The head's title: the list shown (Today, a list on this PC, an account's list), else the kind's own word while
    /// there is none (root [S-18802]).
    /// </summary>
    private string ListTitle()
    {
        if (IsLocal)
        {
            return _local?.Find(_localListId) is { } local ? Display(local.Name) : TasksStr.WidgetsA_Catalog_Tasks_Label.Text();
        }

        if (_feed is { IsToday: true } || TaskRules.IsToday(_config.ListId))
        {
            return TasksStr.Todo_TodayList.Text();
        }

        var name = ShownList()?.Name ?? _config.ListName;
        return _feed is null && string.IsNullOrEmpty(_config.ListId)
            ? TasksStr.WidgetsA_Catalog_Tasks_Label.Text()
            : HeadLayout.Title(name, TasksStr.WidgetsA_Catalog_Tasks_Label.Text());
    }

    /// <summary>[S-18850] Whether the list shown may be renamed here (a list on this PC that can be written, an account's own list).</summary>
    private bool CanRenameShown
        => IsLocal
            ? _local is { Writable: true } && _local.Find(_localListId) is not null
            : _feed is { ReadOnly: false, IsToday: false } && TaskRules.CanRename(ShownList());

    private void Retitle()
    {
        _head.Title = ListTitle();
        _head.Renames = CanRenameShown ? () => RenameInHead(_head.Title) : null;
    }

    /// <summary>
    /// [S-614] [S-18850] Rename the shown list in the head's title (root [S-18802]): Enter or leaving it commits, Escape does
    /// not. The one rename of a list here: the box under the picker is gone.
    /// </summary>
    private void RenameInHead(string current)
        => _head.Rename(current, name =>
        {
            if (name is not null && !_detached && !_widgetHost.IsPreview)
            {
                RenameShownList(name);
            }

            Retitle();
        }, takeKeys: !_widgetHost.IsPreview);

    /// <summary>[S-614] A blank or unchanged name writes nothing; To Do's own lists and Today are never offered.</summary>
    private void RenameShownList(string typed)
    {
        if (_service is null)
        {
            return;
        }

        if (IsLocal)
        {
            if (_local?.Find(_localListId) is { } local && TaskRules.RenameTo(local.Name, typed) is { } name)
            {
                _service.Local.Rename(local.Id, name);
            }

            return;
        }

        if (_feed is { } feed && ShownList() is { } list && TaskRules.RenameTo(list.Name, typed) is { } clean)
        {
            if (list.Id == _config.ListId)
            {
                // The name the header shows while the lists load next time.
                _config.ListName = clean;
                _surface?.RequestSave();
            }

            _ = _service.RenameListAsync(feed.AccountId, list, clean);
        }
    }
}
