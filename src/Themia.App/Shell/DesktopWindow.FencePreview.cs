using Microsoft.UI.Xaml;
using Themia.App.Services;
using Themia.App.Shell.Motion;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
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

        // [S-25127] Where it can't be let go the fences show what they hold: that is what the drop leaves.
        _refused = next?.Refused;
        next = _refused is null ? next : null;
        ShowFencing(next, moving.Select(c => c.Model.Id).ToHashSet(StringComparer.Ordinal));
        if (next is null)
        {
            EndHeldLooks();
            return false;
        }

        // An icon over a fence that does not take it stays under the pointer, the drop alone puts it beside.
        foreach (var card in moving)
        {
            var id = card.Model.Id;
            var at = next.Rects.TryGetValue(id, out var rect) ? rect : landed![id];
            Carry(card, at);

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
                icon.PreviewLook(_host.HeldLook(Layout.View, over, onTitle));
            }
        }

        return true;
    }

    /// <summary>[S-20220] The icons that stay go from where the fences showed them to where <paramref name="next"/> does; <paramref name="moving"/> are their mover's.</summary>
    /// <param name="carried">[S-24268] Whether an icon (its id, where it was, where it goes) goes there at once instead of gliding; null: none does.</param>
    private void ShowFencing(FencePreview? next, HashSet<string> moving, Func<string, FracRect, FracRect, bool>? carried = null)
    {
        if (_fencing is null && next is null)
        {
            return;
        }

        Light(next is { AtHead: true, Target: { } taker } ? (taker.Widget.Id, _overTab) : null);

        var ids = (_fencing?.Rects.Keys ?? []).Concat(next?.Rects.Keys ?? []).Where(id => !moving.Contains(id)).ToHashSet(StringComparer.Ordinal);
        var cards = _cards.Where(c => ids.Contains(c.Model.Id)).ToList();
        var from = cards.ConvertAll(c => (Rect: Standing(c), Shown: c.Visibility == Visibility.Visible));
        _fencing = next;
        var hidden = UndrawnIcons(Layout);
        for (var i = 0; i < cards.Count; i++)
        {
            var card = cards[i];
            var shown = !hidden.Contains(card.Model.Id);
            card.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
            if (shown && from[i].Shown && Lattice.Same(from[i].Rect, Standing(card)))
            {
                continue;
            }

            if (!shown || !from[i].Shown || carried?.Invoke(card.Model.Id, from[i].Rect, Standing(card)) == true || !GlideCard(card.Model.Id, from[i].Rect))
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

    /// <summary>[S-24268] The box each fence held in a resize was last shown in, by its id; empty while none is.</summary>
    private readonly Dictionary<string, FracRect> _sizedFences = new(StringComparer.Ordinal);

    /// <summary>
    /// [S-24268] A resize (a grip, the selection's frame, the arrow keys) shows <paramref name="cards"/> in the boxes they stand in now: the
    /// icons of the fences among them stand as letting go would lay them, a List's rows as wide as the fence at every step (owner,
    /// 2026-12-26: "when resizing a fence the contents dont change its size immediately to fit the fence again, only when i release").
    /// The state is read, never written.
    /// </summary>
    private void FollowFences(IEnumerable<WidgetCard> cards)
    {
        var sized = cards.Where(c => c.Model.Config is IHoldsDesktopItems).ToDictionary(c => c.Model.Id, c => c.LiveRect, StringComparer.Ordinal);
        if (sized.Count == 0 || _move is not null || _host.FenceResized(this, sized) is not { } next)
        {
            return;
        }

        var members = _host.FencesOf(Layout).Members;
        ShowFencing(next, new HashSet<string>(_nudged.Keys, StringComparer.Ordinal), (id, was, now) =>
            members.TryGetValue(id, out var held) && sized.TryGetValue(held.Fence.Widget.Id, out var to)
            && DesktopFences.Carried(was, now, _sizedFences.TryGetValue(held.Fence.Widget.Id, out var at) ? at : held.Fence.Widget.Rect, to));
        foreach (var (id, rect) in sized)
        {
            _sizedFences[id] = rect;
        }
    }

    /// <summary>[S-24268] The resize is let go: the icons stand where the state puts them, which its landing, about to be written, makes the same.</summary>
    private void LetGoFences()
    {
        if (_sizedFences.Count > 0)
        {
            _sizedFences.Clear();
            LetGoFencing();
        }
    }

    /// <summary>[S-20461] The rolled-up fence lit as a drop target, by its id; [S-25058] the tab of it, where a tab is what takes the icons.</summary>
    private (string Fence, string? Tab)? _lit;

    /// <summary>[S-20461] Light the title bar of a fence alone, [S-25058] or one tab of it; null puts the light out.</summary>
    private void Light((string Fence, string? Tab)? to)
    {
        if (to == _lit)
        {
            return;
        }

        if (_lit is { } was)
        {
            Lit(was, on: false);
        }

        _lit = to;
        if (to is { } now)
        {
            Lit(now, on: true);
        }
    }

    private void Lit((string Fence, string? Tab) at, bool on)
    {
        var view = CardFor(at.Fence)?.View;
        if (at.Tab is not null)
        {
            (view as IWidgetTabs)?.LightTab(on ? at.Tab : null);
        }
        else
        {
            (view as IWidgetHoldsIcons)?.PreviewTaken(on);
        }
    }

    /// <summary>[S-25058] The tab the held icon is on, as last seen.</summary>
    private string? _overTab;

    /// <summary>[S-20461] The rolled-up fence on whose title bar the held icon is, as last seen.</summary>
    private string? _over;

    /// <summary>
    /// [S-20461] The held icon is at <paramref name="pointer"/> (null: held no more). True when it came onto the title bar of a rolled-up
    /// fence or left it: what it would land in is another then, on the same cell too.
    /// </summary>
    private bool HoldOver((double X, double Y)? pointer)
    {
        // [S-25058] A tab takes it too, and is shown after a moment.
        _overTab = TabUnder(pointer);
        _host.HoldOverTab(_overTab);
        var now = _overTab ?? (pointer is { } p && _host.RolledUnder(this, p) is { OnHead: true, Fence: var on } ? on.Widget.Id : null);
        if (string.Equals(now, _over, StringComparison.Ordinal))
        {
            return false;
        }

        _over = now;
        return true;
    }

    /// <summary>[S-25058] The tab under what is held here is shown now: what letting go would do is another, and is shown with the pointer still.</summary>
    internal void TabOpened()
    {
        (_over, _lit) = (string.Empty, null);
        if (_move is { HeldByIcon: true, Moved: true } move)
        {
            StepMove(move, move.Dx, move.Dy);
        }
    }

    /// <summary>[S-13042] The widgets no card draws now, icons nearly always: the ones their fences do not show, [S-20220] as a held move would leave them.</summary>
    private HashSet<string> UndrawnIcons(Themia.Core.Model.Arrangement layout)
    {
        var hidden = _host.FenceHidden(layout, Metrics);
        if (_fencing is { } fencing)
        {
            hidden.ExceptWith(fencing.Rects.Keys);
            hidden.UnionWith(fencing.Hidden);
        }

        // [S-24803] This display shows none of the desktop's icons: their cards are there, drawn by none.
        if (!Themia.Core.Desktop.DesktopViews.IconsOn(_host.State, _monitor.Id))
        {
            hidden.UnionWith(layout.Widgets.Where(w => Themia.Core.Desktop.DesktopViews.IsOfIcons(w.Config)).Select(w => w.Id));
        }

        // [S-24969] A double-click hid everything here.
        if (_host.HidesEverything(this))
        {
            hidden.UnionWith(layout.Widgets.Select(w => w.Id));
        }

        return hidden;
    }

    /// <summary>[S-24969] Everything on this display was hidden, or comes back: each card is drawn or not, as the host says now.</summary>
    internal void SyncHidden()
    {
        if (_closed)
        {
            return;
        }

        var hidden = UndrawnIcons(Layout);
        foreach (var card in _cards)
        {
            card.Visibility = hidden.Contains(card.Model.Id) ? Visibility.Collapsed : Visibility.Visible;
        }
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
    /// would take. Over anything else, or null, the icons stand at home as ever during that drag ([S-13026]), [S-24780] with the
    /// local grid where they would land and the corners of what is near it, as in a move.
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
        var elsewhere = HoldOver(pointer);
        if (!elsewhere && landing is { } same && _dragged.Count > 0 && same.Landed[same.Held] == _draggedAt)
        {
            return;
        }

        var preview = landing is { Here: true } here ? _host.FencePreview(this, here.Landed, here.Held, pointer) : null;
        if (landing is { Here: true } over && preview is { Target: not null, Refused: null })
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
            ShowDeskLanding(
                BlockGeometry.Bounds([.. cards.Where(c => _fencing?.Hidden.Contains(c.Model.Id) != true).Select(c => c.LiveRect)]),
                cards,
                atHome: false);
            return;
        }

        if (_dragged.Count > 0)
        {
            StandDragged();
        }

        // [S-25127] Over the empty desktop; from another display the icons land by the fence under the pointer.
        _refused = landing is null ? null : landing is { Here: true } ? preview?.Refused : FenceUnder(at!.Value) is null ? _host.DeskDragTakenBack(this) : null;
        ShowDeskLanding(
            landing is { } free && _refused is null ? BlockGeometry.Bounds([.. free.Landed.Values]) : null,
            landing is { Here: true } own ? [.. _cards.Where(c => own.Landed.ContainsKey(c.Model.Id))] : [],
            atHome: true,
            landing,
            fenced: landing is { Here: false } && FenceUnder(at!.Value) is not null);
    }

    /// <summary>Where the local grid of the shell's drag stands; null while it shows none.</summary>
    private (FracRect? At, bool Fenced) _deskLanding;

    /// <summary>[S-24780] The local grid at <paramref name="target"/> with the corners of what is near it, for the shell's drag; null takes away what it showed.</summary>
    private void ShowDeskLanding(FracRect? target, IReadOnlyCollection<WidgetCard> held, bool atHome,
        (IReadOnlyDictionary<string, FracRect> Landed, string Held, bool Here, IReadOnlyList<string> Icons)? free = null, bool fenced = false)
    {
        if ((target, fenced) != _deskLanding)
        {
            _deskLanding = (target, fenced);

            // [S-25109] On the free desktop of a view with its icon grid on, the cells they land in; none for another view's over a fence, which takes them.
            var landed = target is null ? null : free?.Landed;
            var cells = landed is null ? null : AppHost.IconLanding(this, landed, joining: fenced ? [] : free!.Value.Icons);
            ShowLocalGrid(target, held, atHome, cells is null ? null : [.. cells.Values], cells is null ? null : Rest(landed!, cells));
        }
    }

    /// <summary>[S-20220] The dragged icons a fence showed stand at home again.</summary>
    private void StandDragged()
    {
        var back = _cards.Where(c => _dragged.Contains(c.Model.Id)).ToList();
        PreviewFences(back, null, null);
        EndDeskDrag();
        var hidden = UndrawnIcons(Layout);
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

        ShowDeskLanding(null, [], atHome: true);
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
        (_over, _overTab) = (null, null);
        _host.HoldOverTab(null);
        Light(null);
        EndHeldLooks();
        foreach (var fence in _counted)
        {
            (CardFor(fence)?.View as IWidgetHoldsIcons)?.PreviewCount(null);
        }

        _counted.Clear();
    }
}
