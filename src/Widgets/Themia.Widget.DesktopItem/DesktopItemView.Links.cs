using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Sdk;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-11930] [S-11934] [S-11945] [S-11949] The desktop icon's place on the links. A desktop item
/// is its file, folder or link by its path (<see cref="LinkKeys.LocalFileLink"/>; This PC, the Recycle
/// Bin and every other shell item are none). An own icon whose target is an executable is that app
/// (<see cref="OwnIconRules.AppKey"/>); one whose target is a file or a folder is that file
/// (<see cref="OwnIconRules.FileKey"/>, its stored path); a site, a location, a Settings page and a
/// layout take no part. The pointer on the icon points at what it is (<see cref="LinkTopics.HoveredApp"/>,
/// <see cref="LinkTopics.HoveredFile"/>). An icon that is the app or file another widget points at, or the app picked
/// (<see cref="LinkTopics.SelectedApp"/>), is marked as every card is ([S-24533]); the other icons stay as they are. A click keeps
/// its meaning (select, open): a desktop icon never picks.
/// </summary>
internal sealed partial class DesktopItemView
{
    private readonly WidgetLinks _links = new();
    private LinkCard? _card;

    /// <summary>The icon's own hover is its highlight.</summary>
    private LinkCard Card => _card ??= new LinkCard(_links, this, fills: false, LinkTopics.HoveredApp, LinkTopics.SelectedApp, LinkTopics.HoveredFile);

    private void JoinLinks()
    {
        _links.Join(_surface?.Links);
        Card.Publishes(this);
    }

    private void LeaveLinks()
    {
        Card.Release();
        _links.Leave();
    }

    /// <summary>What the icon is now.</summary>
    private void LinkIcon() => Card.Is(LinkTie.It(LinkTopics.HoveredApp, App), LinkTie.It(LinkTopics.HoveredFile, App is null ? LinkedFile : null));

    private AppLink? App => Own && !_config.IsLayout && OwnIconRules.AppKey(_target) is { } key ? new AppLink(key) : null;

    private FileLink? LinkedFile => Own
        ? _config.IsLayout ? null : OwnIconRules.FileKey(_target)
        : Item is { Kind: not DesktopItemKind.ShellItem } item ? LinkKeys.LocalFileLink(item.Key) : null;
}
