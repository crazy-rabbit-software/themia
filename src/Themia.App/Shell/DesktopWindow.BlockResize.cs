using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Themia.App.Services;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>
/// [S-2460]..[S-2465] Several selected widgets resized as one block: the selection's frame round them in edit mode
/// (<see cref="SelectionFrame"/>, on the marker layer) and its drag. Every step is Core's (<see cref="BlockResize"/>):
/// the members scaled about the opposite edge or corner and settled on the grid, each in its own sizing; the cards are
/// drawn where they land while the pointer moves, joined among themselves, and the whole resize is one undo step.
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>[S-2460] A drag of the frame: its handle, where the pointer pressed, the members with their start rects and sizing.</summary>
    private sealed class BlockResizeSession(ResizeHandle handle, Point pressed, List<(WidgetCard Card, FracRect Start)> cards, SizeLimits?[] limits)
    {
        public ResizeHandle Handle { get; } = handle;

        public Point Pressed { get; } = pressed;

        public List<(WidgetCard Card, FracRect Start)> Cards { get; } = cards;

        public SizeLimits?[] Limits { get; } = limits;

        /// <summary>Where the members stand now: where they land.</summary>
        public IReadOnlyList<FracRect> Now { get; set; } = [.. cards.Select(c => c.Start)];

        /// <summary>A step has been drawn: the members land (where they stand, the start again included).</summary>
        public bool Stepped { get; set; }

        public bool Holds(WidgetCard card) => Cards.Exists(c => ReferenceEquals(c.Card, card));
    }

    private BlockResizeSession? _blockResize;

    private bool _frameHooked;

    /// <summary>[S-14310] The cards the frame was last drawn round (none without a frame): they show no marks of their own.</summary>
    private List<WidgetCard> _framed = [];

    /// <summary>
    /// [S-2460] [S-14310] The cards the selection's frame goes round on this display now, in the view's order
    /// (<see cref="SelectionRules.Framed{T}"/>): of the cards drawn here, the selected ones; none when fewer than two are, nor
    /// while a widget is placed, nor outside edit mode, where icons alone are selected and their highlight is their mark
    /// ([S-11889]).
    /// </summary>
    private List<WidgetCard> FrameMembers()
    {
        if (_closed || !EditMode || !Metrics.IsUsable || _host.Placing is not null)
        {
            return [];
        }

        if (_blockResize is { } session)
        {
            return session.Cards.ConvertAll(c => c.Card);
        }

        var ofThisView = string.Equals(_host.Selection.ViewId, ViewForThisMonitor(_host.State).Id, StringComparison.Ordinal);
        return SelectionRules.Framed(
            editing: true,
            _cards.Where(c => c.Visibility == Visibility.Visible && c.IsShown(editMode: true))
                .Select(c => (c, ofThisView && IsSelected(c), c.View is IDesktopIconView)));
    }

    /// <inheritdoc />
    public int FramedWith(WidgetCard card) => _framed.Contains(card) ? _framed.Count : 0;

    /// <summary>
    /// [S-2460] The frame round the selection as it stands now: round two or more selected cards of this display
    /// (<see cref="FrameMembers"/>), where they are drawn (a move's or a resize's step included): its hairline, markers and
    /// grips, [S-23581] its four corners alone while the block is moved. A card that joins or leaves the frame
    /// draws its own marks again, so a card alone selected loses them as a second is added and gets them back as one goes.
    /// </summary>
    private void SyncFrame()
    {
        if (!_frameHooked)
        {
            _frameHooked = true;
            _markerLayer.Frame.Pressed += OnFramePressed;
            _markerLayer.Frame.Dragged += OnFrameDragged;
            _markerLayer.Frame.Released += EndBlockResize;
            _markerLayer.Frame.Grips.RightTapped += OnFrameRightTapped;
        }

        var cards = FrameMembers();
        var before = _framed;
        _framed = cards;
        if (before.Count != cards.Count || !before.SequenceEqual(cards))
        {
            // [S-25156] One in the frame before and after has no marks of its own either way.
            foreach (var card in before.Except(cards).Concat(cards.Except(before)).Where(_cards.Contains).ToList())
            {
                card.ApplySelection();
            }
        }

        // [S-23584] The frame fades with edit mode, as it stood.
        if (_leaving)
        {
            return;
        }

        if (cards.Count == 0)
        {
            _markerLayer.Frame.Hide();
            return;
        }

        // [S-24503] Round the cards as a move paints them, or round their lines.
        var box = cards.TrueForAll(c => c.Carried is not null)
            ? DipRect.FromEdges(cards.Min(c => c.Cell.X), cards.Min(c => c.Cell.Y), cards.Max(c => c.Cell.Right), cards.Max(c => c.Cell.Bottom))
            : GridGeometry.PaintedCell(BlockGeometry.Bounds([.. cards.Select(c => c.LiveRect)]), Metrics, RasterScale);
        var (width, height) = BlockResize.Free([.. cards.Select(c => c.Limits)], cards.Count);
        _markerLayer.Frame.Show(box, RasterScale, width, height, cornersOnly: _move is { Moved: true });
    }

    /// <summary>[S-24182] A right-click on the frame's edge is one on the selection: a member's menu, which acts on all of them.</summary>
    private void OnFrameRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        try
        {
            if (FrameMembers() is [.., var member])
            {
                member.RightClick(e.GetPosition(member));
                e.Handled = true;
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "could not open the selection's menu", ex);
        }
    }

    /// <summary>[S-2460] A grip of the frame pressed: the selection's resize as a block starts.</summary>
    private void OnFramePressed(ResizeHandle handle, PointerRoutedEventArgs e)
    {
        var cards = FrameMembers();
        if (!EditMode || _blockResize is not null || _move is not null || cards.Count < 2 || !Metrics.IsUsable)
        {
            _markerLayer.Frame.ReleaseHeld();
            return;
        }

        _blockResize = new BlockResizeSession(handle, e.GetCurrentPoint(_root).Position, cards.ConvertAll(c => (c, c.LiveRect)), [.. cards.Select(c => c.Limits)]);

        // The keys stay the surface's.
        _root.Focus(FocusState.Pointer);
    }

    /// <summary>
    /// [S-2460] The pointer moved: the block is laid again from where it started and every member drawn where it lands,
    /// at the size it lands, its config as it was ([S-14502]); the members join among themselves ([S-2457]).
    /// </summary>
    private void OnFrameDragged(PointerRoutedEventArgs e) => FrameStep(e.GetCurrentPoint(_root).Position);

    /// <summary>[S-2460] The block laid again for the pointer at <paramref name="now"/> (the root's DIPs): <see cref="OnFrameDragged"/>'s step.</summary>
    private void FrameStep(Point now)
    {
        var metrics = Metrics;
        if (_blockResize is not { } session || !metrics.IsUsable)
        {
            return;
        }

        // [S-19102] The pointer's travel as a change of place in the layout, through the one door.
        var (fromX, fromY) = GridGeometry.FractionAt(new DipPoint(session.Pressed.X, session.Pressed.Y), metrics);
        var (toX, toY) = GridGeometry.FractionAt(new DipPoint(now.X, now.Y), metrics);
        var rects = BlockResize.Resize(
            [.. session.Cards.Select(c => c.Start)],
            session.Limits,
            session.Handle,
            toX - fromX,
            toY - fromY,
            metrics);
        if (rects.SequenceEqual(session.Now))
        {
            return;
        }

        session.Now = rects;
        session.Stepped = true;

        // [S-2343] [S-3710] [S-23581] Nothing hangs over the selection while it is resized; the local grid stands round it.
        _host.SyncHolds();
        StandBlock(session);
    }

    /// <summary>[S-2460] The members where the block lands, [S-24502] in the pointer's cells on every display.</summary>
    private void StandBlock(BlockResizeSession session)
    {
        for (var i = 0; i < session.Cards.Count; i++)
        {
            var card = session.Cards[i].Card;
            card.PreviewResize(session.Now[i]);
            PositionCard(card, session.Now[i]);
        }

        FollowFences(session.Cards.Select(c => c.Card));
        JoinCards();
        ShowLocalGrid(BlockGeometry.Bounds([.. session.Cards.Select(c => c.Card.LiveRect)]));
    }

    /// <summary>
    /// [S-2460] The frame let go: every member lands where it was drawn, with the config its size means, and the whole
    /// resize is one undo step ([S-884]); the bar, the grid and the selection's page come back ([S-23581]).
    /// </summary>
    private void EndBlockResize()
    {
        if (_blockResize is not { } session)
        {
            return;
        }

        _blockResize = null;
        ShowLocalGrid(null);
        if (session.Stepped)
        {
            for (var i = 0; i < session.Cards.Count; i++)
            {
                PositionCard(session.Cards[i].Card, session.Now[i]);
            }
        }

        JoinCards();
        if (session.Stepped)
        {
            // [S-15662] Landed as one step where the cards show it; [S-13040] a fence is laid again in it, [S-24268] as it stood while held.
            LetGoFences();
            _host.Land(this, [.. session.Cards.Select((c, i) => new Landing(c.Card.Model.Id, session.Now[i]))], UndoAction.Resize);
        }

        _host.SyncHolds();
        PressEnded(session.Cards[0].Card);
    }
}
