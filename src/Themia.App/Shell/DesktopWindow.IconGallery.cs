using Microsoft.UI.Xaml;
using Themia.App.Services.Files;
using Themia.Core.Desktop;
using Themia.Core.Localization;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell;

/// <summary>
/// [S-23460]..[S-23462] [S-24145] [S-13700]..[S-13713] The icon gallery on this display, opened from Add icon, one page: the desktop's icons
/// the view shown here does not place, then what of this PC an icon can stand for (a shortcut, the drives, the devices, the networks and the
/// rest), read for this display's view every time it is drawn. Icons are dragged onto the desktop or taken by a click or Enter and placed by the
/// next click ([S-24140]): the one placement session, the gallery stepping aside meanwhile; desktop icons
/// moved onto the page leave the view (the inverse, [S-13713]). The rules are Core's (<see cref="IconOffers"/>,
/// <see cref="UnplacedItems"/>).
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>[S-23460] The bar's Add icon: the icon gallery opened, or closed again.</summary>
    private void ToggleIconGallery()
    {
        if (_open.IsIcons)
        {
            CloseWidgetGallery();
        }
        else
        {
            OpenIconGallery();
        }
    }

    /// <summary>[S-23460] The icon gallery, as the widget gallery opens: in edit mode, not while placing, any other flyout closed first.</summary>
    internal void OpenIconGallery()
    {
        if (!_open.IsIcons)
        {
            OpenGallery(OpenFlyout.Icons, new WidgetGalleryCommands(BeginGalleryDrag, () => _ = _root.Focus(FocusState.Programmatic))
            {
                Icons = () => new IconPageView(IconCommands()),
                DeskLayout = () => ViewForThisMonitor(_host.State).IconLayout,
            }, AddPage.Of([], []));
        }

        if (_open.IsIcons)
        {
            _widgetGallery?.ShowIcons();

            // [S-23862] Laid here, where a layout that throws costs the gallery and not the frame.
            RescueLayout();
        }
    }

    /// <summary>[S-23460] The page of icons, over this display's view.</summary>
    private IconPageCommands IconCommands() => new(
        Read: IconsNow,
        Drag: (keys, grip, held) => BeginIconDrag(Offered(keys), grip, held),
        Icon: HostDesktopItems.Instance.IconAsync,
        Things: _host.Things);

    /// <summary>The offers of <paramref name="keys"/> as the page has them now: one gone meanwhile is left.</summary>
    private IReadOnlyList<IconOffer> Offered(IReadOnlyList<string> keys)
    {
        var icons = IconsNow().Icons;
        return [.. keys.Select(key => icons.FirstOrDefault(i => DesktopItemKeys.Comparer.Equals(i.Key, key))).OfType<IconOffer>()];
    }

    /// <summary>[S-13713] The page of icons while it is open here; null otherwise.</summary>
    internal IconPageView? OpenIconPage => _widgetGallery?.IconPage;

    /// <summary>
    /// [S-13713] Whether <paramref name="at"/> (the root's DIPs) is over the open page of icons here, its well:
    /// where a move of desktop icons let go takes them off the view.
    /// </summary>
    internal bool OverIconPage(Windows.Foundation.Point at)
    {
        if (!EditMode || _widgetGallery is not { IconRoom: { } room })
        {
            return false;
        }

        var corner = _galleryLayer.TransformToVisual(_root).TransformPoint(new Windows.Foundation.Point(room.X, room.Y));
        return at.X >= corner.X && at.X < corner.X + room.Width && at.Y >= corner.Y && at.Y < corner.Y + room.Height;
    }

    /// <summary>[S-13713] The page lit as a drop target, or not; a move's every step says which.</summary>
    private void ShowIconDrop(bool over) => OpenIconPage?.DropOver(over);

    /// <summary>
    /// [S-23460] [S-24145] What the page shows now: what this display's view does not place ([S-13700]), then what this PC's feeds last read,
    /// [S-23461] what the view has marked; [S-13707] in the box the view gives an icon on this display ([S-24430]), [S-24040] in the layout the
    /// gallery's switch shows.
    /// </summary>
    private IconPageModel IconsNow()
    {
        var view = ViewForThisMonitor(_host.State);
        var look = new DesktopLook(view.IconSize, WidgetGalleryView.IconLayoutOver(view.IconLayout));
        return new IconPageModel(
        [
            .. _host.UnplacedDesktopItems(view.Id).Select(IconOffer.Of),
            .. IconOffers.ThisPc(Strings.Current, Str.IconGallery_Shortcut.Text(), _host.Things.Pc, _host.ShownArrangement(view, Surface)),
        ])
        {
            View = view.Name,
            Look = look,
            Box = UnplacedItems.Box(look, Metrics),
        };
    }

    /// <summary>[S-13706] A read of the desktop came in: the icon gallery follows it.</summary>
    private void OnDesktopListedForIcons()
    {
        if (_closed || !EditMode)
        {
            return;
        }

        _widgetGallery?.SyncIcons();
        SyncAddView();
    }

    /// <summary>
    /// [S-13705] [S-24140] Icons dragged off the page, or taken by a click or Enter: their placement starts at once, each icon where
    /// <paramref name="grip"/> took it (the gallery steps aside for it, [S-16727]), and lands where the pointer lets go
    /// (<paramref name="held"/>) or on the next click, on this display or another.
    /// </summary>
    private void BeginIconDrag(IReadOnlyList<IconOffer> items, IconGrip grip, bool held)
    {
        if (items.Count == 0 || _host.Placing is not null)
        {
            return;
        }

        HoldGallery(held);
        if (_widgetGallery is { } gallery)
        {
            _galleryIcons = true;
            gallery.BeginFollow([]);
        }

        // [S-16408] A new shortcut's page opens where it lands, as a widget's does: it asks what it opens.
        var payload = _host.BeginPlacement(items, Layout.View, Metrics, grip);
        _galleryPayload = items is [{ Waits: true }] ? payload : null;
        if (payload is null)
        {
            _galleryHeld = false;
            if (_galleryIcons)
            {
                _galleryIcons = false;
                _widgetGallery?.EndFollow();
            }
        }
    }

    /// <summary>A check's hand: these icons dragged off the page, as a press past the dead zone on them does.</summary>
    internal void DebugIconDrag(IReadOnlyList<string> keys) => IconCommands().Drag(keys, IconGrip.Middle(keys), true);

    /// <summary>A check's hand: these icons taken by a click and placed by the next one, at a fraction of the display.</summary>
    internal bool DebugIconPlace(IReadOnlyList<string> keys, double x = 0.5, double y = 0.5)
    {
        IconCommands().Drag(keys, IconGrip.Middle(keys), false);
        return _host.CompletePlacement(this, x, y);
    }
}
