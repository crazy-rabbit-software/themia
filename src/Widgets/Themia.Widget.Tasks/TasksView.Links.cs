using Microsoft.UI.Xaml;
using Themia.Core.Links;
using Themia.Core.Tasks;
using Themia.Sdk.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-24541] The tasks on the links: a row is its task, the same one in another list of tasks, and belongs to the day it is due. Its hover and its menu
/// are the list's own.
/// </summary>
internal sealed partial class TasksView
{
    private readonly WidgetLinks _links = new();
    private LinkLights? _lights;

    private LinkLights RowLights => _lights ??= new LinkLights(_links, LinkTopics.HoveredTask, LinkTopics.HoveredDate);

    private void LinkRow(KitItem item, FrameworkElement row) => RowLights.Mark(row, Ties(item));

    private IReadOnlyList<LinkTie> Ties(KitItem? item)
    {
        if (item is null || TaskOf(item) is not { } task)
        {
            return [];
        }

        TaskLink? link = LocalTarget(task) is { } local ? new TaskLink(local.ListId, local.TaskId)
            : Target(task) is { } target ? new TaskLink(target.Feed.AccountId, target.Task.Id)
            : null;
        return LinkTie.All(
        [
            LinkTie.It(LinkTopics.HoveredTask, link),
            LinkTie.Of(LinkTopics.HoveredDate, TaskDue.Day(task.DueRaw, TimeZoneInfo.Local) is { } day ? new DateLink(day) : null),
        ]);
    }
}
