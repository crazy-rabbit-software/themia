using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.Parts;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk;
using Windows.Foundation;
using Themia.Widget.Scratchpad;

namespace Themia.App.Widgets;

/// <summary>
/// A surface to draw on.
/// <para>
/// <b>The drawing is kept as strokes, not as a picture.</b> The original web widget serialised its
/// canvas to a base64 PNG and stored that in the widget's config; here that would be wrong three
/// times over. The state file is one document written atomically by a single writer, so a few
/// hundred kilobytes of base64 would be rewritten in full every time <i>any</i> widget saved —
/// dragging a clock across the desktop would rewrite the sketch. A bitmap is also pinned to the
/// size it was captured at, so every resize resamples it and the drawing goes soft, while strokes
/// are redrawn at whatever size the widget now is and stay sharp. And strokes can be undone, erased
/// one at a time and read in the file; a PNG can only be replaced. See <see cref="ScratchpadConfig"/>.
/// </para>
/// <para>
/// <b>What the eraser does changed with it.</b> The original cut pixels with
/// <c>destination-out</c>, which has no meaning for geometry. Here the eraser removes whole strokes
/// it touches, which is what a vector eraser does, is undoable, and never leaves a scratched-out
/// smear behind. That is a deliberate behaviour change and the only one.
/// </para>
/// <para>
/// <b>Pointer input.</b> The card above this view starts a drag on <c>PointerPressed</c> and
/// captures the pointer <i>only in edit mode</i>, and it never marks the press handled. So outside
/// edit mode nothing competes and this view draws; in edit mode the card takes capture on the press
/// and this view simply stops receiving the gesture — which is exactly the discrimination the pad
/// needs, with no new API between them. Every stroke is therefore committed on a release this view
/// actually saw: a press it never sees the end of was a widget being dragged, and is discarded.
/// </para>
/// </summary>
internal sealed partial class ScratchpadView : Grid, IWidgetView, IWidgetSizeAware, IWidgetSurfaceAware, IWidgetContextActions, IWidgetGroundAware, IWidgetTopEdge, IWidgetInset
{
    /// <summary>[S-20056] The pad is the card's box: a drawing keeps its place and its ends.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>
    /// [S-20240] [S-5700] The head stands on the card's top edge and the pad right under it: the card gives neither an inset
    /// there.
    /// </summary>
    public bool OwnsTopEdge => true;

    private const string Scope = "scratchpad";

    /// <summary>How many steps back the pad remembers. Enough to undo a bad minute, not a session.</summary>
    private const int UndoDepth = 32;

    /// <summary>[S-20240] The head and the body beside it (root [S-18800], [S-20290]).</summary>
    private readonly HeadFrame _frame = new(ownsTopEdge: true);

    private readonly Canvas _pad = new();

    /// <summary>What holds the pad in the card; empty while the pad is full screen.</summary>
    private readonly Grid _padHost = new();

    /// <summary>[S-21715] "Draw here", in the middle of an empty pad.</summary>
    private readonly TextBlock _hint = Family.Text(FamilyType.Body, ColourRole.TextTertiary);

    /// <summary>[S-21711] The pencil an empty pad too small for words is.</summary>
    private readonly FontIcon _pencil = Family.Glyph(ScratchpadModule.Glyph);

    /// <summary>[S-21711] The pad's name beside the drawing of a low card.</summary>
    private readonly TextBlock _name = Family.Text(FamilyType.BodyStrong);

    /// <summary>One visual per committed stroke, in the same order, so an erase can remove both together.</summary>
    private readonly List<UIElement> _visuals = [];

    private readonly List<Change> _undo = [];

    private ScratchpadConfig _config = new();
    private IWidgetSurface? _surface;

    /// <summary>The stroke being drawn, in pad units. Empty when nothing is being drawn.</summary>
    private readonly List<InkPoint> _current = [];

    private Polyline? _live;
    private Pointer? _captured;
    private Change? _erasing;

    private bool _pressed;
    private bool _detached;

