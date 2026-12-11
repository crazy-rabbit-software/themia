namespace Themia.Sdk.Parts;

/// <summary>
/// [S-19001] A kind's part table, checked by the compiler: a type of the kind's (<c>&lt;Kind&gt;Parts</c>) that says each part's
/// group and name. Write <see cref="Group"/> and <see cref="Name"/> as switch expressions over the enum with an arm per member
/// and NO discard arm: the build treats warnings as errors, so a part added to the enum without a group or a name is a
/// compile error (CS8509); the repo silences CS8524 (an undefined value, which the load's repair drops first).
/// </summary>
public interface IPartTable<TPart>
    where TPart : struct, Enum
{
    /// <summary>The card the part's toggle stands in on the page.</summary>
    static abstract PartGroup Group(TPart part);

    /// <summary>The part's name on the page, through the kind's <c>Str</c>.</summary>
    static abstract string Name(TPart part);

    /// <summary>A part a new card leaves out (a clock's seconds, a stream's status chip); none by default.</summary>
    static virtual bool StartsHidden(TPart part) => false;

    /// <summary>
    /// [S-19004] The face is its parts and nothing else (Now playing): the last part shown stays, a face of nothing is no face.
    /// A kind whose face stands without its parts (a clock without its seconds) may leave every one out.
    /// </summary>
    static virtual bool KeepsOne => false;
}
