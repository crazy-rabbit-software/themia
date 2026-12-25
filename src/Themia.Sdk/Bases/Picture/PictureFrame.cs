using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Sdk.Bases.Picture;

/// <summary>
/// [S-22843] How a picture that is a widget's whole content stands in its card: framed under a title bar, with the system widgets' margins and the
/// family's radius (on a transparent card with no margin at its sides, as everything there); to the card's edges and in its corners where no title bar stands. Nothing is drawn over it either way.
/// </summary>
/// <param name="Side">The room at both sides.</param>
/// <param name="End">The room over and under it.</param>
/// <param name="Framed">Whether it has corners of its own; false: the card's.</param>
public readonly record struct PictureFrame(double Side, double End, bool Framed)
{
    /// <summary>The frame in a card <paramref name="width"/> by <paramref name="height"/> whose title bar is <paramref name="bar"/> high (0: none stands); <paramref name="bare"/>: it is transparent.</summary>
    public static PictureFrame In(double width, double height, double bar, bool bare = false)
    {
        if (!(bar > 0))
        {
            return default;
        }

        var (side, end) = MeterLayout.Edge(new MeterRoom(width, height, bar));
        return new(bare ? 0 : side, end, Framed: true);
    }

    /// <summary>The picture's own corner radius; null: it takes the card's corners.</summary>
    public double? Radius => Framed ? FamilyShape.Radius : null;
}
