using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Themia.App.Services.Files;
using Themia.Core.Desktop;
using Themia.Core.Localization;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell;

/// <summary>
/// [S-23460]..[S-23462] [S-13700]..[S-13713] The icon gallery on this display, opened from Add icon: This PC (a shortcut, the drives, the
/// devices, the networks an icon can stand for) and Not on view (the desktop's icons the view shown here does not place), each read
/// for this display's view every time it is drawn. Icons are placed at the next free cells (a double-click, Enter) or dragged onto
/// the desktop (the one placement session, let go where the pointer lets go, the gallery stepping aside meanwhile); desktop icons
/// moved onto Not on view leave the view (the inverse, [S-13713]). The rules are Core's (<see cref="IconOffers"/>,
/// <see cref="UnplacedItems"/>).
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>The tabs' keys.</summary>
    internal const string ThisPcTab = "thisPc";

    internal const string NotOnViewTab = "notOnView";

    /// <summary>[S-13705] A placement the page's drag began: it lands where the pointer lets go.</summary>
    private bool _iconDrag;

    private bool _iconReleaseHooked;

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

    /// <summary>[S-23460] The icon gallery on <paramref name="tab"/>, as the widget gallery opens: in edit mode, not while placing, any other flyout closed first.</summary>
    internal void OpenIconGallery(string tab = ThisPcTab)
    {
        if (!_open.IsIcons)
        {
            OpenGallery(OpenFlyout.Icons, new WidgetGalleryCommands(BeginGalleryDrag, () => _ = _root.Focus(FocusState.Programmatic))
            {
                IconTabs =
                [
                    new IconTab(ThisPcTab, () => (Str.IconGallery_ThisPc.Text(), 0, null), () => new IconPageView(ThisPcCommands())),
                    new IconTab(NotOnViewTab, NotOnWords, () => new IconPageView(NotOnCommands())) { TakesIcons = true },
                ],
            }, AddPage.Of([], []));
        }

        if (_open.IsIcons)
        {
            _widgetGallery?.ShowIcons(tab);

            // [S-23862] Laid here, where a layout that throws costs the gallery and not the frame.
            RescueLayout();
        }
    }

    /// <summary>[S-13700] The Not on view page, over this display's view.</summary>
    private IconPageCommands NotOnCommands() => new(
        Read: NotOnNow,
        Place: keys => _host.PlaceDesktopItems(CurrentViewId, keys),
        Drag: keys => BeginIconDrag([.. keys.Select(HostDesktopItems.Instance.Find).OfType<DesktopItem>().Select(IconOffer.Of)]),
        Icon: HostDesktopItems.Instance.IconAsync,
        Things: _host.Things);

    /// <summary>[S-23460] The This PC page, over this display's view.</summary>
    private IconPageCommands ThisPcCommands() => new(
        Read: ThisPcNow,
        Place: keys => PlaceOffers(Offered(keys)),
        Drag: keys => BeginIconDrag(Offered(keys)),
        Icon: HostDesktopItems.Instance.IconAsync,
        Things: _host.Things)
    {
        Follows = true,
    };

    /// <summary>The offers of <paramref name="keys"/> as This PC has them now: one gone meanwhile is left.</summary>
    private IReadOnlyList<IconOffer> Offered(IReadOnlyList<string> keys)
    {
        var icons = ThisPcNow().Icons;
        return [.. keys.Select(key => icons.FirstOrDefault(i => DesktopItemKeys.Comparer.Equals(i.Key, key))).OfType<IconOffer>()];
    }

    /// <summary>[S-23460] Icons put on the view at its next free places; a new shortcut alone has its page opened, to say what it opens.</summary>
    private void PlaceOffers(IReadOnlyList<IconOffer> icons)
    {
        var placed = _host.PlaceIcons(icons, this);
        if (placed.Count == 1 && icons is [{ Waits: true }])
        {
            CloseWidgetGallery();
            _host.SelectMany(CurrentViewId, placed);
            SyncProperties();
            OpenSelectionPage(focus: false);
        }
    }

    /// <summary>[S-13713] The Not on view page while the icon gallery shows it here; null otherwise.</summary>
    internal IconPageView? OpenNotOnPage => _widgetGallery is { TakesIcons: true } gallery ? gallery.IconPage : null;

    /// <summary>
    /// [S-13713] Whether <paramref name="at"/> (the root's DIPs) is over the gallery's Not on view tab here, its well:
    /// where a move of desktop icons let go takes them off the view.
    /// </summary>
    internal bool OverNotOnPage(Windows.Foundation.Point at)
    {
        if (!EditMode || _widgetGallery is not { TakesIcons: true, IconRoom: { } room })
        {
            return false;
        }

        var corner = _galleryLayer.TransformToVisual(_root).TransformPoint(new Windows.Foundation.Point(room.X, room.Y));
        return at.X >= corner.X && at.X < corner.X + room.Width && at.Y >= corner.Y && at.Y < corner.Y + room.Height;
    }

    /// <summary>[S-13713] The page lit as a drop target, or not; a move's every step says which.</summary>
    private void ShowNotOnDrop(bool over) => OpenNotOnPage?.DropOver(over);

    /// <summary>
    /// [S-13700] What the page shows now: what this display's view does not place; [S-13707] its icons in
    /// the box the desktop gives an icon on this display (<see cref="UnplacedItems.Box"/>: it follows the icon size).
    /// </summary>
    private IconPageModel NotOnNow()
    {
        var view = ViewForThisMonitor(_host.State);
        return Boxed(new IconPageModel([.. _host.UnplacedDesktopItems(view.Id).Select(IconOffer.Of)])
        {
            Title = UnplacedItems.Title(view.Name),
            None = Str.Unplaced_Page_None.Text(),
        });
    }

    /// <summary>[S-23460] What This PC shows now: what its feeds last read; [S-23461] what this display's view has marked.</summary>
    private IconPageModel ThisPcNow()
    {
        var things = _host.Things;
        var view = ViewForThisMonitor(_host.State);
        return Boxed(new IconPageModel(IconOffers.ThisPc(Strings.Current, Str.IconGallery_Shortcut.Text(),
            things.Drives.Drives, things.Bluetooth.Last, things.Batteries.Last, things.Networks.Last, _host.ShownArrangement(view, Surface)))
        {
            Title = Str.IconGallery_ThisPc.Text(),
        });
    }

    private IconPageModel Boxed(IconPageModel model)
    {
        // [S-24040] In the layout the gallery's switch shows, at the desktop's icon size.
        var look = new DesktopLook(DesktopCell.Current, WidgetGalleryView.IconLayout);
        return model with { Look = look, Box = UnplacedItems.Box(look, Metrics) };
    }

    /// <summary>[S-13701] The Not on view tab's words ("Not on" this display's view), its count, and that count said.</summary>
    private (string Title, int Count, string? Said) NotOnWords()
    {
        var view = ViewForThisMonitor(_host.State);
        var count = _closed ? 0 : _host.UnplacedDesktopItems(view.Id).Count;
        return (UnplacedItems.Title(view.Name), count, count > 0 ? Str.Unplaced_Badge.Plural(count) : null);
    }

    /// <summary>[S-13706] A read of the desktop came in: the icon gallery's tab and its page follow it.</summary>
    private void OnDesktopListedForIcons()
    {
        if (_closed || !EditMode)
        {
            return;
        }

        _widgetGallery?.SyncIcons();
    }

    /// <summary>
    /// [S-13705] Icons dragged off the page: their placement starts at once (the gallery steps aside for it, [S-16727]) and
    /// lands where the pointer lets go, on this display or another; a press places it as any placement.
    /// </summary>
    private void BeginIconDrag(IReadOnlyList<IconOffer> items)
    {
        if (items.Count == 0)
        {
            return;
        }

        if (!_iconReleaseHooked)
        {
            _iconReleaseHooked = true;
            _root.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler(OnIconDragReleased), handledEventsToo: true);
        }

        _iconDrag = true;
        if (_widgetGallery is { } gallery)
        {
            _galleryIcons = true;
            gallery.BeginFollow([]);
        }

        // [S-16408] A new shortcut's page opens where it lands, as a widget's does: it asks what it opens.
        var payload = _host.BeginPlacement(items, Metrics);
        _galleryPayload = items is [{ Waits: true }] ? payload : null;
        if (payload is null)
        {
            _iconDrag = false;
            if (_galleryIcons)
            {
                _galleryIcons = false;
                _widgetGallery?.EndFollow();
            }
        }
    }

    /// <summary>A check's hand: these desktop items dragged off the page, as a press past the dead zone on them does.</summary>
    internal void DebugIconDrag(IReadOnlyList<string> keys) => NotOnCommands().Drag(keys);

    /// <summary>A check's hand: these icons of This PC dragged off it.</summary>
    internal void DebugThingDrag(IReadOnlyList<string> keys) => ThisPcCommands().Drag(keys);

    /// <summary>A check's hand: these icons of This PC placed as Enter places them.</summary>
    internal void DebugThingPlace(IReadOnlyList<string> keys) => ThisPcCommands().Place(keys);

    /// <summary>[S-13705] The drag's release: the placement lands at that point.</summary>
    private void OnIconDragReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_iconDrag)
        {
            return;
        }

        _iconDrag = false;
        if (_host.Placing is not null && EditMode)
        {
            var (x, y) = FractionOfDip(e.GetCurrentPoint(_root).Position);
            _host.CompletePlacement(this, x, y);
            e.Handled = true;
        }
    }
}
