namespace Themia.Core.Links;

/// <summary>
/// [S-24533] What a whole card that is one thing (a drive's card, today's date) publishes and how it stands, apart from drawing it.
/// The pointer on a part the card publishes from points at its <see cref="Ties"/>; on the card itself it is lit as under the pointer ([S-11962]).
/// What another widget points at changes nothing on it: it has no other parts that could step back.
/// </summary>
public sealed class LinkCardState
{
    private readonly Action<IReadOnlyList<LinkTie>> _publish;
    private IReadOnlyList<LinkTie> _ties = [];
    private bool _onCard;

    /// <param name="publish">This card's pointer is on a thing of these ties; none: it left.</param>
    public LinkCardState(Action<IReadOnlyList<LinkTie>> publish)
    {
        ArgumentNullException.ThrowIfNull(publish);
        _publish = publish;
    }

    /// <summary>What the card is now and belongs to; none: it publishes nothing and is never lit.</summary>
    public IReadOnlyList<LinkTie> Ties
    {
        get => _ties;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (_ties.SequenceEqual(value))
            {
                return;
            }

            _ties = value;
            if (Pointing)
            {
                _publish(value);
            }
        }
    }

    /// <summary>Whether the pointer is on one of the parts the card publishes from.</summary>
    public bool Pointing { get; private set; }

    /// <summary>
    /// The pointer came onto a part the card publishes from: publish its thing. <paramref name="wholeCard"/>: the part
    /// is the card itself, which then shows the hover under its own pointer; a smaller part (a folder's header, its
    /// path) has its own hover and leaves the card as it is.
    /// </summary>
    public void Enter(bool wholeCard)
    {
        if (_ties.Count == 0)
        {
            return;
        }

        (Pointing, _onCard) = (true, wholeCard);
        _publish(_ties);
    }

    /// <summary>The pointer left (or the card let go of its parts): let go of the hover this card set.</summary>
    public void Leave()
    {
        if (!Pointing)
        {
            return;
        }

        (Pointing, _onCard) = (false, false);
        _publish([]);
    }

    /// <summary>How the whole card stands now.</summary>
    public LinkLight Light => _onCard && _ties.Count > 0 ? LinkLight.Pointed : LinkLight.None;
}
