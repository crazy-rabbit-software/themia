namespace Themia.Sdk.Parts;

/// <summary>
/// [S-19000] A config whose face has parts that can be left out (WR-81, owner 2026-12-12: "the now playing widget has
/// individual customization options to show the individual buttons for example. this should implemented for all the other
/// widgets where it makes sense as well"). A part is a member of the kind's own enum (<c>&lt;Kind&gt;Part</c>; a kind drawn
/// by the item base uses <c>ItemPart</c>) and its table (<see cref="IPartTable{TPart}"/>) gives its group and name. Stored as
/// <c>"hiddenParts": ["album", "next"]</c>, the members' camelCase names, through <see cref="PartsJsonConverter{TPart}"/>
/// (put <c>[JsonConverter(typeof(PartsJsonConverter&lt;TPart&gt;))]</c> on the property); its rules are <see cref="PartRules"/>.
/// A kind on the item base keeps its own pieces beside the base's parts as details (<see cref="IHasDetails{TDetail}"/>).
/// </summary>
public interface IHasParts<TPart> : IPartSet<TPart>
    where TPart : struct, Enum
{
    /// <summary>
    /// The parts left out. Hidden, not shown: a part added later shows on every card that exists. A new card holds the
    /// parts its table starts hidden (<see cref="PartRules.Initial{TPart, TTable}"/>).
    /// </summary>
    List<TPart> HiddenParts { get; set; }

    /// <summary>
    /// [S-19002] Whether the look the config is in now draws <paramref name="part"/> at all (Now playing's strip has no cover):
    /// a part not offered is neither drawn nor on the page. Every part by default.
    /// </summary>
    new bool Offers(TPart part) => true;

    List<TPart> IPartSet<TPart>.LeftOut
    {
        get => HiddenParts;
        set => HiddenParts = value;
    }

    bool IPartSet<TPart>.Offers(TPart part) => Offers(part);
}
