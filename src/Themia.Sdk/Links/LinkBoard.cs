using Themia.Core.Diagnostics;

namespace Themia.Core.Links;

/// <summary>[S-24530] What a topic holds for a widget the pointer is not on: the value, and whether it is only what the thing pointed at belongs to.</summary>
/// <param name="Value">The topic's value.</param>
/// <param name="Near">The thing pointed at is not this, it belongs to it: an event's day, a mail's sender.</param>
public readonly record struct LinkHeld(object Value, bool Near);

/// <summary>
/// [S-3300] What the user points at and has picked, by topic, shared by every widget shown on every display ([S-24550]).
/// <para>
/// Widgets take part through a <see cref="LinkMember"/> (<see cref="Join"/>): join in Attach,
/// dispose in Detach. A member never hears its own change ([S-3303]), so a widget that lights a
/// row and publishes it does not light it twice. UI thread only: the board has no lock, because
/// every caller is a widget view and every view lives on the one UI thread ([S-3306]).
/// </para>
/// <para>
/// [S-24535] A hover is its owner's at once and the others' once the pointer rests: until then they keep what they show, so
/// crossing a month's days flickers through nothing. A pick is everyone's at once.
/// </para>
/// </summary>
public sealed class LinkBoard
{
    private const string Scope = "links";

    /// <summary>[S-24535] How long the pointer rests on a thing before the other widgets show it, and as long until they let go.</summary>
    public static readonly TimeSpan Rest = TimeSpan.FromMilliseconds(80);

    /// <summary>What each topic holds now, and what the other members were told.</summary>
    private readonly Dictionary<LinkTopicId, Entry> _values = [];
    private readonly Dictionary<LinkTopicId, Entry> _told = [];

    /// <summary>The topics set since the others were told, with who set each last.</summary>
    private readonly Dictionary<LinkTopicId, LinkMember?> _changed = [];
    private readonly List<LinkMember> _members = [];
    private readonly Action? _ask;

    /// <param name="ask">Asked on every change of a hover: call <see cref="Settle"/> once it was not asked for <see cref="Rest"/>; null: settled at once (a render, a test).</param>
    public LinkBoard(Action? ask = null) => _ask = ask;

    /// <summary>[S-24535] The pointer rests: the others are told what it points at now.</summary>
    public void Settle() => Tell();

    /// <summary>Widgets taking part right now. A view that is not shown has none ([S-3305]).</summary>
    public int MemberCount => _members.Count;

    /// <summary>
    /// [S-11908] While the app is in edit mode nothing is published: a pointer over a card being arranged
    /// lights nothing elsewhere. Going quiet takes every hover away (telling the members); a selection stays.
    /// </summary>
    public bool Quiet
    {
        get => _quiet;
        set
        {
            _quiet = value;
            if (value)
            {
                LetGo();
            }
        }
    }

    private bool _quiet;

    /// <summary>[S-24536] Nothing is pointed at, for every member and at once (a menu opens); what is picked stays.</summary>
    public void LetGo()
    {
        foreach (var topic in LinkTopics.All.Where(t => t.Lifetime == LinkLifetime.Hover && _values.Remove(t.Id)))
        {
            _changed[topic.Id] = null;
        }

        Tell();
    }

    /// <summary>Take part: watch topics and publish to them until the member is disposed.</summary>
    public LinkMember Join()
    {
        var member = new LinkMember(this);
        _members.Add(member);
        return member;
    }

    /// <summary>The value a topic holds now, or null.</summary>
    public T? Peek<T>(LinkTopic<T> topic)
        where T : class, IEquatable<T>
        => _values.TryGetValue(topic.Id, out var entry) ? (T)entry.Value : null;

    /// <summary>[S-24540] How many different things of a topic the widgets shown are: a mark that would stand on all of them says nothing.</summary>
    public int Offered(LinkTopicId topic) => _members.Select(m => m.Offer(topic)).OfType<object>().Distinct().Count();

    /// <summary>What the topic holds for <paramref name="member"/>: its own hover as it is now, another's as it was told.</summary>
    internal object? Value(LinkTopic topic, LinkMember member)
        => topic.Lifetime == LinkLifetime.Sticky || (_values.TryGetValue(topic.Id, out var own) && ReferenceEquals(own.Owner, member))
            ? _values.TryGetValue(topic.Id, out var now) ? now.Value : null
            : Elsewhere(topic.Id, member)?.Value;

    /// <summary>What another member than <paramref name="member"/> points at, as the others were told.</summary>
    internal LinkHeld? Elsewhere(LinkTopicId topic, LinkMember member)
        => _told.TryGetValue(topic, out var entry) && !ReferenceEquals(entry.Owner, member) ? new LinkHeld(entry.Value, entry.Near) : null;

