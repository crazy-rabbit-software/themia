using Themia.Core.Links;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11930] [S-11932] [S-11965] The mixer's place on its view's links: grouped by app, a row is its app
/// (<see cref="MixerRules.AppKey"/>; the system sounds and a session whose process could not be read take
/// no part); ungrouped, a row is one session and takes no part. The pointer or the keyboard cursor on a row publishes the app
/// (<see cref="LinkTopics.HoveredApp"/>); a row lights for the app pointed at anywhere on the view (the item
/// layer's hover fill) and for the app picked there (<see cref="LinkTopics.SelectedApp"/>: the selected fill
/// and the accent pill), in place. A click keeps its meaning: the mixer never picks.
/// </summary>
internal sealed partial class MixerView
{
    private readonly WidgetLinks _links = new();
    private LinkLights? _apps;

    private LinkLights Apps => _apps ??= new LinkLights(_links, LinkTopics.HoveredApp, LinkTopics.SelectedApp);

    /// <summary>An item the list drew: its app.</summary>
    private void LinkItem(Themia.Sdk.Items.Item item, Microsoft.UI.Xaml.FrameworkElement view)
        => Apps.Row(view, [_shown.TryGetValue(item.Id, out var shown) ? AppOf(shown) : null]);

    /// <summary>The list draws its items again: the old ones are forgotten.</summary>
    private void ForgetItems() => Apps.Clear();

    /// <summary>[S-3307] The keyboard cursor publishes its item's app as the hover; none when it lets go. [S-1225] Its item takes the level keys.</summary>
    private void PointCursor(Themia.Sdk.Items.Item? item)
    {
        _cursor = item?.Id;
        Apps.Point(item is not null && _shown.TryGetValue(item.Id, out var shown) ? AppOf(shown) : null);
    }

    /// <summary>[S-24531] A row a program is that program; a row a session belongs to it.</summary>
    private LinkTie? AppOf(MixerRow row)
    {
        var app = MixerRules.AppKey(row) is { } key ? new AppLink(key) : null;
        return _config.GroupByApp ? LinkTie.It(LinkTopics.HoveredApp, app) : LinkTie.Of(LinkTopics.HoveredApp, app);
    }
}
