using Themia.Core.Geometry;

namespace Themia.Core.Widgets;

/// <summary>[S-25020] One widget as the fade sees it.</summary>
/// <param name="Id">The widget.</param>
/// <param name="Body">Its box on the display, or that of the cards it is joined with ([S-2240]): they fade as one.</param>
/// <param name="Fence">The fence that holds it, where it is a desktop icon in one: it fades with that fence.</param>
/// <param name="Fades">False for a widget the user excepted and for an icon that stands free on the desktop.</param>
/// <param name="Used">It is used now, wherever the pointer is: it has the keyboard, or something in it asks for attention.</param>
public readonly record struct FadeCard(string Id, DipRect Body, string? Fence, bool Fades, bool Used);

/// <summary>[S-25020] What fades and comes back as one: a widget, a fence with its icons, cards that are joined.</summary>
public sealed class FadeUnit
{
    private readonly List<string> _members = [];

    internal FadeUnit(DipRect box) => Box = box;

    /// <summary>The ids of the widgets in it.</summary>
    public IReadOnlyList<string> Members => _members;

    public DipRect Box { get; }

    /// <summary>One of its widgets is used wherever the pointer is.</summary>
    public bool Used { get; private set; }

    /// <summary>The pointer is on it or close to it.</summary>
    public bool Near { get; internal set; }

    internal void Take(FadeCard card)
    {
        _members.Add(card.Id);
        Used |= card.Used;
    }

    /// <summary>[S-25021] Whether a point of the display is on it or within <see cref="IdleFade.Reach"/> of it.</summary>
    public bool Reaches(double x, double y)
        => x >= Box.X - IdleFade.Reach && x <= Box.Right + IdleFade.Reach && y >= Box.Y - IdleFade.Reach && y <= Box.Bottom + IdleFade.Reach;
}

/// <summary>
/// [S-25019] When the widgets of one display fade because nobody uses them, and when they come back. It holds no timer: whoever drives it passes the
/// time and is told when something is next due, or that nothing is, so an idle desktop costs nothing.
/// </summary>
public sealed class IdleFade
{
    /// <summary>[S-25021] How close to a widget the pointer counts as on it, in DIPs.</summary>
    public const double Reach = 24;

    private sealed class Rest
    {
        public TimeSpan Since;
        public bool Used;
        public bool Faded;
    }

    private readonly Dictionary<string, Rest> _rests = new(StringComparer.Ordinal);
    private List<FadeUnit> _units = [];

    public IReadOnlyList<FadeUnit> Units => _units;

    /// <summary>Whether <paramref name="id"/> is faded now.</summary>
    public bool IsFaded(string id) => _rests.TryGetValue(id, out var rest) && rest.Faded;

    /// <summary>[S-25020] The widgets that stand on the display now. What was near the pointer still is, where it still stands.</summary>
    public void Stand(IReadOnlyList<FadeCard> cards)
    {
        ArgumentNullException.ThrowIfNull(cards);
        var near = _units.Where(u => u.Near).SelectMany(u => u.Members).ToHashSet(StringComparer.Ordinal);
        var units = new List<FadeUnit>();
        var byBody = new Dictionary<DipRect, FadeUnit>();
        var byId = new Dictionary<string, FadeUnit>(StringComparer.Ordinal);
        foreach (var card in cards.Where(c => c.Fades && c.Fence is null))
        {
            if (!byBody.TryGetValue(card.Body, out var unit))
            {
                byBody[card.Body] = unit = new FadeUnit(card.Body);
                units.Add(unit);
            }

            unit.Take(card);
            byId[card.Id] = unit;
        }

        foreach (var card in cards.Where(c => c.Fence is not null))
        {
            // The icons of a fence that does not fade do not either.
            if (byId.TryGetValue(card.Fence!, out var fence))
            {
                fence.Take(card);
            }
        }

        foreach (var unit in units)
        {
            unit.Near = unit.Members.Any(near.Contains);
        }

        _units = units;
        var stand = units.SelectMany(u => u.Members).ToHashSet(StringComparer.Ordinal);
        foreach (var gone in _rests.Keys.Where(id => !stand.Contains(id)).ToList())
        {
            _rests.Remove(gone);
        }
    }

    /// <summary>[S-25021] The pointer is at this point of the display, or (null) not on it. True where that changed what it is near.</summary>
    public bool PointAt(DipPoint? at)
    {
        var changed = false;
        foreach (var unit in _units)
        {
            var near = at is { } p && unit.Reaches(p.X, p.Y);
            changed |= near != unit.Near;
            unit.Near = near;
        }

        return changed;
    }

    /// <summary>
    /// [S-25019] How everything stands at <paramref name="now"/>: a unit that is used is whole, one that was not for <paramref name="after"/> is faded.
    /// </summary>
    /// <param name="now">A time that never goes back.</param>
    /// <param name="after">How long unused until it fades; null: nothing fades.</param>
    /// <param name="allUsed">Everything is used (edit mode, a drag over the display).</param>
    /// <returns>How long until the next one fades; null: nothing is on its way, and no timer is needed.</returns>
    public TimeSpan? Pass(TimeSpan now, TimeSpan? after, bool allUsed)
    {
        if (after is not { } wait)
        {
            _rests.Clear();
            return null;
        }

        TimeSpan? next = null;
        foreach (var unit in _units)
        {
            var used = allUsed || unit.Used || unit.Near;

            // Cards that only now became one: the one used last speaks for all.
            var since = now;
            var known = unit.Members.Select(id => _rests.GetValueOrDefault(id)).OfType<Rest>().ToList();
            if (!used && known.Count > 0 && !known.Any(r => r.Used))
            {
                since = known.Max(r => r.Since);
            }

            var faded = !used && now - since >= wait;
            if (!used && !faded && (next is null || since + wait - now < next))
            {
                next = since + wait - now;
            }

            foreach (var id in unit.Members)
            {
                if (!_rests.TryGetValue(id, out var rest))
                {
                    _rests[id] = rest = new Rest();
                }

                (rest.Since, rest.Used, rest.Faded) = (since, used, faded);
            }
        }

        return next;
    }

    /// <summary>[S-25021] Everything counts as used at <paramref name="now"/>: the time starts again for all (a view that came up, an icon looked for).</summary>
    public void Touch(TimeSpan now)
    {
        foreach (var rest in _rests.Values)
        {
            (rest.Since, rest.Faded) = (now, false);
        }
    }
}