    /// <summary>What is picked of the thing <paramref name="hovered"/> is the hover of (<see cref="LinkTopic.Picks"/>), or null.</summary>
    internal object? Picked(LinkTopicId hovered)
        => LinkTopics.All.FirstOrDefault(t => t.Picks == hovered) is { } pick && _values.TryGetValue(pick.Id, out var entry) ? entry.Value : null;

    internal bool Set(LinkTopic topic, object? value, LinkMember source)
    {
        var changed = Put(topic, value, near: false, source);
        Changed(topic);
        return changed;
    }

    /// <summary>[S-24530] <paramref name="source"/>'s pointer is on a thing of these ties (none: it left): there is one pointer, so every other hover goes.</summary>
    internal void Point(IReadOnlyList<LinkTie> ties, LinkMember source)
    {
        ties = ties.Any(t => !t.Told) ? [.. ties.Where(t => t.Told)] : ties;
        foreach (var topic in LinkTopics.All)
        {
            if (topic.Lifetime != LinkLifetime.Hover)
            {
                continue;
            }

            if (ties.FirstOrDefault(t => t.Topic == topic.Id) is { } tie)
            {
                Put(topic, tie.Value, near: !tie.Is, source);
            }
            else if (_values.TryGetValue(topic.Id, out var held) && (ties.Count > 0 || ReferenceEquals(held.Owner, source)))
            {
                _values.Remove(topic.Id);
                _changed[topic.Id] = source;
            }
        }

        TellRested();
    }

    internal void Leave(LinkMember member)
    {
        _members.Remove(member);

        // [S-3304] A widget that goes takes its hover with it; what it selected stays.
        foreach (var topic in LinkTopics.All.Where(t => t.Lifetime == LinkLifetime.Hover))
        {
            if (_values.TryGetValue(topic.Id, out var entry) && ReferenceEquals(entry.Owner, member))
            {
                _values.Remove(topic.Id);
                _changed[topic.Id] = member;
            }
        }

        if (_changed.Count > 0)
        {
            Tell();
        }
    }

    private bool Put(LinkTopic topic, object? value, bool near, LinkMember source)
    {
        var had = _values.TryGetValue(topic.Id, out var entry);
        if (value is null)
        {
            // [S-3304] A hover belongs to whoever set it: a late "pointer left" from one widget never
            // clears what another has lit since.
            if (!had || (topic.Lifetime == LinkLifetime.Hover && !ReferenceEquals(entry.Owner, source)))
            {
                return false;
            }

            _values.Remove(topic.Id);
            _changed[topic.Id] = source;
            return true;
        }

        if (_quiet)
        {
            return false;
        }

        // The same value again changes nothing, but the latest to set a hover owns it.
        var same = had && value.Equals(entry.Value) && near == entry.Near;
        _values[topic.Id] = new Entry(value, near, source);
        _changed[topic.Id] = source;
        return !same;
    }

    private void Changed(LinkTopic topic)
    {
        if (topic.Lifetime == LinkLifetime.Sticky)
        {
            Tell(topic.Id);
        }
        else
        {
            TellRested();
        }
    }

    private void TellRested()
    {
        if (_changed.Count == 0)
        {
            return;
        }

        if (_ask is { } ask)
        {
            ask();
        }
        else
        {
            Tell();
        }
    }

    /// <summary>
    /// Tell the members what changed (<paramref name="only"/>: of one topic): every topic first, then each member but the one that set it. Over a
    /// copy, so a handler may join, leave or set another topic; each hears the value as it is when its turn comes, never a stale one.
    /// </summary>
    private void Tell(LinkTopicId? only = null)
    {
        var told = new List<(LinkTopicId Topic, LinkMember? Source, LinkMember? Taken)>();
        foreach (var (id, source) in _changed.Where(c => only is null || c.Key == only).ToList())
        {
            _changed.Remove(id);
            var had = _told.TryGetValue(id, out var before);
            if (!_values.TryGetValue(id, out var now))
            {
                if (_told.Remove(id))
                {
                    told.Add((id, source, null));
                }

                continue;
            }

            _told[id] = now;
            if (!had || !before.Value.Equals(now.Value) || before.Near != now.Near)
            {
                told.Add((id, source, null));
            }
            else if (before.Owner is { } taken && !ReferenceEquals(taken, now.Owner))
            {
                // [S-11964] The same thing in the next widget: the one the pointer left shows it as pointed at elsewhere now.
                told.Add((id, source, taken));
            }
        }

        foreach (var (id, source, taken) in told)
        {
            foreach (var member in _members.ToArray())
            {
                if (ReferenceEquals(member, source) || member.IsDisposed || (taken is not null && !ReferenceEquals(member, taken)))
                {
                    continue;
                }

                try
                {
                    member.Deliver(id);
                }
                catch (Exception ex)
                {
                    // One widget failing to redraw must not keep the others from hearing the change.
                    Log.Error(Scope, $"a widget failed handling {id}", ex);
                }
            }
        }
    }

