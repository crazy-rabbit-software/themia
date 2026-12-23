using Microsoft.UI.Xaml;
using Themia.App.Shell.Motion;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell;

/// <summary>
/// [S-20220]..[S-20223] A fence while icons are held over it (the owner, 2026-12-22: "reordering should be smoothly and
/// immeadiate preview when dragging", "when dragging an item into it it should properly change the style to match the one of the
/// fence"): its items stand where letting go now would put them, by the drop's own decision (<see cref="DesktopFences.Preview"/>),
/// and glide there (<see cref="GlideCard"/>); the moving icons stand on the cells they would take, in the fence's look. Drawn
/// alone: the state is read, never written, until the drop.
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>[S-20220] What the fences show for the icons held now; null while they show the state.</summary>
    private FencePreview? _fencing;

    /// <summary>[S-20222] The icons drawn in another look than their own while they are held, with the fence that look is of (empty: the desktop's) and whether it is the one of its title bar ([S-20463]).</summary>
    private readonly Dictionary<string, (string Fence, bool OnTitle)> _worn = new(StringComparer.Ordinal);

    /// <summary>[S-20220] The fences told how many items a held move would leave them.</summary>
    private readonly HashSet<string> _counted = new(StringComparer.Ordinal);

    /// <summary>
    /// [S-20220] The fences show what letting go of <paramref name="moving"/> at <paramref name="landed"/> would give
    /// (<paramref name="held"/>: the one the pointer holds), and the moving icons stand in it. Null <paramref name="landed"/>
    /// takes it back: every icon of a fence glides to its own cell, the moving ones are drawn as they are again (their caller
    /// places them). True when the moving icons were placed here.
    /// </summary>
    private bool PreviewFences(IReadOnlyList<WidgetCard> moving, IReadOnlyDictionary<string, FracRect>? landed, string? held, (double X, double Y)? pointer = null)
    {
        var next = landed is null ? null : _host.FencePreview(this, landed, held, pointer);
        ShowFencing(next, moving.Select(c => c.Model.Id).ToHashSet(StringComparer.Ordinal));
        if (next is null)
        {
            EndHeldLooks();
            return false;
        }

        // [S-20904] What no fence takes stands where the drop will leave it; an icon over a fence that does not take it stays under
        // the pointer, the drop alone puts it beside.
        var places = moving.Any(c => !next.Landed.Contains(c.Model.Id)) ? Settle(landed!, next) : null;
        foreach (var card in moving)
        {
            var id = card.Model.Id;
            var at = next.Rects.TryGetValue(id, out var rect) ? rect : landed![id];
            if (!next.Free.TryGetValue(id, out var free) || Lattice.Same(free, at))
            {
                at = places?.Place(id) ?? at;
            }

            card.SetLiveRect(at);
            card.FollowMove(GridGeometry.PaintedCell(at, Metrics, RasterScale));

            // Never collapsed: the held card has the pointer, and one that goes loses it.
            card.SetTucked(next.Hidden.Contains(id));
            if (card.View is not IDesktopIconView icon)
            {
                continue;
            }

            var over = next.Landed.Contains(id) ? next.Target : null;
            var onTitle = over is not null && next.AtHead && string.Equals(id, held, StringComparison.Ordinal);
            var worn = (over?.Widget.Id ?? string.Empty, onTitle);
            if (!_worn.TryGetValue(id, out var was) || was != worn)
            {
                _worn[id] = worn;
                icon.PreviewLook(_host.HeldLook(over, onTitle));
            }
        }

        return true;
    }

    /// <summary>[S-20220] The icons that stay go from where the fences showed them to where <paramref name="next"/> does; <paramref name="moving"/> are their mover's.</summary>
    private void ShowFencing(FencePreview? next, HashSet<string> moving)
    {
        if (_fencing is null && next is null)
        {
            return;
        }

        Light(next is { AtHead: true, Target: { } taker } ? taker.Widget.Id : null);

        var ids = (_fencing?.Rects.Keys ?? []).Concat(next?.Rects.Keys ?? []).Where(id => !moving.Contains(id)).ToHashSet(StringComparer.Ordinal);
        var cards = _cards.Where(c => ids.Contains(c.Model.Id)).ToList();
        var from = cards.ConvertAll(c => (Rect: Standing(c), Shown: c.Visibility == Visibility.Visible));
        _fencing = next;
        var hidden = HiddenByFences(Layout);
        for (var i = 0; i < cards.Count; i++)
        {
            var card = cards[i];
            var shown = !hidden.Contains(card.Model.Id);
            card.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
            if (shown && from[i].Shown && Lattice.Same(from[i].Rect, Standing(card)))
            {
                continue;
            }

            if (!shown || !from[i].Shown || !GlideCard(card.Model.Id, from[i].Rect))
            {
                _glides.Remove(card.Model.Id);
                PositionCard(card, Standing(card));
            }
        }

        foreach (var fence in _counted.Concat(next?.Counts.Keys ?? []).ToHashSet(StringComparer.Ordinal))
        {
            (CardFor(fence)?.View as IWidgetHoldsIcons)?.PreviewCount(next is not null && next.Counts.TryGetValue(fence, out var count) ? count : null);
        }

        _counted.Clear();
        _counted.UnionWith(next?.Counts.Keys ?? []);
    }

    /// <summary>[S-20461] The rolled-up fence lit as a drop target, by its id.</summary>
    private string? _lit;

    /// <summary>[S-20461] Light the title bar of the fence <paramref name="fence"/> alone; null puts the light out.</summary>
    private void Light(string? fence)
    {
        if (string.Equals(fence, _lit, StringComparison.Ordinal))
        {
            return;
        }

        if (_lit is { } was)
        {
            (CardFor(was)?.View as IWidgetHoldsIcons)?.PreviewTaken(false);
        }

        _lit = fence;
        if (fence is not null)
        {
            (CardFor(fence)?.View as IWidgetHoldsIcons)?.PreviewTaken(true);
        }
    }

    /// <summary>[S-20462] The rolled-up fence the held icon is over and whether on its title bar, as last told.</summary>
    private (string? Fence, bool Lit) _over;

    /// <summary>
    /// [S-20462] The held icon <paramref name="held"/> is at <paramref name="pointer"/> (null: held no more): a rolled-up fence there hears
    /// it as the pointer over it, which opens it where Open on hover is on, and rolls up again when the icon leaves it. True when what
    /// the icon would land in may be another than at the last step.
    /// </summary>
    private bool HoldOver((double X, double Y)? pointer, string? held)
    {
        var at = pointer is { } p ? _host.RolledUnder(this, p) : null;
        var fence = at is not null && pointer is { } on ? _host.RolledFenceUnder(this, on, held) : null;
        var (was, had) = _over;
        var now = (fence, at?.OnHead ?? false);
        if (now == (was, had))
        {
            return false;
        }

        _over = now;
        if (!string.Equals(was, fence, StringComparison.Ordinal))
        {
            if (was is not null)
            {
                (CardFor(was)?.View as IWidgetHoldsIcons)?.HoverHeld(false);
            }

            if (fence is not null)
            {
                (CardFor(fence)?.View as IWidgetHoldsIcons)?.HoverHeld(true);
            }
        }

        return true;
    }

    /// <summary>[S-13042] The icons no card draws now: the ones their fences do not show, [S-20220] as a held move would leave them.</summary>
    private HashSet<string> HiddenByFences(Themia.Core.Model.Arrangement layout)
    {
        var hidden = _host.FenceHidden(layout, Metrics);
        if (_fencing is { } fencing)
        {
            hidden.ExceptWith(fencing.Rects.Keys);
            hidden.UnionWith(fencing.Hidden);
        }

        return hidden;
    }

    /// <summary>[S-20222] The icons a move held are drawn as their config and the host say again: after the drop the look they were held in.</summary>
    private void EndHeldLooks()
    {
        foreach (var id in _worn.Keys.ToList())
        {
            if (CardFor(id) is { } card)
            {
                card.SetTucked(false);
                (card.View as IDesktopIconView)?.PreviewLook(null);
            }
        }

        _worn.Clear();
    }

    /// <summary>[S-20220] The icons the shell's drag of the desktop's own icons shows in a fence now, by widget id; empty while it is over none.</summary>
    private readonly HashSet<string> _dragged = new(StringComparer.Ordinal);

    /// <summary>Where the drag's held icon was last shown landing: a drag tells its place many times a second, a cell changes seldom.</summary>
    private FracRect _draggedAt;

    /// <summary>
    /// [S-20220] The shell's drag of the desktop's icons ([S-11878]: a move that left the desktop, or passed over a free folder)
    /// back over a fence at <paramref name="at"/>: the fence makes room as for a move, the icons their ghosts on the cells they
    /// would take. Over anything else, or null, the icons stand at home as ever during that drag ([S-13026]).
    /// </summary>
    private void ShowDeskDrag(Windows.Foundation.Point? at)
    {
        // The move's own preview is the move's.
        if (_move is not null)
        {
            return;
        }

        var landing = at is { } point ? _host.DeskDragLanding(this, point) : null;
        (double X, double Y)? pointer = at is { } dip && landing is not null ? GridGeometry.FractionAt(new DipPoint(dip.X, dip.Y), Metrics) : null;
        var elsewhere = HoldOver(pointer, landing?.Held);
        if (!elsewhere && landing is { } same && _dragged.Count > 0 && same.Landed[same.Held] == _draggedAt)
        {
            return;
        }

        if (landing is { } over && _host.FencePreview(this, over.Landed, over.Held, pointer)?.Target is not null)
        {
            var cards = _cards.Where(c => over.Landed.ContainsKey(c.Model.Id)).ToList();
            _draggedAt = over.Landed[over.Held];
            var top = _cards.Count;
            foreach (var card in cards)
            {
                card.SetGhost(true);
                card.Visibility = Visibility.Visible;
                Microsoft.UI.Xaml.Controls.Canvas.SetZIndex(card, top++);
                _dragged.Add(card.Model.Id);
            }

            PreviewFences(cards, over.Landed, over.Held, pointer);
            return;
        }

        if (_dragged.Count == 0)
        {
            return;
        }

        var back = _cards.Where(c => _dragged.Contains(c.Model.Id)).ToList();
        PreviewFences(back, null, null);
        EndDeskDrag();
        var hidden = HiddenByFences(Layout);
        foreach (var card in back)
        {
            card.Visibility = hidden.Contains(card.Model.Id) ? Visibility.Collapsed : Visibility.Visible;
            PositionCard(card, Standing(card));
        }
    }

    /// <summary>[S-20223] The shell's drag shows nothing in a fence any more: its icons are whole and wear their own look.</summary>
    private void EndDeskDrag()
    {
        if (_dragged.Count > 0)
        {
            foreach (var id in _dragged)
            {
                CardFor(id)?.SetGhost(false);
            }

            _dragged.Clear();
            ApplyPaintOrder(Layout);
        }

        EndFencing();
    }

    /// <summary>
    /// [S-20220] [S-20223] The move is let go: the cards stand where the state puts them from here on, which the drop is about to
    /// write; what the fences and the icons still wear of the move goes after it (<see cref="EndFencing"/>), so nothing is drawn
    /// between the two.
    /// </summary>
    private void LetGoFencing() => _fencing = null;

    /// <summary>[S-20223] The drop is written and drawn: the fences count their own items and the icons wear their own look, the same as while held.</summary>
    private void EndFencing()
    {
        // Let go over a fence open for now: the pointer is over it still, and its own hover goes on from there.
        _over = default;
        Light(null);
        EndHeldLooks();
        foreach (var fence in _counted)
        {
            (CardFor(fence)?.View as IWidgetHoldsIcons)?.PreviewCount(null);
        }

        _counted.Clear();
    }
}
