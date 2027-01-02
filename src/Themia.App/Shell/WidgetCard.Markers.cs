using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell;

/// <summary>
/// [S-31b]/[S-31c] The edit-mode markers: no outline round the card, only a square-cornered bracket
/// at each corner and a short bar at the centre of each edge. They are the eight resize handles too;
/// <see cref="EditMarkers"/> places them, this paints them. The grips (which take the presses) are the
/// card's own; the ink is on two plates the surface's <see cref="EditMarkerLayer"/> draws above every
/// card, every halo under every bar, so where two widgets meet their marks are one line; [S-25120] what a card in front
/// covers of them is cut out (<see cref="MarkCovers"/>). [S-1597] A
/// selected card's grips and its move area are lifted onto a third plate above every card
/// (<see cref="MarkerLift"/>), so a selected card under another is still resized and moved by all of it
/// (<see cref="SelectionRules.PressTarget"/>); the cards' drawing order stays. [S-14310] A card that is one of a selection's
/// frame of several shows no marks and no grips (the frame's are the block's); its move area stays lifted.
/// </summary>
internal sealed partial class WidgetCard
{
    /// <summary>
    /// The eight grips, one <see cref="ResizeHandleDot"/> each, over everything the card paints. [S-23501] Built with the plates when the
    /// card first shows marks (edit mode, an icon's move): outside edit mode no card pays for some thirty parts nobody sees, which was a
    /// sixth of a view switch.
    /// </summary>
    private Canvas? _markers;

    /// <summary>[S-23501] The surface's plates the marks join as they are built; null on a card that stands on none.</summary>
    private EditMarkerLayer? _marksOn;

    /// <summary>The surface's marks this card's stand on, now or as they are built.</summary>
    internal void MarkOn(EditMarkerLayer layer)
    {
        _marksOn = layer;
        if (_markers is not null && MarkerHalos.Parent is null)
        {
            layer.Hold(this);
        }
    }

    /// <summary>[S-23501] The marks, built the first time they are asked for.</summary>
    private Canvas Markers()
    {
        if (_markers is null)
        {
            _markers = UiLanguage.KeepLeftToRight(BuildMarkers());
            Children.Add(_markers);
            _marksOn?.Hold(this);
        }

        return _markers;
    }

    /// <summary>The halos of the eight markers, in the card's own coordinates, placed where the card stands.</summary>
    internal Canvas MarkerHalos { get; } = new() { IsHitTestVisible = false };

    /// <summary>The bars of the eight markers, in the card's own coordinates, placed where the card stands.</summary>
    internal Canvas MarkerInks { get; } = new() { IsHitTestVisible = false };

    private readonly List<Marker> _markerParts = [];

    /// <summary>
    /// [S-1597] The plate a selected card's grips stand on in edit mode, above every card: its move area under
    /// its eight grips, in the card's own coordinates, placed where the card stands. Takes the presses it gets
    /// as the card does.
    /// </summary>
    internal Canvas MarkerLift { get; } = new();

    /// <summary>[S-1597] The selected card's move area on the lift plate: the whole card, under its grips.</summary>
    private readonly ResizeHandleDot _liftBody = new() { Background = Family.Brush(ColourRole.Clear) };

    /// <summary>[S-1597] Whether the grips are on the lift plate now (selected, in edit mode, on a surface).</summary>
    private bool _lifted;

    /// <summary>The size and scale the markers were last laid out for, so a repeat is free.</summary>
    private (double Width, double Height, double Scale) _markersLaidOut = (-1, -1, -1);

    private XamlRoot? _markerRoot;

    /// <summary>The contrast stroke under every bar, opaque.</summary>
    internal static readonly Brush MarkerHalo = ShellBrush.Of(ShellRole.CardBase);

    /// <summary>The theme's neutral strong stroke, translucent: never drawn itself (see <see cref="NeutralInk"/>).</summary>
    private static readonly Brush MarkerNeutral = ShellBrush.Of(ShellRole.StrongFill);

    private static SolidColorBrush? _neutralInk;

