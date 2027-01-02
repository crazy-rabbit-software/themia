using Themia.Core.Geometry;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-25125] How strong the menu of a drawn area and the area itself are drawn while the pointer moves (the owner, 2027-01-02:
/// "when moving away with the mouse it should fade away the selection too"): one strength for both, by the pointer's distance from
/// the menu alone, so they go and come back as one and nobody loses the menu on the way to it.
/// </summary>
/// <param name="menu">The menu's box as it opened.</param>
/// <param name="x">Where the pointer was as it opened, in the box's units (DIPs).</param>
/// <param name="y">The same, down.</param>
public sealed class OfferFade(DipRect menu, double x, double y)
{
    /// <summary>Up to this far from the menu (DIPs) it is whole: a hand that overshoots a line loses nothing.</summary>
    public const double Near = 48;

    /// <summary>From here on it is gone: about the menu's own width, clearly somewhere else.</summary>
    public const double Far = 160;

    // A menu that could not open at the pointer (a display's edge) is as whole there as one that did.
    private readonly double _start = LocalGrid.Distance(menu, x, y);

    /// <summary>1 whole to 0 gone with the pointer at a point; without <paramref name="fades"/> (no animations) nothing between.</summary>
    public double Strength(double x, double y, bool fades)
    {
        var away = LocalGrid.Distance(menu, x, y) - _start;
        return away >= Far ? 0 : !fades || away <= Near ? 1 : (Far - away) / (Far - Near);
    }
}
