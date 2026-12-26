using Themia.Core.Links;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11950] The drive card's place on its view's links: the card is its drive (<see cref="LinkKeys.DriveLink"/>
/// of its root). The pointer on it publishes the drive (<see cref="LinkTopics.HoveredDrive"/>), and while the
/// drive is pointed at in another widget the card is marked ([S-24533]).
/// </summary>
internal sealed partial class DriveView
{
    private readonly WidgetLinks _links = new();
    private LinkCard? _card;

    private LinkCard Card => _card ??= new LinkCard(_links, this, fills: true, LinkTopics.HoveredDrive);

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

    /// <summary>The drive shown now is what the card is.</summary>
    private void LinkDrive() => Card.Is(LinkTie.It(LinkTopics.HoveredDrive, LinkKeys.DriveLink(_drive?.Root)));
}