    /// <summary>
    /// [S-31b] The neutral bars' one brush: the theme's strong stroke as it looks over the halo every
    /// bar stands on, made opaque, so where two neighbours' bars overlap they read as one bar instead
    /// of a brighter square. Follows both theme brushes as they are recoloured in place.
    /// </summary>
    internal static SolidColorBrush NeutralInk()
    {
        if (_neutralInk is null)
        {
            _neutralInk = new SolidColorBrush();
            Blend();
            MarkerNeutral.RegisterPropertyChangedCallback(SolidColorBrush.ColorProperty, (_, _) => Blend());
            MarkerHalo.RegisterPropertyChangedCallback(SolidColorBrush.ColorProperty, (_, _) => Blend());
        }

        return _neutralInk;

        static void Blend()
        {
            if (_neutralInk is not null && MarkerNeutral is SolidColorBrush ink && MarkerHalo is SolidColorBrush under)
            {
                // The halo's own colour (opaque), recoloured to the bar over it: derived from the two theme brushes.
                var bar = ink.Color;
                var shown = under.Color;
                (shown.R, shown.G, shown.B) = EditMarkers.Over((bar.A, bar.R, bar.G, bar.B), (shown.R, shown.G, shown.B));
                _neutralInk.Color = shown;
            }
        }
    }

    /// <summary>One handle: its grip, its bars in the card's own coordinates, and whether they are drawn.</summary>
    private sealed record Marker(ResizeHandle Handle, ResizeHandleDot Grip)
    {
        public IReadOnlyList<DipRect> Bars { get; set; } = [];

        public bool Inked { get; set; } = true;
    }

    private Canvas BuildMarkers()
    {
        var canvas = new Canvas { Visibility = Visibility.Collapsed };

        foreach (var handle in Enum.GetValues<ResizeHandle>())
        {
            // Transparent, not null: the whole grip takes the press, not just its ink.
            var grip = new ResizeHandleDot { Background = Family.Brush(ColourRole.Clear), Tag = handle };
            grip.SetCursorShape(CursorFor(handle));

            canvas.Children.Add(grip);
            _markerParts.Add(new Marker(handle, grip));
        }

        // [S-1597] The lift plate: the move area first, the grips over it while lifted.
        _liftBody.SetCursorShape(InputSystemCursorShape.SizeAll);
        MarkerLift.Children.Add(_liftBody);
        MarkerLift.Visibility = Visibility.Collapsed;
        MarkerLift.PointerPressed += OnPointerPressed;
        MarkerLift.RightTapped += OnRightTapped;

        SizeChanged += (_, _) => LayoutMarkers();
        Loaded += (_, _) => WatchScale(XamlRoot);
        Unloaded += (_, _) => WatchScale(null);

        // Built with the card already sized: neither event may come again before they show.
        WatchScale(IsLoaded ? XamlRoot : null);

        // The plates stand where the card stands and show when its grips do.
        RegisterPropertyChangedCallback(Canvas.LeftProperty, (_, _) => FollowPlates());
        RegisterPropertyChangedCallback(Canvas.TopProperty, (_, _) => FollowPlates());
        RegisterPropertyChangedCallback(VisibilityProperty, (_, _) => FollowPlates());
        RegisterPropertyChangedCallback(OpacityProperty, (_, _) => FollowPlates());
        canvas.RegisterPropertyChangedCallback(VisibilityProperty, (_, _) => FollowPlates());
        FollowPlates();
        return canvas;
    }

