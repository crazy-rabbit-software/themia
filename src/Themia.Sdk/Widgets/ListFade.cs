namespace Themia.Core.Widgets;

/// <summary>
/// [S-1281] The bottom fade of a scrolling widget list: the row the bottom edge of the viewport cuts
/// fades, saying "this scrolls" without a scroll bar. [S-21608] A row that stands whole is drawn plain.
/// <para>
/// An opacity per row, not a gradient painted over the list: the card can be transparent, and a
/// gradient to "the card's colour" would lay a band over the wallpaper. The same depth and floor as
/// the Tasks list's fade ([S-781]), so every list on a desktop fades alike.
/// </para>
/// </summary>
public static class ListFade
{
    /// <summary>How far above the viewport's bottom edge the fade reaches, in DIPs.</summary>
    public const double Depth = 48;

    /// <summary>The faintest a faded row gets: still legible, clearly "more below".</summary>
    public const double Floor = 0.35;

    /// <summary>[S-21608] The least of a cut row that fades, however little of it is hidden: one line of Caption.</summary>
    public const double Least = 16;

    /// <summary>[S-21608] How much of a row the fade takes where <paramref name="hidden"/> of it is past the edge: that much, at least <see cref="Least"/>; none of a whole row.</summary>
    public static double Reach(double hidden) => double.IsFinite(hidden) && hidden > LayoutMath.Tolerance ? Math.Max(Least, hidden) : 0;

    /// <summary>
    /// [S-21608] The opacity of a row that ends at <paramref name="rowBottom"/> and never fades by its place: the first in sight ([S-20794]: in a card of one row it
    /// is all there is) and one of a list that runs across. Whole it is plain; cut by the edge it fades by the least there is, so no letter looks chopped.
    /// </summary>
    public static double Cut(double rowBottom, double viewBottom) => Reach(rowBottom - viewBottom) > 0 ? Dimmed(Least) : 1;

    /// <summary>What <paramref name="reach"/> of a row fading leaves of its opacity: nothing taken at 0, <see cref="Floor"/> at <see cref="Depth"/>.</summary>
    private static double Dimmed(double reach) => 1 - ((1 - Floor) * Math.Clamp(reach / Depth, 0, 1));

    /// <summary>
    /// A row's opacity: 1 when nothing is below the viewport or the row stands whole in it; for one the edge cuts by how near its middle is to the edge, within
    /// <paramref name="depth"/>, and always at least by what is hidden of it (<see cref="Reach"/>), so a tall row that loses two pixels fades too; down to <see cref="Floor"/> at (or past) the edge, and none where a third
    /// of it or less shows.
    /// </summary>
    /// <param name="rowTop">The row's top in the list's own coordinates.</param>
    /// <param name="rowBottom">The row's bottom in the list's own coordinates.</param>
    /// <param name="viewBottom">The viewport's bottom in the same coordinates (scroll offset + viewport height).</param>
    /// <param name="moreBelow">Whether the list continues past the viewport.</param>
    /// <param name="depth">How far above the bottom edge it reaches (<see cref="DepthIn"/>).</param>
    public static double Opacity(double rowTop, double rowBottom, double viewBottom, bool moreBelow, double depth = Depth)
    {
        if (!moreBelow || !double.IsFinite(rowTop) || !double.IsFinite(rowBottom) || !double.IsFinite(viewBottom) || rowBottom <= viewBottom + LayoutMath.Tolerance)
        {
            return 1;
        }

        // [S-20852] A sliver of a row ([S-20795], the one rule for it) says nothing and looks like dirt on the card's edge: it is not drawn, its room stays free.
        if (rowBottom > viewBottom && viewBottom > rowTop && ItemSize.IsSliver(viewBottom - rowTop, rowBottom - rowTop))
        {
            return 0;
        }

        var distance = viewBottom - ((rowTop + rowBottom) / 2);
        return Math.Min(Dimmed(Reach(rowBottom - viewBottom)), Floor + ((1 - Floor) * Math.Clamp(distance / depth, 0, 1)));
    }

    /// <summary>
    /// [S-20846] How far the fade reaches in a viewport <paramref name="viewport"/> tall: a third of a short one, so the one or two
    /// rows a small card shows are not dimmed as if they were off.
    /// </summary>
    public static double DepthIn(double viewport) => double.IsFinite(viewport) ? Math.Clamp(viewport / 3, 1, Depth) : Depth;

    /// <summary>Whether a list of <paramref name="extent"/> continues past a viewport ending at <paramref name="viewBottom"/>.</summary>
    public static bool MoreBelow(double viewBottom, double extent) => viewBottom < extent - LayoutMath.Tolerance;
}
