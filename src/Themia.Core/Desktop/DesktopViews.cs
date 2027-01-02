using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-24803] [S-24804] [S-24950] The desktop items on each view, as pure rules. Each is on one view (<see cref="DesktopHomes"/>): an
/// item widget (a widget with a key), free or in a fence of that view. Own icons ([S-5600]) are widgets of the one view
/// they were placed on. A display shows the icons of its view or none of them.
/// </summary>
public static class DesktopViews
{
    /// <summary>
    /// [S-24803] What a display with its desktop icons switched off does not show: every icon, an own one too, and the fences that
    /// hold them. A fence of files found by Windows Search ([S-13023]) holds none and stays.
    /// </summary>
    public static bool IsOfIcons(WidgetConfig config)
        => config is IDesktopItemConfig || (config is IHoldsDesktopItems fence && FenceTabs.Of(fence).Any(tab => tab.Source != FenceSource.Search));

    /// <summary>[S-24803] Whether the display <paramref name="displayId"/> shows the desktop's icons.</summary>
    public static bool IconsOn(AppState state, string displayId)
    {
        ArgumentNullException.ThrowIfNull(state);
        return !state.DisplaysWithoutIcons.Contains(displayId);
    }

    /// <summary>[S-24803] Show the desktop's icons on the display <paramref name="displayId"/>, or none of them. Their places are kept.</summary>
    public static void ShowIcons(AppState state, string displayId, bool on)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.DisplaysWithoutIcons.RemoveAll(id => id == displayId);
        if (!on)
        {
            state.DisplaysWithoutIcons.Add(displayId);
        }
    }

    /// <summary>[S-24804] An icon or a fence of icons put on a display that shows none: its icons are on again, or it would be nowhere to be seen.</summary>
    public static void ShowFor(AppState state, string displayId, IEnumerable<WidgetConfig> landed)
    {
        ArgumentNullException.ThrowIfNull(landed);
        if (landed.Any(IsOfIcons))
        {
            ShowIcons(state, displayId, on: true);
        }
    }

    /// <summary>
    /// [S-24952] The view new desktop items appear in: the one open on the main display, which is the first of <paramref name="displays"/>
    /// (those Themia is on, the main one first). [S-24803] A display that shows no icons is passed over for the next that does, so a
    /// new file is not put where nobody sees it; where none shows them, it is the first after all.
    /// </summary>
    public static ViewState ForArrivals(AppState state, IReadOnlyList<string> displays)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(displays);
        return (displays.FirstOrDefault(id => IconsOn(state, id)) ?? displays.FirstOrDefault()) is { } display ? state.ViewForMonitor(display) : state.ActiveView();
    }

    /// <summary>
    /// [S-24951] The icon of the desktop item <paramref name="key"/> taken off whichever view has it, out of its fence there: to be
    /// placed on another as itself. Null where no view has one.
    /// </summary>
    public static WidgetInstance? Take(AppState state, string key)
    {
        ArgumentNullException.ThrowIfNull(state);
        WidgetInstance? taken = null;
        foreach (var view in state.Views)
        {
            if (view.Arrangement.Widgets.FirstOrDefault(w => w.Config is IDesktopItemConfig c && DesktopItemKeys.Comparer.Equals(c.Item, key)) is { } icon)
            {
                // [S-25077] On several views as the one icon of a fence that stands on every view: it leaves them all.
                taken ??= new WidgetInstance(icon.Widget) { Rect = icon.Rect };
                Leave(view, key);
            }
        }

        return taken;
    }

    /// <summary>
    /// [S-24958] The icons of <paramref name="keys"/> (desktop items and own icons) move to the view <paramref name="to"/> from wherever
    /// they are, each the same widget, out of its fence: a free one to where it stood, or the free spot nearest it, and then those a fence held,
    /// which had no place of their own, to the first free ones. <paramref name="screen"/>: what <paramref name="to"/> is laid out on.
    /// One that is there already stays, [S-25077] as does one in a fence that stands on every view. Returns how many moved.
    /// </summary>
    public static int MoveTo(AppState state, ViewState to, IReadOnlyCollection<string> keys, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(to);
        ArgumentNullException.ThrowIfNull(keys);
        var set = new HashSet<string>(keys, DesktopItemKeys.Comparer);
        set.ExceptWith(to.Widgets.Select(w => w.Config).OfType<IDesktopItemConfig>().Select(DesktopItemKeys.Of));
        var moving = new List<(WidgetInstance Icon, bool Held)>();
        foreach (var view in state.Views.Where(v => !ReferenceEquals(v, to)))
        {
            var fences = FenceIndex.Of(view.Arrangement);
            var here = view.Arrangement.Widgets
                .Where(w => w.Config is IDesktopItemConfig c && set.Contains(DesktopItemKeys.Of(c)))
                .Select(w => (Icon: w, Held: fences.Holding(DesktopItemKeys.Of((IDesktopItemConfig)w.Config)) is not null, w.Rect))
                .OrderBy(w => w.Rect.X).ThenBy(w => w.Rect.Y)
                .ToList();
            foreach (var (icon, held, rect) in here)
            {
                _ = DesktopFences.TakeOut(view, [DesktopItemKeys.Of((IDesktopItemConfig)icon.Config)]); // ignore: whether a fence held it
                view.Remove(icon.Id);
                moving.Add((new WidgetInstance(icon.Widget) { Rect = rect }, held));
            }
        }

        var occupied = DesktopGrid.Occupied(to.Arrangement);
        var size = DesktopGrid.IconSize(to.IconLook.Cell, screen);
        foreach (var (icon, held) in moving.OrderBy(m => m.Held))
        {
            var (cx, cy) = held ? ((double?)null, (double?)null) : (icon.Rect.X + (icon.Rect.W / 2), icon.Rect.Y + (icon.Rect.H / 2));
            icon.Rect = DesktopGrid.Arrive(occupied, size, cx, cy, screen, IconCells.Of(to.Arrangement, screen)) ?? DesktopGrid.LastSpot(size, screen);
            to.Add(icon);
        }

        return moving.Count;
    }

    /// <summary>[S-24951] The icon <paramref name="key"/> leaves <paramref name="view"/>: its icon, and its place in a fence there.</summary>
    public static void Leave(ViewState view, string key)
    {
        ArgumentNullException.ThrowIfNull(view);
        _ = DesktopFences.TakeOut(view, [key]); // ignore: whether a fence held it
        _ = view.RemoveAll(w => w.Config is IDesktopItemConfig c && DesktopItemKeys.Comparer.Equals(DesktopItemKeys.Of(c), key)); // ignore: how many there were
    }

    /// <summary>
    /// [S-24950] [S-13001] The keys of the desktop items this view shows: its free icons (<see cref="Free"/>) and the items its fences hold (<see cref="DesktopFences.Held"/>), which are shown with their
    /// fence; an item shown either way gets no second icon.
    /// </summary>
    public static IReadOnlySet<string> Shown(ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        var shown = DesktopFences.Held(view);
        shown.UnionWith(Free(view));
        return shown;
    }

    /// <summary>
    /// [S-24950] The keys of the free desktop icons this view holds (an item widget each).
    /// [S-13042] An item a fence of the view holds is not free: its icon is the fence's.
    /// </summary>
    public static IReadOnlySet<string> Free(ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        var free = new HashSet<string>(
            view.Widgets.Select(w => w.Config).OfType<IDesktopItemConfig>().Select(c => c.Item).Where(key => key.Length > 0),
            DesktopItemKeys.Comparer);
        free.ExceptWith(DesktopFences.Held(view));
        return free;
    }

    /// <summary>
    /// [S-13015] One icon per item on a view: every item widget after the first of its key (the view's order, so the one
    /// that stood there first) leaves it. Two widgets of one key are one item to the selection, the drag and every
    /// command (they share the key), so the second would be a copy that moves with the first. Returns how many left.
    /// </summary>
    public static int Dedupe(ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        var seen = new HashSet<string>(DesktopItemKeys.Comparer);
        return view.RemoveAll(w => w.Config is IDesktopItemConfig { Item.Length: > 0 } config && !seen.Add(config.Item));
    }

    /// <summary>[S-13015] Whether <paramref name="view"/> shows <paramref name="key"/> already: a free icon of it, or in a fence.</summary>
    public static bool ShowsItem(ViewState view, string key)
    {
        ArgumentNullException.ThrowIfNull(view);
        return key.Length > 0 && Shown(view).Contains(key);
    }

    /// <summary>[S-25104] Whether <see cref="FollowLook"/> has an icon grid to lay, which it does on the view's design: one that is on, or was, and is another now.</summary>
    public static bool FollowsGrid(ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return view.LaidIn is { } was && was != view.IconLaw && (was.Grid.On || view.AlignIcons);
    }

    /// <summary>
    /// [S-24431] The view's icon size or layout is another than its free icons were laid in: every one of them keeps its place in the
    /// arrangement, which grows or shrinks with the icon's box (<see cref="DesktopGrid.Rebox"/>: no two overlap, none on a widget),
    /// on <paramref name="on"/>, the metrics what the change works on is laid out on; nothing is written on provisional ones ([S-854]).
    /// A fence and the icons it holds keep their own ([S-19950]). With the icon grid on or switched ([S-25104], [S-25105]) by its own rule
    /// (<see cref="DesktopIconGrid.Follow"/>). Whether the look or the grid changed.
    /// </summary>
    public static bool FollowLook(ViewState view, ArrangementMetrics on)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (view.LaidIn is not { } was)
        {
            view.Laid();
            return false;
        }

        var now = view.IconLaw;
        if (was == now)
        {
            return false;
        }

        if (!on.Writable)
        {
            return false;
        }

        if (was.Grid.On || now.Grid.On)
        {
            DesktopIconGrid.Follow(view.Arrangement, was, on.Screen);
            return true;
        }

        if (was.Look != now.Look)
        {
            _ = DesktopGrid.Rebox(view.Arrangement, was.Look.Cell, now.Look.Cell, on.Screen); // ignore: whether an icon moved; the look changed whatever stood there
        }

        view.Laid();
        return true;
    }

    /// <summary>
    /// [S-13015] Load: an undefined icon size or layout Explorer's, a picture's path that can name none is none, and an item shown twice keeps its first icon (<see cref="Dedupe"/>); each repair is said.
    /// </summary>
    public static IReadOnlyList<string> Repair(ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        var repairs = new List<string>();
        // [S-24430] A number that names no icon size or layout (the names are read strictly) is Explorer's default.
        if (!Enum.IsDefined(view.IconSize))
        {
            view.IconSize = DesktopIconSize.Medium;
            repairs.Add($"view '{view.Id}' had an unknown desktop icon size; medium icons");
        }

        if (!Enum.IsDefined(view.IconLayout))
        {
            view.IconLayout = DesktopIconLayout.Below;
            repairs.Add($"view '{view.Id}' had an unknown desktop icon layout; text below the icons");
        }

        // [S-25101] The space of its icon grid alike.
        if (!Enum.IsDefined(view.IconSpacing))
        {
            view.IconSpacing = IconSpacing.Normal;
            repairs.Add($"view '{view.Id}' had an unknown space between its desktop icons; normal");
        }

        // [S-24433] Its picture, by the widgets' own rule.
        var (image, imageRepair) = Widgets.BackgroundImage.Repair(view.BackgroundImage);
        view.BackgroundImage = image.Length == 0 ? null : image;
        if (imageRepair is not null)
        {
            repairs.Add($"view '{view.Id}': {imageRepair}");
        }

        if (Dedupe(view) is > 0 and var twice)
        {
            repairs.Add($"view '{view.Id}' showed {twice} desktop item(s) a second time; each keeps its first icon");
        }

        return repairs;
    }
}
