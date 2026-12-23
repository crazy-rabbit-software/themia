using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>[S-20794] The least a list's row is: room for the start of its name (what leaves before that is <see cref="ItemRows"/>'s). Pure.</summary>
public static class RowNarrow
{
    /// <summary>The least of a name worth drawing: some five letters.</summary>
    public const double NameLeast = 40;

    /// <summary>The narrowest list that names its items, their leads in slots of <paramref name="lead"/> (0: none).</summary>
    public static double Named(double lead) => (2 * FamilySpace.Inset) + (lead > 0 ? lead + FamilySpace.GlyphGap : 0) + NameLeast;
}