    /// <summary>The gesture is a pen's eraser end: it erases whatever tool is chosen.</summary>
    private bool _penEraser;

    /// <summary>[S-1498] The eraser is the chosen tool (the row's, or full screen's).</summary>
    private bool _eraserOn;

    public ScratchpadView()
    {
        FillHead();

        // The clear role rather than no brush: a panel with a null background is not hit-testable at
        // all, and the pad would never see a pointer. The card does the same thing for its own drag area.
        _pad.Background = Family.Brush(ColourRole.Clear);

        // [S-14303] The pad is the card's free field: its strokes stand where they were drawn.
        FieldMark.Mark(_pad);

        // [S-07] The hint never intercepts the pointer: the first stroke has to land on the pad even when it starts on the words.
        foreach (var words in new FrameworkElement[] { _hint, _pencil, _name })
        {
            words.IsHitTestVisible = false;
        }

        _hint.Text = ScratchpadStr.Scratchpad_DrawHere.Text();
        _hint.TextAlignment = TextAlignment.Center;
        _hint.TextTrimming = _name.TextTrimming = TextTrimming.CharacterEllipsis;
        _hint.TextWrapping = _name.TextWrapping = TextWrapping.NoWrap;
        _padHost.Children.Add(_pad);
        _face = new Face(this);
        _face.Tapped += OnFaceTapped;
        _frame.Add(_face);

        _pad.PointerPressed += OnPointerPressed;
        _pad.PointerMoved += OnPointerMoved;
        _pad.PointerReleased += OnPointerReleased;
        _pad.PointerCaptureLost += OnPointerCaptureLost;
        _pad.PointerCanceled += OnPointerCaptureLost;

        _pad.SizeChanged += OnPadSizeChanged;
    }

    // -----------------------------------------------------------------------------------------
    // Chrome
    // -----------------------------------------------------------------------------------------

    /// <summary>[S-20240] The head's title and the body beside it; where it stands is the frame's (root [S-20290]). The pad measures itself.</summary>
    private void FillHead()
    {
        // [S-20240] A drawing has no words to search. [S-20299] Its name is the user's own word for the pad, the widget's while there is none.
        _frame.Least(static () => OneSize.FormsDecide);
        _frame.Head.Searchable = false;
        _frame.Titled(static () => ScratchpadStr.Widget_Scratchpad_Label.Text());
        BuildHeadTools();
        Children.Add(_frame);
    }

