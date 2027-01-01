namespace Themia.Core.Widgets;

/// <summary>
/// [S-24940] The shadow round the edit bar and the panels hung from it, as shapes laid over one another, each a little larger than the next: the
/// one way a picture of the surface shows it too. Karpo's settings cast the same one.
/// </summary>
public static class PanelShadow
{
    /// <summary>How dark it is <paramref name="distance"/> DIPs out (under the panel: less than 0): <paramref name="opacity"/> at the edge, gone <paramref name="blur"/> out.</summary>
    public static double At(double distance, double opacity, double blur) => opacity * Math.Pow(Math.Max(0, 1 - (distance / blur)), 2);

    /// <summary>
    /// The shapes, the largest first: how far past the panel's edge each reaches, and its strength. One a DIP, so no step is seen, from
    /// <paramref name="under"/> inside the edge, where the shadow's fall bares it. Each strength is a whole step of a colour's alpha, what it
    /// rounds away given to the next.
    /// </summary>
    public static IReadOnlyList<(double Spread, byte Alpha)> Rings(double opacity, double blur, double under)
    {
        var rings = new List<(double Spread, byte Alpha)>();
        var laid = 0.0;
        for (var spread = blur; spread > -under; spread--)
        {
            // Over what is laid already, so that both together are as dark as the middle of this DIP.
            var alpha = (byte)Math.Round(255 * (At(spread - 0.5, opacity, blur) - laid) / (1 - laid));
            if (alpha > 0)
            {
                rings.Add((spread, alpha));
                laid += (1 - laid) * alpha / 255;
            }
        }

        return rings;
    }
}
