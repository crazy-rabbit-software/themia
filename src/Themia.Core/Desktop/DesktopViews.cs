using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-5525]..[S-5529] The desktop items on each view, as pure rules. The items a view shows are the item widgets it holds (a
/// widget with a key) and those its fences hold; its <see cref="ViewState.NewIcons"/> says whether an item new on the
/// desktop is placed on it. Own icons ([S-5600]) are the view's placed widgets and are never touched here.
/// </summary>
public static class DesktopViews
{
    /// <summary>[S-5526] Whether a new item that was not dropped on this view is placed on it.</summary>
    public static bool Receives(ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return view.NewIcons == NewDesktopIcons.Placed;
    }

    /// <summary>
    /// [S-5527] [S-13001] The keys of the desktop items this view shows: its free icons (<see cref="Free"/>) and the items its fences hold (<see cref="DesktopFences.Held"/>), which are shown with their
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
    /// [S-5527] The keys of the free desktop icons this view holds (an item widget each).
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
    /// [S-5527] Hide items from this view: their item widgets leave it (the files stay, other views keep theirs). An
    /// item hidden is not new: it stays off the view until it is placed there. Returns how many widgets left.
    /// </summary>
    public static int Hide(ViewState view, IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(keys);
        var hidden = new HashSet<string>(keys, DesktopItemKeys.Comparer);
        return view.RemoveAll(w => w.Config is IDesktopItemConfig { Item.Length: > 0 } config && hidden.Contains(config.Item));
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

    /// <summary>
    /// [S-24431] The view's icon size or layout is another than its free icons were laid in: every one of them keeps its place in the
    /// arrangement, which grows or shrinks with the icon's box (<see cref="DesktopGrid.Rebox"/>: no two overlap, none on a widget),
    /// on <paramref name="on"/>, the metrics what the change works on is laid out on; nothing is written on provisional ones ([S-854]).
    /// A fence and the icons it holds keep their own ([S-19950]). Whether the look changed.
    /// </summary>
    public static bool FollowLook(ViewState view, ArrangementMetrics on)
    {
        ArgumentNullException.ThrowIfNull(view);
        var now = view.IconLook;
        if (view.LaidIn is not { } was || was == now)
        {
            view.LaidIn = now;
            return false;
        }

        if (!on.Writable)
        {
            return false;
        }

        _ = DesktopGrid.Rebox(view.Arrangement, was.Cell, now.Cell, on.Screen); // ignore: whether an icon moved; the look changed whatever stood there
        view.LaidIn = now;
        return true;
    }

    /// <summary>
    /// [S-5525] [S-13015] Load: an undefined value is Placed, an undefined icon size or layout Explorer's, a picture's path that can name none is none, and an item shown twice keeps its first icon (<see cref="Dedupe"/>); each repair is said.
    /// </summary>
    public static IReadOnlyList<string> Repair(ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        var repairs = new List<string>();
        if (!Enum.IsDefined(view.NewIcons))
        {
            view.NewIcons = NewDesktopIcons.Placed;
            repairs.Add($"view '{view.Id}' had an unknown value for new desktop icons; they are placed");
        }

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
