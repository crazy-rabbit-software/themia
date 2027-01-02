using Themia.Core.Geometry;

namespace Themia.Core.Model;

/// <summary>
/// [S-1580]..[S-1583] The widgets edit mode acts on: one or many, always from <b>one</b> view.
/// <para>
/// One view, because everything a selection does — drag together, copy, delete, layer — is about
/// widgets that are drawn together on one display. Picking a widget on a display that shows another
/// view starts a new selection there instead of mixing the two.
/// </para>
/// <para>
/// Ordered by when each widget was picked; the last one is the <see cref="Primary"/>, the widget a
/// single-widget command (the picker's "Add to", Settings) means.
/// </para>
/// </summary>
public sealed class WidgetSelection
{
    private readonly List<string> _ids = [];

    /// <summary>The view the selected widgets are in; null when nothing is selected.</summary>
    public string? ViewId { get; private set; }

    /// <summary>The selected ids, in the order they were picked.</summary>
    public IReadOnlyList<string> Ids => _ids;

    /// <summary>The most recently picked widget, or null.</summary>
    public string? Primary => _ids.Count > 0 ? _ids[^1] : null;

    public int Count => _ids.Count;

    public bool IsEmpty => _ids.Count == 0;

    public bool Contains(string? id) => id is not null && _ids.Contains(id, StringComparer.Ordinal);

    /// <summary>[S-1580] Select exactly one widget, or nothing for a null id. Returns whether anything changed.</summary>
    public bool Set(string? viewId, string? id)
    {
        if (id is null || viewId is null)
        {
            return Clear();
        }

        return Replace(viewId, [id]);
    }

    /// <summary>[S-1580] Ctrl+click: add the widget, or take it out if it is in. Another view starts over.</summary>
    public bool Toggle(string viewId, string id)
    {
        ArgumentNullException.ThrowIfNull(viewId);
        ArgumentNullException.ThrowIfNull(id);

        if (!string.Equals(viewId, ViewId, StringComparison.Ordinal))
        {
            return Replace(viewId, [id]);
        }

        if (_ids.Remove(id))
        {
            if (_ids.Count == 0)
            {
                ViewId = null;
            }

            return true;
        }

        _ids.Add(id);
        return true;
    }

    /// <summary>Select exactly these widgets of one view (duplicates dropped, order kept).</summary>
    public bool Replace(string viewId, IEnumerable<string> ids)
    {
        ArgumentNullException.ThrowIfNull(viewId);
        ArgumentNullException.ThrowIfNull(ids);

        var next = ids.Where(id => !string.IsNullOrEmpty(id)).Distinct(StringComparer.Ordinal).ToList();
        if (next.Count == 0)
        {
            return Clear();
        }

        if (string.Equals(viewId, ViewId, StringComparison.Ordinal) && next.SequenceEqual(_ids, StringComparer.Ordinal))
        {
            return false;
        }

        _ids.Clear();
        _ids.AddRange(next);
        ViewId = viewId;
        return true;
    }

    public bool Clear()
    {
        if (_ids.Count == 0 && ViewId is null)
        {
            return false;
        }

        _ids.Clear();
        ViewId = null;
        return true;
    }

