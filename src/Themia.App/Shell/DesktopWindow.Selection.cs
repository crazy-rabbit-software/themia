using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Interop;
using Themia.App.Services;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>
/// [S-1580]..[S-1586], [S-1591] Multi-select on this display: the rubber band, Ctrl+A, and dragging
/// the whole selection as one block — clamped and snapped together, and handed to another display
/// together. [S-2008] [S-11879] The same move on the locked desktop, where the selection is the desktop's
/// one (icons alone, <see cref="Themia.Core.Desktop.DesktopPicks"/>) and the local grid shows where
/// the block lands ([S-11874]).
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>A move of one or more cards that started on this surface.</summary>
    private sealed class MoveSession(WidgetCard anchor, List<(WidgetCard Card, FracRect Start)> cards, PlacementPayload? payload, BlockMove block)
    {
        /// <summary>[S-25040] The view it began on.</summary>
        public required string ViewId { get; init; }

        /// <summary>The last step: how far the pointer is from its press, as fractions of the layout, and where it is, in the root's DIPs.</summary>
        public double Dx { get; set; }

        /// <inheritdoc cref="Dx"/>
        public double Dy { get; set; }

        /// <inheritdoc cref="Dx"/>
        public Point At { get; set; }

        /// <summary>The card the pointer holds.</summary>
        public WidgetCard Anchor { get; } = anchor;

        /// <summary>Every card that moves, with the rect it started at.</summary>
        public List<(WidgetCard Card, FracRect Start)> Cards { get; } = cards;

        /// <summary>[S-1591] The same widgets as a move anchored on the held card, for a hand-off to another display.</summary>
        public PlacementPayload? Payload { get; } = payload;

        /// <summary>[S-2244] The cards have moved: they are free of their neighbours until dropped.</summary>
        public bool Moved { get; set; }

        /// <summary>[S-11890] [S-11891] Where the block is drawn and lands: on the grid.</summary>
        public BlockMove Block { get; } = block;

        /// <summary>[S-11890] The pointer's moves since the last frame, the latest kept.</summary>
        public PointerFrames Frames { get; } = new();

        /// <summary>[S-78] Whether the last step showed the block going to another display.</summary>
        public bool Leaving { get; set; }

        /// <summary>[S-13046] Whether a desktop icon holds the move: its icons stand where they land as their ghosts.</summary>
        public bool HeldByIcon { get; init; }

        /// <summary>
        /// [S-13048] The held icon's picture alone while a desktop icon holds the move; else null. [S-16460] Never shown while the move
        /// stays on the desktop: it is the picture the shell's drag carries when the move becomes one ([S-13047], <see cref="HandedMove"/>).
        /// </summary>
        public Themia.Core.Files.DragPicture? Picture { get; init; }

        /// <summary>[S-13046] Where the pointer pressed, in the root's DIPs: the pointer is there plus the move's translation.</summary>
        public Point Press { get; init; }

        /// <summary>[S-20461] The same point in the widget layer's DIPs, which the layout's fractions are of.</summary>
        public Point PressOnLayer { get; init; }

        /// <summary>[S-20461] Where the pointer is now, a fraction of the display, while a desktop icon holds the move; null before its first step.</summary>
        public (double X, double Y)? Pointer { get; set; }

        /// <summary>[S-25127] Whether it can't be let go where it is: its cards stand at home.</summary>
        public bool Refused { get; set; }
    }

    private MoveSession? _move;

    /// <summary>
    /// [S-13047] The move that became the shell's drag ([S-11878]): where it was pressed (physical screen pixels) and the held
    /// icon's picture it composed (<see cref="MoveSession.Picture"/>). The drag shows that picture, held where the icon was grabbed,
    /// and lands the icons by that grab. [S-16460] It is the first picture under the pointer: the move on the desktop showed the
    /// icons themselves alone. Null until a move hands over; a new move clears it.
    /// </summary>
    internal (Interop.Win32.Point Press, Themia.Core.Files.DragPicture? Picture)? HandedMove { get; private set; }

    /// <summary>
    /// [S-11877] Whether the widget <paramref name="widgetId"/> is drawn on this surface now (a card that hides itself, [S-873],
    /// is not; [S-13042] nor an icon its fence does not show).
    /// </summary>
    internal bool Draws(string widgetId) => CardFor(widgetId) is not { } card || (card.Visibility == Visibility.Visible && card.IsShown(EditMode));

    /// <summary>[S-11877] The desktop's one selection changed: every icon draws whether it is in it.</summary>
    internal void RepaintDeskSelection()
    {
        if (_closed || EditMode)
        {
            return;
        }

        foreach (var card in _cards)
        {
            card.ApplySelection();
        }

        StandFade();
    }

    /// <summary>[S-25016] Every card whose file icons have another tone now draws them in it.</summary>
    internal void RetintIcons()
    {
        foreach (var card in _closed ? [] : _cards)
        {
            card.RetintIcons();
        }
    }

    /// <summary>The ids of the cards on this surface that are collapsed, so draw nothing.</summary>
    private HashSet<string> HiddenIds()
    {
        var carded = _cards.Select(c => c.Model).ToHashSet(ReferenceEqualityComparer.Instance);
        return [.. _cards.Where(c => c.Visibility == Visibility.Collapsed).Select(c => c.Model.Id),
            .. Layout.Widgets.Where(w => !carded.Contains(w)).Select(w => w.Id)];
    }

    // -----------------------------------------------------------------------------------------
    // Moving the selection
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// [S-1584] A move starts on <paramref name="card"/>: it moves, and so does every other selected
    /// widget on this display. A card outside the selection moves alone (pressing it
    /// selected it alone). [S-11879] Outside edit mode an icon alone starts one ([S-12950]), and
    /// carries every selected icon of this display's view when it is selected.
    /// </summary>
    public void BeginMove(WidgetCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        BeginMove(card, card.PressPoint);
    }

    /// <summary>
    /// [S-1584] <see cref="BeginMove(WidgetCard)"/> with the pointer's press at <paramref name="press"/> (the widget layer's
    /// DIPs): [S-13046] held by a desktop icon, the move composes the held icon's picture held there ([S-13048]: it alone), for the
    /// shell's drag it may become ([S-13047]); [S-16460] on the desktop nothing but the icons themselves is drawn.
    /// </summary>
    internal void BeginMove(WidgetCard card, Point press)
    {
        ArgumentNullException.ThrowIfNull(card);

        // [S-23584] An icon moved as edit mode is still fading: its marks are the move's from here on.
        if (!EditMode)
        {
            FinishChrome();
        }

        var layout = Layout;
        var view = layout.View;
        var ids = !EditMode
            ? _host.DeskMoving(layout, card.Model.Id)
            : _host.Selection.Contains(card.Model.Id) && string.Equals(_host.Selection.ViewId, view.Id, StringComparison.Ordinal)
                ? SelectionRules.InView(layout, _host.Selection.Ids)
                : [];
        if (!ids.Contains(card.Model.Id))
        {
            ids.Add(card.Model.Id);
        }

        // [S-13042] A fence moves its icons with it: they stay on its cells.
        foreach (var fence in ids.Where(id => view.Find(id)?.Config is IHoldsDesktopItems).ToList())
        {
            ids.AddRange(_host.FenceIconsOf(layout, fence).Where(icon => !ids.Contains(icon)));
        }

        var cards = new List<(WidgetCard Card, FracRect Start)>();
        foreach (var id in ids)
        {
            if (CardFor(id) is { Visibility: Visibility.Visible } moving)
            {
                cards.Add((moving, moving.LiveRect));
            }
        }

        if (!cards.Exists(c => ReferenceEquals(c.Card, card)))
        {
            cards.Add((card, card.LiveRect));
        }

        // [S-13041] Icons alone land on a fence too (its cells are the grid's): the held icon lands by the one drop
        // computation (on a fence's body, on its cell). A move may land over a card that stays: nothing keeps widgets apart.
        var models = cards.ConvertAll(c => c.Card.Model);
        var cell = _host.DropCellFor(this, models);

        // [S-13047] Held by a desktop icon: the held icon's picture, held where it was grabbed, for the shell's drag the move may
        // become; [S-13048] it alone, however many icons move. [S-16460] Not drawn while the move stays on the desktop.
        HandedMove = null;
        var heldByIcon = card.View is IDesktopIconView;
        var pressAt = _widgetLayer.TransformToVisual(_root).TransformPoint(press);
        GripRows(cards, card, press);
        _move = new MoveSession(card, cards, PlacementPayload.FromView(layout, ids, PlacementMode.Move, card.Model.Id), Block(cards, cards.FindIndex(c => ReferenceEquals(c.Card, card)), cell))
        {
            ViewId = view.Id,
            HeldByIcon = heldByIcon,
            Picture = heldByIcon ? DeskDragPicture(card, cards.Count(c => c.Card.View is IDesktopIconView), pressAt) : null,
            Press = pressAt,
            PressOnLayer = press,
        };
    }

    /// <summary>
    /// [S-20224] The rows of a List among <paramref name="cards"/> are carried by the part the pointer holds the held one by, as
    /// wide as a free icon (<see cref="Themia.Core.Desktop.DesktopFences.Grip"/>).
    /// </summary>
    private void GripRows(List<(WidgetCard Card, FracRect Start)> cards, WidgetCard held, Point press)
    {
        static bool IsRow(WidgetCard card) => card.Model.Config is Themia.Core.Model.IDesktopItemConfig { HeldLook.IsRow: true };
        if (!IsRow(held) || !Metrics.IsUsable)
        {
            return;
        }

        var row = held.LiveRect;
        var (x, _) = GridGeometry.FractionAt(new DipPoint(press.X, press.Y), Metrics);
        var grip = Themia.Core.Desktop.DesktopFences.Grip(row, x, AppHost.DeskIconBox(this).W, Metrics);
        for (var i = 0; i < cards.Count; i++)
        {
            if (IsRow(cards[i].Card) && Lattice.Same(cards[i].Start.W, row.W))
            {
                cards[i] = (cards[i].Card, cards[i].Start with { X = cards[i].Start.X + (grip.X - row.X), W = grip.W });
            }
        }
    }

    /// <summary>[S-11890] The two translations of a move of <paramref name="cards"/>, on this display as it is now; [S-13041] the held card's landing on the cell of what it lands on.</summary>
    private BlockMove Block(List<(WidgetCard Card, FracRect Start)> cards, int held = -1, Func<FracRect, FracRect>? cell = null)
        => new([.. cards.Select(c => c.Start)], Metrics, held, cell);

    /// <summary>
    /// [S-1584] The pointer moved: every moving card follows by the same translation ([S-11892]: whole cells, every card
    /// on the grid's lines, each line on its pixel, [S-11873]). [S-11891] They are drawn where they land: snapped to the
    /// grid as a block (<see cref="BlockGeometry.Move"/>), clamped for the block as a whole, which the local grid lights. [S-78] The display the drop would hand the widgets to shows their ghost, and the cards here fade.
    /// [S-11890] The first move is drawn at once; the ones after are coalesced to one step a rendered frame
    /// (<see cref="PointerFrames"/>, <see cref="CompositionTarget.Rendering"/>), the latest pointer winning.
    /// </summary>
    public void PreviewMove(WidgetCard card, double dxFrac, double dyFrac)
    {
        if (_move is not { } move || !ReferenceEquals(move.Anchor, card) || !Metrics.IsUsable)
        {
            return;
        }

        if (!move.Moved)
        {
            StepMove(move, dxFrac, dyFrac);
            return;
        }

        if (move.Frames.Offer(dxFrac, dyFrac))
        {
            CompositionTarget.Rendering += OnMoveFrame;
        }
    }

    /// <summary>[S-11890] A frame is about to be drawn: the move takes the pointer's latest place.</summary>
    private void OnMoveFrame(object? sender, object args)
    {
        CompositionTarget.Rendering -= OnMoveFrame;
        if (_move is { } move && !_closed && move.Frames.Take() is { } at)
        {
            StepMove(move, at.Dx, at.Dy);
        }
    }

    /// <summary>[S-11890] The move's waiting pointer step, if any, applied now (before a drop, and by the bench).</summary>
    internal void FlushMove()
    {
        CompositionTarget.Rendering -= OnMoveFrame;
        if (_move is { } move && move.Frames.Take() is { } at)
        {
            StepMove(move, at.Dx, at.Dy);
        }
    }

    /// <summary>
    /// [S-11890] One step of a move, touching only what changed: the moving cards' offsets, the local grid and the
    /// border marks ([S-11874], [S-11881]) when where the block lands changed (another cell); the grid and marks also
    /// when the hand-off preview came or went. The first step also frees the moving cards from their neighbours
    /// (one join pass, [S-2244]); after it the joins stand still until the drop: the moving cards keep their places to
    /// one another and join only among themselves ([S-2457]). Nothing is stored and no event raised until the drop.
    /// </summary>
    private void StepMove(MoveSession move, double dxFrac, double dyFrac)
    {
        var metrics = Metrics;
        if (!metrics.IsUsable)
        {
            return;
        }

        // [S-2343] [S-3710] [S-23581] Nothing hangs over the selection while it is dragged: the bar with its page and the whole grid step aside.
        var first = !move.Moved;
        move.Moved = true;
        (move.Dx, move.Dy) = (dxFrac, dyFrac);
        move.At = new Point(move.Press.X + (dxFrac * metrics.Width), move.Press.Y + (dyFrac * metrics.Height));
        _host.SyncHolds();

        DragProfile.Start();
        var landed = move.Block.Step(dxFrac, dyFrac);
        if (move.HeldByIcon)
        {
            // [S-20461] On or off the title bar of a rolled-up fence it lands elsewhere without another cell.
            var (fromX, fromY) = GridGeometry.FractionAt(new DipPoint(move.PressOnLayer.X, move.PressOnLayer.Y), metrics);
            move.Pointer = (fromX + dxFrac, fromY + dyFrac);
            landed |= !HoldsFromAway && HoldOver(move.Pointer);
        }

        DragProfile.Lap(DragStage.Geometry);

        if (HoldsFromAway)
        {
            StepAway(move);
            _host.HoldAtEdge(this, ToScreen(move.At));
            return;
        }

        if (first)
        {
            // [S-23581] A widget held shows its corners alone: nothing of it is resized now.
            foreach (var (moving, _) in move.Cards)
            {
                moving.ShowCornersAlone(true);
            }
        }

        if (first || landed)
        {
            StandMove(move, away: move.Leaving);

            // [S-2460] The selection's frame goes with the block ([S-14310]: on the locked desktop its corners).
            SyncFrame();
        }

        DragProfile.Lap(DragStage.Position);

        if (first)
        {
            // [S-2244] Dragged cards are free; the ones they leave get their corners back at once.
            JoinCards();

            // [S-13046] What moves is drawn over every other card (an icon over the fence it lands in), and the icons a
            // desktop icon's move carries stand where they land as their ghosts.
            LiftMoving(move);
            if (move.HeldByIcon)
            {
                foreach (var (moving, _) in move.Cards.Where(c => c.Card.View is IDesktopIconView))
                {
                    moving.SetGhost(true);
                }
            }
        }

        var leaving = move.Payload is { } payload && _host.PreviewHandOff(this, payload);

        var leavingChanged = first || leaving != move.Leaving;
        move.Leaving = leaving;
        if (leavingChanged)
        {
            foreach (var (moving, _) in move.Cards)
            {
                moving.SetLeaving(leaving);
            }

            // [S-20220] Going elsewhere, no fence here makes room for them; back, it does.
            StandMove(move, leaving);
        }

        DragProfile.Lap(DragStage.HandOff);

        if (first || leavingChanged || landed)
        {
            ShowLanding(move, leaving || _refused is not null);
        }

        ShowRefusal(move, dxFrac, dyFrac);

        // [S-25052] Over another fence's title bar: it joins there, its cards faded as ones that go elsewhere.
        var joined = _joins is not null;
        var joins = ShowJoin(move, leaving);
        if (joins != joined || (joins && leavingChanged))
        {
            foreach (var (moving, _) in move.Cards)
            {
                moving.SetLeaving(joins || leaving);
            }

            ShowLanding(move, joins || leaving || _refused is not null);
        }
        else if (joins && landed)
        {
            ShowLanding(move, away: true);
        }

        _host.HoldAtEdge(this, ToScreen(move.At));
    }

    /// <summary>
    /// [S-11874] The local grid round where the block lands, not
    /// while the block is going to another display (<paramref name="away"/>). [S-11881] On the
    /// locked desktop the borders near it with it.
    /// </summary>
    private void ShowLanding(MoveSession move, bool away)
    {
        var target = !away ? BlockGeometry.Bounds([.. move.Cards.Where(c => _fencing?.Hidden.Contains(c.Card.Model.Id) != true).Select(c => c.Card.LiveRect)]) : (FracRect?)null;

        // [S-25109] Where the view's icons stand in cells, those the icons land in.
        var shown = move.Cards.Where(c => _fencing?.Hidden.Contains(c.Card.Model.Id) != true).ToDictionary(c => c.Card.Model.Id, c => c.Card.LiveRect, StringComparer.Ordinal);
        var cells = AppHost.IconLanding(this, shown, _fencing?.Landed);
        ShowLocalGrid(target, [.. move.Cards.Select(c => c.Card)], cells: [.. cells.Values], rest: Rest(shown, cells));
        if (target is null)
        {
            MarkNear(null);
        }
    }

    /// <summary>[S-25109] The box round what of <paramref name="held"/> lands in none of <paramref name="cells"/>; null where all of it does.</summary>
    private static FracRect? Rest(IReadOnlyDictionary<string, FracRect> held, IReadOnlyDictionary<string, FracRect> cells)
        => held.Where(h => !cells.ContainsKey(h.Key)).Select(h => h.Value).ToList() is { Count: > 0 } rest ? BlockGeometry.Bounds(rest) : null;

    /// <summary>
    /// [S-11890] The moving cards where the block lands, [S-24502] in the pointer's cell on every display; [S-20220] where a fence is in it, as letting go now would leave them, the
    /// fence's items making room. <paramref name="away"/>: they would land elsewhere, so no fence of this display takes them.
    /// </summary>
    private void StandMove(MoveSession move, bool away)
    {
        var at = new Dictionary<string, FracRect>(StringComparer.Ordinal);
        foreach (var (moving, start) in move.Cards)
        {
            at[moving.Model.Id] = move.Block.At(start, move.Block.Landing);
        }

        if (PreviewFences([.. move.Cards.Select(c => c.Card)], away ? null : at, move.Anchor.Model.Id, move.Pointer))
        {
            return;
        }

        // [S-25127] It can't be let go here: every card of the drag is where it was, as after the drop.
        if (_refused is not null)
        {
            foreach (var (moving, _) in move.Cards)
            {
                PositionCard(moving, Standing(moving));
            }

            return;
        }

        foreach (var (moving, _) in move.Cards)
        {
            Carry(moving, at[moving.Model.Id]);
        }
    }

    /// <summary>[S-24503] A card a move carries at <paramref name="rect"/>: as large as it was where the pointer has it, else (a cell of a fence) that box's cell.</summary>
    private void Carry(WidgetCard card, FracRect rect)
    {
        var painted = _move is { } move && move.Cards.Find(c => ReferenceEquals(c.Card, card)) is { Card: not null } held && Lattice.Same(rect, move.Block.At(held.Start, move.Block.Landing))
            ? move.Block.Painted(held.Start, RasterScale)
            : GridGeometry.PaintedCell(rect, Metrics, RasterScale);
        card.SetLiveRect(rect);
        card.Carried = painted;
        card.FollowMove(painted);
    }

    /// <summary>[S-20220] A layout pass put every card where the state has it: the held move's cards and the fences under it stand as the move has them.</summary>
    private void RestandMove()
    {
        if (_move is not { Moved: true } move || !Metrics.IsUsable)
        {
            return;
        }

        // [S-25040] Over another view its ghost is drawn again on what that shows now.
        if (HoldsFromAway)
        {
            StepAway(move);
            return;
        }

        StandMove(move, move.Leaving);
        LiftMoving(move);
    }

    /// <summary>[S-13046] Every moving card over every other card while it moves, in the order they had among themselves (a fence's icons over it).</summary>
    private void LiftMoving(MoveSession move)
    {
        var top = _cards.Count;
        foreach (var moving in move.Cards.Select(c => c.Card).OrderBy(c => Canvas.GetZIndex(c)).ToList())
        {
            Canvas.SetZIndex(moving, top++);
        }
    }

    /// <summary>[S-13046] The move is over (landed, handed off or undone): the icons are whole again and every card back in the view's paint order.</summary>
    private void EndMoveLook(MoveSession move)
    {
        foreach (var (moving, _) in move.Cards)
        {
            moving.SetGhost(false);
            moving.ShowCornersAlone(false);
        }

        ApplyPaintOrder(Layout);
        CoverMarks();
    }

    /// <summary>
    /// [S-11881] While a block moves on the locked desktop: the marks of the cards it holds, and the marks of the
    /// cards near where it lands fading as the local grid does (<see cref="LocalGrid.Borders"/>); none with null.
    /// <paramref name="atHome"/>: what is held stands where it was ([S-24780]) and shows none.
    /// </summary>
    private void ShowMoveBorders(FracRect? target, IReadOnlyCollection<WidgetCard> held, bool atHome)
    {
        var moving = held.ToHashSet();
        var borders = target is { } box
            ? LocalGrid.Borders(
                box,
                atHome ? [] : moving.Select(c => c.Model.Id),
                _cards.Where(c => !moving.Contains(c) && c.Visibility == Visibility.Visible && c.IsShown(EditMode)).Select(c => (c.Model.Id, c.LiveRect)),
                Metrics)
            : new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var card in _cards)
        {
            card.ShowMoveMarks(borders.TryGetValue(card.Model.Id, out var alpha) ? alpha : null);
        }
    }

    /// <summary>
    /// [S-11878] Whether the move <paramref name="card"/> holds becomes the shell's drag now: it is a desktop
    /// icon's on the locked desktop, it carries files, and the pointer is off the desktop or over a drop
    /// target (<see cref="Themia.Core.Desktop.DesktopDragOut"/>).
    /// </summary>
    public bool DragsOut(WidgetCard card)
    {
        if (_move is not { Moved: true } move || !ReferenceEquals(move.Anchor, card) || EditMode || HoldsFromAway || card.View is not IDesktopIconView
            || !Interop.Win32.GetCursorPos(out var at))
        {
            return false;
        }

        var moving = move.Cards.Select(c => c.Card).ToHashSet();
        return Themia.Core.Desktop.DesktopDragOut.Starts(
            heldIsIcon: true,
            carriesFiles: _host.DeskCarriesFiles(moving.Select(c => c.Model)),
            overDesktop: _host.OverDesktop(at),
            overDropTarget: DropTargetUnder(ToContent(at.X, at.Y), moving));
    }

    /// <summary>
    /// [S-11878] A widget under <paramref name="point"/> that takes a drop of files, the moving cards looked through. [S-13041]
    /// [S-13047] Never a fence nor an icon a fence holds (<see cref="Themia.Core.Desktop.DesktopDragOut.DropTarget"/>): the
    /// desktop's own icons land on its cells by the move, nothing under the pointer ([S-16460]).
    /// </summary>
    internal bool DropTargetUnder(Point point, IReadOnlySet<WidgetCard> moving)
    {
        foreach (var element in VisualTreeHelper.FindElementsInHostCoordinates(point, _root))
        {
            for (DependencyObject? at = element; at is not null; at = VisualTreeHelper.GetParent(at))
            {
                if (at is WidgetCard card)
                {
                    if (moving.Contains(card))
                    {
                        break;
                    }

                    return Themia.Core.Desktop.DesktopDragOut.DropTarget(
                        takesDrops: card.View is IDesktopIconView icon ? icon.TakesDrops : card.View is Themia.App.Widgets.IWidgetDropTarget,
                        fenced: _host.FencesOf(Layout).FenceAt(card.Model.Id) is not null);
                }
            }
        }

        return false;
    }

    /// <summary>
    /// [S-11878] The move became the shell's drag: every moving card back where it started, nothing stored, nothing handed off.
    /// [S-13047] Its press and its picture are kept for the drag (<see cref="HandedMove"/>).
    /// </summary>
    public void CancelMove(WidgetCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (_move is not { } move || !ReferenceEquals(move.Anchor, card))
        {
            return;
        }

        _move = null;
        EndJoin();
        _host.HoldOverTab(null);
        HandedMove = (ToScreen(move.Press), move.Picture);
        CompositionTarget.Rendering -= OnMoveFrame;
        _host.EndHandOffPreview();
        ShowLocalGrid(null);
        HoldOver(null);
        EndRefusal(move);
        PreviewFences([.. move.Cards.Select(c => c.Card)], null, null);
        foreach (var (moving, _) in move.Cards)
        {
            moving.SetLeaving(false);
            PositionCard(moving, Standing(moving));
        }

        EndMoveLook(move);
        DropAloft();
        JoinCards();
        _host.EndEdgeHold();
        _host.SyncHolds();
    }

    /// <summary>
    /// [S-23881] The right button drags the desktop icon <paramref name="card"/> from <paramref name="press"/> (the widget
    /// layer's DIPs): the icons stay where they are, the held one's picture under the pointer, since the drop may copy or link
    /// as well as move. False when nothing can be dragged.
    /// </summary>
    public bool BeginRightDrag(WidgetCard card, Point press)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (_closed || EditMode || card.Model.Config is not Themia.Core.Model.IDesktopItemConfig icon)
        {
            return false;
        }

        var at = _widgetLayer.TransformToVisual(_root).TransformPoint(press);
        HandedMove = (ToScreen(at), DeskDragPicture(card, 1, at));
        return _host.BeginRightDrag(Themia.Sdk.DesktopItemKeys.Of(icon), this);
    }

    /// <inheritdoc cref="IWidgetCardHost.RightDragMoved"/>
    public void RightDragMoved() => _host.RightDragMoved();

    /// <inheritdoc cref="IWidgetCardHost.RightDragEnded"/>
    public void RightDragEnded(bool drop) => _host.EndRightDrag(drop);

    /// <summary>
    /// [S-1584]/[S-1591] The move ended. Over another display showing another view, the widgets go
    /// there ([S-76]); otherwise every moved card keeps the rect it was dragged to.
    /// </summary>
    public void CommitMove(WidgetCard card)
    {
        ArgumentNullException.ThrowIfNull(card);

        // [S-11890] The pointer's last place counts: a step still waiting for its frame is taken first.
        FlushMove();

        // [S-25040] The views a drag given up goes back to; one that lands stays where it landed.
        var turned = _host.TakeTurned();

        // [S-25127] Let go where it can't be: nothing happened, and no step of undo.
        if (_move is { Refused: true } refused && ReferenceEquals(refused.Anchor, card))
        {
            CancelMove(card);
            HandedMove = null;
            _host.TurnBack(turned);
            return;
        }

        var move = _move is { } session && ReferenceEquals(session.Anchor, card)
            ? session
            : new MoveSession(card, [(card, card.LiveRect)], null, Block([(card, card.LiveRect)])) { ViewId = CurrentViewId };
        var away = HoldsFromAway;
        var at = HeldAt;
        _move = null;
        LetGoFencing();
        try
        {
            LandMove(card, move, away ? at : null, turned);
        }
        finally
        {
            EndFencing();
            _host.EndEdgeHold();

            // [S-23581] The bar, the grid and the other widgets' marks come back.
            _host.SyncHolds();
        }
    }

    /// <summary>[S-1584] What <see cref="CommitMove"/> does with the move let go; [S-25040] <paramref name="away"/>: where, when this display shows another view than it began on.</summary>
    private void LandMove(WidgetCard card, MoveSession move, Win32.Point? away, IReadOnlyList<KeyValuePair<string, string>> turned)
    {
        _host.EndHandOffPreview();
        ShowLocalGrid(null);
        foreach (var (moving, _) in move.Cards)
        {
            moving.SetLeaving(false);
        }

        EndMoveLook(move);

        if (away is { } at)
        {
            // The held cards stood for widgets of another view; what lands is built on this one.
            DropAloft();
            if (!HandOffTo(_host.SurfaceAt(at.X, at.Y) ?? this, at, move.Payload!, card))
            {
                _host.TurnBack(turned);
            }

            return;
        }

        if (LandJoin(move))
        {
            return;
        }

        if (move.Payload is { } payload && TryHandOff(payload, card))
        {
            return;
        }

        // [S-11891] They land where they were drawn and the local grid lit: on the grid.
        var landings = new List<Landing>(move.Cards.Count);
        foreach (var (moving, start) in move.Cards)
        {
            var rect = move.Moved ? move.Block.At(start, move.Block.Landing) : moving.LiveRect;
            landings.Add(new Landing(moving.Model.Id, rect));
            PositionCard(moving, rect);
        }

        // [S-2244] Dropped: they join where they landed, one join pass.
        JoinCards();

        // [S-884] [S-15662] The whole drag, every selected widget, is one undo step; [S-13041] its icons land in a fence or out of one in it,
        // [S-16461] all of them where the held icon lands.
        _host.Land(this, landings, UndoAction.Move, move.Anchor.Model.Id, move.Pointer);
    }

    /// <summary>
    /// [S-76]/[S-77]/[S-1591] A drag that ends with the pointer over a display showing a different
    /// view hands every dragged widget to it, keeping their identity and their offsets to the held
    /// one, whose centre lands on the pointer. The drop point, not the dragged rects, decides: those
    /// are clamped to this screen ([S-09]) and can never reach across the boundary.
    /// </summary>
    private bool TryHandOff(PlacementPayload payload, WidgetCard held)
        => _host.HandOffTarget(this, out var cursor) is { } target && HandOffTo(target, cursor, payload, held);

    /// <summary>The widgets of <paramref name="payload"/> land on <paramref name="target"/>, the held one at <paramref name="cursor"/>. False when they may not.</summary>
    private bool HandOffTo(DesktopWindow target, Win32.Point cursor, PlacementPayload payload, WidgetCard held)
    {
        var targetViewId = target.CurrentViewId;
        if (!_host.Land(target.PlanAt(cursor, payload), target, held: held.Model.Id, pointer: target.FractionOf(cursor)))
        {
            return false;
        }

        Log.Info(Scope, $"{payload.Count} widget(s) handed to {target.Monitor.GdiName} (view '{targetViewId}')");
        return true;
    }

    // -----------------------------------------------------------------------------------------
    // The rubber band
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// [S-1581] Start a rubber band at a point of empty surface. With Ctrl or Shift it adds to what is
    /// selected on this display; without, it starts from nothing.
    /// </summary>
    private void BeginLasso(PointerRoutedEventArgs e, Point at)
    {
        var additive = IsDown(Windows.System.VirtualKey.Control) || IsDown(Windows.System.VirtualKey.Shift);
        var viewId = CurrentViewId;

        List<string> kept = additive && string.Equals(_host.Selection.ViewId, viewId, StringComparison.Ordinal)
            ? [.. _host.Selection.Ids]
            : [];

        if (!additive)
        {
            _host.Select(null);
        }

        _band = Arm(e, new RubberBand(BandKind.Lasso, new BandGesture(at.X, at.Y)) { Base = kept });
    }

    /// <summary>[S-1581] The drawn lasso follows the pointer, and the selection follows the lasso live.</summary>
    private void UpdateLasso(RubberBand band, Point now)
    {
        var metrics = Metrics;
        if (!metrics.IsUsable)
        {
            return;
        }

        var rect = band.Gesture.To(now.X, now.Y);
        ShowBand(rect);

        var layout = Layout;
        var frac = GridGeometry.FractionOf(new DipRect(rect.Left, rect.Top, rect.Width, rect.Height), metrics);

        // [S-25156] Over the same widgets as at the last move nothing is asked of a card and nothing told to the bar.
        _ = SelectionRules.Lasso(layout, frac, into: band.Over); // ignore: the list given
        if (band.Was is not null && band.Over.SequenceEqual(band.Was))
        {
            return;
        }

        (band.Was, band.Over) = (band.Over, band.Was ?? []);
        var hits = SelectionRules.Lasso(layout, frac, HiddenIds());
        band.Caught = hits.Count;
        _host.SelectMany(layout.View.Id, band.Base.Concat(hits));
    }

    private void OnRootPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        TouchReleased(e);
        if (EndBand(e))
        {
            e.Handled = true;
        }
    }

    private void OnRootPointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        TouchReleased(e);
        _ = EndBand(null); // ignore: whether there was one
    }

    /// <summary>[S-1582] Ctrl+A: select every widget the grid places on this display.</summary>
    public void SelectAll()
    {
        if (_closed)
        {
            return;
        }

        var layout = Layout;
        _host.SelectMany(layout.View.Id, SelectionRules.All(layout, HiddenIds()));
    }
}
