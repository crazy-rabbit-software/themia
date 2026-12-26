using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Themia.App.Services.Tasks;
using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Kit;
using Windows.System;
using Themia.Widget.Tasks;

namespace Themia.App.Widgets;

/// <summary>
/// [S-24563] The list picker in the title bar (root [S-24560]): the lists to switch to, over every account and this PC; [S-614] and
/// Rename list… for the one shown, renamed in the head's title ([S-18850]). An account list is renamed at the provider through the account's
/// queue ([S-2610]); a list on this PC in the pool every widget shares ([S-603]).
/// </summary>
internal sealed partial class TasksView
{
    /// <summary>[S-18850] The head's box (the search or the title's rename) has the keys.</summary>
    private bool _heading;

    /// <summary>[S-24563] What the picker offers now. A picture's chevron opens nothing: its lists are not there to choose.</summary>
    private IReadOnlyList<HeadChoice> PickerLines()
        => _detached || _service is not { } service || _widgetHost.IsPreview ? []
            : TaskPicks.Lines(_config, [.. service.Accounts.Select(a => Offered(service, a))], service.Local.Lists, service.Local.Writable, ShowPicked, () => service.Local.Create(LocalTaskLists.NewListName));

    /// <summary>An account's lists as the service holds them; those not read yet are asked for and there the next time it opens.</summary>
    private static TaskPickAccount Offered(ITaskSource service, TaskAccount account)
    {
        if (account.Problem is not null)
        {
            return new TaskPickAccount(account.Id, account.Label, null, TasksStr.WidgetsC_Tasks_Settings_List_SignInAgain.Text());
        }

        var read = ReadForPickerAsync(service, account.Id);
        return !read.IsCompleted ? new(account.Id, account.Label, null, TasksStr.Todo_LoadingLists.Text())
            : read.Result is { } lists ? new(account.Id, account.Label, lists)
            : new(account.Id, account.Label, null, TasksStr.WidgetsC_Tasks_Settings_List_Failed.Text());
    }

    /// <summary>The lists of every account, asked once so the picker opens on them: the service holds them and asks nothing twice.</summary>
    private void WarmPicker()
    {
        if (_widgetHost.IsPreview || _service is not { } service)
        {
            return;
        }

        foreach (var account in service.Accounts.Where(static a => a.Problem is null))
        {
            _ = ReadForPickerAsync(service, account.Id);
        }
    }

    /// <summary>An account's lists, null where they could not be read.</summary>
    private static async Task<IReadOnlyList<TaskListInfo>?> ReadForPickerAsync(ITaskSource service, string accountId)
    {
        try
        {
            return await service.ListsAsync(accountId).ConfigureAwait(true);
        }
        catch (AccountException ex)
        {
            Log.Debug(Scope, $"the picker could not read the lists of {accountId}: {ex.Message}");
            return null;
        }
    }

    /// <summary>A pick has written the config, as the widget's page does: kept, and the list shown.</summary>
    private void ShowPicked()
    {
        if (_detached)
        {
            return;
        }

        Head.CloseSearch();
        _surface?.RequestSave();
        Resubscribe();
        Rebind();
    }

    /// <summary>[S-612] Rename list…, in the bar, for the one shown where it may be renamed.</summary>
    private WidgetAction[] RenameAction()
        => !_detached && CanRenameShown ? [new WidgetAction(Glyphs.Rename, TasksStr.WidgetsC_Tasks_RenameListEllipsis.Text(), () => RenameInHead(Head.Title))] : [];

    private TaskListInfo? ShownList()
        => _feed is { IsToday: false } feed ? feed.Lists?.FirstOrDefault(l => l.Id == feed.ListId) : null;

    private static string Display(string name) => string.IsNullOrWhiteSpace(name) ? TasksStr.WidgetsC_Tasks_UntitledList.Text() : name;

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

        if (TodayShown)
        {
            return TasksStr.Todo_TodayList.Text();
        }

        var name = ShownList()?.Name ?? _config.ListName;
        return _feed is null && string.IsNullOrEmpty(_config.OneList?.ListId)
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
        Head.Title = ListTitle();
        Head.Renames = CanRenameShown ? () => RenameInHead(Head.Title) : null;
    }

    /// <summary>
    /// [S-614] [S-18850] Rename the shown list in the head's title (root [S-18802]): Enter or leaving it commits, Escape does
    /// not. The one rename of a list here: the box under the picker is gone.
    /// </summary>
    private void RenameInHead(string current)
        => Head.Rename(current, name =>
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
            if (list.Id == _config.OneList?.ListId)
            {
                // The name the header shows while the lists load next time.
                _config.ListName = clean;
                _surface?.RequestSave();
            }

            _ = _service.RenameListAsync(feed.AccountId, list, clean);
        }
    }
}