    /// <summary>
    /// Place the plates on the card: the ink exactly while its marks show; [S-1597] the lift plate while it is lifted,
    /// [S-14310] its move area too when it is one of a frame of several and shows no marks (its grips are not shown then).
    /// </summary>
    private void FollowPlates()
    {
        if (_markers is null)
        {
            return;
        }

        var drawn = Visibility == Visibility.Visible;
        var shown = drawn && _markersShown ? Visibility.Visible : Visibility.Collapsed;
        foreach (var plate in new[] { MarkerHalos, MarkerInks })
        {
            Canvas.SetLeft(plate, Canvas.GetLeft(this));
            Canvas.SetTop(plate, Canvas.GetTop(this));
            plate.Opacity = Opacity * MoveMarksAlpha * _marksStrength * _platesStrength;
            plate.Visibility = shown;
        }

        Canvas.SetLeft(MarkerLift, Canvas.GetLeft(this));
        Canvas.SetTop(MarkerLift, Canvas.GetTop(this));
        MarkerLift.Visibility = _lifted && drawn ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>
    /// [S-1597] Lift the grips onto <see cref="MarkerLift"/> (above every card) or put them back on the card. Only on
    /// a surface whose marker layer holds the plate; a card on none keeps them.
    /// </summary>
    private void Lift(bool up)
    {
        up &= MarkerLift.Parent is not null;
        if (up == _lifted || _markers is null)
        {
            return;
        }

        _lifted = up;
        (_markers.Parent as Panel)?.Children.Remove(_markers);
        (up ? MarkerLift.Children : Children).Add(_markers);
        FollowPlates();
    }

    /// <summary>Whether the marks show (<see cref="SelectionRules.MarksShown"/>); the field is read before the grip canvas exists.</summary>
    private bool _markersShown;

    /// <summary>[S-14310] Whether this card draws marks of its own now (the checks read it).</summary>
    internal bool MarksDrawn => _markersShown;

    /// <summary>[S-11881] The strength of this card's marks while a block moves on the locked desktop; null when none moves.</summary>
    private double? _moveMarks;

    /// <summary>[S-11881] The plates' strength: a locked move's for this card, else full.</summary>
    private double MoveMarksAlpha => !_host.EditMode && _moveMarks is { } alpha ? Math.Clamp(alpha, 0, 1) : 1;

    /// <summary>
    /// [S-11881] While a block moves on the locked desktop, show this card's corner marks (edit mode's look)
    /// at <paramref name="alpha"/>: 1 for a moving card, the local grid's strength for a neighbour near where
    /// it lands (<see cref="LocalGrid.Borders"/>); null takes them away again, as the block lands.
    /// </summary>
    public void ShowMoveMarks(double? alpha)
    {
        if (_moveMarks == alpha)
        {
            return;
        }

        _moveMarks = alpha;
        ApplySelection();
    }

    /// <summary>Take the plates off the surface's marker layer, as the card leaves it.</summary>
    private void DropPlates()
    {
        Lift(false);
        foreach (var plate in new[] { MarkerHalos, MarkerInks, MarkerLift })
        {
            (plate.Parent as Panel)?.Children.Remove(plate);
        }
    }

    /// <summary>A DPI change re-lays the markers on the new device pixels; the card's size in DIPs may not change.</summary>
    private void WatchScale(XamlRoot? root)
    {
        if (_markerRoot is not null)
        {
            _markerRoot.Changed -= OnMarkerRootChanged;
        }

        _markerRoot = root;
        if (root is not null)
        {
            root.Changed += OnMarkerRootChanged;
        }

        LayoutMarkers();
    }

    private void OnMarkerRootChanged(XamlRoot sender, XamlRootChangedEventArgs args) => LayoutMarkers();

    /// <summary>[S-31b] Place the grips and bars for the card's current size and scale.</summary>
    private void LayoutMarkers()
    {
        var scale = XamlRoot?.RasterizationScale ?? 1.0;
        _liftBody.Width = Math.Max(0, ActualWidth);
        _liftBody.Height = Math.Max(0, ActualHeight);
        var key = (ActualWidth, ActualHeight, scale);
        if (ActualWidth <= 0 || ActualHeight <= 0 || key == _markersLaidOut)
        {
            return;
        }

        _markersLaidOut = key;
        var layout = EditMarkers.For(ActualWidth, ActualHeight, scale).ToDictionary(m => m.Handle);
        foreach (var part in _markerParts)
        {
            var marker = layout[part.Handle];
            Canvas.SetLeft(part.Grip, marker.Hit.X);
            Canvas.SetTop(part.Grip, marker.Hit.Y);
            part.Grip.Width = marker.Hit.Width;
            part.Grip.Height = marker.Hit.Height;

            // The plates are in the card's coordinates, so each bar is offset by its grip's corner.
            part.Bars = [.. marker.Bars.Select(bar => new DipRect(marker.Hit.X + bar.X, marker.Hit.Y + bar.Y, bar.Width, bar.Height))];
        }

        DrawBars();
    }

    /// <summary>[S-25120] What lies in front of this card, in its own coordinates.</summary>
    private IReadOnlyList<DipRect> _covers = [];

    /// <summary>[S-25121] How strongly a selected card's bars are drawn where another lies in front of them.</summary>
    private const double CoveredStrength = 0.4;

    /// <summary>
    /// [S-25120] Cut out of every card's marks what the cards in front of it cover, by where <paramref name="cards"/> stand and their drawing
    /// order now. For the surface to call once cards have moved, come, gone or been put in another order.
    /// </summary>
    public static void CoverMarks(IReadOnlyList<WidgetCard> cards, double scale, bool editMode)
    {
        ArgumentNullException.ThrowIfNull(cards);
        var boxes = cards.Select(card => new MarkCard(
            new DipRect(Canvas.GetLeft(card), Canvas.GetTop(card), card.Width, card.Height),
            Canvas.GetZIndex(card),
            card.Visibility == Visibility.Visible && card.IsShown(editMode),
            Icon: card.View is IDesktopIconView,
            HoldsIcons: card.Model.Config is IHoldsDesktopItems)).ToList();
        for (var i = 0; i < cards.Count; i++)
        {
            var covers = MarkCovers.Of(i, boxes, scale);
            if (!covers.SequenceEqual(cards[i]._covers))
            {
                cards[i]._covers = covers;
                cards[i].DrawBars();
            }
        }
    }

    /// <summary>
    /// The bars on the ink plate and the contrast stroke under each on the halo plate: every halo under every bar, so an L's two strokes merge
    /// instead of crossing its joint, and a neighbour's halo never cuts this card's bar. [S-25120] Nothing of them over a card in front,
    /// [S-25121] but a selected card's bars faintly, as its grips take the press there ([S-1597]).
    /// </summary>
    private void DrawBars()
    {
        // Asked for while the marks are still being built, too.
        if (_markerParts.Count == 0)
        {
            return;
        }

        var scale = XamlRoot?.RasterizationScale ?? 1.0;
        var ink = _markedSelected ? SelectedInk() : NeutralInk();
        var bars = _markerParts.Where(static p => p.Inked).SelectMany(static p => p.Bars).ToList();
        Fill(MarkerHalos, bars.SelectMany(b => MarkCovers.Open(EditMarkers.Haloed(b, scale), _covers)).Select(static b => (b, 1.0)), MarkerHalo);
        var open = bars.SelectMany(b => MarkCovers.Open(b, _covers)).Select(static b => (b, 1.0));

        // See-through, so an L's joint is drawn by one of its two strokes alone.
        var covered = _markedSelected
            ? bars.SelectMany((b, i) => MarkCovers.Covered(b, _covers).SelectMany(c => MarkCovers.Open(c, bars[..i]))).Select(static b => (b, CoveredStrength))
            : [];
        Fill(MarkerInks, open.Concat(covered), ink);

        // The shapes stay and are used again; the ones left over are hidden. None takes input: the press must land on the grip, whose Tag names the handle.
        static void Fill(Canvas plate, IEnumerable<(DipRect Box, double Strength)> boxes, Brush brush)
        {
            var used = 0;
            foreach (var (box, strength) in boxes)
            {
                if (used == plate.Children.Count)
                {
                    plate.Children.Add(new Rectangle { IsHitTestVisible = false });
                }

                var shape = (Rectangle)plate.Children[used++];
                Canvas.SetLeft(shape, box.X);
                Canvas.SetTop(shape, box.Y);
                shape.Width = box.Width;
                shape.Height = box.Height;
                shape.Fill = brush;
                shape.Opacity = strength;
                shape.Visibility = Visibility.Visible;
            }

            for (; used < plate.Children.Count; used++)
            {
                plate.Children[used].Visibility = Visibility.Collapsed;
            }
        }
    }

    /// <summary>Whether the bars are drawn in a selected card's ink.</summary>
    private bool _markedSelected;

    /// <summary>
    /// [S-31c] Selected, the bars take the accent; otherwise a neutral strong stroke, so every widget in
    /// edit mode shows where it is and which ones the commands act on. Where a selected widget meets
    /// one that is not, the selected one's bars are on top.
    /// </summary>
    private void PaintMarkers(bool selected)
    {
        Canvas.SetZIndex(MarkerInks, selected ? 1 : 0);
        if (_markedSelected != selected)
        {
            _markedSelected = selected;
            DrawBars();
            return;
        }

        // The accent may be another one since.
        var ink = selected ? SelectedInk() : NeutralInk();
        foreach (var bar in MarkerInks.Children.OfType<Rectangle>())
        {
            bar.Fill = ink;
        }
    }

    /// <summary>[S-31c] A selected widget's bars: the accent. [S-2460] The selection's frame is drawn in it too.</summary>
    internal static Brush SelectedInk() => ThemeBrush.Of("AccentFillColorDefaultBrush", Colors.DodgerBlue);

    /// <summary>
    /// [S-2444] A fixed axis has no handle: the edges of that axis lose their grip and their bar, a
    /// corner resizes the free axis alone (with that axis's cursor) and, on a widget fixed both ways,
    /// keeps its bracket as a mark but takes no press.
    /// </summary>
    public void ApplyResizable()
    {
        var limits = Limits;
        var redraw = false;
        var (freeW, freeH) = (limits is not { Width.Fixed: true }, limits is not { Height.Fixed: true });
        foreach (var part in _markerParts)
        {
            var (w, h) = EditMarkers.Moves(part.Handle, freeW, freeH);
            var resizes = w || h;
            part.Grip.IsHitTestVisible = resizes;
            part.Grip.SetCursorShape(CursorFor(part.Handle, w, h));

            // [S-11877] Outside edit mode a selected card shows its four corners alone.
            var inked = IsCorner(part.Handle) || (resizes && (_host.EditMode || _editLook) && !_cornersAlone);
            redraw |= part.Inked != inked;
            part.Inked = inked;
        }

        if (redraw)
        {
            DrawBars();
        }
    }

    /// <summary>[S-23581] The card is moved: its four corners alone, as an icon's move shows; its handles come back as it lands.</summary>
    public void ShowCornersAlone(bool alone)
    {
        if (_cornersAlone != alone)
        {
            _cornersAlone = alone;
            ApplyResizable();
        }
    }

    private bool _cornersAlone;

    /// <summary>
    /// [S-23580] How strongly edit mode's look is drawn on this card, 0 to 1: <paramref name="marks"/> its own marks (away while a gesture holds other
    /// widgets), <paramref name="editing"/> edit mode itself, which alone draws a card that hides itself ([S-873]),
    /// <paramref name="plates"/> every card's marks together, coming and going with edit mode.
    /// </summary>
    public void SetEditStrength(double editing, double marks, double plates = 1)
    {
        if (_editStrength.Equals(editing) && _marksStrength.Equals(marks) && _platesStrength.Equals(plates))
        {
            return;
        }

        (_editStrength, _marksStrength, _platesStrength) = (editing, marks, plates);
        ShowMoveOpacity();
        FollowPlates();
    }

    private double _editStrength = 1;
    private double _marksStrength = 1;
    private double _platesStrength = 1;

#if DEBUG
    /// <summary>[S-23588] A debug check's reading: how strongly this card's marks are drawn.</summary>
    internal double MarksStrengthForCheck => _markersShown ? _marksStrength : 0;

    /// <summary>[S-24780] A debug check's reading: how strongly this card's corners are drawn on the surface now, in edit mode or outside it; none while they have no size.</summary>
    internal double CornersForCheck => MarkerInks.Parent is not null && MarkerInks.Visibility == Visibility.Visible && _markersLaidOut.Width > 0 ? MarkerInks.Opacity : 0;

    /// <summary>[S-24582] A debug check's reading: whether this card shows its corners without its edge bars.</summary>
    internal bool CornersAloneForCheck => _cornersAlone;
#endif

    /// <summary>[S-23584] Edit mode has ended and its look fades: what the card draws of it stays as it stood, out of reach, until told it is gone.</summary>
    public void HoldEditLook(bool hold)
    {
        if (_editLook == hold)
        {
            return;
        }

        _editLook = hold;
        if (!hold)
        {
            ApplySelection();
            ApplyHidden();
            ShowMoveOpacity();
        }
    }

    private bool _editLook;

    /// <summary>[S-31b] A grip's cursor for the axes it resizes ([S-2460]: the selection's frame's too).</summary>
    internal static InputSystemCursorShape CursorFor(ResizeHandle handle, bool width, bool height)
        => width && height ? CursorFor(handle)
            : width ? InputSystemCursorShape.SizeWestEast
            : height ? InputSystemCursorShape.SizeNorthSouth
            : InputSystemCursorShape.SizeAll;

    internal static bool IsCorner(ResizeHandle handle)
        => handle is ResizeHandle.TopLeft or ResizeHandle.TopRight or ResizeHandle.BottomLeft or ResizeHandle.BottomRight;

    private static InputSystemCursorShape CursorFor(ResizeHandle handle) => handle switch
    {
        ResizeHandle.TopLeft or ResizeHandle.BottomRight => InputSystemCursorShape.SizeNorthwestSoutheast,
        ResizeHandle.TopRight or ResizeHandle.BottomLeft => InputSystemCursorShape.SizeNortheastSouthwest,
        ResizeHandle.Left or ResizeHandle.Right => InputSystemCursorShape.SizeWestEast,
        _ => InputSystemCursorShape.SizeNorthSouth,
    };
}