    /// <inheritdoc />
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Stand();
        _frame.Size(area);
    }

    /// <summary>[S-20167] [S-21716] What the pad stands on: Transparent, the head and the tools run edge to edge and the head has no hairline.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        _bare = ground == WidgetGround.Transparent;
        _frame.Ground = ground;
        _frame.Apart = _bare;
        Stand();
    }

    /// <summary>[S-21711] A press on a drawing that is not drawn on opens it full screen.</summary>
    private void OnFaceTapped(object sender, TappedRoutedEventArgs args)
    {
        if (!_plan.Draws)
        {
            args.Handled = true;
            EnterFullScreen();
        }
    }

    /// <summary>
    /// Clearing throws away work that has no other copy, so it asks first, through the widgets' one
    /// confirmation ([S-1500]), beside <paramref name="anchor"/>: a popup of its own, so the surface's
    /// region does not clip it to the tile. The undo stack survives a clear, but only until the app
    /// closes, so this is still the last word on a drawing.
    /// </summary>
    private async Task AskToClearAsync(FrameworkElement anchor)
    {
        if (_config.Strokes.Count == 0)
        {
            return;
        }

        if (await ConfirmDialog.AskAsync(anchor, ScratchpadStr.WidgetsC_Scratchpad_ClearConfirm.Text(), Str.Common_Clear.Text()).ConfigureAwait(true) && !_detached)
        {
            ClearAll();
        }
    }

    /// <summary>
    /// [S-1501] Clearing the drawing is the pad's own command, on its card menu while there is a
    /// drawing (and on full screen's toolbar): not a tool of the head.
    /// </summary>
    public IReadOnlyList<WidgetAction> ContextActions
    {
        get
        {
            List<WidgetAction> actions = [.. _frame.Actions];

            // [S-21711] A card without the button has it here.
            if (!PartRules.Shows(_config, ScratchpadPart.Tools) || (!_plan.Titled && !_plan.Tools.Any(t => t.Tool == PadTool.FullScreen)))
            {
                actions.Add(new(Glyphs.FullScreen, ScratchpadStr.WidgetsC_Scratchpad_FullScreen.Text(), EnterFullScreen));
            }

            if (_config.Strokes.Count > 0)
            {
                actions.Add(new(Glyphs.Delete, ScratchpadStr.WidgetsC_Scratchpad_ClearDrawing.Text(), () => _ = AskToClearAsync(this), MenuSection.Remove));
            }

            return actions;
        }
    }

    // -----------------------------------------------------------------------------------------
    // Lifecycle
    // -----------------------------------------------------------------------------------------

    /// <inheritdoc />
    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        // Nothing to tick: a drawing changes when it is drawn on.
        Strings.Changed += OnLanguage;
        _frame.Attach(_surface);
        ApplyConfig(config);
    }

    /// <summary>[S-1110] Re-read the texts set once at construction; the drawing is untouched.</summary>
    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        _hint.Text = ScratchpadStr.Scratchpad_DrawHere.Text();
        Stand();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        var incoming = config as ScratchpadConfig ?? new ScratchpadConfig();

        if (!ReferenceEquals(incoming, _config))
        {
            // A different config object means a different widget's drawing — a paste, a duplicate,
            // a view switch. Whatever is half-drawn here belongs to the old one, and the undo stack
            // refers to strokes that are no longer on this pad.
            AbandonStroke();
            _undo.Clear();
            _config = incoming;
        }

        Stand();
    }

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        // The last stroke has no other copy: commit it before anything is unhooked.
        CommitStroke();

        // [S-1499] A view switch or a removed widget takes its full-screen pad with it.
        ExitFullScreen();
        _detached = true;
        _frame.Detach();
        Strings.Changed -= OnLanguage;

        ReleaseCapture();

        _face.Tapped -= OnFaceTapped;
        _pad.PointerPressed -= OnPointerPressed;
        _pad.PointerMoved -= OnPointerMoved;
        _pad.PointerReleased -= OnPointerReleased;
        _pad.PointerCaptureLost -= OnPointerCaptureLost;
        _pad.PointerCanceled -= OnPointerCaptureLost;

        _pad.SizeChanged -= OnPadSizeChanged;
    }

    // -----------------------------------------------------------------------------------------
    // Input
    // -----------------------------------------------------------------------------------------

    private void OnPointerPressed(object sender, PointerRoutedEventArgs args)
    {
        // Left button (or a pen's tip or eraser end) only: a right press opens the card's context
        // menu and must not paint.
        var properties = args.GetCurrentPoint(_pad).Properties;
        if (_detached || !(_plan.Draws || IsFullScreen) || !(properties.IsLeftButtonPressed || properties.IsEraser))
        {
            return;
        }

        AbandonStroke();
        _pressed = true;

        // [S-1498] The pen's eraser end erases, whichever tool is chosen, as it does in Windows Ink.
        _penEraser = properties.IsEraser;

        if (!Erasing)
        {
            _current.Add(PadPoint(args));
        }

        // Deliberately NOT handled, and deliberately no capture yet. In edit mode the card's own
        // handler runs next and takes the pointer for a drag; taking capture here would either fail
        // or steal the drag, and marking the press handled would stop the card from starting one at
        // all.
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs args)
    {
        if (_detached || !_pressed)
        {
            return;
        }

        var properties = args.GetCurrentPoint(_pad).Properties;
        if (!(properties.IsLeftButtonPressed || properties.IsEraser))
        {
            // The button came up somewhere this view never saw — in edit mode, under the card's
            // capture. Whatever was pressed was not a stroke.
            AbandonStroke();
            return;
        }

        // The first move is where this becomes a gesture of ours rather than one the card might
        // take, so this is where the pad asks for the pointer. In edit mode the card already has it
        // and this line is never reached, because a captured pointer stops raising events here.
        if (_captured is null && _pad.CapturePointer(args.Pointer))
        {
            _captured = args.Pointer;
        }

        var point = PadPoint(args);

        if (Erasing)
        {
            Erase(point);
        }
        else
        {
            Extend(point);
        }

        args.Handled = true;
    }

    private void OnPointerReleased(object sender, PointerRoutedEventArgs args)
    {
        if (_detached || !_pressed)
        {
            return;
        }

        // A tap with the eraser, which never raised a move. Safe to do here and nowhere else: this
        // view only sees a release when the card did NOT take the pointer, so a press that was a
        // widget drag can never rub anything out.
        if (Erasing && _erasing is null)
        {
            Erase(PadPoint(args));
        }

        CommitStroke();
        ReleaseCapture();

        // Handled so the gesture recogniser does not also read this as a tap. Without it a pair of
        // quick dots would reach the card as a double tap and flip the desktop into edit mode in
        // the middle of drawing.
        args.Handled = true;
    }

    private void OnPointerCaptureLost(object sender, PointerRoutedEventArgs args)
    {
        // Capture can go without a release — a display change, another window taking input. What is
        // drawn so far is still what the user drew, so it is kept rather than thrown away.
        if (_pressed)
        {
            CommitStroke();
        }

        _captured = null;
    }

    /// <summary>[S-1498] This gesture erases: the eraser is chosen, or it is a pen's eraser end.</summary>
    private bool Erasing => _eraserOn || _penEraser;

    /// <summary>Where the pointer is, in the pad's unit square, clamped to it.</summary>
    private InkPoint PadPoint(PointerRoutedEventArgs args)
    {
        var position = args.GetCurrentPoint(_pad).Position;
        return Room.Unit(new InkPoint(position.X, position.Y));
    }

    // -----------------------------------------------------------------------------------------
    // Drawing
    // -----------------------------------------------------------------------------------------

    private void Extend(InkPoint point)
    {
        if (_current.Count > 0 && !InkGeometry.ShouldKeep(_current[^1], point))
        {
            return;
        }

        if (_current.Count >= InkGeometry.MaxPointsPerStroke)
        {
            return;
        }

        _current.Add(point);

        _live ??= NewLine(InkBrush(_config.EffectivePenColor), _config.EffectivePenWidth);

        if (!_pad.Children.Contains(_live))
        {
            _pad.Children.Add(_live);
        }

        _live.Points.Add(ToPixels(point, Room));
        if (_live.Points.Count == 1)
        {
            // The hint goes as the first line comes.
            _face.Refresh();
        }
    }

    /// <summary>
    /// Cut every stroke the eraser is over.
    /// <para>
    /// Measured in <b>pixels</b>, not in pad units: the eraser should be the size it looks on
    /// screen, and a pad dragged into a long thin shape would otherwise erase in an ellipse.
    /// </para>
    /// </summary>
    private void Erase(InkPoint probe)
    {
        var (room, frame) = (Room, _shown.Frame);
        if (!room.IsUsable)
        {
            return;
        }

        var radius = _config.EffectivePenWidth * InkGeometry.EraserScale / 2;
        var target = room.At(probe);

        for (var i = _config.Strokes.Count - 1; i >= 0; i--)
        {
            var points = InkGeometry.Unpack(_config.Strokes[i].Points);
            var scaled = new List<InkPoint>(points.Count);

            foreach (var point in points)
            {
                scaled.Add(frame.At(point));
            }

            if (!InkGeometry.Touches(scaled, target, radius))
            {
                continue;
            }

            // One undo entry for the whole sweep, not one per stroke: an eraser drag is a single
            // thing the user did, and undoing it twenty times is not undo.
            _erasing ??= new Change(ChangeKind.Erase);
            _erasing.Removed.Add((i, _config.Strokes[i]));

            _config.Strokes.RemoveAt(i);

            if (i < _visuals.Count)
            {
                _pad.Children.Remove(_visuals[i]);
                _visuals.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// End the gesture: keep what was drawn or erased, and remember how to take it back.
    /// Idempotent, so calling it from the release, the capture loss and <see cref="Detach"/> costs
    /// nothing.
    /// </summary>
    private void CommitStroke()
    {
        var changed = false;

        if (_erasing is { Removed.Count: > 0 })
        {
            Remember(_erasing);
            _erasing = null;
            changed = true;

            // Less ink may stand larger now.
            RenderAll();
        }

        if (_current.Count > 0)
        {
            if (_config.Strokes.Count >= InkGeometry.MaxStrokes)
            {
                // Refusing beats dropping the oldest stroke: the pad is the user's, and silently
                // deleting part of their drawing to make room for more of it is not a trade they
                // were offered.
                Log.Warn(Scope, $"the pad is full at {InkGeometry.MaxStrokes} strokes; the last one was not kept");
                AbandonStroke();
                UpdateTools();
                return;
            }

            var stroke = new InkStroke
            {
                Color = _config.EffectivePenColor,
                Width = _config.EffectivePenWidth,
                Points = Kept(_current),
            };

            _config.Strokes.Add(stroke);
            Remember(new Change(ChangeKind.Add));

            // The line that was drawn live IS the stroke's visual once it is a single point or more
            // than one; a lone point has to become a dot, which a polyline cannot draw.
            RemoveLive();
            _visuals.Add(Draw(stroke));
            changed = true;
        }

        _current.Clear();
        _pressed = false;
        _erasing = null;
        RemoveLive();

        if (changed)
        {
            // The store coalesces; there is no second debounce here, and no second writer.
            _surface?.RequestSave();
        }

        UpdateTools();
        _face.Refresh();
    }

    /// <summary>Throw away a gesture that was never ours — a widget drag, a press with the wrong button.</summary>
    private void AbandonStroke()
    {
        _current.Clear();
        _pressed = false;
        _erasing = null;
        RemoveLive();
    }

    private void RemoveLive()
    {
        if (_live is not null)
        {
            _pad.Children.Remove(_live);
            _live = null;
        }
    }

    private void ReleaseCapture()
    {
        if (_captured is null)
        {
            return;
        }

        _pad.ReleasePointerCapture(_captured);
        _captured = null;
    }

    // -----------------------------------------------------------------------------------------
    // Undo and clear
    // -----------------------------------------------------------------------------------------

    private void Remember(Change change)
    {
        if (change.Kind == ChangeKind.Clear)
        {
            change.Removed.Clear();

            for (var i = 0; i < _config.Strokes.Count; i++)
            {
                change.Removed.Add((i, _config.Strokes[i]));
            }
        }

        _undo.Add(change);

        while (_undo.Count > UndoDepth)
        {
            _undo.RemoveAt(0);
        }
    }

    private void Undo()
    {
        if (_undo.Count == 0)
        {
            return;
        }

        var change = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);

        switch (change.Kind)
        {
            case ChangeKind.Add when _config.Strokes.Count > 0:
                _config.Strokes.RemoveAt(_config.Strokes.Count - 1);
                break;

            case ChangeKind.Clear:
            case ChangeKind.Erase:
                // Ascending, so each stroke lands back at the index it was taken from.
                foreach (var (index, stroke) in change.Removed)
                {
                    _config.Strokes.Insert(Math.Clamp(index, 0, _config.Strokes.Count), stroke);
                }

                break;

            default:
                break;
        }

        Stand();
        _surface?.RequestSave();
    }

    private void ClearAll()
    {
        if (_config.Strokes.Count == 0)
        {
            return;
        }

        Remember(new Change(ChangeKind.Clear));
        _config.Strokes.Clear();

        Stand();
        _surface?.RequestSave();
    }

    /// <summary>[S-1498] Choose the eraser, or the pen again.</summary>
    private void SetEraser(bool on)
    {
        if (on == _eraserOn)
        {
            return;
        }

        // Switching tool mid-gesture would otherwise finish a pen stroke as an erase.
        AbandonStroke();
        _eraserOn = on;
        UpdateTools();
    }

    // -----------------------------------------------------------------------------------------
    // Rendering
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// The pad is an inner drawing host, so it re-plots on its own size: the drawing is in pad units,
    /// so a resize is a re-plot, not a resample — the whole reason the strokes are geometry. The
    /// widget's own layout is <see cref="PadLayout"/>'s.
    /// </summary>
    private void OnPadSizeChanged(object sender, SizeChangedEventArgs args) => RenderAll();

    /// <summary>
    /// Redraw every stroke at the pad's current size. Called on a resize and after anything that
    /// changes the list — never per frame while drawing, where only the live line is touched.
    /// </summary>
    private void RenderAll()
    {
        if (_detached)
        {
            return;
        }

        var width = _pad.ActualWidth;
        var height = _pad.ActualHeight;

        // Half a stroke width can sit outside the pad at the very edge; the clip keeps it off the
        // card's border rather than relying on the card to catch it.
        _pad.Clip = width > 0 && height > 0
            ? new RectangleGeometry { Rect = new Rect(0, 0, width, height) }
            : null;

        _pad.Children.Clear();
        _visuals.Clear();
        _live = null;
        _shown = Placed();

        foreach (var stroke in _config.Strokes)
        {
            _visuals.Add(Draw(stroke));
        }
    }

    /// <summary>Put one stroke on the pad and hand back its visual, so an erase can take it off again.</summary>
    private UIElement Draw(InkStroke stroke)
    {
        var points = InkGeometry.Unpack(stroke.Points);
        var width = InkGeometry.ClampWidth(stroke.Width);

        var brush = InkBrush(stroke.Color);

        if (points.Count == 1)
        {
            // A tap. A polyline of one point draws nothing at all, so a dot is a dot.
            width = Drawn(width);
            var dot = new Ellipse
            {
                Width = width,
                Height = width,
                Fill = brush,
            };

            var centre = ToPixels(points[0], _shown.Frame);
            Canvas.SetLeft(dot, centre.X - (width / 2));
            Canvas.SetTop(dot, centre.Y - (width / 2));
            _pad.Children.Add(dot);
            return dot;
        }

        var line = NewLine(brush, width);

        foreach (var point in points)
        {
            line.Points.Add(ToPixels(point, _shown.Frame));
        }

        _pad.Children.Add(line);
        return line;
    }

    private Polyline NewLine(Brush brush, double width) => new()
    {
        Stroke = brush,
        StrokeThickness = Drawn(width),
        StrokeLineJoin = PenLineJoin.Round,
        StrokeStartLineCap = PenLineCap.Round,
        StrokeEndLineCap = PenLineCap.Round,
    };

    /// <summary>
    /// The ink, as a brush: a data colour ([S-6705], <see cref="Family.Data"/>), what was drawn. A
    /// colour that no longer parses falls back to the default pen rather than reaching a brush as nothing.
    /// </summary>
    private static Brush InkBrush(string? hex)
    {
        var normalised = HexColor.Normalise(hex);
        return Family.Data(normalised.Length > 0 && HexColor.TryParse(normalised, out _, out _, out _) ? normalised : ScratchpadConfig.DefaultPenColor);
    }

    private static Point ToPixels(InkPoint point, PadBox box) => box.At(point) is var at ? new Point(at.X, at.Y) : default;

    // -----------------------------------------------------------------------------------------

    private enum ChangeKind
    {
        Add,
        Erase,
        Clear,
    }

    /// <summary>One undoable thing the user did, and what it takes to put it back.</summary>
    private sealed class Change(ChangeKind kind)
    {
        public ChangeKind Kind { get; } = kind;

        /// <summary>The strokes taken away, with the index each came from. Empty for an add.</summary>
        public List<(int Index, InkStroke Stroke)> Removed { get; } = [];
    }
}
