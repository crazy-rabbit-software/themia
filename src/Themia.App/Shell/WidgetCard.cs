using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>What a card needs from the surface it lives on.</summary>
internal interface IWidgetCardHost
{
    ScreenMetrics Metrics { get; }

    DesignState Design { get; }

    Ticker Ticker { get; }

    bool EditMode { get; }

    /// <summary>The card moved or resized and is still being dragged: reposition it, do not re-layout everything.</summary>
    void OnGeometryPreview(WidgetCard card);

    /// <summary>The drag ended: persist.</summary>
    void OnGeometryCommitted(WidgetCard card);

    /// <summary>
    /// [S-1862] The card's Set up button: go where what the widget waits for is set (its properties
    /// menu in edit mode, or settings › Accounts when an account is all it lacks).
    /// </summary>
    void RequestSetup(WidgetCard card);

    /// <summary>
    /// [S-3558] A widget's way to its accounts (its "Open Accounts settings", a status's sign-in
    /// problem): settings › Accounts on this display, edit mode entered. False where there is none (a render).
    /// </summary>
    bool RequestAccounts();

    void RequestDelete(WidgetCard card);

    void RequestEditMode(bool enabled);

    /// <summary>[S-20081] A card safe mode paused was started: safe mode may be over.</summary>
    void OnPausedCardStarted()
    {
        // ignore: a debug render has no safe mode to end
    }

    bool IsSelected(WidgetCard card);

    /// <summary>[S-25021] What the card shows asks for attention now, or no longer.</summary>
    void AttentionChanged(WidgetCard card)
    {
        // ignore: nothing fades off the desktop
    }

    /// <summary>
    /// [S-14310] How many widgets the selection's frame this card is one of goes round (<see cref="SelectionRules.Framed{T}"/>:
    /// two or more), 0 when no frame holds it: a member of a frame of several shows no marks of its own.
    /// </summary>
    int FramedWith(WidgetCard card) => 0;

    void RequestSelect(WidgetCard card);

    void RequestCopy(WidgetCard card);

    void RequestCut(WidgetCard card);

    /// <summary>[S-23824] The user's Refresh on this card: every widget shown reads its sources again. A render's card has only its own.</summary>
    void RequestRefresh(WidgetCard card) => card.OwnRefresh(asked: true)?.Invoke();

    void RequestPaste();

    /// <summary>The layout these cards are drawn from, so a card can ask where it sits in the paint order.</summary>
    Arrangement? LayoutForCards { get; }

    bool CanPaste { get; }

    /// <summary>[S-24995] A click on a card gives it the style taken now; a render's never does.</summary>
    bool Painting => false;

    /// <summary>[S-24994] A style was taken in this session.</summary>
    bool HoldsStyle => false;

    /// <summary>[S-24994] Take the selected card's style and begin painting.</summary>
    void RequestCopyStyle()
    {
        // ignore: a render's card gives and takes no style
    }

    /// <summary>[S-24994] Give the style taken to the selection.</summary>
    void RequestPasteStyle()
    {
        // ignore: as above
    }

    /// <summary>[S-24996] The card was clicked while painting: it takes the style.</summary>
    void RequestPaint(WidgetCard card)
    {
        // ignore: as above
    }

    /// <summary>A widget changed its own config: persist it without re-running layout.</summary>
    void RequestSaveConfig();

    /// <summary>
    /// [S-801] A text box in the widget gained or lost focus. The surface is normally unfocusable, so
    /// this — the keyboard lease, held for typing — is what makes typing into a widget reach it at all.
    /// </summary>
    void RequestTextInput(WidgetCard card, bool wanted);

    /// <summary>
    /// [S-800] The user pressed somewhere in this card outside edit mode: the keyboard lease moves to
    /// it when its view takes keys (<see cref="IWidgetKeys"/>), and ends for whichever widget had it
    /// otherwise.
    /// </summary>
    void KeyboardPress(WidgetCard card);

    /// <summary>[S-23906] Whether the surface the card is on can be seen; null for a host that is no surface.</summary>
    Themia.Core.Shell.Sight? Sight => null;

    /// <summary>[S-1251] True for a debug render's host: its cards are previews and must not act on the machine.</summary>
    bool IsPreview => false;

    /// <summary>[S-16724] A preview host whose cards read what they show live (the widget gallery's).</summary>
    bool ReadsLive => false;

    /// <summary>
    /// [S-11851] What this host's cards read in place of this PC (the add page's pictures: the sample PC's
    /// hub, their own gallery service), handed to them explicitly; null for every desktop surface, whose
    /// cards read the app's own. Only a preview host has one.
    /// </summary>
    SampleWorld? Samples => null;

    /// <summary>
    /// [S-2118] The blurred wallpaper of the display these cards are on, shared by all of them, or null
    /// where there is none (most debug renders): the cards then draw without it ([S-2111]).
    /// </summary>
    Backdrop? Backdrop => null;

    /// <summary>[S-24550] The links every display's cards share.</summary>
    Themia.Core.Links.LinkBoard? Links => AppServices.Links;

    /// <summary>
    /// [S-873] The card's drawn frame changed — hidden or shown — so it is positioned and joined
    /// again. Nothing is persisted.
    /// </summary>
    void OnCardFrameChanged(WidgetCard card)
    {
        // ignore: a host with no layout of its own (a debug render) has nothing to redo
    }

    /// <summary>[S-13012] [S-20162] Roll the card's widget up to its head or let it down.</summary>
    void RollUp(WidgetCard card, bool rolledUp)
    {
        // ignore: a debug render's cards roll nothing
    }

    /// <summary>[S-20163] The card's rolled-up widget stands open for now, or that ends.</summary>
    void Peek(WidgetCard card, bool open)
    {
        // ignore: as above
    }

    /// <summary>[S-874] Bring the widget to the front of the view, or send it to the back.</summary>
    void RequestZOrder(WidgetCard card, bool front)
    {
        // ignore: a host with no view (a debug render) has no order to change
    }

    /// <summary>[S-1580] Ctrl+click: add the card to the selection, or take it out.</summary>
    void RequestToggleSelect(WidgetCard card) => RequestSelect(card);

    /// <summary>How many widgets are selected, so the card menu can say what its commands act on.</summary>
    int SelectionCount => 1;

    /// <summary>[S-25163] How many of the selected are desktop icons, which a fence can hold.</summary>
    int SelectedIcons => 0;

    /// <summary>[S-25163] The menu of <paramref name="card"/>, opened at <paramref name="at"/> (surface DIPs): a fence of the selected desktop icons.</summary>
    void RequestFence(WidgetCard card, Point at)
    {
        // ignore: a debug render's cards are on no desktop
    }

    /// <summary>
    /// [S-15832] The menu's Widget settings: edit mode entered where it is off, and the page of the card, or of the selection it is in, opened.
    /// </summary>
    void RequestSettings(WidgetCard card)
    {
        // ignore: a debug render's cards have no page to open
    }

    /// <summary>[S-23692] The card menu's Add widget: edit mode entered where it is off, and the widget gallery opened on this display.</summary>
    void RequestAddWidget()
    {
        // ignore: a debug render has no gallery to open
    }

    /// <summary>
    /// [S-14321] Open this card's menu at <paramref name="at"/> (a point of the card; null: from the keys) the way the
    /// desktop's own menus open (the surface's menu anchor, at the pointer). False where there is no surface (a render).
    /// </summary>
    bool OpenCardMenu(WidgetCard card, Point? at) => false;

    /// <summary>[S-23692] Outside edit mode: what the card menu's Desktop submenu holds (<see cref="Themia.Core.Desktop.DesktopBackground.OnWidget"/>), for a menu at <paramref name="at"/> (surface DIPs).</summary>
    IReadOnlyList<ItemMenuEntry> DesktopLines(WidgetCard card, Point at) => [];

    /// <summary>
    /// [S-2343] The pointer that pressed this card let go (a click, the end of a move or of a resize), or
    /// its press could not be held after all: nothing moves under the pointer any more, and in edit mode the
    /// host opens the selection's page.
    /// </summary>
    void PressEnded(WidgetCard card)
    {
        // ignore: a host with no page (a debug render) has nothing to open
    }

    /// <summary>[S-1584] A move of this card starts: it and every other selected card move together.</summary>
    void BeginMove(WidgetCard card)
    {
        // ignore: a debug render's cards do not move
    }

    /// <summary>[S-1584] The pointer moved by a fraction of the screen since the move began; the block lands on the grid ([S-06]).</summary>
    void PreviewMove(WidgetCard card, double dxFrac, double dyFrac)
    {
        // ignore: as above
    }

    /// <summary>
    /// [S-11878] Whether the move this card holds (a desktop icon's, outside edit mode) is to become the
    /// shell's drag now: the pointer left the desktop or is over a drop target on it.
    /// </summary>
    bool DragsOut(WidgetCard card) => false;

    /// <summary>[S-23881] The right button drags this card's desktop icon from <paramref name="press"/> (the widget layer's DIPs); false when it cannot.</summary>
    bool BeginRightDrag(WidgetCard card, Point press) => false;

