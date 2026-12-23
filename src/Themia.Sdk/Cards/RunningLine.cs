using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Cards;

/// <summary>
/// [S-21002] The line that runs along a card's foot (a track's progress, an armed button's time): 2 high, in from both edges by the inset, so
/// the card's round corners never cut it. Its top stands 8 over the card's bottom edge, 4 in a card under 60 high, 2 in one under 30.
/// </summary>
public static class RunningLine
{
    /// <summary>Its height: the family's stroke.</summary>
    public const double Height = FamilyShape.Stroke;

    /// <summary>Its box in a card <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static GraphBox Box(double width, double height, bool bare = false)
    {
        var strip = height < CardForms.Row;
        var side = bare ? 0 : strip ? FamilySpace.Inset / 2 : FamilySpace.Inset;
        var up = strip ? Height : height < CardForms.Head ? FamilySpace.S1 : FamilySpace.S2;
        return new GraphBox(side, height - up, Math.Max(0, width - (2 * side)), Height);
    }
}
