using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-19350]..[S-19355] A view's "Fit to this display": the display the page is open on becomes the screen the view was
/// made on, at the zoom it shows the view at now, so nothing changes size there and the view's grid has square cells on it.
/// Every card keeps the box it has there, put on the new grid by the fits that exist (<see cref="GridFit.Layout"/>, touching
/// cards as one block); fences are laid on their title rows and boxes again by the host's settle
/// (<see cref="DesktopFences.Lay"/>); free desktop icons keep their arrangement on whole cells of the new grid
/// (<see cref="DesktopGrid.Rescale"/>). Pure: the host runs it inside one change.
/// </summary>
public static class ViewFit
{
    /// <summary>
    /// [S-19350] [S-19351] The screen a view made on <paramref name="madeOn"/> becomes when fitted to a display of
    /// <paramref name="display"/> (DIPs): the display's shape at the zoom it shows the view at
    /// (<see cref="ScreenMetrics.Zoom"/>, the tighter axis), so the zoom stays. Null where there is nothing to do (the
    /// action is not offered): no made-on screen yet, no display size, or a display of the view's shape at any size, where
    /// the fitted screen would have the grid the view has (<see cref="GridGeometry.GridDims"/>: the zoom alone differs, and
    /// a DIP or two of a display's rounding moves no line). [S-19621] In whole cells: the shape kept to under a cell.
    /// </summary>
    public static SizeDip? Target(SizeDip? madeOn, SizeDip display)
    {
        if (madeOn is not { } made || !ViewScreens.IsSize(made) || !ViewScreens.IsSize(display))
        {
            return null;
        }

        var zoom = Math.Min(display.Width / made.Width, display.Height / made.Height);
        var screen = new ScreenMetrics(display.Width / zoom, display.Height / zoom);
        return GridGeometry.GridDims(screen) != GridGeometry.GridDims(new ScreenMetrics(made.Width, made.Height)) ? new SizeDip(screen.Width, screen.Height) : null;
    }

    /// <summary>
    /// [S-19351]..[S-19353] Fit <paramref name="layout"/> to the display <paramref name="here"/> is its metrics on (the
    /// view's layout and the display's own size, <see cref="GridGeometry.ViewScreen"/>; its allowed area the one every
    /// display showing the view shares): its made-on screen becomes <see cref="Target"/>; each card keeps its fraction (the
    /// box it has on the display, which is the new screen's shape) and is laid on the new grid, fitted to its kind's sizing
    /// there at <paramref name="scale"/> (the display's widget scale), the cards that touch as one block so they keep
    /// touching; blocks that would come to overlap are laid together, so none overlaps that did not; each block is kept in
    /// reach of the allowed area. The free desktop icons (<paramref name="iconCell"/>: the desktop's cell, DIPs) keep their
    /// arrangement on whole cells of the new grid. Returns false, changing nothing, where <see cref="Target"/> gives none
    /// or the metrics are unusable.
    /// </summary>
    public static bool Fit(ViewLayout layout, ScreenMetrics here, SizeDip iconCell, double scale)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (!here.IsUsable || Target(layout.Screen, here.Shown) is not { } target)
        {
            return false;
        }

        var fitted = here with { Width = target.Width, Height = target.Height, Shown = here.Shown };
        var s = double.IsFinite(scale) && scale > 0 ? scale : 1;
        var cards = layout.Widgets.Where(w => w.Config is not IDesktopItemConfig).ToList();
        var laid = LayoutFit.Lay(cards, fitted, s);
        for (var i = 0; i < cards.Count; i++)
        {
            cards[i].Rect = laid[i];
        }

        // [S-19353] The free icons round the cards as they now stand, a fence on its new title rows and boxes.
        var box = DesktopGrid.IconSize(iconCell, fitted);
        var icons = DesktopFences.FreeIcons(layout);
        if (icons.Count > 0)
        {
            var others = cards.Select(w => FenceCells.Standing(w.Config is IHoldsDesktopItems ? FenceCells.Snap(w.Rect, fitted, box) : w.Rect, w.Config, fitted)).ToList();
            var moved = DesktopGrid.Rescale([.. icons.Select(w => w.Rect)], others, DesktopGrid.IconSize(iconCell, here), box, fitted);
            for (var i = 0; i < icons.Count; i++)
            {
                icons[i].Rect = moved[i];
            }
        }

        // [S-19620] The cards and icons are on the new grid's lines: the layout belongs to it now.
        layout.KeyFrom(LayoutGrids.Of(target), bound: true);
        return true;
    }
}