    /// <summary>[S-23881] The pointer of that drag moved.</summary>
    void RightDragMoved()
    {
        // ignore: a host with no desktop starts no such drag
    }

    /// <summary>[S-25054] [S-25055] The pointer that pressed <paramref name="tab"/> of this card at <paramref name="press"/> is at <paramref name="at"/> (the widget layer's DIPs).</summary>
    void DragTab(WidgetCard card, WidgetTab tab, Point press, Point at)
    {
        // ignore: a debug render's tabs do not move
    }

    /// <summary>That drag ended: let go (<paramref name="drop"/>), or given up.</summary>
    void EndTab(bool drop)
    {
        // ignore: as above
    }

    /// <summary>[S-25051] Show another tab of a card.</summary>
    void ShowTab(string tabId)
    {
        // ignore: as above
    }

    /// <summary>[S-25052] How many fences are selected on this display.</summary>
    int SelectedFences => 0;

    /// <summary>[S-25052] The selected fences in one frame, this card's where it is one of them.</summary>
    void RequestCombine(WidgetCard card)
    {
        // ignore: a debug render's selection is drawn, not acted on
    }

    /// <summary>[S-23881] That drag ended: let go (<paramref name="drop"/>), or the pointer was lost.</summary>
    void RightDragEnded(bool drop)
    {
        // ignore: as above
    }

    /// <summary>[S-11878] The move ends without landing (it became the shell's drag): every moving card back where it started, nothing stored.</summary>
    void CancelMove(WidgetCard card)
    {
        // ignore: a debug render's cards do not move
    }

    /// <summary>[S-1584]/[S-1591] The move ended: persist it, or hand the widgets to another display.</summary>
    void CommitMove(WidgetCard card)
    {
        // ignore: as above
    }

    /// <summary>
    /// [S-1593] A press on the card in edit mode: the card alone, or a selection that holds it kept so the drag
    /// carries all of it. Returns whether the selection changed; one that kept it lets the release decide
    /// (<see cref="RequestClick"/>).
    /// </summary>
    bool RequestPress(WidgetCard card, bool onHandle)
    {
        RequestSelect(card);
        return true;
    }

    /// <summary>[S-1593] Released without moving after a press that kept the selection: narrow to the card.</summary>
    void RequestClick(WidgetCard card) => RequestSelect(card);
}

/// <summary>
/// One widget on the desktop: the Fluent card chrome, the drag and resize affordances, and the
/// right-click menu. The widget's own view is dropped inside and knows nothing about input.
/// </summary>
internal sealed partial class WidgetCard : Grid, IWidgetSurface, IItemPaletteOwner, IInkScopeOwner, IGridCellHost, IMenuHome
{
    private const string Scope = "card";

    private readonly IWidgetCardHost _host;

    /// <summary>[S-6913] What the view may ask of the host, handed to its module when it is built.</summary>
    private readonly IWidgetHost _widgetHost;

    /// <summary>[S-2000] The last press reached the card unhandled, outside edit mode: its tap may open.</summary>
    private bool _openArmed;

    /// <summary>[S-2008] A left press on a desktop icon outside edit mode that may become its move, and where it was (the surface's DIPs).</summary>
    private bool _moveArmed;
    private Point _moveStart;

    /// <summary>[S-6512] The item fills of this widget's view, from its own item layer or the app-wide one.</summary>
    private readonly ItemPalette _items = new();

    /// <summary>[S-2100] The card's one fill, across the whole card.</summary>
    private readonly Border _fill;
    private readonly Border _surface;

    /// <summary>
    /// [S-824] The border, drawn as a path because a <see cref="Border"/> cannot dash; a path, not a
    /// rectangle, because a card joined to its neighbours leaves sides out ([S-2243]).
    /// </summary>
    private readonly Microsoft.UI.Xaml.Shapes.Path _stroke;

    /// <summary>
    /// [S-826] Carries the design's font to the content: text inherits a font family from the
    /// nearest presenter or control above it, and a <see cref="Border"/> has none to give.
    /// </summary>
    private readonly ContentPresenter _fontScope;

    /// <summary>[S-24885] What stands on the card, in the ink that reads on its colour.</summary>
    private readonly InkScope _inks;
    InkScope IInkScopeOwner.Inks => _inks;

    /// <summary>[S-821] The text size the text already on this card was laid out at.</summary>
    private double _textScale = FamilyType.TextScale;

    /// <summary>[S-24821] The type its content was laid out in.</summary>
    private TypeLook _type = FamilyLook.Type;

    /// <summary>[S-873] The view asked to paint nothing (outside edit mode).</summary>
    private bool _hidden;

    /// <summary>The widget's view, or its error card ([S-891]) when the view failed. Swapped by a retry.</summary>
    private FrameworkElement _view;

    /// <summary>The view and what the card lays over it: what [S-850]'s content scale magnifies.</summary>
    private readonly Grid _content;

    /// <summary>[S-850] The content scale on the layout's basis: the widget's own times the display's widget scale.</summary>
    private double _contentScale = 1.0;

    private FracRect _dragStartRect;
    private Point _dragStartPoint;

    /// <summary>[S-78] [S-13046] The move's look: going to another display, a ghost where it lands.</summary>
    private bool _leaving;
    private bool _ghost;
    private ResizeHandle? _activeHandle;

    /// <summary>[S-1593] The press landed on a card of a multi-selection: a click without a drag narrows the selection to it.</summary>
    private bool _narrowOnRelease;

    /// <summary>Whether the pointer has travelled far enough since the press to count as a drag ([S-1745]).</summary>
    private bool _moved;

    private bool _dragging;

    public WidgetCard(IWidgetCardHost host, WidgetInstance model)
    {
        _host = host;
        _widgetHost = new CardWidgetHost(host) { CardTint = TintNow };
        Model = model;
#if DEBUG
        Gallery.LiveCensus.CardBuilt(this);
#endif

        // [S-6512] The item fills are right before the view paints its first item, and what the view
        // paints while the card is built (it attaches in here too) is drawn from them.
        ApplyItems();
        using var building = ItemPalette.Building(_items);

        // [S-891] Guarded: a view that throws while being built becomes an error card, not a hole.
        _view = CreateView(model.Kind);

        // [S-12480] No card has a header: a widget is its content, and a title is a Header widget of its
        // own ([S-9600]). [S-891] A view that throws here, or on the first tick it asks for, is swapped for its
        // error card before the card is assembled, so the card is built around whichever it is.
        // [S-6583] Aligned first, so the first layout it does sits where the widget asks.
        ApplyAlign(building: true);
        AttachView();

        // Fill and content are separate borders so the surface opacity setting fades the card
        // without fading the text on it.
        _fill = new Border
        {
            // [S-27c] The opaque base runs under the stroke, not just inside it. Fluent's card stroke
            // is a ~10% overlay meant to sit on something; WinUI's default paints a border's
            // background only inside the stroke, so the outer pixel of every card was a nearly clear
            // ring over the wallpaper. Two neighbours at a 0px gap read as a visible gap between them.
            BackgroundSizing = BackgroundSizing.OuterBorderEdge,
        };

        // No padding: the content area goes edge to edge and each view insets its own parts. A card
        // that padded everything pushed every list row away from the edge and stopped its hover
        // highlight short of it, so a row read as a box inside a box rather than as a row ([S-6711]:
        // a row carries the side inset itself). The card gives the view's top its inset ([S-5700]),
        // joined or alone ([S-12483]).
        var content = new Grid();

        // [S-2103] The widget's fill is one surface across the whole card.
        // [S-6590] The background image under everything, across the whole card; [S-24839] the card under it while it shows in part.
        // [S-2140] The grain over the material, under the content.
        // [S-16640] A view's own grounds in place of the card's, under the content.
        // [S-11963] The card lit as one item (view links), over the material and under the view.
        foreach (var layer in new FrameworkElement[] { _under, _image, _fill, _glass, _lens, _grain, _grounds, _linkFill })
        {
            content.Children.Add(layer);
        }

        content.Children.Add(_view);

        // The card's content never draws past its cell over a neighbour.
        content.SizeChanged += (_, args) => content.Clip = new RectangleGeometry { Rect = new Rect(0, 0, args.NewSize.Width, args.NewSize.Height) };

        _content = content;

        // [S-1862] Over the view, once the content grid exists to hold it.
        AttachSetup();

        // [S-13975] What the view draws past the card stands on its own plate, over every card.
        BuildOverhang();

        _fontScope = new ContentPresenter
        {
            Content = content,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
        };
        _inks = new InkScope(_fontScope);

        // [S-2114] The blurred wallpaper under everything the card paints, outside the content's scale
        // ([S-850]) and inside the surface's rounded clip, so the picture, the fill over it and the
        // border all meet the same corner.
        _surface = new Border
        {
            Child = new Grid { Children = { _frost, _fontScope } },
            Padding = new Thickness(0),
        };
        AttachBackdrop();

        // Over the content, as a CSS border sits round it: a full-bleed chart would otherwise cover
        // the line along its edges. Never hit-testable, so it cannot take a click from the widget.
        _stroke = new Microsoft.UI.Xaml.Shapes.Path { IsHitTestVisible = false };

        _surface.SizeChanged += (_, _) =>
        {
            FitContent();
            LayEdges();
            DrawStroke();
            PaintLinkFill();
        };

        // [S-1113] The card's content (the view, its menus) flows with the language; the resize
        // grips are physical corners and keep their places, so a drag on the left grip still moves
        // the left edge.
        UiLanguage.ApplyFlow(this);
        Children.Add(_glassLift);
        Children.Add(_surface);
        Children.Add(_dividers);
        Children.Add(_stroke);

        Background = Family.Brush(ColourRole.Clear); // makes the whole card hit-testable for drags

        // Focusable so that clicking a widget gives the surface keyboard focus. Without something
        // focusable in the tree no KeyDown is raised at all, and the edit-mode shortcuts never fire.
        IsTabStop = true;
        UseSystemFocusVisuals = false;
        ApplyEdges();
        ApplyDesign();
        ApplyEditMode(host.EditMode);

        // [S-663] A view that discloses by size is told its slot - the card less its insets - once
        // per layout pass that changed it. The view's own SizeChanged is that signal exactly: it is
        // raised after arrange, only when the slot really changed (a resize, a join), and the slot is
        // the cell of a fixed-size card, so nothing the view shows in response can feed back into it.
        HookViewSize();

        PointerPressed += OnPointerPressed;
        AddHandler(PointerMovedEvent, new PointerEventHandler(OnPointerMoved), handledEventsToo: true);
        PointerReleased += OnPointerReleased;
        PointerCaptureLost += OnPointerCaptureLost;
        RightTapped += OnRightTapped;
        Tapped += OnTapped;

        // [S-800] Handled presses too: a click on a row's button or a list item is still a click in
        // this widget, and the controls inside mark their presses handled.
        AddHandler(PointerPressedEvent, new PointerEventHandler(OnLeasePointerPressed), handledEventsToo: true);
    }