    /// <summary>
    /// [S-1593] What a press on a widget selects at once: a press on a selected widget keeps the selection
    /// (the drag that may follow carries all of it); anything else selects the widget alone. Returns whether
    /// the selection changed; a press that kept it lets <see cref="Click"/> decide on release.
    /// </summary>
    public bool Press(ViewState view, string id)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(id);
        return !Keeps(view, id) && Replace(view.Id, [id]);
    }

    /// <summary>[S-1593] Whether a press on <paramref name="id"/> keeps the selection: it is selected already.</summary>
    public bool Keeps(ViewState view, string id)
    {
        ArgumentNullException.ThrowIfNull(view);
        return SameView(view) && Contains(id);
    }

    /// <summary>
    /// [S-23590] [S-23753] Whether a click on <paramref name="id"/> flips its settings (open where they are closed, closed where they
    /// are open): it is the one widget selected, whenever the last click was. Asked before the press selects.
    /// </summary>
    public bool FlipsSettings(ViewState view, string id) => Keeps(view, id) && Count == 1;

    /// <summary>
    /// [S-1593] A click (released without moving) on a widget whose press kept the selection: the selection
    /// narrows to that widget. Returns whether anything changed.
    /// </summary>
    public bool Click(ViewState view, string id)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(id);
        return Replace(view.Id, [id]);
    }

    /// <summary>
    /// [S-1973] Tab in edit mode: the widget after the primary in reading order, alone; Shift+Tab goes back.
    /// False when there is nothing to land on.
    /// </summary>
    public bool Cycle(Arrangement layout, bool backwards, IReadOnlySet<string>? hidden = null)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return SelectionRules.Cycle(layout, SameView(layout.View) ? Primary : null, backwards, hidden) is { } next && Replace(layout.View.Id, [next]);
    }

    private bool SameView(ViewState view) => string.Equals(view.Id, ViewId, StringComparison.Ordinal);

    /// <summary>
    /// [S-1583] Drop what no longer exists in the selection's view — deleted, or moved to another
    /// view. A selection whose view is gone is cleared. Returns whether anything changed.
    /// </summary>
    public bool Prune(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (ViewId is null)
        {
            return false;
        }

        if (state.FindView(ViewId) is not { } view)
        {
            return Clear();
        }

        var removed = _ids.RemoveAll(id => view.Find(id) is null);
        if (_ids.Count == 0)
        {
            ViewId = null;
        }

        return removed > 0;
    }

    /// <summary>
    /// [S-24764] Drop a selection whose view no display shows any more (its display is gone): Delete or a move would act on
    /// widgets nobody sees. Returns whether anything changed.
    /// </summary>
    public bool KeepShown(IEnumerable<string> shownViews)
    {
        ArgumentNullException.ThrowIfNull(shownViews);

        return ViewId is { } view && !shownViews.Contains(view, StringComparer.Ordinal) && Clear();
    }
}

/// <summary>
/// [S-1581]/[S-1582] Which widgets a gesture picks, and which of the picked ones a command acts on.
/// Pure functions over a view.
/// </summary>
public static class SelectionRules
{
    /// <summary>
    /// [S-31b] [S-11881] [S-11889] Whether a widget draws its marks: always in edit mode; outside it while a block moves
    /// (<paramref name="moveAlpha"/>: its strength, 1 moving, the local grid's near where the block lands), and while it is
    /// picked in the widget gallery (its four corners). A selected, hovered or highlighted desktop <paramref name="icon"/>
    /// shows its highlight alone (owner, 2026-11-16: "when highlighting a folder it should not show the corners"), its corners
    /// only where a widget's are about placing (edit mode, a move).
    /// [S-14310] Never while it is one of a selection's frame of several (<paramref name="framed"/>: how many widgets the
    /// frame it is in goes round, <see cref="Framed{T}"/>; 0 in none): the frame alone marks the block (owner, 2026-11-20:
    /// "when mutliple widgets are selected the individual widgets corners in the group should not be highlighted / show
    /// up").
    /// </summary>
    public static bool MarksShown(bool editing, bool selected, double? moveAlpha, bool icon, int framed)
        => framed < FrameMinimum && (editing || moveAlpha is not null || (selected && !icon));

    /// <summary>[S-2460] [S-14310] The fewest widgets a selection's frame goes round: one selected shows its own marks.</summary>
    public const int FrameMinimum = 2;

    /// <summary>
    /// [S-2460] [S-14310] The widgets the selection's frame goes round on one display, in the order given: of the widgets
    /// <paramref name="drawn"/> there, the selected ones; in edit mode every one, in the widget gallery's pick its cards and
    /// never a desktop icon ([S-11889]). None when fewer than <see cref="FrameMinimum"/> are:
    /// no frame then, and every one keeps its own marks. The surface counts "several" by this alone, so the frame and the
    /// members' missing marks always agree.
    /// </summary>
    public static List<T> Framed<T>(bool editing, IEnumerable<(T Widget, bool Selected, bool Icon)> drawn)
    {
        ArgumentNullException.ThrowIfNull(drawn);
        var members = drawn.Where(d => d.Selected && (editing || !d.Icon)).Select(d => d.Widget).ToList();
        return members.Count >= FrameMinimum ? members : [];
    }

