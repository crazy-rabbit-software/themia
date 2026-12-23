namespace Themia.Sdk.Cards;

/// <summary>
/// [S-21005] A box on the display's own pixels. The rules place in whole DIPs, which at 125 or 150 % fall between two pixels, and the layout then
/// rounds a box's start and its length each for itself: a text that ends on the inset ended up to a pixel past it. Here one edge is held, the
/// other gives way outwards, so the box is never narrower than its text. Pure.
/// </summary>
public static class CardPixels
{
    /// <summary>What a product of a DIP and a scale may be off by.</summary>
    private const double Tolerance = 0.001;

    /// <summary>
    /// A box from <paramref name="start"/>, <paramref name="length"/> long, on pixels of <paramref name="scale"/>: <paramref name="fromEnd"/> its
    /// end is held and never passes where it was asked to stand (a text at the end of its line), else its start.
    /// </summary>
    public static (double Start, double Length) On(double start, double length, double scale, bool fromEnd)
    {
        if (!(scale > 0) || !double.IsFinite(scale))
        {
            return (start, length);
        }

        double Down(double dip) => Math.Floor((dip * scale) + Tolerance) / scale;
        double Up(double dip) => Math.Ceiling((dip * scale) - Tolerance) / scale;
        if (fromEnd)
        {
            var end = Down(start + length);
            var from = Down(end - length);
            return (from, end - from);
        }

        var at = Down(start);
        return (at, Up(at + length) - at);
    }
}