    /// <summary>The placement this card shows: its box on the layout the display shows; its widget (id, config, look) shared.</summary>
    public WidgetInstance Model { get; private set; }

    /// <summary>
    /// [S-19602] Show another placement of the same widget (the view's own arrangement or one scaled to this display, made or
    /// made again): the view keeps running, only the box it stands in is another's.
    /// </summary>
    internal void Rebind(WidgetInstance model)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (!ReferenceEquals(model.Widget, Model.Widget))
        {
            throw new ArgumentException($"a card of '{Model.Id}' rebound to another widget, '{model.Id}'", nameof(model));
        }

        Model = model;
    }

    /// <inheritdoc />
    public ItemPalette Items => _items;

    /// <summary>The widget's own view, so the surface can ask what it takes (a drop, keys).</summary>
    public FrameworkElement View => _view;

    /// <summary>[S-23641] Whether its widget counts time the user started, so it runs on while its display is paused.</summary>
    public bool KeepsTime => _running && _view is IWidgetKeepsTime { KeepsTime: true };

    /// <summary>The rect the card is currently showing, which during a drag leads the persisted model.</summary>
    public FracRect LiveRect { get; private set; }

    // -----------------------------------------------------------------------------------------
    // Appearance
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// [S-5700] [S-12483] Lay the view under the card's top: at the family's inset, none where the view owns the
    /// edge (<see cref="CardContent.TopInset"/>). Never the joins: a card joined to another lays its content out
    /// exactly as alone. Re-run on every config and view swap.
    /// </summary>
    public void ApplyEdges()
    {
        // [S-17250] [S-20055] A transparent card takes back the padding its view keeps: the content reaches its edges.
        _bare = !DrawsSurface;
        (_view as IWidgetGroundAware)?.ApplyGround(Bare ? WidgetGround.Transparent : WidgetGround.Card);

        // [S-20062] Items standing apart each keep their padding inside their own card: none to take back.
        _apart = ItemsApart;
        var inset = _apart ? ContentInset.None
            : (_view as IWidgetInset)?.Inset ?? (_view is IWidgetCorners ? ContentInset.None : ContentInset.Rows);
        _taken = inset;
        ApplyPlate();
        LayEdges();
    }

    /// <summary>The padding a transparent card takes back from its view, as <see cref="ApplyEdges"/> found it.</summary>
    private ContentInset _taken;

    /// <summary>[S-20611] The view's margins at the card's size: a small transparent card takes back only what its view keeps there.</summary>
    private void LayEdges()
    {
        var (width, height) = ActualWidth > 0 && ActualHeight > 0 ? (ActualWidth, ActualHeight) : (double.PositiveInfinity, double.PositiveInfinity);
        var (left, top, right, bottom) = CardContent.Margins((_view as IWidgetTopEdge)?.OwnsTopEdge == true, _taken, Bare, width, height);
        var margin = new Thickness(left, top, right, bottom);
        if (_view.Margin != margin)
        {
            _view.Margin = margin;
        }
    }

    /// <summary>[S-17250] Whether the card drew nothing when its edges were last laid (its view then has no inset).</summary>
    private bool _bare;

    /// <summary>[S-20054] Whether the view's items stood apart on cards of their own when the card's edges were last laid.</summary>
    private bool _apart;

    /// <summary>[S-20054] Whether the view's items stand apart on cards of their own now: a Transparent list's, never while the card is drawn.</summary>
    private bool ItemsApart => _view is IWidgetGrounds { Grounds: not null };

    /// <summary>[S-873] Whether the card draws anything: a hidden one draws only in edit mode.</summary>
    public bool IsShown(bool editMode) => !_hidden || editMode;

    /// <summary>
    /// Paint the card from the design: corner radius, fill colour and opacity, border and
    /// font. The one per-card apply path ([S-820]..[S-829]); the app-wide half (theme, accent, text
    /// size) is <see cref="DesignApplier"/>. Runs on every state change, and only sets properties, so
    /// a slider dragged across the Appearance page re-paints cards without rebuilding any.
    /// </summary>
    public void ApplyDesign()
    {
        var design = _host.Design;

        // [S-826] The design's font for everything in the card that does not pick its own; icons
        // name Segoe Fluent Icons themselves, so their glyphs are untouched.
        // [S-24821] Before anything below has the view measure a text, whose width is kept by the type.
        if (DesignApplier.ContentFont is { } font)
        {
            _fontScope.FontFamily = font;
        }
        else
        {
            _fontScope.ClearValue(ContentPresenter.FontFamilyProperty);
        }

        // The ground, or whether the items stand apart on it, is another than the edges were laid for.
        if (_bare == DrawsSurface || _apart != ItemsApart)
        {
            ApplyEdges();
        }

        // [S-11880] A desktop icon on no card is not clipped to a card's corners: its highlight keeps its own four. [S-20054] Items
        // on cards of their own have the card's.
        var radiusPx = CardJoins.ClipRadius(ModuleCatalog.Of(Model.Kind).Traits, DrawsSurface || _apart, DesignLook.CornerRadius(design.CornerRadiusPx));

        // [S-2241] Round only where no joined neighbour covers the corner.
        var radius = Corners(radiusPx);

        // [S-6510] The second layer: the view's items, on their own colour whatever the card's fill.
        ApplyItems();

        // The content border is rounded too, so anything drawn edge to edge inside it - a meter's
        // graph reaches the bottom and both sides - is clipped to the card's corners instead of
        // squaring them off.
        _surface.CornerRadius = radius;

        // [S-2250] The layers inside that clip take the radius all round or not at all, never one a corner.
        var inside = InsideCorners(radiusPx);
        _insideRadius = inside.TopLeft;
        ApplyViewCorners();

        // [S-823] [S-2100] The card paints its own fill, one colour at one opacity: Themia's neutral
        // card for the theme by default, the user's colour exactly otherwise. The surface is genuinely
        // transparent, so what shows through it is the desktop.
        // [S-6592] Over a background image only a colour of the widget's own is painted, as a tint.
        ApplyImage(inside);
        BindBackdrop();
        var cardFill = CardFillNow();
        var fill = PaintedFillNow();
        var under = UnderFill(cardFill);
        ApplyFrost(under.Painted ? under : fill);

        _fill.CornerRadius = inside;
        (_fill.Background, _fill.Opacity) = FillInk(fill, Glass && Frosted ? LightBehind() : null);
        _under.CornerRadius = inside;
        (_under.Background, _under.Opacity) = FillInk(under, Glass && Frosted ? LightBehind() : null);

        // [S-824] The border: style, width, colour and opacity, over the content.
        var border = DesignLook.Border(cardFill, design.BorderStyle, design.BorderWidthPx, design.BorderOpacity);
        if (border.Visible && (!_hidden || _host.EditMode || _editLook))
        {
            _stroke.Visibility = Visibility.Visible;
            // [S-6481] The user's colour exactly, else the theme stroke for this weight: the card
            // hairline only for a solid 1px line, the strong stroke for anything heavier or broken.
            // [S-2102] The theme's hairline is Themia's own pair, a colour at its alpha.
            var ink = DesignLook.Ink(border, design.BorderColours, DesignApplier.IsDark, cardFill.Dark);
            var strong = ThemeBrush.Of(ink.ThemeKey ?? DesignLook.StrongStrokeKey, Colors.Gray);
            _stroke.Stroke = (ink.Colour is { } line ? DesignApplier.UserBrush(HexColor.From(line.R, line.G, line.B), ink.Alpha) : null)
                ?? DesignApplier.Counterpart(strong, cardFill.Dark) ?? strong;
            _stroke.StrokeThickness = border.Thickness;
            _stroke.Opacity = border.Opacity;
            _strokeLook = (border.Thickness, radiusPx);
            DrawStroke();

            var dashes = new DoubleCollection();
            foreach (var dash in border.Dashes)
            {
                dashes.Add(dash);
            }

            _stroke.StrokeDashArray = dashes;
            _stroke.StrokeDashCap = border.RoundCaps ? PenLineCap.Round : PenLineCap.Flat;
            _stroke.StrokeStartLineCap = _stroke.StrokeEndLineCap = _stroke.StrokeDashCap;
        }
        else
        {
            _stroke.Visibility = Visibility.Collapsed;
        }

        // [S-2123] Liquid glass: its tint, sheen, lens, rim and lift over what the design painted.
        ApplyGlass(inside, radiusPx, fill);

        // [S-2133] [S-2140] The accent in a default card, the grain.
        ApplyLook(inside, fill);

        // [S-16640] A view drawn as several cards: its grounds in place of the card's own.
        ApplyGrounds(radiusPx);

        // [S-24885] What stands on it, in the ink that reads there: before a view that draws with values asks for them.
        var below = HasImage && !fill.Painted ? fill : cardFill;
        _inks.Set(BackgroundImage.InkDark(cardFill, fill, HasImage ? ImageShows : 0, DesignApplier.IsDark), OwnColours(below));
        DressTitle(below);

        // [S-23545] What a view draws with values, not with the design's brushes.
        (_view as IWidgetLookAware)?.ApplyLook(DesignApplier.ContentFont);

        RetintIcons();

        // [S-23711] Its full screen stands on the same.
        _fullScreen?.Paint();
    }

    /// <summary>[S-24917] What the widget's own colours are drawn in on <paramref name="ground"/>, a card's fill; on no fill (the wallpaper, a picture) as they were picked.</summary>
    private CardColours? OwnColours(CardFill ground) => Model.Colours.IsSet
        ? CardColours.Of(Model.Colours, ModuleCatalog.Of(Model.Kind).Colours(Model.Config), DesignApplier.IsDark, ground.Painted ? DesignLook.Ground(ground, DesignApplier.IsDark) : null, DesignApplier.Tone)
        : null;

    /// <summary>[S-6512] The items' fills and text, from this widget's own layer or the app-wide one, on this card.</summary>
    private void ApplyItems()
    {
        var (design, dark) = (_host.Design, DesignApplier.IsDark);
        _items.Apply(ItemLook.Effective(design, Model, _preview?.Items), ItemLook.TextColour(design, Model, dark, _preview?.Items), dark, design.Tokens ?? new LookTokens(), CardFillNow());
    }

    /// <summary>[S-6563] What this card's background paints: its own choice (or one previewed, [S-3731]), or the app-wide one for Default.
    /// [S-20054] A Transparent widget paints none, but its items standing apart are painted as its card would be (<see cref="WidgetGrounds.On"/>).</summary>
    private CardFill CardFillNow()
    {
        var appWide = _host.Design.Background;
        var own = DrawsSurface ? WidgetGrounds.CardFill(appWide, _preview?.Background ?? Model.Background)
            : _apart ? WidgetGrounds.On(WidgetGround.Card, appWide, _preview?.Background ?? Model.Background)
            : FillChoice.Transparent();
        return DesignLook.Card(FillChoice.Effective(appWide, own), DesignApplier.IsDark, Frosted);
    }

    /// <summary>[S-3731] A fill the selection's page's slider shows while it is dragged; null: the card's own.</summary>
    private CardPreview? _preview;

    /// <summary>
    /// [S-3731] Show a background or item fill not yet stored while a slider of the selection's page
    /// is dragged, or the card's own again (null). Paints only: nothing is stored or rebuilt. The
    /// content scale is the surface's (<see cref="ApplyContentScale"/>).
    /// </summary>
    public void Preview(CardPreview? preview)
    {
        _preview = preview;
        ApplyDesign();
    }

    /// <summary>
    /// [S-873] Draw the card or nothing. Hidden, the fill, content and border collapse (the view
    /// stays attached and keeps receiving its updates, so it can show itself again); edit mode
    /// always draws it, as it is when it shows (owner, 2026-11-21: "in edit mode they should appear normally"), so it
    /// can be found, placed and set.
    /// </summary>
    private void ApplyHidden()
    {
        var editing = _host.EditMode;
        var visibility = !_hidden || editing || _editLook ? Visibility.Visible : Visibility.Collapsed;

        _under.Visibility = visibility;
        _image.Visibility = visibility;
        _fill.Visibility = visibility;
        _surface.Visibility = visibility;
        _grounds.Visibility = _groundsOn ? visibility : Visibility.Collapsed;
    }

    /// <summary>
    /// [S-821] Bring text already on the card to the current text size, before the view lays itself
    /// out again from the (already scaled) type ramp. Text a view builds from the ramp is right by
    /// construction; this catches what it built once — labels — so the card follows
    /// the setting without being rebuilt. Only sizes set on the element itself are scaled; text
    /// that inherits its size follows its parent.
    /// </summary>
    private void ApplyTextScale()
    {
        var scale = FamilyType.TextScale;
        if (Math.Abs(scale - _textScale) < 0.0001)
        {
            return;
        }

        var ratio = scale / _textScale;
        _textScale = scale;
        Rescale(_content, ratio);
    }

    private static void Rescale(DependencyObject node, double ratio)
    {
        switch (node)
        {
            case TextBlock text when text.ReadLocalValue(TextBlock.FontSizeProperty) != DependencyProperty.UnsetValue:
                text.FontSize *= ratio;
                if (text.LineHeight > 0)
                {
                    text.LineHeight *= ratio;
                }

                break;

            case RichTextBlock rich when rich.ReadLocalValue(RichTextBlock.FontSizeProperty) != DependencyProperty.UnsetValue:
                rich.FontSize *= ratio;
                break;

            case Control control when control.ReadLocalValue(Control.FontSizeProperty) != DependencyProperty.UnsetValue:
                control.FontSize *= ratio;
                break;
        }

        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            Rescale(VisualTreeHelper.GetChild(node, i), ratio);
        }
    }

    /// <summary>[S-25156] Whether the card was selected when it last drew its selection.</summary>
    internal bool SelectionDrawn { get; private set; }

    /// <summary>
    /// Show whether this card is the one the keyboard commands will act on. Without it, Ctrl+C in a
    /// view with several widgets is a guess.
    /// </summary>
    public void ApplySelection()
    {
        var editing = _host.EditMode;
        var selected = SelectionDrawn = _host.IsSelected(this);
        if (_editLook && !editing)
        {
            // [S-23584] The marks fade as they stood; the grips are gone at once.
            _markers?.Visibility = Visibility.Collapsed;
            Lift(false);
            return;
        }

        // [S-11881] A move outside edit mode shows the corners of the moving icons and of the widgets near where they land.
        // [S-11889] A selected icon shows its highlight alone there, its corners in edit mode and in a move. A picked card of the
        // widget gallery shows its four corners alone, in the accent: no handles, no grips. [S-14310] One of a selection's frame of several shows
        // none and its grips take no press: the frame marks and resizes the block.
        _markersShown = SelectionRules.MarksShown(editing, selected, editing ? null : _moveMarks, icon: _view is IDesktopIconView, framed: _host.FramedWith(this));
        if (_markers is null && !_markersShown && !(editing && selected))
        {
            // [S-23501] No marks to show and none built.
            return;
        }

        Markers().Visibility = editing && _markersShown ? Visibility.Visible : Visibility.Collapsed;

        // [S-1597] A selected card's grips and move area stand above every card, so one under another keeps all of them.
        Lift(editing && selected);
        ApplyResizable();
        FollowPlates();
        PaintMarkers(selected);
    }

    public void ApplyEditMode(bool editing)
    {
        if (editing)
        {
            LeaveFullScreen();
        }

        ApplySelection();
        ApplyHidden();
        PaintLinkFill();

        // Outside edit mode the card must not eat pointer input at all: a clock is something you
        // look at, and the desktop underneath stays usable.
        IsHitTestVisible = true;

        // [S-1751] In edit mode the view is inert, all of it, for every widget: presses, right-clicks,
        // long presses and hovers fall through to the card (its transparent background) and select,
        // drag or open the card menu. Each view guarding itself left Mail's message menu reachable.
        _surface.IsHitTestVisible = CardGestures.ContentTakesInput(editing);

        ApplyCursor(editing);
    }

    /// <summary>The pointer over the card: what a press would do in edit mode, a move, or [S-24995] giving it the style taken.</summary>
    internal void ApplyCursor(bool editing)
    {
        var shape = !editing ? InputSystemCursorShape.Arrow : _host.Painting ? InputSystemCursorShape.Cross : InputSystemCursorShape.SizeAll;

        // [S-2363] A cursor made only when it is another one.
        if (_cursor != shape)
        {
            _cursor = shape;
            ProtectedCursor = InputSystemCursor.Create(shape);
            _liftBody.SetCursorShape(shape == InputSystemCursorShape.Cross ? shape : InputSystemCursorShape.SizeAll);
        }
    }

    /// <summary>[S-25128] While what this card holds can't be let go the pointer says so.</summary>
    public void ShowRefused(bool refused)
        => ProtectedCursor = InputSystemCursor.Create(refused ? InputSystemCursorShape.UniversalNo : _cursor ?? InputSystemCursorShape.Arrow);

    /// <summary>[S-2363] The card's pointer as it was made; null before the first.</summary>
    private InputSystemCursorShape? _cursor;

    public void ApplyConfig()
    {
        // Before the view re-lays itself out from the ramp, or its fresh sizes would be scaled twice.
        ApplyTextScale();

        // [S-6583] The alignment lives on the instance; a style change can also make it apply or not.
        ApplyAlign(building: false);

        // [S-891] Guarded like Attach: a view that throws on its new settings becomes its error card.
        ApplyViewConfig();

        // [S-1862] The config may have supplied what was missing, or taken it away.
        ApplySetup();

        // [S-5700] A style may own the top edge, or stop owning it.
        ApplyEdges();
        ApplyDesign();
    }

    /// <summary>
    /// [S-15660] The app-wide design moved and this card's config did not: its text brought to the text size, then painted
    /// again (<see cref="ApplyDesign"/>). The type ramp's and the look tokens' own followers restyle what a view built.
    /// </summary>
    public void ApplyDesignChange()
    {
        ApplyTextScale();
        ApplyDesign();
        ApplyType();
    }

    /// <summary>
    /// [S-24821] Another font, weight or tracking: every part of the content measures again, and the view is told its box again, for what it
    /// laid out by the old widths. A part whose own size did not move would keep them, and cut its text.
    /// </summary>
    private void ApplyType()
    {
        if (ReferenceEquals(_type, FamilyLook.Type))
        {
            return;
        }

        _type = FamilyLook.Type;
        Remeasure(_content);
        if (_running && _view is IWidgetSizeAware sizeAware and FrameworkElement { ActualWidth: > 0, ActualHeight: > 0 } view)
        {
            sizeAware.ApplySize(AreaOf(view.ActualWidth, view.ActualHeight));
        }
    }

    private static void Remeasure(DependencyObject node)
    {
        (node as UIElement)?.InvalidateMeasure();
        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            Remeasure(VisualTreeHelper.GetChild(node, i));
        }
    }

    public void Detach()
    {
        DetachBackdrop();
        DetachSetup();
        StopView();
        DropGrounds();
        DropPlates();
        DropOverhang();
        _inks.Release();
    }

    public void SetLiveRect(FracRect rect) => LiveRect = rect;

    // -----------------------------------------------------------------------------------------
    // Sizing ([S-2444]..[S-2446])
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// [S-2444] This card's sizing on its display, as fractions of the screen; null before the display
    /// is measured. [S-11807] Whole grid cells, every widget (a desktop icon too, [S-11875]). [S-13012] A rolled-up fence's
    /// its title rows tall (<see cref="FenceCells.Standing(SizeLimits?, WidgetConfig, ScreenMetrics, double)"/>): what a gesture on it takes.
    /// </summary>
    public SizeLimits? Limits
        => _host.Metrics is { IsUsable: true } metrics
            ? FenceCells.Standing(SizeFit.Limits(Model, metrics, _contentScale), Model.Config, metrics, _contentScale)
            : null;

    /// <summary>
    /// [S-12830] The desktop grid's pitch on this card's display, in the card's content units (the content scale
    /// divides it): what the view's items are whole numbers of. The target before the display is measured.
    /// </summary>
    public double CellPitch
        => GridGeometry.CellDip / (_contentScale > 0 && double.IsFinite(_contentScale) ? _contentScale : 1);

    /// <summary>[S-663] [S-12830] The slot the view hears: <paramref name="width"/> × <paramref name="height"/> of its own DIPs on this card's grid.</summary>
    private WidgetArea AreaOf(double width, double height)
        => new(width, height, CellPitch, XamlRoot?.RasterizationScale ?? 1) { Bare = Bare && !_apart };

    /// <summary>
    /// [S-2460] A step of the selection's resize as a block: the card shows <paramref name="rect"/>, nothing stored until the
    /// surface lands it ([S-15662]). [S-14502] Its view shows what that box holds: counts follow the card live; a resize
    /// stores the box alone, never a config.
    /// </summary>
    public void PreviewResize(FracRect rect) => LiveRect = rect;

    /// <summary>
    /// [S-2445] [S-14500] Where a grip's drag of (<paramref name="dxFrac"/>, <paramref name="dyFrac"/>) from
    /// <paramref name="start"/> puts this card: the moved edge on a whole cell of the grid, stopped at the sizing's Min and Max.
    /// The one step of a grip's resize (the pointer's, and a check's, [S-20898]).
    /// </summary>
    internal FracRect GripTo(FracRect start, ResizeHandle handle, double dxFrac, double dyFrac, ScreenMetrics metrics)
        => GridGeometry.Settle(GridGeometry.Resize(start, handle, dxFrac, dyFrac, metrics), metrics, handle, Limits);

    /// <summary>
    /// [S-850] Magnify the card's content — text, icons, padding — without touching its cell:
    /// the card stays exactly where it is and the same size, and the view lays out in the smaller
    /// (or larger) logical space the scale leaves it, so it discloses less (or more) per [S-663].
    /// <para>
    /// <paramref name="scale"/> is on the layout's basis (what the sizing and the grid's pitch count in); a display
    /// shows its layout at zoom 1 ([S-19602]), so the content is drawn at it.
    /// </para>
    /// </summary>
    public void ApplyContentScale(double scale)
    {
        var next = double.IsFinite(scale) && scale > 0 ? scale : 1.0;
        if (Math.Abs(next - _contentScale) < 0.0001)
        {
            return;
        }

        _contentScale = next;
        FitContent();
        ApplyViewCorners();
    }

    /// <summary>[S-2250] The radius of the layers inside the surface's clip as the last design set it (0: square).</summary>
    private double _insideRadius;

    /// <summary>
    /// [S-11883] A view whose fill reaches the card's edge takes the card's corners, in its own DIPs (the content is
    /// scaled by the content scale): [S-2250] the card's radius all round on a card whose four corners are round, square
    /// on a joined one, where the surface's clip rounds the fill at the corners the card keeps.
    /// </summary>
    private void ApplyViewCorners()
    {
        // The view is built (and attached) before the card's surface exists; the first design brings the corners then.
        if (_view is not IWidgetCorners corners || _surface is null)
        {
            return;
        }

        var s = _contentScale > 0 ? _contentScale : 1;
        corners.ApplyCorners(new CornerRadius(_insideRadius / s));
    }

    /// <summary>
    /// WinUI has no layout transform, so the content is laid out at the painted size divided by the
    /// scale and then render-scaled back up to fill it exactly.
    /// </summary>
    private void FitContent()
    {
        var scale = _contentScale;
        if (Math.Abs(scale - 1.0) < 0.0001)
        {
            _content.Width = double.NaN;
            _content.Height = double.NaN;
            _content.HorizontalAlignment = HorizontalAlignment.Stretch;
            _content.VerticalAlignment = VerticalAlignment.Stretch;
            _content.RenderTransform = null;
            return;
        }

        var width = _surface.ActualWidth;
        var height = _surface.ActualHeight;
        if (width <= 0 || height <= 0)
        {
            return; // not laid out yet; SizeChanged brings it back here
        }

        _content.HorizontalAlignment = HorizontalAlignment.Left;
        _content.VerticalAlignment = VerticalAlignment.Top;
        _content.Width = width / scale;
        _content.Height = height / scale;
        _content.RenderTransform = new ScaleTransform { ScaleX = scale, ScaleY = scale };

        // [S-2123] The glass's gradients run in the content's DIPs: drawn again at the new scale.
        if (Glass)
        {
            ApplyDesign();
        }
    }

    /// <summary>[S-1007] The intro's cover over the painted surface, while one plays; otherwise null.</summary>
    private FrameworkElement? _motionCover;

    /// <summary>
    /// [S-1007] Lay an intro's cover (the hacker tile) over the painted surface, under the edit
    /// markers, or take it away with null. Never hit-testable: the widget under it is
    /// live and takes clicks from the first frame ([S-1013]).
    /// </summary>
    public void SetMotionCover(FrameworkElement? cover)
    {
        if (_motionCover is not null)
        {
            Children.Remove(_motionCover);
        }

        _motionCover = cover;
        if (cover is null)
        {
            return;
        }

        cover.IsHitTestVisible = false;
        Children.Insert(_markers is not null && Children.IndexOf(_markers) is >= 0 and var marks ? marks : Children.Count, cover);
    }

    // -----------------------------------------------------------------------------------------
    // Input
    // -----------------------------------------------------------------------------------------

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!_host.EditMode)
        {
            LockedPress(
                e.GetCurrentPoint(ParentSurface()).Position,
                e.GetCurrentPoint(this).Properties.IsLeftButtonPressed,
                e.KeyModifiers != Windows.System.VirtualKeyModifiers.None);
            return;
        }

        _openArmed = false;
        _moveArmed = false;

        // [S-24996] While painting a press gives the style and does nothing else: no selection, no drag, no resize.
        if (_host.Painting && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            PaintPress();
            e.Handled = true;
            return;
        }

        // [S-1745] What the press starts.
        var handle = HitHandle(e.OriginalSource);
        var press = CardGestures.Press(
            editMode: true,
            leftButton: e.GetCurrentPoint(this).Properties.IsLeftButtonPressed,
            ctrl: IsKeyDown(Windows.System.VirtualKey.Control),
            onHandle: handle is not null);

        switch (press)
        {
            case CardPress.None:
                return;

            case CardPress.ToggleSelect:
                // [S-1580] Ctrl+click picks the widget in or out of the selection and does nothing else.
                _host.RequestToggleSelect(this);
                Focus(FocusState.Pointer);
                e.Handled = true;
                return;
        }

        EditPress(handle, e.GetCurrentPoint(ParentSurface()).Position, () => CapturePointer(e.Pointer));
        e.Handled = _dragging;
    }

    /// <summary>[S-24996] A left press while painting: the card takes the style, and the keyboard, so Esc ends it.</summary>
    internal void PaintPress()
    {
        _host.RequestPaint(this);
        Focus(FocusState.Pointer);
    }

    /// <summary>
    /// [S-1745] A plain left press in edit mode, on <paramref name="handle"/> or on the card (null), at <paramref name="at"/> (the
    /// surface's DIPs): the selection it makes and the drag it may become. <paramref name="take"/> takes the pointer for the card.
    /// </summary>
    private void EditPress(ResizeHandle? handle, Point at, Func<bool> take)
    {
        _activeHandle = handle;

        // [S-1593] A press on a widget already in a multi-selection keeps the selection, so the drag
        // that may follow carries all of it. A resize is about this one widget only. [S-23754] A press on a grip let go
        // where it went down is a click on the widget, as one on the card is.
        _narrowOnRelease = !_host.RequestPress(this, onHandle: _activeHandle is not null);

        Focus(FocusState.Pointer);
        _dragStartRect = LiveRect;
        _dragStartPoint = at;
        _moved = false;
        _dragging = take();

        // [S-25054] A press on a tab holds that tab, not the frame.
        _heldTab = _dragging && _activeHandle is null ? TabAt(at) : null;
        if (_dragging && _activeHandle is null && _heldTab is null)
        {
            _host.BeginMove(this);
        }
        else if (!_dragging)
        {
            // The press could not be held: no release will end it.
            _host.PressEnded(this);
        }
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(ParentSurface());
        if (RightDrag(point.Position, point.Properties.IsRightButtonPressed, () => TakePointer(e)))
        {
            e.Handled = true;
            return;
        }

        if (!_dragging && !LockedMove(point.Position, point.Properties.IsLeftButtonPressed, () => TakePointer(e)))
        {
            return;
        }

        if (Follow(point.Position) && _view is IDesktopIconView icon)
        {
            DragOut(e, icon);
        }

        e.Handled = true;
    }

    /// <summary>
    /// The held press's step to <paramref name="now"/> (the surface's DIPs): a resize or the move of what is selected. True
    /// when a desktop icon's move is to become the shell's drag from here on ([S-11878]).
    /// </summary>
    private bool Follow(Point now)
    {
        var metrics = _host.Metrics;
        if (!metrics.IsUsable)
        {
            return false;
        }

        var (dx, dy) = (now.X - _dragStartPoint.X, now.Y - _dragStartPoint.Y);
        _moved |= _host.EditMode ? CardGestures.MovesInEdit(dx, dy) : CardGestures.Travelled(dx, dy);
        if (_heldTab is { } tab)
        {
            if (_moved)
            {
                _host.DragTab(this, tab, _dragStartPoint, now);
            }

            return false;
        }

        // [S-19102] The pointer's travel as a change of place in the layout, through the one door.
        var (fromX, fromY) = GridGeometry.FractionAt(new DipPoint(_dragStartPoint.X, _dragStartPoint.Y), metrics);
        var (toX, toY) = GridGeometry.FractionAt(new DipPoint(now.X, now.Y), metrics);
        var (dxFrac, dyFrac) = (toX - fromX, toY - fromY);

        if (_activeHandle is { } handle)
        {
            // [S-2445] The moved edge stops at the sizing's Min and Max; [S-06] [S-14500] on every whole cell of the grid.
            LiveRect = GripTo(_dragStartRect, handle, dxFrac, dyFrac, metrics);
            _host.OnGeometryPreview(this);
        }
        else if (_moved)
        {
            // [S-1584] The host moves the whole selection as one block, this card included, on the grid.
            _host.PreviewMove(this, dxFrac, dyFrac);

            // [S-11878] A desktop icon's move that leaves the desktop (or reaches a drop target) is the shell's drag from here on.
            return !_host.EditMode && _view is IDesktopIconView && _host.DragsOut(this);
        }

        return false;
    }

    /// <summary>
    /// [S-11878] The move becomes the shell's drag of the icons: the cards go back where they were, the card
    /// lets the pointer go, and the icon starts the drag with this event's pointer, still pressed.
    /// </summary>
    private void DragOut(PointerRoutedEventArgs e, IDesktopIconView icon)
    {
        _host.CancelMove(this);
        _dragging = false;
        _activeHandle = null;
        _narrowOnRelease = false;
        ReleasePointerCapture(e.Pointer);
        _host.PressEnded(this);
        icon.DragOut(e.GetCurrentPoint(_view));
    }

    /// <summary>[S-20221] Escape while the move is held: everything back where it was, the pointer let go, and its release does nothing.</summary>
    internal void GiveUpMove()
    {
        if (_activeHandle is not null)
        {
            return;
        }

        // First: letting the pointer go is heard as the move's end, which lands it.
        _dragging = false;
        _narrowOnRelease = false;
        _host.CancelMove(this);
        ReleasePointerCaptures();
        _host.PressEnded(this);
    }

    /// <summary>[S-24581] The resize held is given up by the surface: the pointer is let go, and its release does nothing.</summary>
    internal void GiveUpSizing()
    {
        // First: letting the pointer go is heard as the resize's end, which lands it.
        _dragging = false;
        _activeHandle = null;
        _narrowOnRelease = false;
        ReleasePointerCaptures();
    }

    /// <summary>
    /// [S-2008] The pointer for the card's move: taken from every element inside that holds it (a button holds it from its
    /// press: the card's capture would fail and the press end as the button's click, a toggle flipped by a drag), then
    /// captured by the card. False when the card could not capture it.
    /// </summary>
    private bool TakePointer(PointerRoutedEventArgs e)
    {
        TakePointerFromInside(e);
        return CapturePointer(e.Pointer);
    }

    /// <summary>
    /// [S-2008] Release the pointer from every element between the one pressed and this card, so the card
    /// can capture it and the element (a button) forgets its press and does not click on the release.
    /// </summary>
    private void TakePointerFromInside(PointerRoutedEventArgs e)
    {
        for (var element = e.OriginalSource as DependencyObject; element is not null && !ReferenceEquals(element, this); element = VisualTreeHelper.GetParent(element))
        {
            if (element is UIElement inner && inner.PointerCaptures is { Count: > 0 })
            {
                inner.ReleasePointerCapture(e.Pointer);
            }
        }
    }

    private static bool IsKeyDown(Windows.System.VirtualKey key)
        => InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);

    private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (_rightDragging)
        {
            EndRightDrag(drop: true);
            ReleasePointerCapture(e.Pointer);
            e.Handled = true;
            return;
        }

        if (!_dragging)
        {
            return;
        }

        ReleasePointerCapture(e.Pointer);
        EndDrag();
        e.Handled = true;
    }

    private void OnPointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        EndRightDrag(drop: false);

        // Capture can be lost without a release (a display change, another window grabbing input).
        // Committing here rather than dropping the gesture avoids a widget stuck mid-drag.
        if (_dragging)
        {
            EndDrag();
        }
    }

    private void EndDrag()
    {
        var resizing = _activeHandle is not null;
        var tab = _heldTab;
        var narrow = _narrowOnRelease && !_moved;
        _heldTab = null;
        _dragging = false;
        _activeHandle = null;
        _narrowOnRelease = false;

        // Only a move may hand widgets to another display: a resize that happens to end with the
        // pointer over another screen is still a resize.
        // [S-15662] A resize lands where the card shows it: the surface lands its live rect.
        if (resizing)
        {
            _host.OnGeometryCommitted(this);
        }
        else if (tab is { } held)
        {
            narrow &= !EndTabPress(held);
        }
        else
        {
            _host.CommitMove(this);
        }

        // [S-1593] A click, not a drag, on a card of a multi-selection selects just that card; [S-23590] on the one selected flips its settings.
        if (narrow)
        {
            _host.RequestClick(this);
        }

        // [S-2343] Last: the selection is what it will be, and nothing moves under the pointer any more.
        _host.PressEnded(this);
    }

    /// <summary>
    /// [S-78] Fade the card while its drop would land on another display, so the screen it is
    /// leaving says so as clearly as the ghost on the screen it is going to.
    /// </summary>
    public void SetLeaving(bool leaving)
    {
        _leaving = leaving;
        ShowMoveOpacity();
    }

    /// <summary>
    /// [S-13046] While a move held by a desktop icon carries this icon: it stands where the block lands as the icon's ghost
    /// (the whole icon, faint), the picture under the pointer being the icon the hand holds.
    /// </summary>
    public void SetGhost(bool ghost)
    {
        _ghost = ghost;
        ShowMoveOpacity();
    }

    /// <summary>[S-20220] While a move carries it over a fence that would not show it there (a row it scrolls to): not drawn, still the move's.</summary>
    public void SetTucked(bool tucked)
    {
        _tucked = tucked;
        ShowMoveOpacity();
    }

    private bool _tucked;

    /// <summary>[S-78] [S-13046] Faded going to another display, a ghost where it lands, else whole; [S-20220] nothing where the fence would not show it; [S-25019] less of it while it is faded.</summary>
    private void ShowMoveOpacity()
        => Opacity = _tucked ? 0 : (_leaving ? 0.35 : _ghost ? SelectionLook.Landing : 1.0) * (_hidden && (_host.EditMode || _editLook) ? _editStrength : 1.0) * _seen;

    /// <summary>[S-23581] The rect the card had as the pointer took it.</summary>
    internal FracRect GestureStart => _dragStartRect;

    /// <summary>[S-13046] Where the pointer pressed the card, in its parent's (the surface's widget layer's) DIPs.</summary>
    internal Point PressPoint => _dragStartPoint;

    private ResizeHandle? HitHandle(object? source)
        => source is FrameworkElement { Tag: ResizeHandle handle } ? handle : null;

    private UIElement ParentSurface() => Parent as UIElement ?? this;

    /// <summary>
    /// [S-2000] A click the view's own buttons, rows, links and controls did not take opens what the
    /// widget is about, at once ([S-2001]: the view says what, <see cref="IWidgetOpens"/>). The press
    /// must have reached the card unhandled too: a control that takes the press but not the tap
    /// keeps its click. Outside edit mode only; in edit mode the press selected.
    /// </summary>
    private void OnTapped(object sender, TappedRoutedEventArgs e)
    {
        var armed = _openArmed;
        _openArmed = false;

        if (armed && RunMessage())
        {
            e.Handled = true;
            return;
        }

        // [S-20520] The room under the item of a taller card opens nothing; a card showing its Set up opens nothing either ([S-1862]).
        if (!armed || ShowsSetup || _view is not IWidgetOpens opens || !CardItem.Holds(_view, e.GetPosition(_view)))
        {
            return;
        }

        try
        {
            if (opens.Opens is not { } target)
            {
                return;
            }

            e.Handled = true;
            var outcome = _widgetHost.Launcher.OpenCard(target);
            if (outcome != LaunchOutcome.Opened)
            {
                Log.Warn(Scope, $"{Model.Kind}: a click opened nothing ({outcome})");
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"{Model.Kind} threw saying what a click opens", ex);
        }
    }

    /// <summary>
    /// [S-1743] [S-14321] The card's menu, Windows 11 style, opened where the right-click was through the surface, as the
    /// desktop's own menus (<see cref="IWidgetCardHost.OpenCardMenu"/>). Which commands apply is
    /// <see cref="ShellMenus.ForCard"/>'s; <see cref="CardMenu"/> only words them and wires them up.
    /// </summary>
    private void OnRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        try
        {
            RightClick(e.GetPosition(this));
            e.Handled = true;
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "could not open the widget context menu", ex);
        }
    }

    /// <summary>[S-1592] [S-14321] A right-click at <paramref name="at"/> (the card's DIPs): what it selects, and the card's menu.</summary>
    internal void RightClick(Point at)
    {
        // [S-1592] In edit mode a right-click on a selected card keeps the selection: the commands act on all of it. On
        // any other card it selects just that one first. [S-14321] Outside edit mode the surface puts it in the desktop's
        // one selection, as a right-click on an icon.
        if (_host.EditMode && !_host.IsSelected(this))
        {
            // ignore: whether it changed; the menu acts on what is selected now
            _ = _host.RequestPress(this, onHandle: false);

            // [S-2343] A right-click holds nothing: the press ends here, or the selection's page
            // would stay held shut until some later press let go.
            _host.PressEnded(this);
        }

        if (!_host.OpenCardMenu(this, at))
        {
            Log.Debug(Scope, $"{Model.Kind}: no card menu here");
        }
    }

    /// <summary>
    /// [S-1743] [S-14321] The card menu's entries, read when it opens at <paramref name="at"/> (surface DIPs: where what the
    /// desktop's lines bring lands, outside edit mode).
    /// </summary>
    internal List<ItemMenuEntry> CardMenu(Point at)
    {
        // The view's own commands (pause a camera, clear a history), read fresh each time so their text can follow the state
        // they toggle. [S-1746] None of them changes how the widget looks: that is its settings' job.
        var actions = OwnActions;
        var cards = _host.LayoutForCards;
        var facts = new CardMenuFacts(
            EditMode: _host.EditMode,
            CanBringToFront: cards?.CanBringToFront(Model.Id) == true,
            CanSendToBack: cards?.CanSendToBack(Model.Id) == true,
            // Outside edit mode the menu acts on the widget clicked: no selection holds it ([S-12953]).
            SelectionCount: _host.EditMode ? _host.SelectionCount : 1,
            CanPaste: _host.CanPaste,
            CanRefresh: actions.Any(action => action.Quick == QuickCommand.Refresh),
            CanRename: actions.Any(action => action.Quick == QuickCommand.Rename),
            HoldsStyle: _host.HoldsStyle,
            SelectedIcons: _host.EditMode ? _host.SelectedIcons : 0,
            SelectedFences: _host.EditMode ? _host.SelectedFences : 0);

        var entries = new List<ItemMenuEntry>();
        foreach (var item in ShellMenus.ForCard(facts))
        {
            switch (item.Command)
            {
                case ShellCommand.Refresh or ShellCommand.Rename:
                    entries.Add(OwnInBar(actions, item));
                    break;

                case ShellCommand.WidgetActions:
                    entries.AddRange(actions
                        .Where(action => action.Quick is not (QuickCommand.Refresh or QuickCommand.Rename))
                        .Select(action => new ItemMenuEntry(
                            action.Glyph, action.Text, action.Invoke, Danger: action.Section == MenuSection.Remove, Quick: action.Quick, Section: action.Section)));
                    break;

                case ShellCommand.DesktopMenu:
                    if (_host.DesktopLines(this, at) is { Count: > 0 } desktop)
                    {
                        entries.Add(new ItemMenuEntry(Glyphs.Display, Str.Shell_Card_Desktop.Text(), null, Children: desktop, Section: item.Section));
                    }

                    break;

                case ShellCommand.CreateFence:
                    entries.Add(new ItemMenuEntry(Glyphs.Group, Str.Desktop_Fence_FromSelection.Text(), () => _host.RequestFence(this, at), Section: item.Section));
                    break;

                case ShellCommand.CombineFences:
                    entries.Add(new ItemMenuEntry(Glyphs.Group, Str.Desktop_Fence_CombineTabs.Text(), () => _host.RequestCombine(this), Section: item.Section));
                    break;

                default:
                    entries.Add(CardEntry(item, facts.SelectionCount));
                    break;
            }
        }

        return entries;
    }

    /// <summary>The view's own commands now; none while it is not running (its Set up shows).</summary>
    private IReadOnlyList<WidgetAction> OwnActions => _running && _view is IWidgetContextActions { ContextActions: { } own } ? own : [];

    /// <summary>[S-23692] The widget's Refresh or Rename in the bar, its own words the tooltip; greyed where it has none ([S-15830], [S-23420]).</summary>
    private ItemMenuEntry OwnInBar(IReadOnlyList<WidgetAction> actions, ShellMenuItem item)
    {
        var action = actions.FirstOrDefault(a => a.Quick == item.Quick);
        var text = item.Enabled ? action.Text : (item.Command == ShellCommand.Rename ? Str.Common_Rename : Str.Common_Refresh).Text();
        return new ItemMenuEntry(null, text, item.Command == ShellCommand.Refresh ? RequestRefresh : action.Invoke ?? (static () => { }), Disabled: !item.Enabled, Quick: item.Quick);
    }

    /// <summary>[S-23693] What the menu of an item in this widget has at its bar's end: the widget's Refresh, where it has one, and its settings.</summary>
    IReadOnlyList<ItemMenuEntry> IMenuHome.MenuBar =>
    [
        .. OwnActions.Where(a => a.Quick == QuickCommand.Refresh).Take(1).Select(a => new ItemMenuEntry(null, a.Text, RequestRefresh, Quick: a.Quick)),
        CardEntry(new ShellMenuItem(ShellCommand.WidgetSettings), 1),
    ];

    /// <summary>One of the card's own commands, worded and wired.</summary>
    private ItemMenuEntry CardEntry(ShellMenuItem item, int count)
    {
        // [S-1592] One widget reads "Copy"; a selection reads "Copy 3 widgets", one sentence per
        // language rather than a verb with a count glued on.
        string Verb(Str one, Str many) => count > 1 ? many.Plural(count) : one.Text();

        // [S-1753] Shortcuts are chords; the menu writes them as Windows does ("Strg+C" in German).
        var disabled = !item.Enabled;
        return item.Command switch
        {
            ShellCommand.Cut => new(Glyphs.Cut, Verb(Str.CtxMenu_Cut, Str.Shell_Card_CutMany), () => _host.RequestCut(this), Quick: item.Quick, Word: Str.CtxMenu_Cut.Text(), Shortcut: KeyChord.Ctrl(ChordKey.X)),
            ShellCommand.Copy => new(Glyphs.Copy, Verb(Str.CtxMenu_Copy, Str.Shell_Card_CopyMany), () => _host.RequestCopy(this), Quick: item.Quick, Word: Str.CtxMenu_Copy.Text(), Shortcut: KeyChord.Ctrl(ChordKey.C)),
            ShellCommand.Paste => new(Glyphs.Paste, Str.CtxMenu_Paste.Text(), _host.RequestPaste, Disabled: disabled, Quick: item.Quick, Shortcut: KeyChord.Ctrl(ChordKey.V)),
            ShellCommand.Delete => new(Glyphs.Delete, Verb(Str.Common_Delete, Str.Shell_Card_DeleteMany), () => _host.RequestDelete(this), Danger: true, Quick: item.Quick, Word: Str.Common_Delete.Text(), Shortcut: KeyChord.Plain(ChordKey.Delete)),
            ShellCommand.BringToFront => new(Glyphs.MoveUp, Str.Shell_Card_BringToFront.Text(), () => _host.RequestZOrder(this, front: true), Disabled: disabled, Section: item.Section),
            ShellCommand.SendToBack => new(Glyphs.MoveDown, Str.Shell_Card_SendToBack.Text(), () => _host.RequestZOrder(this, front: false), Disabled: disabled, Section: item.Section),
            ShellCommand.CopyStyle => new(Glyphs.Personalize, Str.PaintStyle_Copy.Text(), _host.RequestCopyStyle, Disabled: disabled, Section: item.Section, Shortcut: KeyChord.CtrlShift(ChordKey.C)),
            ShellCommand.PasteStyle => new(Glyphs.Paste, Str.PaintStyle_Paste.Text(), _host.RequestPasteStyle, Disabled: disabled, Section: item.Section, Shortcut: KeyChord.CtrlShift(ChordKey.V)),
            // [S-15832] Its page, edit mode entered for it.
            ShellCommand.WidgetSettings => new(Glyphs.Settings, Str.Shell_Card_WidgetSettings.Text(), () => _host.RequestSettings(this), Quick: item.Quick),
            ShellCommand.AddWidget => new(Glyphs.Apps, Str.Shell_Toolbar_AddWidget.Text(), _host.RequestAddWidget, Section: item.Section),
            // [S-65] [S-23970] [S-24410] One line: Edit mode under its pencil, and Done under a check in edit mode.
            ShellCommand.ToggleEditMode when _host.EditMode => new(Glyphs.Done, Str.Common_Done.Text(), () => _host.RequestEditMode(false), Section: item.Section),
            ShellCommand.ToggleEditMode => new(Glyphs.Edit, Str.Shell_Menu_EditMode.Text(), () => _host.RequestEditMode(true), Section: item.Section),
            _ => ItemMenuEntry.Separator,
        };
    }

    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// A resize grip.
    /// <para>
    /// A subclass only because <c>UIElement.ProtectedCursor</c> is protected: a resize handle whose
    /// pointer does not change shape reads as decoration rather than something you can grab, and
    /// the shape is the whole affordance. It derives from <see cref="Grid"/> rather than
    /// <c>Rectangle</c> because WinUI seals its shape primitives.
    /// </para>
    /// </summary>
    private sealed partial class ResizeHandleDot : Grid
    {
        private InputSystemCursorShape? _shape;

        /// <summary>
        /// [S-2363] The pointer's shape over the grip, a cursor made only when it changes: every layout of the surface asks
        /// each grip again (eight a card), and making a cursor each time was a third of a state change's cost.
        /// </summary>
        public void SetCursorShape(InputSystemCursorShape shape)
        {
            if (_shape == shape)
            {
                return;
            }

            _shape = shape;
            ProtectedCursor = InputSystemCursor.Create(shape);
        }
    }


    // ---- the keyboard lease ([S-800]) --------------------------------------------------------------

    /// <summary>[S-800] Whether a click here takes the keyboard: the view navigates with keys, and this is a real desktop card.</summary>
    public bool TakesKeys => _running && _view is IWidgetKeys { WantsKeys: true } && !_host.IsPreview;

    /// <summary>
    /// [S-803] Hand the view a key from the lease. A view that throws is logged, not rethrown: the key
    /// arrives from the surface's input handler, and one widget's bug must not take the surface down.
    /// </summary>
    public bool SendKey(WidgetKey key)
    {
        if (!_running || _view is not IWidgetKeys keys)
        {
            return false;
        }

        try
        {
            // [S-23824] F5 (and Ctrl+R) in a widget that has a Refresh is the menu's.
            if (key == WidgetKey.Refresh && OwnRefresh(asked: true) is not null)
            {
                RequestRefresh();
                return true;
            }

            return keys.HandleKey(key);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"{Model.Kind} threw handling {key}", ex);
            return false;
        }
    }

    /// <summary>[S-1997] Hand the view a typed character from the lease (type-ahead), guarded like <see cref="SendKey"/>.</summary>
    public bool SendText(char character)
    {
        if (!_running || _view is not IWidgetKeys keys)
        {
            return false;
        }

        try
        {
            return keys.HandleText(character);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"{Model.Kind} threw handling typed text", ex);
            return false;
        }
    }

    private void OnLeasePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var pressed = e.GetCurrentPoint(this).Properties;
        LeasePress(e.OriginalSource, e.GetCurrentPoint(ParentSurface()).Position, pressed.IsLeftButtonPressed, pressed.IsRightButtonPressed, e.Handled);
    }

    // ---- IWidgetSurface ------------------------------------------------------------------------

    /// <inheritdoc />
    void IWidgetSurface.RequestSave()
    {
        // [S-1862] A view that changed its own config (a shortcut dropped on it) may now be set up.
        ApplySetup();
        _host.RequestSaveConfig();
    }

    /// <inheritdoc />
    void IWidgetSurface.RequestTextInput(bool wanted) => _host.RequestTextInput(this, wanted);

    WidgetConfig? IWidgetSurface.Stored => Model.Config;

    bool IWidgetSurface.IsPreview => _host.IsPreview;

    bool IWidgetSurface.ReadsLive => _host.ReadsLive;

    bool IWidgetSurface.EditMode => _host.EditMode;

    string? IWidgetSurface.WidgetId => _host.IsPreview ? null : Model.Id;

    Themia.Core.Links.LinkBoard? IWidgetSurface.Links => _host.Links;

    /// <summary>
    /// [S-11962] [S-11963] The card lit as one item (a drive's card under the pointer): one layer over the card's material and under the view, the item's box ([S-20520]: the whole content area
    /// where the card is no taller) edge to edge,
    /// clipped to the card's corners by the surface, so the band is the card and never the view's box (which stops
    /// at the inset the card gives its top). Not in edit mode, where the view takes no pointer ([S-1751]).
    /// </summary>
    void IWidgetSurface.LightCard(ItemState state)
    {
        _linkState = state;
        PaintLinkFill();
    }

    private readonly Border _linkFill = new() { IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    private ItemState _linkState = ItemState.Rest;

    private void PaintLinkFill()
    {
        var lit = _linkState != ItemState.Rest && !_host.EditMode;
        if (lit)
        {
            ItemFill.Paint(_linkFill, ItemRole.Row, _linkState);

            // [S-20520] WR-13: the item's box alone, where the card is taller than its item.
            var foot = CardItem.Foot(_view, _surface);
            _linkFill.Height = foot ?? double.NaN;
            _linkFill.VerticalAlignment = foot is null ? VerticalAlignment.Stretch : VerticalAlignment.Top;
        }

        _linkFill.Visibility = lit ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <inheritdoc />
    void IWidgetSurface.RollUp(bool rolledUp) => _host.RollUp(this, rolledUp);

    /// <inheritdoc />
    void IWidgetSurface.Peek(bool open) => _host.Peek(this, open);

    /// <inheritdoc />
    void IWidgetSurface.RequestSetup() => _host.RequestSetup(this);

    /// <inheritdoc />
    void IWidgetSurface.SetHidden(bool hidden)
    {
        if (_hidden == hidden)
        {
            return;
        }

        _hidden = hidden;
        ApplyHidden();
        ApplyDesign();
        _host.OnCardFrameChanged(this);
    }
}