    private readonly record struct Entry(object Value, bool Near, LinkMember? Owner);
}

/// <summary>
/// [S-3303] One widget's place on a <see cref="LinkBoard"/>. Disposing it unwatches everything and
/// clears the hovers it set; afterwards every call is a no-op, so a late pointer event from a
/// detached view is harmless.
/// </summary>
public sealed class LinkMember : IDisposable
{
    private readonly LinkBoard _board;
    private readonly Dictionary<LinkTopicId, Action> _watches = [];
    private readonly Dictionary<LinkTopicId, object> _offers = [];

    internal LinkMember(LinkBoard board) => _board = board;

    public bool IsDisposed { get; private set; }

    /// <summary>The value a topic holds for this widget now (its own, or another's as told), or null.</summary>
    public T? Get<T>(LinkTopic<T> topic)
        where T : class, IEquatable<T>
        => IsDisposed ? null : (T?)_board.Value(topic, this);

    /// <summary>[S-24530] What another widget points at or picked, or null: what this one's parts light for.</summary>
    public LinkHeld? Elsewhere(LinkTopicId topic) => IsDisposed ? null : _board.Elsewhere(topic, this);

    /// <summary>What is picked, by any widget, of the thing a hover topic is of: the day of <see cref="LinkTopicId.HoveredDate"/>; or null.</summary>
    public object? Picked(LinkTopicId hovered) => IsDisposed ? null : _board.Picked(hovered);

    /// <summary>Hear every change another member makes to <paramref name="topic"/>. One handler per topic: a second replaces the first.</summary>
    public void Watch<T>(LinkTopic<T> topic, Action<T?> changed)
        where T : class, IEquatable<T>
    {
        ArgumentNullException.ThrowIfNull(changed);
        Watch((LinkTopic)topic, () => changed(Get(topic)));
    }

    /// <summary>Hear that another member changed <paramref name="topic"/>, whatever it holds.</summary>
    public void Watch(LinkTopic topic, Action changed)
    {
        ArgumentNullException.ThrowIfNull(topic);
        ArgumentNullException.ThrowIfNull(changed);

        if (!IsDisposed)
        {
            _watches[topic.Id] = changed;
        }
    }

    /// <summary>Publish a value, or null to clear it. True when the board changed.</summary>
    public bool Set<T>(LinkTopic<T> topic, T? value)
        where T : class, IEquatable<T>
        => !IsDisposed && _board.Set(topic, value, this);

    /// <summary>[S-24530] This widget's pointer or keyboard cursor is on a thing of <paramref name="ties"/>; none: it left.</summary>
    public void Point(IReadOnlyList<LinkTie> ties)
    {
        ArgumentNullException.ThrowIfNull(ties);
        if (!IsDisposed)
        {
            _board.Point(ties, this);
        }
    }

    /// <summary>[S-24540] What of a topic this widget is, for <see cref="LinkBoard.Offered"/>; null: none.</summary>
    public void Offers(LinkTopicId topic, object? value)
    {
        if (value is null)
        {
            _offers.Remove(topic);
        }
        else
        {
            _offers[topic] = value;
        }
    }

    internal object? Offer(LinkTopicId topic) => _offers.GetValueOrDefault(topic);

    /// <summary>[S-24540] Whether the widgets shown are more than one thing of a topic.</summary>
    public bool Tells(LinkTopicId topic) => !IsDisposed && _board.Offered(topic) > 1;

    /// <summary>Clear a topic. A hover is only cleared by the member that set it ([S-3304]).</summary>
    public bool Clear<T>(LinkTopic<T> topic)
        where T : class, IEquatable<T>
        => Set(topic, null);

    /// <summary>
    /// [S-3302] Select <paramref name="value"/>, or clear the topic when it is already the selection:
    /// clicking the selected thing again lets it go. Returns what the topic holds afterwards.
    /// </summary>
    public T? Toggle<T>(LinkTopic<T> topic, T value)
        where T : class, IEquatable<T>
    {
        ArgumentNullException.ThrowIfNull(value);

        if (IsDisposed)
        {
            return null;
        }

        _board.Set(topic, value.Equals(_board.Peek(topic)) ? null : value, this);
        return _board.Peek(topic);
    }

    public void Dispose()
    {
        if (IsDisposed)
        {
            return;
        }

        IsDisposed = true;
        _watches.Clear();
        _board.Leave(this);
    }

    internal void Deliver(LinkTopicId id)
    {
        if (_watches.TryGetValue(id, out var handler))
        {
            handler();
        }
    }
}
