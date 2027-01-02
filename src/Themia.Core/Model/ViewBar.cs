using Themia.Core.Geometry;
using Themia.Core.Widgets;

namespace Themia.Core.Model;

/// <summary>[S-906] Where a display's view bar sits: a corner or the middle of an edge of the work area.</summary>
public enum ViewBarAnchor
{
    BottomLeft,
    BottomCenter,
    BottomRight,
    TopLeft,
    TopCenter,
    TopRight,
    LeftCenter,
    RightCenter,
}

/// <summary>[S-907] Whether the view bar is drawn, and how.</summary>
public enum ViewBarShow
{
    /// <summary>Not drawn: hidden by the user, or nothing to switch between.</summary>
    None,

    /// <summary>Drawn as the user set it up.</summary>
    Shown,

    /// <summary>Edit mode on a display whose bar is hidden: drawn faded, so it can still be dragged and used.</summary>
    HiddenPreview,
}

/// <summary>
/// [S-906] One display's view bar. Every display has its own, keyed like
/// <see cref="AppState.MonitorViews"/>; a display with no entry uses these defaults, so only
/// displays the user changed are stored.
/// </summary>
public sealed class ViewBarSettings
{
    /// <summary>Bottom left by default, where the original put it.</summary>
    public ViewBarAnchor Anchor { get; set; } = ViewBarAnchor.BottomLeft;

    public ViewBarSize Size { get; set; } = ViewBarSize.Medium;

    /// <summary>[S-5400] Inline by default, as the bar always was.</summary>
    public ViewBarType Type { get; set; } = ViewBarType.Inline;

    /// <summary>[S-5405] Icon and text by default.</summary>
    public ViewBarLabels Labels { get; set; } = ViewBarLabels.IconAndText;

    /// <summary>The user turned the bar off on this display. Edit mode still shows a faded preview.</summary>
    public bool Hidden { get; set; }

    /// <summary>
    /// [S-908] The views this display's bar offers, by id, in no particular order (the bar keeps the
    /// user's view order). Empty means every view, so a view created later appears by itself.
    /// </summary>
    public List<string> VisibleViews { get; set; } = [];

    /// <summary>[S-24763] Whether <paramref name="other"/> is set up the same.</summary>
    public bool Same(ViewBarSettings other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return (Anchor, Size, Type, Labels, Hidden) == (other.Anchor, other.Size, other.Type, other.Labels, other.Hidden)
            && VisibleViews.ToHashSet(StringComparer.Ordinal).SetEquals(other.VisibleViews);
    }

    public ViewBarSettings Clone() => new()
    {
        Anchor = Anchor,
        Size = Size,
        Type = Type,
        Labels = Labels,
        Hidden = Hidden,
        VisibleViews = [.. VisibleViews],
    };

    /// <summary>
    /// [S-906] Bring a read bar back inside its invariants, saying what changed: an unknown anchor, size, type or labels
    /// is its default, and the whitelist keeps only views that exist (<paramref name="isView"/>), once each. A whitelist
    /// that ends up empty means "all views", never an empty bar.
    /// </summary>
    public IReadOnlyList<string> Repair(string monitorId, Func<string, bool> isView)
    {
        ArgumentNullException.ThrowIfNull(isView);
        var repairs = new List<string>();

        if (!Enum.IsDefined(Anchor))
        {
            Anchor = ViewBarAnchor.BottomLeft;
            repairs.Add($"view bar on '{monitorId}' had an unknown position");
        }

        if (!Enum.IsDefined(Size))
        {
            Size = ViewBarSize.Medium;
            repairs.Add($"view bar on '{monitorId}' had an unknown size");
        }

        if (!Enum.IsDefined(Type))
        {
            // [S-5400] Inline, the bar as it always was.
            Type = ViewBarType.Inline;
            repairs.Add($"view bar on '{monitorId}' had an unknown type");
        }

        if (!Enum.IsDefined(Labels))
        {
            // [S-5405] Icon and text.
            Labels = ViewBarLabels.IconAndText;
            repairs.Add($"view bar on '{monitorId}' had unknown labels");
        }

        var visible = (VisibleViews ?? [])
            .Where(isView)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (VisibleViews is null || visible.Count != VisibleViews.Count)
        {
            repairs.Add($"view bar on '{monitorId}' listed missing or repeated views");
        }

        VisibleViews = visible;
        return repairs;
    }
}

