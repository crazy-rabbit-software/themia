using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Interop;
using Themia.App.Shell.Motion;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>
/// [S-13018] [S-13007] The menu a drawn area opens, and the band that stays with it: one look at one strength, by the pointer's
/// way from the menu ([S-25125]), and gone together.
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>[S-13024] The band whose menu is open: it stays drawn until the menu closes.</summary>
    private FrameworkElement? _heldBand;

    /// <summary>[S-25125] The open menu of the drawn area; null before it stands and after it closed.</summary>
    private ShownMenu? _offer;

    private OfferFade? _offerFade;

    /// <summary>[S-13018] [S-13024] The drawn area's menu at <paramref name="at"/>, its band drawn on while it is open. False: no menu, the band goes.</summary>
    internal bool OfferArea(Point at, IEnumerable<ItemMenuEntry> entries)
    {
        if (!OpenMenuAt(at, entries, EndOffer, menu => FollowOffer(menu, at)))
        {
            return false;
        }

        if (_bandShape is { } band)
        {
            _heldBand = band;
            band.Visibility = Visibility.Visible;
        }

        return true;
    }

    /// <summary>[S-25125] The menu stands: from now on it and the band are as strong as the pointer is near.</summary>
    private void FollowOffer(ShownMenu menu, Point at)
    {
        if (_closed || _heldBand is null)
        {
            return;
        }

        _offer = menu;
        _offerFade = null;
        _offerFrom = at;

        // The menu is a window of its own that takes the pointer from this one, so it is asked for, and only while the menu is open.
        CompositionTarget.Rendering += OnOfferFrame;
    }

    private Point _offerFrom;

    private void OnOfferFrame(object? sender, object e)
    {
        try
        {
#if DEBUG
            if (_offerDriven)
            {
                return;
            }
#endif

            if (Win32.GetCursorPos(out var at))
            {
                OfferPointerAt(ToContent(at.X, at.Y));
            }
        }
        catch (Exception ex)
        {
            CompositionTarget.Rendering -= OnOfferFrame;
            Log.Error(Scope, "could not follow the pointer from a drawn area's menu", ex);
        }
    }

    /// <summary>[S-25125] The pointer is at <paramref name="at"/> (DIPs of this surface) while the menu is open.</summary>
    internal void OfferPointerAt(Point at)
    {
        if (_offer is not { } menu || menu.Ground.ActualWidth <= 0)
        {
            return;
        }

        if (_offerFade is null)
        {
            var corner = menu.Ground.TransformToVisual(_root).TransformPoint(default);
            _offerFade = new OfferFade(new DipRect(corner.X, corner.Y, menu.Ground.ActualWidth, menu.Ground.ActualHeight), _offerFrom.X, _offerFrom.Y);
        }

        var strength = _offerFade.Strength(at.X, at.Y, SystemMotion.AnimationsEnabled);
        menu.Ground.Opacity = strength;
        if (_heldBand is { } band)
        {
            band.Opacity = strength;
        }

        if (strength <= 0)
        {
            menu.Ground.IsHitTestVisible = false;
            menu.Hide();
        }
    }

    /// <summary>[S-13024] The menu closed: its band goes, unless a new band already took the shape over.</summary>
    private void EndOffer()
    {
        CompositionTarget.Rendering -= OnOfferFrame;
        _offer = null;
        _offerFade = null;
        if (_heldBand is not { } band)
        {
            return;
        }

        _heldBand = null;
        if (_band is null)
        {
            band.Visibility = Visibility.Collapsed;
        }

        band.Opacity = 1;
    }

#if DEBUG
    /// <summary>Debug only: what a drawn area's offer shows here: the menu's box and strength, and the band's strength (null: not drawn).</summary>
    internal (DipRect? Menu, double Ground, double? Band) DebugOffer
    {
        get
        {
            DipRect? box = null;
            if (_offer is { } menu)
            {
                var corner = menu.Ground.TransformToVisual(_root).TransformPoint(default);
                box = new DipRect(corner.X, corner.Y, menu.Ground.ActualWidth, menu.Ground.ActualHeight);
            }

            return (box, _offer?.Ground.Opacity ?? 0, _bandShape is { Visibility: Visibility.Visible } band ? band.Opacity : null);
        }
    }

    /// <summary>Debug only: the check says where the pointer is (<see cref="OfferPointerAt"/>), not the mouse.</summary>
    private bool _offerDriven;

    /// <summary>Debug only: the menu counts as opened at its own corner: a stand-in display is off every screen, its menu is not.</summary>
    internal void DebugOfferAtMenu()
    {
        if (_offer is { } menu)
        {
            _offerFade = null;
            _offerFrom = menu.Ground.TransformToVisual(_root).TransformPoint(default);
        }
    }

    /// <summary>Debug only: the band drawn from one point to another and let go having touched nothing, as the pointer does.</summary>
    internal bool DebugDrawArea(Point from, Point to)
    {
        _offerDriven = true;
        ShowBand(new BandRect(from.X, from.Y, to.X, to.Y));
        return _host.LassoReleased(this, from, to, caught: 0);
    }
#endif
}