    /// <summary>
    /// [S-1581] The widgets a rubber band touches: every widget whose cell overlaps it by any area
    /// (<see cref="Geometry.Lattice.Overlaps(FracRect, FracRect)"/>: more than float noise), in view order. <paramref name="hidden"/> are left out (cards that draw nothing). A band of no
    /// area touches nothing. [S-25156] <paramref name="into"/>: the list to fill instead of a new one, for a band asked at every move.
    /// </summary>
    public static List<string> Lasso(Arrangement layout, FracRect band, IReadOnlySet<string>? hidden = null, List<string>? into = null)
    {
        ArgumentNullException.ThrowIfNull(layout);

        var hits = into ?? [];
        hits.Clear();
        if (!band.IsFinite || band.W <= 0 || band.H <= 0)
        {
            return hits;
        }

        foreach (var widget in layout.Widgets)
        {
            if (hidden?.Contains(widget.Id) == true)
            {
                continue;
            }

            if (Geometry.Lattice.Overlaps(Desktop.FenceCells.Standing(widget, layout.Grid), band))
            {
                hits.Add(widget.Id);
            }
        }

        return hits;
    }

    /// <summary>
    /// [S-1597] Which card a press at (<paramref name="x"/>, <paramref name="y"/>) goes to in edit mode. A selected
    /// card's handles and body come first (owner, 2026-11-17: "when a widget is selected even if it clips behind
    /// another one i should be able to grab all its edges and corners to resize it or move it"): the topmost
    /// selected card whose box, grown by <paramref name="grip"/> on every side (its handles stand across its
    /// edges), holds the point; else the topmost card whose box holds it; null over no card. The drawing order
    /// stays: <paramref name="cards"/> in paint order, the last on top.
    /// </summary>
    public static string? PressTarget(IReadOnlyList<(string Id, DipRect Box)> cards, IReadOnlySet<string> selected, double x, double y, double grip)
    {
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentNullException.ThrowIfNull(selected);

        var reach = double.IsFinite(grip) && grip > 0 ? grip : 0;
        static bool Holds(DipRect box, double x, double y, double grow)
            => x >= box.X - grow && x < box.X + box.Width + grow && y >= box.Y - grow && y < box.Y + box.Height + grow;

        for (var i = cards.Count - 1; i >= 0; i--)
        {
            if (selected.Contains(cards[i].Id) && Holds(cards[i].Box, x, y, reach))
            {
                return cards[i].Id;
            }
        }

        for (var i = cards.Count - 1; i >= 0; i--)
        {
            if (Holds(cards[i].Box, x, y, 0))
            {
                return cards[i].Id;
            }
        }

        return null;
    }

    /// <summary>[S-1582] Ctrl+A: every widget of the view, less the hidden ones.</summary>
    public static List<string> All(Arrangement layout, IReadOnlySet<string>? hidden = null)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return [.. layout.Widgets.Where(w => hidden?.Contains(w.Id) != true).Select(w => w.Id)];
    }

    /// <summary>
    /// [S-1973] Tab in edit mode: the widget after <paramref name="currentId"/> in reading order (top
    /// edge, then left edge, then view order), wrapping at the end. From nothing (or a widget that is
    /// not in the view) Tab lands on the first, Shift+Tab on the last. Hidden widgets are skipped;
    /// null when the view has none to land on.
    /// </summary>
    public static string? Cycle(Arrangement layout, string? currentId, bool backwards, IReadOnlySet<string>? hidden = null)
    {
        ArgumentNullException.ThrowIfNull(layout);

        var order = layout.Widgets
            .Select((w, index) => (Widget: w, Index: index))
            .Where(x => hidden?.Contains(x.Widget.Id) != true)
            .OrderBy(x => x.Widget.Y)
            .ThenBy(x => x.Widget.X)
            .ThenBy(x => x.Index)
            .Select(x => x.Widget.Id)
            .ToList();

        if (order.Count == 0)
        {
            return null;
        }

        var at = currentId is null ? -1 : order.IndexOf(currentId);
        if (at < 0)
        {
            return backwards ? order[^1] : order[0];
        }

        var next = backwards ? (at - 1 + order.Count) % order.Count : (at + 1) % order.Count;
        return order[next];
    }

    /// <summary>
    /// [S-1584]/[S-1588] The selected widgets that are in the view, in view order: what a drag moves
    /// and what a copy or move takes. Ids not in the view are ignored.
    /// </summary>
    public static List<string> InView(Arrangement layout, IEnumerable<string> ids)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(ids);

        var picked = new HashSet<string>(ids, StringComparer.Ordinal);
        return [.. layout.Widgets.Where(w => picked.Contains(w.Id)).Select(w => w.Id)];
    }
}
