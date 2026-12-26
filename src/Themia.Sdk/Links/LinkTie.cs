namespace Themia.Core.Links;

/// <summary>
/// [S-24530] What one part of a widget is of a topic, or what it belongs to there: a calendar's cell <b>is</b> its day, an event is itself and
/// belongs to its day and its organiser, a mail to its sender. The pointer on a part publishes all its ties; <see cref="LinkPartsState{TPart}"/>
/// decides by them which parts of the other widgets are meant.
/// </summary>
public sealed record LinkTie
{
    private LinkTie(LinkTopicId topic, object value, bool isIt, bool told = true) => (Topic, Value, Is, Told) = (topic, value, isIt, told);

    public LinkTopicId Topic { get; }

    /// <summary>The topic's value.</summary>
    public object Value { get; }

    /// <summary>Whether the part is it; false: it belongs to it.</summary>
    public bool Is { get; }

    /// <summary>Whether the pointer on the part points at it.</summary>
    public bool Told { get; }

    /// <summary>The part is <paramref name="value"/>; null for none.</summary>
    public static LinkTie? It<T>(LinkTopic<T> topic, T? value)
        where T : class, IEquatable<T>
        => value is null ? null : new(topic.Id, value, true);

    /// <summary>The part belongs to <paramref name="value"/>; null for none.</summary>
    public static LinkTie? Of<T>(LinkTopic<T> topic, T? value)
        where T : class, IEquatable<T>
        => value is null ? null : new(topic.Id, value, false);

    /// <summary>
    /// The part goes with <paramref name="value"/> without saying so: it is marked for it, and the pointer on it does not point at it (the weather now is
    /// today's, yet a pointer crossing it asks nothing of a calendar); null for none.
    /// </summary>
    public static LinkTie? With<T>(LinkTopic<T> topic, T? value)
        where T : class, IEquatable<T>
        => value is null ? null : new(topic.Id, value, false, told: false);

    /// <summary>The ties that are any.</summary>
    public static IReadOnlyList<LinkTie> All(IEnumerable<LinkTie?> ties) => [.. ties.OfType<LinkTie>()];

    /// <summary>
    /// [S-24531] Whether what another widget points at means the part with this tie: the same thing, and one of the two <b>is</b> it. A day means its
    /// events and an event its day; two things of one day mean each other never.
    /// </summary>
    public bool Meant(LinkHeld held) => Value.Equals(held.Value) && (Is || !held.Near);
}
