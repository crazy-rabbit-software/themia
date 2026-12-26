using Themia.Sdk.Kit;

namespace Themia.Core.Links;

/// <summary>
/// [S-24531] [S-11965] The parts one widget draws (rows, cells, marks) by their ties and how each stands, apart from drawing them. Under this widget's
/// own pointer the part under it alone is lit. What another widget points at means the parts of <see cref="LinkTie.Meant"/>: they stay as they are and
/// every other part steps back; where it means none, nothing changes ([S-11900]). A picked value ([S-3302]) lights every part that is it.
/// <para>
/// What the board holds is read when asked, never remembered from the last change heard ([S-11964]).
/// </para>
/// </summary>
/// <typeparam name="TPart">A drawn part; compared by reference.</typeparam>
public sealed class LinkPartsState<TPart>
    where TPart : class
{
    private readonly Func<LinkTopicId, LinkHeld?> _elsewhere;
    private readonly Action<IReadOnlyList<LinkTie>> _publish;
    private readonly Func<LinkTopicId, object?> _picked;
    private readonly Dictionary<TPart, IReadOnlyList<LinkTie>> _parts = new(ReferenceEqualityComparer.Instance);
    private IReadOnlyList<LinkTie> _own = [];
    private TPart? _ownPart;

    /// <summary>How many parts are meant and picked now.</summary>
    private int _meant, _picks;

    /// <param name="elsewhere">What another widget points at, by topic.</param>
    /// <param name="publish">This widget's pointer is on a thing of these ties; none: it left.</param>
    /// <param name="picked">What is picked, by the hover topic of the same thing; null: the widget shows no pick.</param>
    public LinkPartsState(Func<LinkTopicId, LinkHeld?> elsewhere, Action<IReadOnlyList<LinkTie>> publish, Func<LinkTopicId, object?>? picked = null)
    {
        ArgumentNullException.ThrowIfNull(elsewhere);
        ArgumentNullException.ThrowIfNull(publish);
        (_elsewhere, _publish, _picked) = (elsewhere, publish, picked ?? (static _ => null));
    }

    /// <summary>[S-11902] A graph's marks step back beside the one under this widget's own pointer and the one picked, too.</summary>
    public bool Graph { get; init; }

    /// <summary>Whether another widget points at something this one shows.</summary>
    public bool Meets => _meant > 0;

    /// <summary>A part of <paramref name="ties"/> (none: a part that is nothing, which still steps back beside one that is). True: how the parts drawn before stand changed with it.</summary>
    public bool Set(TPart part, IReadOnlyList<LinkTie> ties)
    {
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(ties);
        var (meant, picks) = (_meant > 0, _picks > 0);
        Count(part, -1);
        _parts[part] = ties;
        Count(part, 1);
        return meant != _meant > 0 || (Graph && picks != _picks > 0);
    }

    /// <summary>A part taken down: forgotten, and with it the pointer on it (no leave is heard from a part that is gone); one drawn in its place hears the pointer come.</summary>
    public void Forget(TPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        Count(part, -1);
        _parts.Remove(part);
        if (ReferenceEquals(part, _ownPart))
        {
            Point([]);
        }
    }

    /// <summary>Every part forgotten (the widget draws its parts again).</summary>
    public void ForgetAll()
    {
        _parts.Clear();
        (_meant, _picks) = (0, 0);
        if (_ownPart is not null)
        {
            Point([]);
        }
    }

    /// <summary>The pointer came onto <paramref name="part"/>: what it is, is pointed at. False for a part that is nothing.</summary>
    public bool Enter(TPart part)
    {
        if (!_parts.TryGetValue(part, out var ties) || ties.Count == 0)
        {
            return false;
        }

        (_own, _ownPart) = (ties, part);
        _publish(ties);
        Read();
        return true;
    }

    /// <summary>The pointer left <paramref name="part"/>: when it was the one under it, this widget's hover goes.</summary>
    public bool Leave(TPart part)
    {
        if (!ReferenceEquals(part, _ownPart))
        {
            return false;
        }

        Point([]);
        return true;
    }

    /// <summary>
    /// [S-3307] The keyboard cursor is on a thing of <paramref name="ties"/> (none: it let go), or the widget points at one
    /// without a part: publish it. Nothing here is lit for it.
    /// </summary>
    public void Point(IReadOnlyList<LinkTie> ties)
    {
        ArgumentNullException.ThrowIfNull(ties);
        (_own, _ownPart) = (ties, null);
        _publish(ties);
        Read();
    }

    /// <summary>Another widget changed what is pointed at or picked: this widget's own pointer is no longer it.</summary>
    public void Heard(bool hover = true)
    {
        if (hover)
        {
            (_own, _ownPart) = ([], null);
        }

        Read();
    }

    /// <summary>[S-11901] How <paramref name="part"/> is lit: picked wins, then the one under this widget's pointer, then what is meant by another's.</summary>
    public LinkLight Light(TPart part)
        => !_parts.TryGetValue(part, out var ties) ? LinkLight.None
            : Picked(ties) ? LinkLight.Picked
            : ReferenceEquals(part, _ownPart) ? LinkLight.Pointed
            : Meant(ties) ? LinkLight.Meant : LinkLight.None;

    /// <summary>[S-24532] The factor on a part's own opacity: whole, or the links' less beside the parts meant.</summary>
    public double Strength(TPart part)
    {
        if (!_parts.TryGetValue(part, out var ties))
        {
            return 1;
        }

        if (_meant > 0)
        {
            return Meant(ties) || (Graph && Picked(ties)) ? 1 : LinkEmphasis.Others(pointed: true, picked: Graph && _picks > 0);
        }

        if (!Graph || Picked(ties) || Same(ties))
        {
            return 1;
        }

        return LinkEmphasis.Others(pointed: _ownPart is not null, picked: _picks > 0);
    }

    /// <summary>Whether a part is what this widget's own pointer is on: the part itself, or one drawn for the same thing.</summary>
    private bool Same(IReadOnlyList<LinkTie> ties) => _ownPart is not null && ties.Any(t => t.Is && _own.Contains(t));

    private bool Meant(IReadOnlyList<LinkTie> ties) => _own.Count == 0 && ties.Any(t => _elsewhere(t.Topic) is { } held && t.Meant(held));

    private bool Picked(IReadOnlyList<LinkTie> ties) => ties.Any(t => t.Is && t.Value.Equals(_picked(t.Topic)));

    private void Count(TPart part, int by)
    {
        if (_parts.TryGetValue(part, out var ties))
        {
            _meant += Meant(ties) ? by : 0;
            _picks += Picked(ties) ? by : 0;
        }
    }

    private void Read()
    {
        (_meant, _picks) = (0, 0);
        foreach (var part in _parts.Keys)
        {
            Count(part, 1);
        }
    }
}
