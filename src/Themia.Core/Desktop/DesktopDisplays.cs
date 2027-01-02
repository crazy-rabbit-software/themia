using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>[S-5562] The layout a connected display shows now, with that display's metrics (DIPs and work area).</summary>
public readonly record struct DesktopShownView(Arrangement Layout, ScreenMetrics Screen)
{
    /// <summary>The view the display shows.</summary>
    public string ViewId => Layout.View.Id;
}

/// <summary>[S-5562] The desktop's icons on the displays as they are now, as a pure rule.</summary>
public static class DesktopDisplays
{
    /// <summary>
    /// [S-5562] In every shown view, the icons settled (<see cref="DesktopGrid.Settle"/>, [S-11887]) on the screen the view was
    /// made on: an icon not whole inside its visible area, not at the icon's box, or overlapping an icon before it is laid by the
    /// one collision rule round the valid ones; one with no room stays where it is ([S-24801]). No display decides it ([S-20896]):
    /// a taskbar that moves, grows or stops hiding stores nothing, the view is shown scaled clear of it. Pure: each icon to move
    /// and where to. <paramref name="cellOf"/>: the icon's cell on a view.
    /// </summary>
    public static IReadOnlyList<(WidgetInstance Widget, FracRect Rect)> Settle(AppState state, IReadOnlyList<DesktopShownView> shown, Func<ViewState, SizeDip> cellOf)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(cellOf);

        // The icons' own rule: one no arrangement may hold as it stands goes to a free cell.
        var moves = new List<(WidgetInstance, FracRect)>();
        var fitted = new HashSet<Arrangement>(ReferenceEqualityComparer.Instance);
        foreach (var view in shown.Where(s => s.Screen.IsUsable))
        {
            // Each view once, as the change works on it: a display of another grid shows it scaled from there.
            if (state.FindView(view.ViewId) is not { } held || !ReferenceEquals(held.Arrangement, view.Layout) || !fitted.Add(view.Layout))
            {
                continue;
            }

            // [S-11887] The view's icons settled by the one rule: valid ones stay, an icon outside the visible area the view
            // was made on, of another box or on another icon is laid round them and the widgets.
            var own = ArrangementScreens.Own(view.Layout);

            // [S-25103] With the icon grid on a free icon stands in a cell of it.
            if (IconCells.Of(view.Layout, own) is not null)
            {
                moves.AddRange(DesktopIconGrid.Strays(view.Layout, own));
                continue;
            }

            var size = DesktopGrid.IconSize(cellOf(held), own);
            // [S-13042] A fence's icons are its own to lay: the settle moves the free ones.
            var icons = DesktopFences.FreeIcons(view.Layout);
            var others = view.Layout.Widgets.Where(w => w.Config is not IDesktopItemConfig).Select(w => w.Rect).ToList();
            var settled = DesktopGrid.Settle([.. icons.Select(w => w.Rect)], others, size, own);
            for (var i = 0; i < icons.Count; i++)
            {
                // No room inside: it stays where it was rather than cover another.
                if (settled[i] is { } rect)
                {
                    moves.Add((icons[i], rect));
                }
            }
        }

        return moves;
    }
}
