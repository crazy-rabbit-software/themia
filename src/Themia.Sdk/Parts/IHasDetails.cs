namespace Themia.Sdk.Parts;

/// <summary>
/// [S-19010] A kind on the item base whose face has pieces of its own beside the base's slots (a meeting's place and organiser
/// in its note, a device's connection word in its line, a list's search box): its details, a second set on the parts' one
/// machinery. A detail is a member of the kind's own enum (<c>&lt;Kind&gt;Detail</c>) with its table
/// (<see cref="IPartTable{TDetail}"/>, <c>&lt;Kind&gt;Details</c>), the same rules (<see cref="PartRules"/>), converter and
/// page cards as a part. Stored as <c>"hiddenDetails": ["place"]</c> beside the base's <c>"hiddenParts"</c>. A piece that is
/// exactly one base slot is that slot's part, never a detail ([S-19011]).
/// </summary>
public interface IHasDetails<TDetail> : IPartSet<TDetail>
    where TDetail : struct, Enum
{
    /// <summary>
    /// The details left out. Hidden, not shown: a detail added later shows on every card that exists. A new card holds the
    /// details its table starts hidden (<see cref="PartRules.Initial{TPart, TTable}"/>).
    /// </summary>
    List<TDetail> HiddenDetails { get; set; }

    /// <summary>[S-19002] Whether the look the config is in now draws <paramref name="detail"/> at all. Every detail by default.</summary>
    new bool Offers(TDetail detail) => true;

    List<TDetail> IPartSet<TDetail>.LeftOut
    {
        get => HiddenDetails;
        set => HiddenDetails = value;
    }

    bool IPartSet<TDetail>.Offers(TDetail detail) => Offers(detail);
}
