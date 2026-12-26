namespace Themia.Core.Links;

/// <summary>
/// [S-24533] What a whole card that is one thing (a drive's card, today's date, a place's weather) publishes and how it stands, apart from drawing it.
/// The pointer on a part the card publishes from points at its <see cref="Ties"/>; on the card itself it is lit as under the pointer ([S-11962]).
/// While another widget points at what it is, it is marked ([S-24533]): it has no other parts that could step back.
/// <para>
/// [S-11964] What the board holds is read when asked, never remembered from the last change heard.
/// </para>
/// </summary>
public sealed class LinkCardState
{
    private readonly Func<LinkTopicId, LinkHeld?> _elsewhere;
    private readonly Action<IReadOnlyList<LinkTie>> _publish;
    private readonly Func<LinkTopicId, bool> _tells;
    private readonly Func<LinkTopicId, object?> _picked;
    private IReadOnlyList<LinkTie> _ties = [];
    private bool _onCard;

    /// <param name="elsewhere">What another widget points at, by topic.</param>
    /// <param name="publish">This card's pointer is on a thing of these ties; none: it left.</param>
    /// <param name="tells">[S-24540] Whether a mark for the topic says anything (cards of more than one place are shown); null: always.</param>
    /// <param name="picked">What is picked, by the hover topic of the same thing; null: the card shows no pick.</param>
    public LinkCardState(
        Func<LinkTopicId, LinkHeld?> elsewhere, Action<IReadOnlyList<LinkTie>> publish, Func<LinkTopicId, bool>? tells = null, Func<LinkTopicId, object?>? picked = null)
    {
        ArgumentNullException.ThrowIfNull(elsewhere);
        ArgumentNullException.ThrowIfNull(publish);
        (_elsewhere, _publish, _tells, _picked) = (elsewhere, publish, tells ?? (static _ => true), picked ?? (static _ => null));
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
    public LinkLight Light
        => _ties.Count == 0 ? LinkLight.None
            : _onCard ? LinkLight.Pointed
            : !Pointing && _ties.Any(Meant) ? LinkLight.Meant : LinkLight.None;

    private bool Meant(LinkTie tie)
        => (_elsewhere(tie.Topic) is { } held && tie.Meant(held) && _tells(tie.Topic)) || (tie.Is && tie.Value.Equals(_picked(tie.Topic)));
}
