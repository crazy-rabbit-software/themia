using Microsoft.UI.Xaml;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Sdk.Items;

namespace Themia.Widget.TopProcesses;

/// <summary>
/// [S-11930] The process list's place on its view's links: grouped, an item is its program (<see cref="ProcessItem.App"/>,
/// keyed as screen time keys it, [S-11932]); one item per process is none ([S-11965]). The pointer on it, or the keyboard
/// cursor ([S-3307]), publishes the app (<see cref="LinkTopics.HoveredApp"/>); an item lights in place for the app pointed at
/// (the item layer's hover fill) or picked (<see cref="LinkTopics.SelectedApp"/>: the selected fill and the accent pill)
/// anywhere on the view. A click keeps its own meaning: the list never picks.
/// </summary>
internal sealed partial class TopProcessesView
{
    private readonly WidgetLinks _links = new();
    private LinkLights? _lights;

    /// <summary>Each item shown by its id: the app it is, or null.</summary>
    private Dictionary<string, string?> _apps = new(StringComparer.Ordinal);

    private LinkLights Apps => _lights ??= new LinkLights(_links, LinkTopics.HoveredApp, LinkTopics.SelectedApp);

    /// <summary>An item the list drew: its app, where it is one.</summary>
    private void LinkItem(Item item, FrameworkElement view)
    {
        if (item.Id.Length > 0)
        {
            Apps.Row(view, [LinkTie.It(LinkTopics.HoveredApp, AppOf(item))]);
        }
    }

    /// <summary>The list draws its items again: the old ones are forgotten.</summary>
    private void ForgetItems() => Apps.Clear();

    /// <summary>[S-3307] The keyboard cursor publishes its item's app as the hover; none when it lets go.</summary>
    private void PointCursor(Item? item) => Apps.Point(LinkTie.It(LinkTopics.HoveredApp, item is null ? null : AppOf(item)));

    private AppLink? AppOf(Item item) => _apps.GetValueOrDefault(item.Id) is { } key ? new AppLink(key) : null;
}
