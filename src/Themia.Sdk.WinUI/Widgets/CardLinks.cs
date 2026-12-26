using Microsoft.UI.Xaml;
using Themia.Core.Links;

namespace Themia.App.Widgets;

/// <summary>
/// [S-24533] The whole place on the links of a view that shows one thing (today's date, a place's weather, a countdown's day): the pointer on
/// the card points at what it is, and the card is marked while another widget points at that. Its own look under the pointer is the view's. The view joins
/// it in Attach, says anew what it is whenever it draws (<see cref="Say"/>) and leaves in Detach; its bases do that for their kinds.
/// </summary>
public sealed class CardLinks
{
    private readonly WidgetLinks _links = new();
    private readonly FrameworkElement _view;
    private readonly Func<IEnumerable<LinkTie?>> _ties;
    private readonly LinkCard _card;

    /// <param name="view">The view, as a whole card.</param>
    /// <param name="ties">What it is and belongs to, asked whenever it draws.</param>
    /// <param name="topics">The topics of those, named by the kind.</param>
    public CardLinks(FrameworkElement view, Func<IEnumerable<LinkTie?>> ties, params LinkTopic[] topics)
    {
        _view = view ?? throw new ArgumentNullException(nameof(view));
        _ties = ties ?? throw new ArgumentNullException(nameof(ties));
        _card = new LinkCard(_links, view, fills: false, topics);
    }

    public void Join(IWidgetSurface? surface)
    {
        _links.Join(surface?.Links);
        _card.Publishes(_view);
        Say();
    }

    /// <summary>What the card shows may be another thing now.</summary>
    public void Say() => _card.Is(_ties());

    /// <summary>Safe twice.</summary>
    public void Leave()
    {
        _card.Release();
        _links.Leave();
    }
}