/// <summary>
/// The rules of the desktop view bar: when it shows, which views it offers, where it sits and which
/// anchor a drag drops it on. Pure, so they are tested without a window. [S-906]..[S-913]
/// </summary>
public static class ViewBarRules
{
    /// <summary>[S-909] Distance between the bar and the edge of the work area, in DIPs.</summary>
    public const double EdgeMargin = 16;

    /// <summary>[S-913] How far the pointer has to travel before a press becomes a drag, in DIPs.</summary>
    public const double DragThreshold = 4;

    /// <summary>The display's settings, or the defaults when the user never changed them. Never stored by this.</summary>
    public static ViewBarSettings For(AppState state, string monitorId)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.ViewBars.TryGetValue(monitorId, out var own) && own is not null ? own : new ViewBarSettings();
    }

    /// <summary>Change one display's settings, creating its entry on first change.</summary>
    public static void Update(AppState state, string monitorId, Action<ViewBarSettings> change)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(change);

        if (!state.ViewBars.TryGetValue(monitorId, out var own) || own is null)
        {
            own = new ViewBarSettings();
            state.ViewBars[monitorId] = own;
        }

        change(own);
    }

    /// <summary>
    /// [S-910] The two middle-of-a-side anchors stack the chips; every other anchor lays them in a
    /// row. [S-5401] A select bar is one button, so it is a row at every anchor.
    /// </summary>
    public static bool IsVertical(ViewBarAnchor anchor, ViewBarType type = ViewBarType.Inline)
        => ViewSwitchRules.HasChips(type) && anchor is ViewBarAnchor.LeftCenter or ViewBarAnchor.RightCenter;

    /// <summary>
    /// [S-908] The views the bar offers, in the user's view order. The whitelist filters; an empty
    /// one, or one naming no view that still exists, offers every view — a bar with no chips is a
    /// bar that has silently stopped working.
    /// </summary>
    public static IReadOnlyList<ViewState> VisibleViews(IReadOnlyList<ViewState> views, ViewBarSettings settings)
    {
        ArgumentNullException.ThrowIfNull(views);
        ArgumentNullException.ThrowIfNull(settings);

        if (settings.VisibleViews.Count == 0)
        {
            return views;
        }

        var wanted = new HashSet<string>(settings.VisibleViews, StringComparer.Ordinal);
        var shown = views.Where(v => wanted.Contains(v.Id)).ToList();
        return shown.Count == 0 ? views : shown;
    }

    /// <summary>
    /// [S-25036] The view <paramref name="step"/> away from the one the display <paramref name="monitorId"/> shows, by key, wheel, swipe or a
    /// hold at its edge: as the bar's own wheel steps ([S-13404]), through the views on its bar, round at the ends. With the bar
    /// hidden nothing says which it leaves out, so every view counts. Null where there is nowhere to go.
    /// </summary>
    public static string? StepOn(AppState state, string monitorId, int step)
    {
        ArgumentNullException.ThrowIfNull(state);
        var bar = For(state, monitorId);
        var views = bar.Hidden ? state.Views : VisibleViews(state.Views, bar);
        return ViewSwitchRules.Step([.. views.Select(v => v.Id)], state.ViewForMonitor(monitorId).Id, step);
    }

    /// <summary>
    /// [S-907] Whether the bar is drawn. Outside edit mode: not when the user hid it, and not when
    /// the only thing it could offer is one view — unless the user picked that single view on
    /// purpose. In edit mode it is always there, so it can be dragged and its chips reordered; a bar
    /// the user hid is drawn faded, so it is plain it will be gone when editing ends.
    /// </summary>
    public static ViewBarShow Show(bool editMode, ViewBarSettings settings, IReadOnlyList<ViewState> views)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(views);

        if (editMode)
        {
            return settings.Hidden ? ViewBarShow.HiddenPreview : ViewBarShow.Shown;
        }

        if (settings.Hidden)
        {
            return ViewBarShow.None;
        }

        var explicitChoice = settings.VisibleViews.Any(id => views.Any(v => v.Id == id));
        return VisibleViews(views, settings).Count > 1 || explicitChoice ? ViewBarShow.Shown : ViewBarShow.None;
    }

    /// <summary>
    /// [S-909] Where the bar's top-left corner goes: at its anchor inside the work area, on
    /// its edges ([S-24882]), and never over the taskbar — the work area is the only space it is placed in.
    /// <para>
    /// <paramref name="avoid"/> is the edit toolbar. Here it sits along the top (the original's was
    /// along the bottom and the bar lifted its bottom anchors above it), so a bar that would overlap
    /// it moves down below it instead. Only an overlap moves it: a top-left bar beside a centred
    /// toolbar stays where the user put it.
    /// </para>
    /// <para>
    /// A bar bigger than the area is pinned to the area's top-left, so its first chips are reachable.
    /// </para>
    /// </summary>
    public static (double X, double Y) Place(DipRect area, double width, double height, ViewBarAnchor anchor, DipRect? avoid = null)
    {
        var left = area.X;
        var right = area.X + area.Width - width;
        var centreX = area.X + ((area.Width - width) / 2);
        var top = area.Y;
        var bottom = area.Y + area.Height - height;
        var middleY = area.Y + ((area.Height - height) / 2);

        var (x, y) = anchor switch
        {
            ViewBarAnchor.TopLeft => (left, top),
            ViewBarAnchor.TopCenter => (centreX, top),
            ViewBarAnchor.TopRight => (right, top),
            ViewBarAnchor.LeftCenter => (left, middleY),
            ViewBarAnchor.RightCenter => (right, middleY),
            ViewBarAnchor.BottomLeft => (left, bottom),
            ViewBarAnchor.BottomCenter => (centreX, bottom),
            ViewBarAnchor.BottomRight => (right, bottom),
            _ => (left, bottom),
        };

        if (avoid is { } chrome && GridGeometry.Intersect(new DipRect(x, y, width, height), chrome) is not null)
        {
            y = chrome.Y + chrome.Height + (EdgeMargin / 2);
        }

        // Inside the area, the top-left corner winning when the bar does not fit at all.
        x = Math.Max(area.X, Math.Min(x, area.X + area.Width - width));
        y = Math.Max(area.Y, Math.Min(y, area.Y + area.Height - height));
        return (x, y);
    }

    /// <summary>
    /// [S-917] How long the bar may be along its axis at <paramref name="anchor"/>: the work area's
    /// width (a row) or height (a column), less the margin at both ends. A column in edit mode also
    /// gives up the strip the edit toolbar takes at the top, so a column pushed below the toolbar
    /// ([S-909]) still ends a margin above the bottom.
    /// </summary>
    public static double Room(DipRect area, ViewBarAnchor anchor, DipRect? avoid = null, ViewBarType type = ViewBarType.Inline)
    {
        var m = EdgeMargin;
        if (!IsVertical(anchor, type))
        {
            return Math.Max(0, area.Width - (2 * m));
        }

        var room = area.Height - (2 * m);
        if (avoid is { } chrome)
        {
            room -= Math.Max(0, chrome.Y + chrome.Height + (m / 2) - (area.Y + m));
        }

        return Math.Max(0, room);
    }

    /// <summary>[S-918] Which way a menu hanging from the bar opens: into the display, away from the edge the bar sits on.</summary>
    public static ViewBarMenuSide MenuSide(ViewBarAnchor anchor) => anchor switch
    {
        ViewBarAnchor.TopLeft or ViewBarAnchor.TopCenter or ViewBarAnchor.TopRight => ViewBarMenuSide.Below,
        ViewBarAnchor.LeftCenter => ViewBarMenuSide.Right,
        ViewBarAnchor.RightCenter => ViewBarMenuSide.Left,
        _ => ViewBarMenuSide.Above,
    };

    /// <summary>
    /// [S-918] The tallest a menu opened from <paramref name="from"/> (the bar, or the edit toolbar) may
    /// be: the work area on that side of it, a margin short of the edge, so a long list scrolls inside
    /// the menu instead of running under the taskbar or off the display. A menu beside a column may use
    /// the area's whole height.
    /// </summary>
    public static double MenuHeight(DipRect area, DipRect from, ViewBarMenuSide side)
    {
        var m = EdgeMargin;
        var height = side switch
        {
            ViewBarMenuSide.Above => from.Y - area.Y - m,
            ViewBarMenuSide.Below => area.Y + area.Height - (from.Y + from.Height) - m,
            _ => area.Height - (2 * m),
        };

        return Math.Max(0, height);
    }

    /// <summary>
    /// [S-913] The anchor a dragged bar drops on: the area is cut into thirds each way; the middle
    /// band of the left and right thirds is the vertical anchors, the dead centre goes to the top
    /// or bottom middle by which half the pointer is in. As in the original.
    /// </summary>
    public static ViewBarAnchor PickAnchor(DipRect area, double x, double y)
    {
        var xz = area.Width > 0 ? (x - area.X) / area.Width : 0.5;
        var yz = area.Height > 0 ? (y - area.Y) / area.Height : 0.5;

        var column = xz < 1.0 / 3 ? 0 : xz > 2.0 / 3 ? 2 : 1;

        if (yz >= 1.0 / 3 && yz <= 2.0 / 3)
        {
            return column switch
            {
                0 => ViewBarAnchor.LeftCenter,
                2 => ViewBarAnchor.RightCenter,
                _ => yz < 0.5 ? ViewBarAnchor.TopCenter : ViewBarAnchor.BottomCenter,
            };
        }

        var upper = yz < 0.5;
        return column switch
        {
            0 => upper ? ViewBarAnchor.TopLeft : ViewBarAnchor.BottomLeft,
            2 => upper ? ViewBarAnchor.TopRight : ViewBarAnchor.BottomRight,
            _ => upper ? ViewBarAnchor.TopCenter : ViewBarAnchor.BottomCenter,
        };
    }

    /// <summary>
    /// [S-908] The display's whitelist after ticking or unticking one view on its page: the last view
    /// cannot be unticked, and ticking every view collapses back to "all", which keeps following views
    /// added later.
    /// </summary>
    public static List<string> ToggleVisible(IReadOnlyList<ViewState> views, ViewBarSettings settings, string viewId, bool on)
    {
        ArgumentNullException.ThrowIfNull(views);
        ArgumentNullException.ThrowIfNull(settings);

        var summaries = views.Select(v => new ViewSummary(v.Id, v.Name)).ToList();
        return ViewListRules.Toggle(summaries, settings.VisibleViews, viewId, on);
    }

    /// <summary>
    /// [S-1708] The whitelist after the "All views" box: on is the empty "all" whitelist; off keeps
    /// only <paramref name="keepViewId"/> (the view the display shows), or the first view when that
    /// is not a view — the bar never offers nothing.
    /// </summary>
    public static List<string> SetAllVisible(IReadOnlyList<ViewState> views, bool on, string? keepViewId)
    {
        ArgumentNullException.ThrowIfNull(views);

        if (on || views.Count == 0)
        {
            return [];
        }

        var keep = views.FirstOrDefault(v => v.Id == keepViewId) ?? views[0];
        return views.Count == 1 ? [] : [keep.Id];
    }

    /// <summary>[S-1708] What the "Views on the bar" button says: every view, one view by name, or how many of how many.</summary>
    public static ViewBarOffer Offer(IReadOnlyList<ViewState> views, ViewBarSettings settings)
    {
        ArgumentNullException.ThrowIfNull(views);
        ArgumentNullException.ThrowIfNull(settings);

        var offered = VisibleViews(views, settings);
        return new ViewBarOffer(
            offered.Count == views.Count,
            offered.Count,
            views.Count,
            offered.Count == 1 && views.Count > 1 ? offered[0].Name : null);
    }
}

/// <summary>[S-1708] A display's view bar choice, summed up for its settings button.</summary>
/// <param name="All">Every view is offered (the whitelist is "all", or names every view).</param>
/// <param name="Single">The one view's name when exactly one of several is offered.</param>
public readonly record struct ViewBarOffer(bool All, int Count, int Total, string? Single);
