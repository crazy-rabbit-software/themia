namespace Themia.Sdk.Parts;

/// <summary>
/// [S-19010] One set of a face's parts that can be left out, the one shape <see cref="PartRules"/>, <c>PartLines</c> and the
/// guard read. A config holds it as its parts (<see cref="IHasParts{TPart}"/>, <c>"hiddenParts"</c>) or, beside the item
/// base's parts, as its own details (<see cref="IHasDetails{TDetail}"/>, <c>"hiddenDetails"</c>); each of the two says which
/// of its stored lists this is. Never implemented by a config itself: a config implements one of the two.
/// </summary>
public interface IPartSet<TPart>
    where TPart : struct, Enum
{
    /// <summary>The members left out: the config's <c>HiddenParts</c> or <c>HiddenDetails</c>.</summary>
    List<TPart> LeftOut { get; set; }

    /// <summary>[S-19002] Whether the look the config is in now draws <paramref name="part"/> at all.</summary>
    bool Offers(TPart part) => true;
}
