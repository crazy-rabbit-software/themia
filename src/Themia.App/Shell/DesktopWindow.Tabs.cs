using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>
/// [S-25050]..[S-25060] The tabs of the fences on this display under the pointer while it is the surface's: a fence moved onto another's title
/// bar joins it, a tab dragged out of its frame is a fence on its own, and icons held over a tab land in it. What is at a point and what shows
/// it is the view's own (<see cref="IWidgetTabs"/>); what a drop does is the host's.
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>The topmost card at <paramref name="at"/> (the widget layer's DIPs) where it has a title bar with room for tabs there; <paramref name="but"/> are looked through.</summary>
    private (WidgetCard Card, IWidgetTabs Tabs, Point Local)? BarAt(Point at, Func<WidgetCard, bool>? but = null)
    {
        foreach (var card in _cards.Where(c => c.Visibility == Visibility.Visible && but?.Invoke(c) != true).OrderByDescending(c => Canvas.GetZIndex(c)))
        {
            var inCard = _widgetLayer.TransformToVisual(card).TransformPoint(at);
            if (inCard.X < 0 || inCard.Y < 0 || inCard.X >= card.ActualWidth || inCard.Y >= card.ActualHeight)
            {
                continue;
            }

            return card.View is IWidgetTabs tabs && _widgetLayer.TransformToVisual(card.View).TransformPoint(at) is var local && tabs.OnTitleBar(local) ? (card, tabs, local) : null;
        }

        return null;
    }

    /// <summary>[S-25058] The tab at <paramref name="pointer"/> (a fraction of the display), which takes the icons let go there; null beside every tab. What a drag carries is looked through.</summary>
    internal string? TabUnder((double X, double Y)? pointer)
    {
        if (pointer is not var (x, y) || !Metrics.IsUsable)
        {
            return null;
        }

        var moving = _move?.Cards.Select(c => c.Card).ToHashSet();
        var at = GridGeometry.PointAt(x, y, Metrics);
        return BarAt(new Point(at.X, at.Y), c => c.View is IDesktopIconView || moving?.Contains(c) == true) is var (_, tabs, local) ? tabs.TabAt(local)?.Id : null;
    }

    /// <summary>[S-25051] The wheel at <paramref name="at"/> (the root's DIPs) over a title bar with tabs: the next one, or the one before. False anywhere else.</summary>
    private bool TabWheel(Point at, int delta)
    {
        if (delta == 0 || BarAt(_root.TransformToVisual(_widgetLayer).TransformPoint(at), static c => c.View is IDesktopIconView) is not var (_, tabs, local)
            || tabs.TabAt(local) is null || tabs.NextTab(back: delta > 0) is not { } next)
        {
            return false;
        }

        _host.ShowTab(next);
        return true;
    }

    // ---- a fence onto another's title bar ([S-25052]) -----------------------------------------------

    /// <summary>The frame the move would join if let go now, and before which of its tabs.</summary>
    private (WidgetCard Card, int Gap)? _joins;

    /// <summary>
    /// [S-25052] The move of fences alone is at its last step: over another fence's title bar that bar is lit and shows their names as tabs, and the
    /// moving cards fade. Anywhere else, and for a move of anything more than fences, nothing of it shows.
    /// </summary>
    private bool ShowJoin(MoveSession move, bool away)
    {
        (WidgetCard Card, int Gap)? now = null;
        var fences = away ? [] : FencesAlone(move);
        if (fences.Count > 0)
        {
            var carried = move.Cards.Select(c => c.Card).ToHashSet();
            if (BarAt(_root.TransformToVisual(_widgetLayer).TransformPoint(move.At), c => carried.Contains(c) || c.View is IDesktopIconView) is var (card, tabs, local))
            {
                now = (card, tabs.TabGap(local));
                tabs.PreviewJoin(string.Join(", ", fences.Select(f => ((IHoldsDesktopItems)f.Model.Config).Title)), now.Value.Gap);
            }
        }

        if (_joins is { } was && !ReferenceEquals(was.Card, now?.Card))
        {
            (was.Card.View as IWidgetTabs)?.PreviewJoin(null, 0);
        }

        _joins = now;
        return now is not null;
    }

    /// <summary>The fences <paramref name="move"/> carries; none where it carries anything else than them and their icons.</summary>
    private static List<WidgetCard> FencesAlone(MoveSession move)
        => move.Anchor.Model.Config is not IHoldsDesktopItems || move.Cards.Exists(c => c.Card.Model.Config is not (IHoldsDesktopItems or IDesktopItemConfig)) ? []
            : [.. move.Cards.Select(c => c.Card).Where(c => c.Model.Config is IHoldsDesktopItems)];

    private void EndJoin()
    {
        (_joins?.Card.View as IWidgetTabs)?.PreviewJoin(null, 0);
        _joins = null;
    }

    /// <summary>[S-25052] The move let go over a title bar: its fences are tabs there. False where it was over none.</summary>
    private bool LandJoin(MoveSession move)
    {
        if (_joins is not var (card, gap))
        {
            return false;
        }

        var held = move.Anchor.Model.Id;
        var ids = FencesAlone(move).Select(c => c.Model.Id).OrderByDescending(id => string.Equals(id, held, StringComparison.Ordinal)).ToList();
        EndJoin();
        _host.CombineFences(this, card.Model.Id, ids, gap, show: true);
        return true;
    }

    // ---- a tab out of its frame ([S-25054], [S-25055]) ----------------------------------------------

    /// <summary>The tab the pointer holds in edit mode, and what letting go does: a place among its own, another frame, or a fence of its own.</summary>
    private sealed record TabDrag(WidgetCard Card, WidgetTab Tab)
    {
        /// <summary>The title bar it is over, its own or another's.</summary>
        public WidgetCard? Over { get; init; }

        public int Place { get; init; }

        public FracRect? Box { get; init; }
    }

    private TabDrag? _tab;

    /// <summary>The tab <paramref name="tab"/> of <paramref name="card"/>, pressed at <paramref name="press"/>, is at <paramref name="at"/> (the widget layer's DIPs).</summary>
    public void DragTab(WidgetCard card, WidgetTab tab, Point press, Point at)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (!Metrics.IsUsable)
        {
            return;
        }

        var next = new TabDrag(card, tab);
        if (BarAt(at, c => c.View is IDesktopIconView) is var (over, tabs, local))
        {
            next = ReferenceEquals(over, card)
                ? next with { Over = over, Place = tabs.PreviewTab(tab.Id, tabs.TabGap(local)) }
                : next with { Over = over, Place = tabs.TabGap(local) };
            if (!ReferenceEquals(over, card))
            {
                tabs.PreviewJoin(tab.Title, next.Place);
            }
        }
        else
        {
            // Its frame's size, held where the frame was pressed.
            var (fromX, fromY) = GridGeometry.FractionAt(new DipPoint(press.X, press.Y), Metrics);
            var (toX, toY) = GridGeometry.FractionAt(new DipPoint(at.X, at.Y), Metrics);
            next = next with { Box = GridGeometry.Snap(GridGeometry.Move(card.Model.Rect, toX - fromX, toY - fromY), Metrics) };
        }

        if (_tab?.Over is { } was && !ReferenceEquals(was, next.Over))
        {
            EndTabMarks(was, tab);
        }

        if (_tab?.Box != next.Box)
        {
            ShowGhosts(next.Box is { } box ? [new GhostOutline(box, card.Model.Kind)] : []);
            ShowLocalGrid(next.Box);
        }

        _tab = next;
    }

    private static void EndTabMarks(WidgetCard over, WidgetTab tab)
    {
        (over.View as IWidgetTabs)?.PreviewJoin(null, 0);
        _ = (over.View as IWidgetTabs)?.PreviewTab(tab.Id, null); // ignore: it stands nowhere
    }

    /// <summary>The tab is let go (<paramref name="drop"/>) or given up: what it showed goes, and where it was let go it is.</summary>
    public void EndTab(bool drop)
    {
        if (_tab is not { } held)
        {
            return;
        }

        _tab = null;
        if (held.Over is { } over)
        {
            EndTabMarks(over, held.Tab);
        }

        ShowGhosts([]);
        ShowLocalGrid(null);
        if (!drop)
        {
            return;
        }

        if (held.Box is { } box)
        {
            _host.SeparateTab(held.Tab.Id, box, this);
        }
        else if (held.Over is { } into)
        {
            if (ReferenceEquals(into, held.Card))
            {
                _host.MoveTab(held.Tab.Id, held.Place);
            }
            else
            {
                _host.MoveTabInto(this, held.Tab.Id, into.Model.Id, held.Place);
            }
        }
    }

    /// <summary>[S-25051] A click on another tab in edit mode.</summary>
    public void ShowTab(string tabId) => _host.ShowTab(tabId);

    /// <summary>[S-25052] How many fences are selected here.</summary>
    public int SelectedFences => _host.SelectedFences(this).Count;

    /// <summary>[S-25052] "Combine as tabs".</summary>
    public void RequestCombine(WidgetCard card) => _host.CombineSelected(this, card.Model);
}
