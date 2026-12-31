using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell.Motion;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Windows.System;
using G = Themia.Sdk.Kit.ShellMetrics.WidgetGallery;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>[S-14916] What the gallery asks of its surface.</summary>
/// <param name="Drag">Widgets of the screen shown (<c>screen</c>, the one layout of a view of new widgets on their cells) picked up at a point of the surface (DIPs), held by the pointer's button or (<c>false</c>) clicked or taken by Enter, the next click placing them: the placement starts.</param>
/// <param name="TakeKeys">[S-16557] The keyboard taken out of the search box back to the surface (a press on the cards): the arrows, Enter and Escape are the gallery's again.</param>
internal sealed record WidgetGalleryCommands(Action<Arrangement, IReadOnlyList<string>, Point, bool> Drag, Action TakeKeys)
{
    /// <summary>[S-13018] Enter's pick put where the gallery was opened for (a lassoed area) at once; false: it is placed as a drag is.</summary>
    public Func<Arrangement, IReadOnlyList<string>, bool>? PlaceHere { get; init; }

    /// <summary>[S-23460] The icon gallery's page, built as it is shown; null: it is the widget gallery.</summary>
    public Func<IconPageView>? Icons { get; init; }

    /// <summary>[S-24430] The icon layout of the view the gallery is open over: what the icons' switch starts on.</summary>
    public Func<DesktopIconLayout>? DeskLayout { get; init; }
}

/// <summary>
/// [S-14910]..[S-14917] [S-16400]..[S-16410] The widget gallery (owner, 2026-11-21: "on the independent page it should
/// bascially be a dashboard that you show with the widgets already arranged / shown like it would be on a themia view ...
/// when you want to place a widget you basically just drag it onto the desktop from that preview"; 2026-11-23: "the
/// different categories should be moved to the top as tabs. there should not be a header like Time anymore over the grid";
/// "when you click on a widget it should show the other styles of the widget around it and should also show the
/// description of it somewhere ... like a widget"; "it should be like a little browsing experience"). A window flush under
/// the display's edit bar (<see cref="WidgetGallery.Frame"/>): the categories' tabs and the search box over a well, the
/// display's blurred wallpaper dimmed with the display's own grid on it, in which the category (or what the search finds)
/// stands as a bento of real cards on their samples (<see cref="SampleWorld"/>, <see cref="SampleCards"/>;
/// <see cref="WidgetGallery.Lay"/>), every card on the display's cells: a cell of the gallery is a cell of the desktop, its
/// name a small title over it ([S-16721]). The edit mode's selection rules pick (a press, Ctrl or Shift, the lasso; a
/// group is picked whole), the arrows move the pick. [S-24140] A click on a card, Enter or a drag hands the pick to the surface
/// (<see cref="WidgetGalleryCommands.Drag"/>), which starts the one placement session; while it is aimed the gallery
/// steps aside and the cards picked up follow the ghost (<see cref="Follow"/>) from exactly where they stood.
/// [S-23460] The icon gallery is this window too: a page of desktop icons (<see cref="IconPageView"/>) in the well, no tabs.
/// </summary>
internal sealed partial class WidgetGalleryView : Grid, IDisposable
{
    private const string Scope = "widget-gallery";

    /// <summary>The view id of a screen's widgets: never a view of the state.</summary>
    internal const string ScreenViewId = "widget-gallery";

    private readonly WidgetGalleryCommands _commands;
    private Backdrop? _backdrop;
    private readonly AddPage _page;
    private readonly IReadOnlyList<GalleryCategory> _categories;
    private readonly Services.Ticker _ticker;
    private readonly SampleWorld _samples;
    private readonly HashSet<string> _selected = new(StringComparer.Ordinal);
    private readonly WidgetSelection _selection = new();

    private readonly Canvas _stage = UiLanguage.KeepLeftToRight(new Canvas());
    private readonly Grid _ground = new();
    private readonly Canvas _wallpaper = new() { IsHitTestVisible = false };

    /// <summary>[S-24300] What <see cref="_wallpaper"/> shows.</summary>
    private IReadOnlyList<WallpaperStrip> _strips = [];
    private readonly Border _sheet = new() { IsHitTestVisible = false };
    private readonly SnapGridOverlay _grid = new() { IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    private readonly Canvas _cardLayer = new() { IsHitTestVisible = false };
    private readonly EditMarkerLayer _marks = new();
    private readonly Canvas _markPlates = new() { IsHitTestVisible = false };
    private readonly Canvas _input = new() { Background = Fluent.Clear() };
    /// <summary>
    /// [S-16747] The lasso, in the SDK's one look as the desktop's (<see cref="SelectionChrome.PaintBand"/>), over the cards,
    /// held to the well (its box cut to the well's, never clipped by a geometry in another element's space).
    /// </summary>
    private readonly Border _band = new() { IsHitTestVisible = false, Visibility = Visibility.Collapsed };

    /// <summary>
    /// [S-14911] [S-16558] The window: Windows' sheet, its rim and its lift, under everything of the gallery, hung from the
    /// gallery's button by a beak as every flyout of the bar is (one outline, <see cref="PageFlyout.Outline"/>).
    /// </summary>
    private readonly Grid _window = new();

    private readonly Microsoft.UI.Xaml.Shapes.Path _windowGround = new() { IsHitTestVisible = true };

    private readonly Microsoft.UI.Xaml.Shapes.Path _windowRim = new() { IsHitTestVisible = false };

    /// <summary>[S-16401] [S-16402] The head: the categories' tabs, the search box at its end.</summary>
    private readonly Grid _head = new();

    /// <summary>
    /// [S-23950] The tabs, as wide as they are and never as wide as their line: the search and the hint are given what the tabs leave
    /// (<see cref="ShareHead"/>), and a strip stretched over what those two leave asked for the next share by it, without end.
    /// </summary>
    private readonly StackPanel _tabs = new() { Orientation = Orientation.Horizontal, Spacing = P.TabGap, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly SearchBox _search;

    /// <summary>[S-16566] The tabs' line, scrolled across only when the tabs alone do not fit.</summary>
    private ScrollViewer? _tabScroll;

    /// <summary>[S-16560] The hint beside the search: drag a widget to add it.</summary>
    private readonly TextBlock _hint = Fluent.Text(FamilyType.Caption, "TextFillColorSecondaryBrush");

    /// <summary>[S-16566] The hint's look, apart: what the whole and the short hint measure.</summary>
    private readonly TextBlock _hintMeasure = Fluent.Text(FamilyType.Caption, "TextFillColorSecondaryBrush");

    /// <summary>[S-16402] The words the bento shows the finds of (empty: a category).</summary>
    private string _searched = string.Empty;

    /// <summary>[S-16557] A search asked for and not yet run: typing coalesces into one search after the keys.</summary>
    private bool _searchQueued;

    /// <summary>[S-16563] The desktop's own wallpaper being read for the well.</summary>
    private CancellationTokenSource? _wallpaperLoad;

    /// <summary>[S-14911] The well's rounded box: the ground the cards stand on is clipped to it.</summary>
    private readonly Border _wellBox = new();

    /// <summary>[S-14911] The well's rim, over the cards.</summary>
    private readonly Border _wellRim = new() { IsHitTestVisible = false };

    /// <summary>[S-14913] The well's scroll bar: shown while the sheet is taller than the well.</summary>
    private readonly Microsoft.UI.Xaml.Controls.Primitives.ScrollBar _scrollBar = new()
    {
        Orientation = Orientation.Vertical,
        IndicatorMode = Microsoft.UI.Xaml.Controls.Primitives.ScrollingIndicatorMode.MouseIndicator,
        Visibility = Visibility.Collapsed,
    };

    /// <summary>[S-17161] The well's scroll bar across, at its foot: shown while the sheet is wider than the well.</summary>
    private readonly Microsoft.UI.Xaml.Controls.Primitives.ScrollBar _scrollBarX = new()
    {
        Orientation = Orientation.Horizontal,
        IndicatorMode = Microsoft.UI.Xaml.Controls.Primitives.ScrollingIndicatorMode.MouseIndicator,
        Visibility = Visibility.Collapsed,
    };

    private readonly List<WidgetCard> _cards = [];

    /// <summary>[S-16721] [S-16725] The titles and headings of the sheet shown, each on its box of the sheet.</summary>
    private readonly List<(FrameworkElement Label, CellBox Box)> _labels = [];

    /// <summary>[S-23460] The icon gallery's page and the room it stands in.</summary>
    private readonly ScrollViewer _iconRoom = new()
    {
        HorizontalScrollMode = ScrollMode.Disabled,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        Visibility = Visibility.Collapsed,
    };

    private IconPageView? _iconPage;
    private readonly Host _host;

    private ScreenMetrics _metrics;
    private double _raster = 1;
    private double _contentScale = 1;
    private DipRect _work;
    private GalleryFrame? _frame;

    /// <summary>[S-14912] The cards' room in the well, whole cells of the display's grid.</summary>
    private CellBox _view;

    /// <summary>[S-14913] The category chosen (its place in <see cref="_categories"/>).</summary>
    private int _at;

    /// <summary>[S-16402] What the bento shows: the category chosen, or what the search finds.</summary>
    private GalleryCategory? _base;

    private GallerySheet? _laid;
    private int _scroll;

    /// <summary>[S-17161] How far the sheet is scrolled across, in columns of cells (a curated tab wider than the well).</summary>
    private int _scrollX;
    private Arrangement _screen = Empty();

    /// <summary>[S-16407] The tile the keys stand on (the pick's), or null.</summary>
    private int? _cursor;

    /// <summary>[S-14912] Each widget of the sheet shown: the tile it belongs to and its box on the sheet (cells from its corner).</summary>
    private readonly Dictionary<string, (int Tile, CellBox Box)> _placed = new(StringComparer.Ordinal);

    /// <summary>A press on the cards' room: where (surface DIPs), on which card (null: empty room), and how.</summary>
    private (Point At, string? Card, bool Kept, bool Extending, List<string> Base)? _press;
    private bool _banding;
    private List<WidgetCard>? _following;
    private bool _disposed;

    public WidgetGalleryView(WidgetGalleryCommands commands, Backdrop? backdrop, DesignState design, AddPage page)
    {
        _commands = commands ?? throw new ArgumentNullException(nameof(commands));
        _page = page ?? throw new ArgumentNullException(nameof(page));
        _categories = WidgetGallery.Of(page);
        ArgumentNullException.ThrowIfNull(design);
        _backdrop = backdrop;
        _search = new SearchBox((ForIcons ? Str.IconGallery_Search : Str.Shell_Picker_Search).Text()) { Width = G.Search, VerticalAlignment = VerticalAlignment.Center };
        var dispatcher = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread() ?? throw new InvalidOperationException("the gallery is built on the UI thread");

        // [S-22452] Its cards are samples: they stand at the sample moment however long the page is open.
        _ticker = new Services.Ticker(dispatcher) { Still = true };
        _samples = new SampleWorld(_ticker, dispatcher);
        _host = new Host(_ticker, this) { Design = design, Samples = _samples, Selected = _selected };

        // [S-14911] The window: the edit bar's own ground with its rim, lifted off the desktop as a flyout is. A press
        // on it is the gallery's: it never reaches the desktop under it.
        _windowGround.Fill = ShellBrush.Of(ShellRole.CardBase);
        _windowRim.Stroke = Family.Brush(ColourRole.Accent);
        _windowRim.StrokeThickness = FamilyShape.Stroke;
        _window.Children.Add(_windowGround);
        _window.Children.Add(_windowRim);
        _window.Shadow = new ThemeShadow();
        _window.Translation = new System.Numerics.Vector3(0, 0, (float)ShellMetrics.Shadow.Elevation);
        _window.PointerPressed += (_, e) => e.Handled = true;

        _sheet.Background = ShellBrush.Of(ShellRole.CardBase);
        _ground.Children.Add(_wallpaper);
        _ground.Children.Add(_sheet);
        _ground.Background = ShellBrush.Of(ShellRole.CardBase);
        _wellBox.CornerRadius = new CornerRadius(ShellMetrics.OverlayRadius);
        _wellBox.Child = _ground;
        _wellRim.CornerRadius = new CornerRadius(ShellMetrics.OverlayRadius);
        _wellRim.BorderBrush = ShellBrush.Of(ShellRole.CardStroke);
        _wellRim.BorderThickness = new Thickness(FamilyShape.Hairline);

        SelectionChrome.PaintBand(_band);
        foreach (var plate in new[] { _marks.Halos, _marks.Inks, _marks.Lifts, _marks.Overhangs })
        {
            _markPlates.Children.Add(plate);
        }

        // [S-16401] Every category a tab of the one tab component, in a line at the top; a line wider than the window scrolls.
        foreach (var category in _categories)
        {
            var id = category.Id;
            _tabs.Children.Add(new PageTabButton(id.ToString(), category.Title.Text(), () => ShowCategory(id)));
        }

        AutomationProperties.SetName(_tabs, Str.WidgetGallery_Categories.Text());
        var tabScroll = _tabScroll = new ScrollViewer
        {
            Content = _tabs,
            HorizontalScrollMode = ScrollMode.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollMode = ScrollMode.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalAlignment = VerticalAlignment.Center,
        };

        // [S-16557] The search at the line's end, always open (owner, 2026-11-23: "the search on the topright should always be
        // expanded"); what is typed is looked for in every widget and group, once the keys typed so far are handled.
        _search.Typed += text =>
        {
            // [S-16409] Words the box raises again (its template taking them up) are no new search.
            if (!string.Equals(text, _searched, StringComparison.Ordinal))
            {
                QueueSearch();
            }
        };
        _search.Margin = new Thickness(G.Pad, 0, 0, 0);

        // [S-16560] The hint before it (owner: "there should be a hint on the topright somewhere that says drag widget to add").
        _hint.Text = Hint.Text();
        _hint.VerticalAlignment = VerticalAlignment.Center;
        _hint.TextWrapping = TextWrapping.NoWrap;
        _head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        // [S-23470] Cards or Transparent, before the search; [S-24040] the icons' layout in the icon gallery.
        _switch = ForIcons ? PictureSwitch.IconLayouts(ShowIconsIn) : PictureSwitch.Grounds(ShowOn);
        _switch.Margin = new Thickness(G.Pad, 0, 0, 0);
        SyncSwitch();

        // [S-23460] The icon gallery has no tabs: its hint stands where they would.
        SetColumn(_hint, ForIcons ? 0 : 1);
        _hint.Margin = new Thickness(ForIcons ? Fluent.Space1 : G.Pad, 0, 0, 0);
        SetColumn(_switch, 2);
        SetColumn(_search, 3);
        _tabs.SizeChanged += (_, _) => ShareHead();
        _head.Children.Add(tabScroll);
        _head.Children.Add(_hint);
        _head.Children.Add(_switch);
        _head.Children.Add(_search);
        UiLanguage.ApplyFlow(_head);

        _scrollBar.ValueChanged += (_, e) =>
        {
            // Its own range being set (a sheet shown) is no scroll of the user's.
            if (!_settingBar)
            {
                ScrollTo((int)Math.Round(e.NewValue));
            }
        };
        _scrollBarX.ValueChanged += (_, e) =>
        {
            if (!_settingBar)
            {
                ScrollAcross((int)Math.Round(e.NewValue));
            }
        };

        _stage.Children.Add(_window);
        _stage.Children.Add(_head);
        _stage.Children.Add(_wellBox);
        _stage.Children.Add(_grid);
        _stage.Children.Add(_cardLayer);
        _stage.Children.Add(_markPlates);
        _stage.Children.Add(_input);
        _stage.Children.Add(_iconRoom);
        _stage.Children.Add(_band);
        _stage.Children.Add(_wellRim);
        _stage.Children.Add(_scrollBar);
        _stage.Children.Add(_scrollBarX);
        Children.Add(_stage);

        _input.PointerPressed += OnPressed;
        _input.PointerMoved += OnMoved;
        _input.PointerReleased += OnReleased;
        _input.PointerCaptureLost += (_, _) =>
        {
            EndPress();
#if GALLERY_EDITOR
            EditLost();
#endif
        };
        _input.PointerWheelChanged += OnWheel;
        if (_backdrop is not null)
        {
            _backdrop.Changed += OnBackdrop;
        }

        AutomationProperties.SetName(this, (ForIcons ? Str.IconGallery_Add : Str.WidgetGallery_Entry).Text());
#if GALLERY_EDITOR
        BuildEditor();
#endif
    }

    /// <summary>The categories, in the tabs' order.</summary>
    internal IReadOnlyList<GalleryCategory> Categories => _categories;

    /// <summary>The category chosen.</summary>
    internal GalleryCategory Category => _categories[Math.Clamp(_at, 0, Math.Max(0, _categories.Count - 1))];

    /// <summary>[S-14912] The sheet shown: its tiles.</summary>
    internal GallerySheet? Sheet => _laid;

    /// <summary>[S-23460] Whether this is the icon gallery: a page of icons in place of the bento.</summary>
    internal bool ForIcons => _commands.Icons is not null;

    /// <summary>[S-23460] The page of icons shown; null in the widget gallery.</summary>
    internal IconPageView? IconPage => _iconPage;

    /// <summary>[S-23460] The room the page of icons stands in (surface DIPs); null while none is shown.</summary>
    internal DipRect? IconRoom => _iconPage is not null && _frame is { } frame ? frame.Well : null;

    /// <summary>[S-16560] What the head says to do, whole and short.</summary>
    private Str Hint => ForIcons ? Str.IconGallery_Hint : Str.WidgetGallery_Hint;

    private Str HintShort => ForIcons ? Str.IconGallery_HintShort : Str.WidgetGallery_HintShort;

    /// <summary>[S-16402] Whether what the search finds is shown in place of a category.</summary>
    internal bool Searching => AddPage.Searching(_search.Text);

    /// <summary>[S-14911] The window's parts on the display, and the cards' room in the well.</summary>
    internal GalleryFrame? Frame => _frame;

    /// <summary>[S-14913] How far the sheet shown is scrolled, and how far it scrolls, in rows of cells.</summary>
    internal int Scrolled => _scroll;

    internal int MostScroll => _laid is { } sheet ? WidgetGallery.MaxScroll(sheet.Rows, _view.H) : 0;

    /// <summary>[S-17161] How far the sheet is scrolled across, for a check.</summary>
    internal int ScrolledAcross => _scrollX;

    /// <summary>[S-17161] How far the sheet shown scrolls across: its width past the view's (a curated tab's columns wider than the well).</summary>
    internal int MostScrollAcross => _laid is { Cols: > 0 } sheet ? WidgetGallery.MaxScroll(sheet.Cols, _view.W) : 0;

    /// <summary>The widgets of the sheet shown, on the cells they stand on now: what a drag picks up.</summary>
    internal Arrangement Screen => _screen;

    /// <summary>[S-14912] The widgets of the piece <paramref name="id"/> belongs to: itself, or its ready-made group's every widget.</summary>
    internal IReadOnlyList<string> PieceOf(string id) => [.. Mates(id)];

    /// <summary>The piece a widget of the sheet shown belongs to.</summary>
    internal GalleryPiece? PieceAt(string id) => _placed.TryGetValue(id, out var at) && _laid is { } sheet ? sheet.Tiles[at.Tile].Piece : null;

    /// <summary>The tile of <see cref="Sheet"/> the card <paramref name="id"/> shows, for a check (-1: none).</summary>
    internal int SheetTileOf(string id) => _placed.TryGetValue(id, out var at) ? at.Tile : -1;

    /// <summary>The widgets picked, in the order they were picked.</summary>
    internal IReadOnlyList<string> Picked => _selection.Ids;

    /// <summary>[S-14916] The cards picked up by the placement under way: they follow its ghost.</summary>
    internal bool Following => _following is not null;

    /// <summary>The card of a widget of the screen shown, for a check.</summary>
    internal WidgetCard? CardOf(string id) => _cards.Find(c => string.Equals(c.Model.Id, id, StringComparison.Ordinal));

    /// <summary>[S-16721] [S-16725] The titles and headings shown, for a check: each one's words and its box (surface DIPs).</summary>
    internal IReadOnlyList<(string Text, DipRect Box)> Labels
        => [.. _labels.Select(l => (((l.Label as Border)?.Child as TextBlock)?.Text ?? string.Empty, new DipRect(Canvas.GetLeft(l.Label), Canvas.GetTop(l.Label), l.Label.Width, l.Label.Height)))];

    /// <summary>[S-16557] [S-16560] Where the search box, the hint and the tabs' line stand now (surface DIPs; null: not shown), for a check.</summary>
    internal DipRect? SearchBoxShown => Shown(_search);

    /// <summary>[S-16557] Whether the keyboard is in the search box, for a check.</summary>
    internal bool SearchHasKeys => _search.HasKeys;

    internal DipRect? HintBox => Shown(_hint);

    internal DipRect? TabsShown => Shown((FrameworkElement)_head.Children[0]);

    /// <summary>[S-16563] Whether the well shows the desktop's own wallpaper, for a check.</summary>
    internal bool WallpaperShown => _strips.Count > 0 && _sheet.Opacity == 0;

    private DipRect? Shown(FrameworkElement element)
    {
        if (element.Visibility != Visibility.Visible || element.ActualWidth <= 0 || element.ActualHeight <= 0)
        {
            return null;
        }

        var box = element.TransformToVisual(_stage).TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));
        return new DipRect(box.X, box.Y, box.Width, box.Height);
    }

    /// <summary>
    /// [S-14911] Stand over <paramref name="metrics"/>' display: its work area <paramref name="work"/> (DIPs), the bar's foot
    /// <paramref name="barBottom"/>, the part new geometry may use <paramref name="allowed"/> (DIPs), the raster scale and the
    /// content scale new widgets get there. The sheet is laid again only when one of them changed. [S-16558] The window's
    /// beak points at <paramref name="button"/>'s middle (the gallery's button on the bar, surface DIPs; null: the window's middle).
    /// </summary>
    public void Place(ScreenMetrics metrics, double rasterScale, DipRect work, double barBottom, DipRect allowed, double contentScale, DipRect? button, DipPoint corner = default)
    {
        if (_disposed || !metrics.IsUsable)
        {
            return;
        }

        Width = metrics.Width;
        Height = metrics.Height;
        var same = metrics == _metrics && Math.Abs(rasterScale - _raster) < 1e-9 && work == _work && Math.Abs(contentScale - _contentScale) < 1e-9;
        (_metrics, _raster, _work, _contentScale) = (metrics, rasterScale, work, contentScale);

        // [S-16400] The window flush under the bar, its parts inside it.
        var (cols, rows) = GridGeometry.GridDims(metrics);
        var frame = WidgetGallery.Frame(work, barBottom, allowed, metrics.Width / cols, metrics.Height / rows);
        var moved = frame != _frame;
        _frame = frame;

        // [S-16558] The window and its beak as one outline, the beak's 8 over its top in the flyouts' gap under the bar.
        var beak = ShellMetrics.Flyout.BeakHeight;
        SetBox(_window, new DipRect(frame.Window.X, frame.Window.Y - beak, frame.Window.Width, frame.Window.Height + beak));
        var tip = FlyoutPlacement.Tip((button is { } b ? b.X + (b.Width / 2) : frame.Window.X + (frame.Window.Width / 2)) - frame.Window.X, frame.Window.Width);
        _windowGround.Data = PageFlyout.Outline(frame.Window.Width, frame.Window.Height, tip);
        _windowRim.Data = PageFlyout.Outline(frame.Window.Width, frame.Window.Height, tip);
        Tip = frame.Window.X + tip;
        SetBox(_head, frame.Head);

        // [S-16557] [S-16566] The search box a quarter of the line at the most on a narrow window; the tabs take what they need
        // of the rest, and the hint only what is left (its whole sentence, its short one, or none).
        _line = frame.Head.Width;
        ShareHead();

        // [S-16563] The well: the desktop's own wallpaper as the desktop shows it (owner, 2026-11-23: "the widget gallery
        // should have the same background as the desktop has"), the display's own grid on it ([S-06c]): a cell here is a
        // cell of the desktop, and a card looks as it will there.
        var well = frame.Well;
        SetBox(_wellBox, well);
        SetBox(_wellRim, well);
        // [S-19103] The picture is the display's: from the display's corner, which is before this view's by the layout's origin.
        _wallpaper.Margin = new Thickness(-well.X - corner.X, -well.Y - corner.Y, 0, 0);
        _wallpaper.Width = metrics.Width;
        _wallpaper.Height = metrics.Height;
        _wallpaper.HorizontalAlignment = HorizontalAlignment.Left;
        _wallpaper.VerticalAlignment = VerticalAlignment.Top;
        LayStrips();
        if (!same || moved)
        {
            OnBackdrop();
            _grid.Width = metrics.Width;
            _grid.Height = metrics.Height;
            _grid.Draw(metrics, rasterScale);
        }

        // What stands in the well is cut by it: the grid, the cards (a scrolled one runs under its rim), their marks, the lasso.
        _clip = new Rect(well.X, well.Y, well.Width, well.Height);
        ClipToWell(true);
        SetBox(_input, well);
        SetBox(_scrollBar, new DipRect(well.X + well.Width - G.ScrollBar - FamilyShape.Hairline, well.Y + G.WellPad, G.ScrollBar, Math.Max(0, well.Height - (2 * G.WellPad))));
        SetBox(_scrollBarX, new DipRect(well.X + G.WellPad, well.Y + well.Height - G.ScrollBar - FamilyShape.Hairline, Math.Max(0, well.Width - (2 * G.WellPad) - G.ScrollBar), G.ScrollBar));

        if (same && frame.View == _view && _laid is not null)
        {
            return;
        }

        if (!same || frame.View != _view)
        {
            // [S-23865] Built for another display's cells: nothing kept fits these.
            Trim(0);
        }

        _view = frame.View;
        _sizes = null;
        SetBox(_iconRoom, frame.Well);
        if (_iconPage is not null)
        {
            _iconPage.Width = Math.Max(0, frame.Well.Width);
            _iconPage.FillHeight = frame.Well.Height;
        }
        else if (_base is null)
        {
            Show(_at);
        }
        else
        {
            Present(_base);
        }
    }

    // ---- [S-23470] cards or transparent ---------------------------------------------------------------------------------

    /// <summary>What the switch was last put on, in either display's gallery, while the app runs; null: what the app-wide look says.</summary>
    private static WidgetGround? _groundPicked;

    /// <summary>[S-23470] [S-24040] The head's switch: the widgets' ground, or the icons' layout.</summary>
    private readonly PictureSwitch _switch;

    /// <summary>The switch as it was last put, in this gallery or another display's.</summary>
    private void SyncSwitch() => _switch.Show(ForIcons ? (int)IconLayout : (int)Ground);

    /// <summary>[S-23470] What the widgets shown stand on, and a widget added stands on.</summary>
    internal static WidgetGround Ground => _groundPicked ?? WidgetGrounds.Of(WidgetGrounds.AppWide, FillChoice.Default(), null);

    /// <summary>[S-23470] Show the widgets on <paramref name="ground"/>, the tab or search staying where it is scrolled to.</summary>
    internal void ShowOn(WidgetGround ground)
    {
        if (_disposed || ground == Ground)
        {
            return;
        }

        _groundPicked = ground;
        SyncSwitch();
        _sizes = null;
        if (_base is { } shown && _metrics.IsUsable)
        {
            Present(shown);
        }
    }

    // ---- [S-24040] the icons' layout ------------------------------------------------------------------------------------

    /// <summary>[S-24041] What the icons' switch was last put on, in either display's gallery, while the app runs; null: the view's.</summary>
    private static DesktopIconLayout? _layoutPicked;

    /// <summary>[S-24042] The icon at the well's top when the layout was last switched and where that left the scroll: unmoved since, the same icon is kept.</summary>
    private (string? Top, double At)? _switched;

    /// <summary>[S-24040] The layout the icon gallery shows its icons in: a preview, never the view's own setting ([S-24430]).</summary>
    internal DesktopIconLayout IconLayout => IconLayoutOver(_commands.DeskLayout?.Invoke() ?? DesktopIconLayout.Below);

    /// <summary>[S-24040] The layout the icons' switch shows over a view whose icons have <paramref name="desk"/>.</summary>
    internal static DesktopIconLayout IconLayoutOver(DesktopIconLayout desk) => _layoutPicked ?? desk;

    /// <summary>[S-24040] [S-24042] Show the icons in <paramref name="layout"/>, the row at the well's top staying there.</summary>
    internal void ShowIconsIn(DesktopIconLayout layout)
    {
        if (_disposed || layout == IconLayout)
        {
            return;
        }

        _layoutPicked = layout;
        SyncSwitch();
        if (_iconPage is not { } page)
        {
            return;
        }

        var at = _iconRoom.VerticalOffset;
        var top = _switched is { } last && Math.Abs(last.At - at) < 1 ? last.Top : page.TopAt(at);
        page.Refresh();

        // Laid now: the room scrolls only as far as what it last laid reaches.
        Laid?.Invoke();
        var to = Math.Min(page.PlaceOf(top), _iconRoom.ScrollableHeight);
        _ = _iconRoom.ChangeView(null, to, null, disableAnimation: true);
        _switched = (top, to);
    }

    /// <summary>[S-24042] How far the icons are scrolled, for a check.</summary>
    internal double IconsScrolled => _iconRoom.VerticalOffset;

    /// <summary>[S-24042] How far they can be scrolled, for a check.</summary>
    internal double IconsEnd => _iconRoom.ScrollableHeight;

    /// <summary>[S-24042] A check's hand: the icons scrolled to <paramref name="to"/>.</summary>
    internal void ScrollIcons(double to) => _ = _iconRoom.ChangeView(null, to, null, disableAnimation: true);

    /// <summary>[S-16566] The head's line, DIPs across.</summary>
    private double _line;

    /// <summary>
    /// [S-16566] The tabs first, the search and the hint in what they leave (<see cref="WidgetGallery.Head"/>): again whenever
    /// the tabs are laid out at their width (their buttons' own width is only known then).
    /// </summary>
    private void ShareHead()
    {
        if (_line <= 0)
        {
            return;
        }

        // Measured apart (a text box of the hint's look, never in the tree), so nothing laid out is touched to measure: the
        // tabs' size change that asks again is never set off by the asking.
        var whole = Hint.Text();
        var brief = HintShort.Text();
        double Wide(string text)
        {
            _hintMeasure.Text = text;
            _hintMeasure.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return Math.Ceiling(_hintMeasure.DesiredSize.Width);
        }

        double tabs;
        if (_tabs.ActualWidth > 0)
        {
            tabs = Math.Ceiling(_tabs.ActualWidth);
        }
        else
        {
            _tabs.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            tabs = Math.Ceiling(_tabs.DesiredSize.Width);
        }

        var line = _line - _switch.Across - G.Pad;
#if GALLERY_EDITOR
        TabsFitAsShipped = tabs + G.Pad + G.SearchLeast <= line;
        line -= EditorRoom();
#endif
        (HintShown, var search) = WidgetGallery.Head(line, tabs, Math.Min(G.Search, line / 4), G.SearchLeast, Wide(whole), Wide(brief), G.Pad);
        var text = HintShown == GalleryHint.Long ? whole : brief;
        var shown = HintShown == GalleryHint.None || Editing ? Visibility.Collapsed : Visibility.Visible;
        if (Math.Abs(_search.Width - search) > 0.5)
        {
            _search.Width = search;
        }

        if (!string.Equals(_hint.Text, text, StringComparison.Ordinal))
        {
            _hint.Text = text;
            ToolTipService.SetToolTip(_search, HintShown == GalleryHint.Long ? null : whole);
        }

        if (_hint.Visibility != shown)
        {
            _hint.Visibility = shown;
        }
    }

    /// <summary>[S-16566] Which hint the head shows, for a check.</summary>
    internal GalleryHint HintShown { get; private set; }

    /// <summary>[S-16566] Whether every tab is in sight (the line does not scroll), for a check.</summary>
    internal bool AllTabsShown => _tabScroll is { } scroll && scroll.ScrollableWidth <= 0.5;

#if GALLERY_EDITOR
    /// <summary>[S-16566] Whether every tab fits the line without the Debug build's own buttons in it (Edit), for a check.</summary>
    internal bool TabsFitAsShipped { get; private set; }
#endif

    /// <summary>[S-16558] Where the window's beak points, surface DIPs across: the gallery's button's middle.</summary>
    internal double Tip { get; private set; }

    private Rect _clip;

    /// <summary>The well cuts what stands in it; while a drag is aimed the cards picked up follow the ghost anywhere.</summary>
    private void ClipToWell(bool on)
    {
        foreach (var part in new UIElement[] { _grid, _cardLayer, _markPlates })
        {
            part.Clip = on || ReferenceEquals(part, _grid) ? new RectangleGeometry { Rect = _clip } : null;
        }
    }

    // ---- [S-16403] [S-16404] what a piece asks of the bento ---------------------------------------------------------

    /// <summary>[S-14912] [S-16403] What a piece asks of the bento on this display (<see cref="GallerySizes"/>), made again when the display or the view changes.</summary>
    private GallerySizes? _sizes;

    private GallerySizes Sizes => _sizes ??= new GallerySizes(_metrics, _contentScale, _view.W, Ground);

    private PieceSize Size(GalleryPiece piece) => Sizes.Of(piece);

    /// <summary>What a piece asks of the bento here, for a check.</summary>
    internal PieceSize SizeOf(GalleryPiece piece) => Sizes.Of(piece);

    // ---- [S-14913] [S-16401] [S-16402] [S-16404] what is shown -------------------------------------------------------

    /// <summary>[S-14913] [S-16401] Show category <paramref name="at"/>: its bento from its top, nothing picked, nothing in focus; a search typed is cleared.</summary>
    public void Show(int at)
    {
        if (_disposed || _categories.Count == 0 || !_metrics.IsUsable)
        {
            return;
        }

        _at = Math.Clamp(at, 0, _categories.Count - 1);

        // Emptied for the tab: no search of its own follows (the words it raises are the ones shown).
        _searched = string.Empty;
        if (_search.Text.Length > 0)
        {
            _search.Text = string.Empty;
            _searchQueued = false;
        }

        _base = _categories[_at];
        _scroll = 0;
        _scrollX = 0;
        Present(_base);
    }

    /// <summary>[S-16401] A category's bento (its tab).</summary>
    public void ShowCategory(AddFolderId category)
    {
        for (var i = 0; i < _categories.Count; i++)
        {
            if (_categories[i].Id == category)
            {
                Show(i);
                return;
            }
        }
    }

    /// <summary>
    /// [S-23460] The icon gallery's page in the well, narrowed by the words in the search. Icons are
    /// dragged off it onto the desktop.
    /// </summary>
    internal void ShowIcons()
    {
        if (_disposed || _frame is not { } frame || _commands.Icons is not { } make || _iconPage is not null)
        {
            return;
        }

        _iconPage = make();
        _iconPage.Filter = _search.Text;
        _iconPage.Width = Math.Max(0, frame.Well.Width);
        _iconPage.FillHeight = frame.Well.Height;
        _iconRoom.Content = _iconPage;
        _ = _iconRoom.ChangeView(null, 0, null, disableAnimation: true);
        _iconRoom.Visibility = Visibility.Visible;
        _input.Visibility = Visibility.Collapsed;
#if GALLERY_EDITOR
        PlaceEditor();
#endif
    }

    /// <summary>The page of icons shown goes.</summary>
    private void LeaveIcons()
    {
        _switched = null;
        _iconRoom.Content = null;
        _iconPage?.Dispose();
        _iconPage = null;
    }

    /// <summary>
    /// [S-17650] The well shows no grid (owner, 2026-12-08: "for the gallery preview you should not actually show the desktop
    /// grid inside the gallery preview"): the cards stand on the wallpaper alone. The layout editor (Debug) shows it while it
    /// is on, to place by.
    /// </summary>
    private void SyncGrid(bool well = true) => _grid.Visibility = well && EditorOn ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>[S-13706] The state changed: the icon gallery's page follows.</summary>
    internal void SyncIcons()
    {
        if (!_disposed && ForIcons)
        {
            _iconPage?.Refresh();
        }
    }

    /// <summary>[S-16402] Search for <paramref name="text"/> as typing into the box does (a render's, a check's): at once.</summary>
    internal void Search(string text)
    {
        _searched = text;
        _search.Text = text;
        _searchQueued = false;
        Searched();
    }

    /// <summary>
    /// [S-16557] Typing asks for a search after the keys already typed: many keys in a row are one search, run once the
    /// box has taken them (the dispatcher's low priority comes after input), so typing never waits on laying cards.
    /// </summary>
    private void QueueSearch()
    {
        if (_searchQueued)
        {
            return;
        }

        _searchQueued = true;
        if (!DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            if (_searchQueued)
            {
                _searchQueued = false;
                Searched();
            }
        }))
        {
            _searchQueued = false;
            Searched();
        }
    }

    /// <summary>
    /// [S-16402] [S-16557] The search's words changed: the first <see cref="WidgetGallery.MostFound"/> it finds as a bento,
    /// or the category back when it searches nothing.
    /// </summary>
    private void Searched()
    {
        if (_disposed || !_metrics.IsUsable)
        {
            return;
        }

        _searched = _search.Text;
        if (ForIcons)
        {
            // [S-13702] The icons' search narrows the page shown.
            if (_iconPage is { } page)
            {
                page.Filter = _searched;
            }

            return;
        }

        _base = WidgetGallery.Find(_page, _categories, _search.Text) ?? _categories[Math.Clamp(_at, 0, _categories.Count - 1)];
        _scroll = 0;
        _scrollX = 0;
        Present(_base);
    }

    /// <summary>
    /// [S-16550] [S-16743] A category laid as the owner laid its tab (its curated layout, <see cref="CuratedBento"/>), or, with
    /// none yet, and a search always, as the column bento in the view's width.
    /// </summary>
    private GallerySheet Lay(GalleryCategory content)
    {
        var clock = Stopwatch.StartNew();
        var sheet = CuratedOf(content) is { } layout
            ? CuratedBento.Lay(content.Id, content.Title, layout, Sizes.Curated, Sizes.TitleRows, Sizes.HeadingRows, Editing)
            : WidgetGallery.Lay(content, _view.W, Size, Sizes.TitleRows, Sizes.HeadingRows);
        LastLay = clock.Elapsed;
        return sheet;
    }

    /// <summary>[S-16740] Each tab's curated layout as the build ships it (null: none yet), read once a gallery.</summary>
    private readonly Dictionary<AddFolderId, CuratedLayout?> _shipped = [];

    /// <summary>[S-16740] [S-16746] The curated layout <paramref name="content"/> shows: a tab's own (never a search's); null: laid automatically.</summary>
    private CuratedLayout? CuratedOf(GalleryCategory content)
    {
        if (!_categories.Any(c => ReferenceEquals(c, content)))
        {
            return null;
        }

#if GALLERY_EDITOR
        // [S-16745] What the owner's editor changed this session stands in for the build's file.
        if (EditedLayouts.TryGetValue(content.Id, out var edited))
        {
            return edited;
        }
#endif

        if (!_shipped.TryGetValue(content.Id, out var layout))
        {
            _shipped[content.Id] = layout = CuratedLayouts.Load(content.Id, Sizes.TitleRows);
        }

        return layout;
    }

    /// <summary>[S-16740] Whether the tab shown is a curated one (its sheet the owner's layout).</summary>
    internal bool ShowsCurated => _base is { } shown && !Searching && CuratedOf(shown) is not null;

#if !GALLERY_EDITOR
    /// <summary>[S-16745] The owner's editor is Debug's alone: never on in this build.</summary>
    private static bool Editing => false;

    /// <summary>[S-17650] The editor's switch: never on in this build, so the well never shows the grid.</summary>
    private static bool EditorOn => false;
#endif

    /// <summary>[S-16557] How long the last bento took to lay (a search's share of a keystroke), for a check.</summary>
    internal TimeSpan LastLay { get; private set; }

    /// <summary>
    /// [S-14912] [S-16721] [S-16725] Stand <paramref name="content"/>, laid as <paramref name="sheet"/> (null: as it is laid here), on the display's
    /// cells, scrolled as it stands, nothing picked: the cards shown before fade out and the new ones fade in (a tab or a
    /// search changed), each under its title, or a section's under its heading. Every piece is built, over the next frames
    /// ([S-23864]), the ones under the well's foot too: scrolling moves cards, it builds none; a tab built before stands at once ([S-23865]).
    /// </summary>
    private void Present(GalleryCategory content, GallerySheet? sheet = null)
    {
        if (_disposed || !_metrics.IsUsable)
        {
            return;
        }

        Settle();
        var leaving = Leave();
        _marks.Frame.Hide();
        _selection.Clear();
        _selected.Clear();
        _cursor = null;
        EndPress();

        if (sheet is null && Taken(content) is { } tab)
        {
            Show(tab, leaving);
            return;
        }

        sheet ??= Lay(content);
        if (_categories.Any(c => ReferenceEquals(c, content)))
        {
            // Laid by hand or anew, what was kept of it is no longer it.
            _shown = (content.Id, Ground);
            foreach (var stale in _kept.Where(t => t.Id == content.Id && (t.Ground == Ground || Editing)).ToList())
            {
                _kept.Remove(stale);
                _kept.Insert(0, stale);
                Trim(KeptCards - stale.Cards.Count);
            }
        }

        var (cols, rows) = GridGeometry.GridDims(_metrics);
        _laid = sheet;
        _scroll = Math.Clamp(_scroll, 0, MostScroll);
        _scrollX = Math.Clamp(_scrollX, 0, MostScrollAcross);

        var view = Empty();
        var made = new List<WidgetInstance>();
        _labels.AddRange(Titles(sheet));
        for (var t = 0; t < sheet.Tiles.Count; t++)
        {
            var tile = sheet.Tiles[t];
            var room = sheet.CardOf(tile);

            if (tile.Piece.Group is { } group)
            {
                // [S-2471] A ready-made group as it is placed: its widgets with their own settings, laid as one block; [S-2460]
                // made as wide as its box as one block, every member in its own sizing and every edge on a cell.
                var laid = Sizes.Widen(group, room.W) ?? ReadyMadeGroups.Laid(group, _metrics, new PlacementSizes(_contentScale));
                if (ReadyMadeGroups.Build(group, _metrics) is not { } members || members.Count != laid.Count)
                {
                    continue;
                }

                for (var i = 0; i < members.Count; i++)
                {
                    var box = new CellBox(room.X + (int)Math.Round(laid[i].X * cols), room.Y + (int)Math.Round(laid[i].Y * rows),
                        Math.Max(1, (int)Math.Round(laid[i].W * cols)), Math.Max(1, (int)Math.Round(laid[i].H * rows)));
                    members[i].Rect = RectOf(box);
                    members[i].Background = WidgetGrounds.Shown(Ground, WidgetGrounds.AppWide, members[i].Background);
                    _placed[members[i].Id] = (t, box);
                    view.View.Add(members[i]);
                    made.Add(members[i]);
                }
            }
            else if (tile.Piece.Pick is { } kind)
            {
                // [S-16685] A preset's card is its kind with the preset applied; [S-16742] a curated one's fragment over it.
                var widget = WidgetInstance.Create(kind, RectOf(room));
                if (tile.Piece.Config is { } fragment)
                {
                    try
                    {
                        widget.Config = Themia.Core.Storage.StateJson.Merged(widget.Config, fragment.ToJsonString());
                    }
                    catch (Exception ex) when (ex is InvalidOperationException or System.Text.Json.JsonException)
                    {
                        Log.Warn(Scope, $"the gallery's {kind} card's config fragment does not fit its kind; it shows its default", ex);
                    }
                }

                if (tile.Piece.Style is { } style)
                {
                    WidgetStyles.Set(widget.Config, style);
                }

                // [S-23470] On a card or on nothing, as the switch says: its sizing is that ground's, and placed it stays so.
                widget.Background = WidgetGrounds.Shown(Ground, WidgetGrounds.AppWide, widget.Background);

                // Its box, held to what its sizing takes on this display: what placing it then keeps.
                var held = Held(widget, room);
                widget.Rect = RectOf(held);

                _placed[widget.Id] = (t, held);
                view.View.Add(widget);
                made.Add(widget);
            }
        }

        // [S-16745] While the owner edits, a section's heading is its title box (the editor's), never a label.
        foreach (var heading in Editing ? [] : sheet.Headings)
        {
            _labels.Add((Label(heading.Text.Text(), FamilyType.BodyStrong), heading.Box));
        }

        _screen = view;
        foreach (var (label, box) in _labels)
        {
            PlaceLabel(label, box);
            _cardLayer.Children.Add(label);
        }

        ShowTabs();
        ShowScroll();
        Sync();
        BuildCards(made);

        // [S-16745] An edit shows at once: nothing fades while the owner works.
        Animate(leaving, [.. _labels.Select(l => l.Label)], fade: !Editing);
        if (Editing)
        {
            FinishBuild();
        }

#if GALLERY_EDITOR
        PlaceEditor();
#endif
        Trim();
    }

    /// <summary>[S-23865] A tab built before, shown again from its top.</summary>
    private void Show(KeptTab tab, List<FrameworkElement> leaving)
    {
        _shown = (tab.Id, tab.Ground);
        _cards.AddRange(tab.Cards);
        _labels.AddRange(tab.Labels);
        foreach (var (id, at) in tab.Placed)
        {
            _placed[id] = at;
        }

        _laid = tab.Sheet;
        _screen = tab.Screen;
        _scroll = Math.Clamp(_scroll, 0, MostScroll);
        _scrollX = Math.Clamp(_scrollX, 0, MostScrollAcross);
        StandCards();
        List<FrameworkElement> coming = [.. _cards, .. _labels.Select(l => l.Label)];
        foreach (var element in coming)
        {
            element.Visibility = Visibility.Visible;
        }

        ShowTabs();
        ShowScroll();
        Sync();
        Animate([.. leaving.Except(coming)], coming);
#if GALLERY_EDITOR
        PlaceEditor();
#endif
        Trim();
    }

    /// <summary>[S-16401] The chosen tab lit; none while a search shows its finds.</summary>
    private void ShowTabs()
    {
        for (var i = 0; i < _tabs.Children.Count; i++)
        {
            var tab = (PageTabButton)_tabs.Children[i];
            tab.Chosen = !Searching && i == _at;

            // [S-16566] On a line that scrolls (a small display) the chosen tab is scrolled into sight.
            if (tab.Chosen && !AllTabsShown)
            {
                tab.StartBringIntoView(new BringIntoViewOptions { AnimationDesired = false });
            }
        }
    }

    /// <summary>A widget's box <paramref name="room"/> held to what its sizing takes on this display (whole cells).</summary>
    private CellBox Held(WidgetInstance widget, CellBox room)
    {
        if (SizeFit.Limits(widget, _metrics, _contentScale) is not { } limits)
        {
            return room;
        }

        var (cols, rows) = GridGeometry.GridDims(_metrics);
        var w = limits.Width.Range(room.W / (double)cols);
        return room with
        {
            W = Math.Max(1, (int)Math.Round(w * cols)),
            H = Math.Max(1, (int)Math.Round(limits.Height.Range(room.H / (double)rows) * rows)),
        };
    }

    /// <summary>
    /// [S-16721] [S-17223] The small titles over the cards where the sheet has them: one over each card, and one over each group
    /// of touching cards (its first card's: the top-most, then left-most), across the group.
    /// </summary>
    private static List<(FrameworkElement Label, CellBox Box)> Titles(GallerySheet sheet)
    {
        var titles = new List<(FrameworkElement, CellBox)>();
        if (sheet.Title <= 0)
        {
            return titles;
        }

        foreach (var tile in sheet.Tiles.Where(t => t.Group is null))
        {
            titles.Add((Label(Title(tile.Piece), FamilyType.Caption, Experimental(tile.Piece)), tile.Box with { H = sheet.Title }));
        }

        foreach (var group in sheet.Groups)
        {
            titles.Add((Label(Title(sheet.Tiles[group.Tiles[0]].Piece), FamilyType.Caption), group.Title));
        }

        return titles;
    }

    /// <summary>[S-16724] Whether the card reads what it shows live (a quick toggle: Windows' own state), never a sample.</summary>
    private static bool Live(WidgetCard card) => card.Model.Config is Themia.Core.Model.QuickToggleConfig;

    /// <summary>[S-20281] Whether the widget says it is experimental ([S-20280]).</summary>
    private static bool Experimental(GalleryPiece piece) => piece.Kind is { } kind && ModuleCatalog.Of(kind).Traits.HasFlag(WidgetTraits.Experimental);

    /// <summary>[S-16721] A widget's (its preset's, [S-16685]; or a ready-made group's) name, its title in the gallery.</summary>
    private static string Title(GalleryPiece piece)
        => piece.Group is { } group ? group.Name.Text() : piece.Pick is { } pick ? pick.Name : string.Empty;

    /// <summary>
    /// [S-24849] Words of the well, drawn as the desktop's icon names are: they stand on the wallpaper, whatever Themia's mode.
    /// [S-16721] [S-16725] A title over a card (Caption: subtle and small, owner, 2026-11-23: "give the widgets a
    /// header above them that is their title. it should be subtile and small") or a section's heading (BodyStrong): one line
    /// at the foot of its box, cut with an ellipsis, a step in from the card's corner. [S-20281] An experimental widget's says so
    /// in a small mark after its name, which is never cut.
    /// </summary>
    internal static Border Label(string text, TypeStep type, bool experimental = false)
    {
        var words = new WallpaperLabel(type)
        {
            Text = text,
            Wraps = false,
            MaxLines = 1,
            Alignment = TextAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(Fluent.Space1, 0, Fluent.Space1, Fluent.Space1),
        };
        FrameworkElement line = words;
        if (experimental)
        {
            var mark = Pill(Str.Shell_Widget_Experimental.Text(), (ColourRole.Solid, ColourRole.TextSecondary));
            mark.VerticalAlignment = VerticalAlignment.Bottom;
            mark.Margin = new Thickness(0, 0, 0, Fluent.Space1);
            Grid.SetColumn(mark, 1);
            line = new Grid
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                ColumnDefinitions = { new() { Width = new GridLength(1, GridUnitType.Star) }, new() { Width = GridLength.Auto } },
                Children = { words, mark },
            };
        }

        var label = new Border { Child = line, IsHitTestVisible = false };
        UiLanguage.ApplyFlow(label);
        return label;
    }

    /// <summary>A few words on a small rounded ground: the Experimental mark ([S-20281]) and, in Debug, the review's verdicts.</summary>
    private static Border Pill(string text, (ColourRole Fill, ColourRole Ink) look)
    {
        var words = Fluent.Text(FamilyType.Caption);
        words.Text = text;
        words.Foreground = Family.Brush(look.Ink);
        return new Border
        {
            Child = words,
            Background = Family.Brush(look.Fill),
            CornerRadius = new CornerRadius(FamilyShape.Radius),
            Padding = new Thickness(Fluent.Space2, 0, Fluent.Space2, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    /// <summary>A title or heading on its box of the sheet, as it stands scrolled.</summary>
    private void PlaceLabel(FrameworkElement label, CellBox box)
    {
        var cell = GridGeometry.PaintedCell(RectOf(box), _metrics, _raster);
        label.Width = cell.Width;
        label.Height = cell.Height;
        Canvas.SetLeft(label, cell.X);
        Canvas.SetTop(label, cell.Y);
    }

    /// <summary>[S-14912] A box of the sheet as it stands on the display now: from the view's corner, scrolled.</summary>
    private FracRect RectOf(CellBox box)
    {
        var (cols, rows) = GridGeometry.GridDims(_metrics);
        return new FracRect((_view.X + box.X - _scrollX) / (double)cols, (_view.Y + box.Y - _scroll) / (double)rows, box.W / (double)cols, box.H / (double)rows);
    }

    // ---- [S-16406] the fade -------------------------------------------------------------------------------------------

    /// <summary>[S-16406] The cards on their way: what fades in or out, and when it began.</summary>
    private readonly List<(FrameworkElement Element, double From, double To, bool Drop, long Began)> _tweens = [];
    private bool _ticking;

    /// <summary>
    /// [S-16406] [S-16554] The shell's one glide over the change (<see cref="PageReveal.Ms"/>, eased out): <paramref name="leaving"/>
    /// fades out and goes, <paramref name="coming"/> fades in; a card that stays (the piece put in focus, or left) does
    /// neither and never moves. At once while Windows' animations are off.
    /// </summary>
    private void Animate(List<FrameworkElement> leaving, List<FrameworkElement> coming, bool fade = true)
    {
        if (!fade || !SystemMotion.AnimationsEnabled)
        {
            foreach (var gone in leaving)
            {
                LetGo(gone);
            }

            return;
        }

        var now = Stopwatch.GetTimestamp();
        foreach (var gone in leaving)
        {
            _tweens.Add((gone, gone.Opacity, 0, true, now));
        }

        foreach (var card in coming)
        {
            card.Opacity = 0;
            _tweens.Add((card, 0, 1, false, now));
        }

        if (!_ticking && _tweens.Count > 0)
        {
            _ticking = true;
            CompositionTarget.Rendering += OnFrame;
        }
    }

    private void OnFrame(object? sender, object e)
    {
        // [S-23864] Each since its own beginning: the cards of a later frame come later. The newest are at the end.
        if (_disposed || _tweens.Count == 0 || PageReveal.Done(Stopwatch.GetElapsedTime(_tweens[^1].Began).TotalMilliseconds))
        {
            Settle();
            return;
        }

        foreach (var (element, from, to, _, began) in _tweens)
        {
            element.Opacity = PageReveal.Glide(from, to, Stopwatch.GetElapsedTime(began).TotalMilliseconds);
        }
    }

    /// <summary>[S-16406] Every card as it is going to stand: the fades ended, the cards that went gone.</summary>
    private void Settle()
    {
        if (_ticking)
        {
            CompositionTarget.Rendering -= OnFrame;
            _ticking = false;
        }

        foreach (var (element, _, to, drop, _) in _tweens)
        {
            if (drop)
            {
                LetGo(element);
                continue;
            }

            element.Opacity = to;
        }

        _tweens.Clear();
    }

    private void LetGo(FrameworkElement element)
    {
        // [S-23865] Of a tab that is kept: out of the layout, as it is.
        if (_kept.Exists(t => t.Cards.Exists(c => ReferenceEquals(c, element)) || t.Labels.Exists(l => ReferenceEquals(l.Label, element))))
        {
            element.Visibility = Visibility.Collapsed;
            element.Opacity = 1;
            return;
        }

        if (element is WidgetCard card)
        {
            card.Detach();
        }

        _cardLayer.Children.Remove(element);
    }

    /// <summary>Every widget and title of the sheet on its cells as it stands scrolled, those whose card is still to come too.</summary>
    private void StandCards()
    {
        foreach (var widget in _screen.Widgets)
        {
            if (_placed.TryGetValue(widget.Id, out var at))
            {
                widget.Rect = RectOf(at.Box);
            }
        }

        foreach (var card in _cards)
        {
            card.SetLiveRect(card.Model.Rect);
            card.FollowMove(GridGeometry.PaintedCell(card.Model.Rect, _metrics, _raster));
        }

        foreach (var (label, box) in _labels)
        {
            PlaceLabel(label, box);
        }
    }

    // ---- [S-14913] scrolling --------------------------------------------------------------------------------------------

    /// <summary>
    /// [S-14913] Scroll the sheet shown to <paramref name="rows"/> rows of cells from its top (held to its ends): every
    /// card moves by whole cells, so it stands on the desktop's cells wherever it is scrolled to.
    /// </summary>
    public void ScrollTo(int rows) => ScrollTo(rows, _scrollX);

    /// <summary>[S-17161] Scroll the sheet shown <paramref name="cols"/> columns of cells across from its left (held to its ends), by whole cells.</summary>
    public void ScrollAcross(int cols) => ScrollTo(_scroll, cols);

    private void ScrollTo(int rows, int cols)
    {
        if (_disposed || _laid is null || _following is not null)
        {
            return;
        }

        var to = WidgetGallery.Scroll(0, rows, MostScroll);
        var across = WidgetGallery.Scroll(0, cols, MostScrollAcross);
        if (to == _scroll && across == _scrollX)
        {
            return;
        }

        Settle();
        _scroll = to;
        _scrollX = across;
        StandCards();
        SightFirst();
        EndPress();
        ShowScroll();
        Sync();
#if GALLERY_EDITOR
        PlaceEditor();
#endif
    }

    /// <summary>[S-14913] The scroll bar: there while the sheet is taller than the well, its thumb the part in sight.</summary>
    private void ShowScroll()
    {
        var most = MostScroll;
        _settingBar = true;
        try
        {
            _scrollBar.Visibility = most > 0 ? Visibility.Visible : Visibility.Collapsed;
            _scrollBar.Minimum = 0;
            _scrollBar.Maximum = most;
            _scrollBar.ViewportSize = _view.H;
            _scrollBar.SmallChange = WidgetGallery.Step;
            _scrollBar.LargeChange = WidgetGallery.PageRows(_view.H);
            _scrollBar.Value = _scroll;
            var wide = MostScrollAcross;
            _scrollBarX.Visibility = wide > 0 ? Visibility.Visible : Visibility.Collapsed;
            _scrollBarX.Minimum = 0;
            _scrollBarX.Maximum = wide;
            _scrollBarX.ViewportSize = _view.W;
            _scrollBarX.SmallChange = WidgetGallery.Step;
            _scrollBarX.LargeChange = WidgetGallery.PageRows(_view.W);
            _scrollBarX.Value = _scrollX;
        }
        finally
        {
            _settingBar = false;
        }
    }

    private bool _settingBar;

    // ---- [S-16407] keys -------------------------------------------------------------------------------------------------

    /// <summary>
    /// [S-14913] [S-16407] The gallery's keys: the arrows move the pick from piece to piece (the sheet scrolled to show it),
    /// Enter places the pick, Page Up/Down scroll by a page, Home and End to the top and the foot, Ctrl+A picks every piece,
    /// Escape lets the pick go, then empties the search (with nothing of that it is not the gallery's: it closes). While the
    /// search box has the keys they are its own but Escape. [S-23460] In the icon gallery the keys are its page's.
    /// </summary>
    public bool HandleKey(VirtualKey key, bool ctrl)
    {
        if (_disposed || _following is not null)
        {
            return false;
        }

        if (ForIcons)
        {
            // [S-23462] The page has its own keys while it has the keyboard; Down goes into it, Escape empties the search first.
            switch (key)
            {
                case VirtualKey.Down:
                    return _iconPage?.FocusIcons() == true;
                case VirtualKey.Escape when _search.Text.Length > 0:
                    Search(string.Empty);
                    return true;
                default:
                    return false;
            }
        }

#if GALLERY_EDITOR
        if (EditKey(key, ctrl) is { } edited)
        {
            return edited;
        }
#endif

        // [S-16557] The search box always open keeps the keys it edits with (Left, Right, Home, End, Enter, Ctrl+A); Up and
        // Down, the pages and Escape are the gallery's.
        if (_search.HasKeys && key is not (VirtualKey.Escape or VirtualKey.Up or VirtualKey.Down or VirtualKey.PageUp or VirtualKey.PageDown))
        {
            return false;
        }

        switch (key)
        {
            case VirtualKey.Left:
                return Move(GalleryMove.Left);
            case VirtualKey.Right:
                return Move(GalleryMove.Right);
            case VirtualKey.Up:
                return Move(GalleryMove.Up);
            case VirtualKey.Down:
                return Move(GalleryMove.Down);
            case VirtualKey.Enter:
                return PlacePick();
            case VirtualKey.PageUp:
                ScrollTo(_scroll - WidgetGallery.PageRows(_view.H));
                return true;
            case VirtualKey.PageDown:
                ScrollTo(_scroll + WidgetGallery.PageRows(_view.H));
                return true;
            case VirtualKey.Home:
                ScrollTo(0);
                return true;
            case VirtualKey.End:
                ScrollTo(MostScroll);
                return true;
            case VirtualKey.A when ctrl:
                _selection.Replace(ScreenViewId, SelectionRules.All(_screen));
                Sync();
                return true;
            case VirtualKey.Escape when !_selection.IsEmpty:
                _selection.Clear();
                _cursor = null;
                Sync();
                return true;
            case VirtualKey.Escape when _search.Text.Length > 0:
                Search(string.Empty);
                return true;
            default:
                return false;
        }
    }

    /// <summary>[S-16407] An arrow: the pick to the next piece that way (<see cref="WidgetGallery.Next"/>), the sheet scrolled to show it.</summary>
    internal bool Move(GalleryMove move)
    {
        if (_laid is not { Tiles.Count: > 0 } sheet)
        {
            return false;
        }

        var to = WidgetGallery.Next(sheet, _cursor ?? CursorOfPick(), move);
        _cursor = to;
        _selection.Replace(ScreenViewId, _placed.Where(p => p.Value.Tile == to).Select(p => p.Key));
        ScrollTo(WidgetGallery.Reveal(_scroll, sheet.Tiles[to].Box, _view.H, MostScroll), WidgetGallery.RevealAcross(_scrollX, sheet.Tiles[to].Box, _view.W, MostScrollAcross));
        Sync();
        return true;
    }

    private int? CursorOfPick() => _selection.Ids.Count > 0 && _placed.TryGetValue(_selection.Ids[^1], out var at) ? at.Tile : null;

    /// <summary>
    /// [S-16407] Enter: the pick placed, held at its middle: the ghost follows the pointer from there; [S-13018] opened for a
    /// lassoed area, it goes into it at once where it can.
    /// </summary>
    internal bool PlacePick()
    {
        var ids = SelectionRules.InView(_screen, _selection.Ids);
        if (ids.Count == 0)
        {
            return false;
        }

        if (_commands.PlaceHere is { } here && here(_screen, ids))
        {
            return true;
        }

        var last = _screen.Find(ids[^1])!.Rect;
        Take(new Point((last.X + (last.W / 2)) * _metrics.Width, (last.Y + (last.H / 2)) * _metrics.Height), held: false);
        return true;
    }

    /// <summary>
    /// [S-14916] [S-24140] The pick handed to the surface, taken at <paramref name="at"/> (surface DIPs): it is placed where the button lets
    /// go (<paramref name="held"/>), or by the next click. [S-2346] The placement starts after the pointer's or the key's own event, never inside it.
    /// </summary>
    private void Take(Point at, bool held)
    {
        var ids = SelectionRules.InView(_screen, _selection.Ids);
        var screen = _screen;
        if (ids.Count > 0 && !DispatcherQueue.TryEnqueue(() => _commands.Drag(screen, ids, at, held)))
        {
            Log.Warn(Scope, "placing the gallery's pick could not be started");
        }
    }

    /// <summary>[S-14914] Pick widgets of the screen shown, as a lasso or Ctrl+A would (a check's, and the keys').</summary>
    internal void Pick(IReadOnlyList<string> ids)
    {
        _selection.Replace(ScreenViewId, ids);
        Sync();
    }

    // ---- [S-14916] the drag ---------------------------------------------------------------------------------------------

    /// <summary>
    /// [S-14916] The placement of <paramref name="ids"/> is under way: the gallery steps aside (its ground, grid, tabs and
    /// every other card gone; nothing of it takes the pointer) and the cards picked up stay, to follow the ghost.
    /// </summary>
    public void BeginFollow(IReadOnlyList<string> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        FinishBuild();
        Settle();
        EndPress();
        _following = [.. ids.Select(CardOf).OfType<WidgetCard>()];
        IsHitTestVisible = false;
        ClipToWell(false);
        foreach (var part in Chrome)
        {
            part.Opacity = 0;
        }

        foreach (var card in _cards)
        {
            card.Opacity = _following.Contains(card) ? 1 : 0;
        }

        foreach (var (label, _) in _labels)
        {
            label.Opacity = 0;
        }
    }

    /// <summary>
    /// [S-14916] The ghost moved: the cards picked up stand on its outlines, in the payload's order (the screen's). A
    /// display shows its layout at zoom 1 ([S-19602]), so an outline is its card's own size. False while nothing is held.
    /// </summary>
    public bool Follow(IReadOnlyList<GhostOutline> outlines)
    {
        ArgumentNullException.ThrowIfNull(outlines);
        if (_following is not { } following)
        {
            return false;
        }

        for (var i = 0; i < following.Count && i < outlines.Count; i++)
        {
            var box = GridGeometry.PaintedCell(outlines[i].Rect, _metrics, _raster);
            following[i].Opacity = 1;
            Canvas.SetLeft(following[i], box.X);
            Canvas.SetTop(following[i], box.Y);
        }

        return true;
    }

    /// <summary>[S-24140] The ghost left this display: the cards that stand for it go with it, until it is aimed here again (<see cref="Follow"/>).</summary>
    public void HideFollowed()
    {
        foreach (var card in _following ?? [])
        {
            card.Opacity = 0;
        }
    }

    /// <summary>
    /// [S-14916] The placement is over: the gallery comes back as it was, every card on its cell (given up; [S-16408] one that
    /// landed closes the gallery right after, for the placed widgets' settings).
    /// </summary>
    public void EndFollow()
    {
        _following = null;
        IsHitTestVisible = true;
        ClipToWell(true);
        foreach (var part in Chrome)
        {
            part.Opacity = 1;
        }

        foreach (var card in _cards)
        {
            var cell = GridGeometry.PaintedCell(card.LiveRect, _metrics, _raster);
            Canvas.SetLeft(card, cell.X);
            Canvas.SetTop(card, cell.Y);
            card.Opacity = 1;
        }

        foreach (var (label, _) in _labels)
        {
            label.Opacity = 1;
        }
    }

    /// <summary>[S-14916] Everything of the gallery but its cards: what steps aside while a drag off it is aimed.</summary>
    private UIElement[] Chrome => [_window, _head, _wellBox, _wellRim, _grid, _markPlates, _scrollBar, _scrollBarX, _band, _iconRoom];

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _build?.Drop();
        EndBuilding();
        Settle();
        Trim(0);
        _wallpaperLoad?.Cancel();
        _wallpaperLoad?.Dispose();
        _wallpaperLoad = null;
        if (_backdrop is not null)
        {
            _backdrop.Changed -= OnBackdrop;
        }

        ShowWallpaper([]);
        foreach (var card in _cards)
        {
            card.Detach();
        }

        _cards.Clear();
        LeaveIcons();
        _samples.Dispose();
        _ticker.Dispose();
    }

    /// <summary>[S-24435] The display stands on another picture now: its well and its cards follow it.</summary>
    public void Follow(Backdrop? backdrop)
    {
        if (_disposed || ReferenceEquals(backdrop, _backdrop))
        {
            return;
        }

        if (_backdrop is not null)
        {
            _backdrop.Changed -= OnBackdrop;
        }

        _backdrop = backdrop;
        if (_backdrop is not null)
        {
            _backdrop.Changed += OnBackdrop;
        }

        OnBackdrop();
    }

    /// <summary>
    /// [S-16563] The wallpaper changed (or the gallery stood on its display): the desktop's own picture read again for the
    /// well, the cards' frost following the blurred one.
    /// </summary>
    private void OnBackdrop()
    {
        foreach (var card in _cards.Concat(_kept.SelectMany(t => t.Cards)))
        {
            card.ApplyDesign();
        }

        _wallpaperLoad?.Cancel();
        _wallpaperLoad?.Dispose();
        _wallpaperLoad = null;
        if (_backdrop is null)
        {
            ShowWallpaper([]);
            return;
        }

        var cancel = new CancellationTokenSource();
        _wallpaperLoad = cancel;
        _ = Services.LoadWatch.Of(LoadWallpaperAsync(_backdrop, cancel.Token));
    }

    private async Task LoadWallpaperAsync(Backdrop backdrop, CancellationToken cancel)
    {
        try
        {
            var picture = await backdrop.PlainStripsAsync(cancel).ConfigureAwait(true);
            if (!cancel.IsCancellationRequested && !_disposed)
            {
                ShowWallpaper(picture);
            }
        }
        catch (OperationCanceledException)
        {
            // ignore: a newer read (or the gallery closing) replaced this one.
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "the desktop's wallpaper could not be read for the gallery; its well shows Windows' sheet", ex);
            ShowWallpaper([]);
        }
    }

    /// <summary>[S-16563] The well's ground: the desktop's picture as the desktop shows it; with none, Windows' sheet alone.</summary>
    private void ShowWallpaper(IReadOnlyList<WallpaperStrip> picture)
    {
        _strips = picture;
        _wallpaper.Children.Clear();
        foreach (var strip in picture)
        {
            _wallpaper.Children.Add(new Image { Source = strip.Picture, Stretch = Stretch.Fill });
        }

        LayStrips();
        _sheet.Opacity = picture.Count == 0 ? 1 : 0;
    }

    private void LayStrips()
    {
        // Asked for once the well has its place.
        for (var i = 0; i < _strips.Count && double.IsFinite(_wallpaper.Height); i++)
        {
            var image = (Image)_wallpaper.Children[i];
            image.Width = _wallpaper.Width;
            image.Height = _strips[i].Height * _wallpaper.Height;
            Canvas.SetTop(image, _strips[i].Top * _wallpaper.Height);
        }
    }

    private static Arrangement Empty() => new ViewState { Id = ScreenViewId, Name = string.Empty }.Design;

    private static void SetBox(FrameworkElement element, DipRect box)
    {
        Canvas.SetLeft(element, box.X);
        Canvas.SetTop(element, box.Y);
        element.Width = Math.Max(0, box.Width);
        element.Height = Math.Max(0, box.Height);
    }

    // ---- [S-14914] [S-16404] picking ------------------------------------------------------------------------------------

    private string? CardAt(Point at)
        => SelectionRules.PressTarget([.. _cards.Select(c => (c.Model.Id, new DipRect(Canvas.GetLeft(c), Canvas.GetTop(c), c.Width, c.Height)))], _selected, at.X, at.Y, 0);

    private void OnPressed(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(_stage);
        if (!point.Properties.IsLeftButtonPressed || _following is not null)
        {
            return;
        }

        Settle();
        TakeKeys();
        var extending = (e.KeyModifiers & (VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift)) != 0;
        var at = point.Position;
        var card = CardAt(at);
        var kept = false;
        List<string> start = extending ? [.. _selection.Ids] : [];
        if (card is not null)
        {
            // [S-1580] [S-1593] Ctrl or Shift toggles the card; a press keeps a pick that holds it (the drag carries all of it), else it is picked alone.
            if (extending)
            {
                // A group is toggled whole: one of its widgets let go lets all of it go.
                var had = _selection.Contains(card);
                _selection.Toggle(ScreenViewId, card);
                if (had)
                {
                    var mates = Mates(card).ToHashSet(StringComparer.Ordinal);
                    _selection.Replace(ScreenViewId, _selection.Ids.Where(id => !mates.Contains(id)));
                }
            }
            else
            {
                kept = _selection.Keeps(_screen.View, card);
                _selection.Press(_screen.View, card);
            }

            _cursor = _placed.TryGetValue(card, out var tile) ? tile.Tile : null;
        }
        else if (!extending)
        {
            _selection.Clear();
        }

        _press = (at, card, kept, extending, start);
        _banding = false;
        _ = _input.CapturePointer(e.Pointer);
        Sync();
        e.Handled = true;
    }

    private void OnMoved(object sender, PointerRoutedEventArgs e)
    {
#if GALLERY_EDITOR
        if (EditMoved(e))
        {
            return;
        }
#endif

        if (_press is not { } press || !e.GetCurrentPoint(_stage).Properties.IsLeftButtonPressed)
        {
            return;
        }

        var now = e.GetCurrentPoint(_stage).Position;
        if (!_banding && !CardGestures.Travelled(now.X - press.At.X, now.Y - press.At.Y))
        {
            return;
        }

        if (press.Card is { } card)
        {
            // [S-14916] Past the dead zone a press on a picked card drags the pick onto the desktop.
            _press = null;
            _input.ReleasePointerCapture(e.Pointer);
            if (!_selection.Contains(card))
            {
                return;
            }

            e.Handled = true;
            Take(press.At, held: true);
            return;
        }

        // [S-1581] The lasso: what it touches, added to what Ctrl or Shift kept.
        _banding = true;
        Lasso(press.At, now, press.Base);
        e.Handled = true;
    }

    /// <summary>
    /// [S-1581] [S-16747] The lasso from <paramref name="from"/> to <paramref name="to"/> (surface DIPs): drawn over the cards as
    /// the desktop draws its own, its box cut to the well's (it never runs over the head or the window's rim, scrolled or
    /// not), and the cards it touches there picked, added to <paramref name="kept"/>.
    /// </summary>
    private void Lasso(Point from, Point to, IReadOnlyList<string> kept)
    {
        var well = _clip;
        var left = Math.Clamp(Math.Min(from.X, to.X), well.Left, well.Right);
        var top = Math.Clamp(Math.Min(from.Y, to.Y), well.Top, well.Bottom);
        var right = Math.Clamp(Math.Max(from.X, to.X), well.Left, well.Right);
        var bottom = Math.Clamp(Math.Max(from.Y, to.Y), well.Top, well.Bottom);
        Canvas.SetLeft(_band, left);
        Canvas.SetTop(_band, top);
        _band.Width = right - left;
        _band.Height = bottom - top;
        _band.Visibility = Visibility.Visible;
        var band = new FracRect(left / _metrics.Width, top / _metrics.Height, (right - left) / _metrics.Width, (bottom - top) / _metrics.Height);
        _selection.Replace(ScreenViewId, kept.Concat(SelectionRules.Lasso(_screen, band)));
        Sync();
    }

    /// <summary>[S-16747] A lasso drawn from <paramref name="from"/> to <paramref name="to"/> (surface DIPs) and left standing, for a check: its box shown (null: none).</summary>
    internal DipRect? LassoForCheck(Point from, Point to)
    {
        Lasso(from, to, []);
        return _band.Visibility == Visibility.Visible && _band.Width > 0 && _band.Height > 0
            ? new DipRect(Canvas.GetLeft(_band), Canvas.GetTop(_band), _band.Width, _band.Height)
            : null;
    }

    /// <summary>[S-16747] The lasso put away after a check drew it.</summary>
    internal void EndLassoForCheck() => EndPress();

    private void OnReleased(object sender, PointerRoutedEventArgs e)
    {
#if GALLERY_EDITOR
        if (EditReleased(e))
        {
            return;
        }
#endif

        var press = _press;
        var banded = _banding;
        _input.ReleasePointerCapture(e.Pointer);
        EndPress();
        e.Handled = true;
        if (press is { Card: { } card, Extending: false } p && !banded)
        {
            Clicked(card, p.Kept, p.At);
        }
    }

    /// <summary>
    /// [S-24140] A click (a press let go where it was, at <paramref name="at"/>) on the card <paramref name="card"/>: what is picked is
    /// placed as a drag places it, but by the next click (owner, 2026-12-26: "when someone clicks on a widget in the gallery it should start the
    /// place mode as well, then it should show the ghost preview and when clicking a second time it should place it"); one of several picked
    /// takes them all. While the owner edits the layout a click picks to edit: one of several narrows the pick to it (<paramref name="kept"/>, [S-1593]).
    /// </summary>
    private void Clicked(string card, bool kept, Point at)
    {
        if (!Editing)
        {
            Take(at, held: false);
        }
        else if (kept)
        {
            _selection.Click(_screen.View, card);
            Sync();
        }
    }

    /// <summary>[S-24140] A click on the card <paramref name="id"/> as the pointer makes one (pressed and let go at its middle), a check's; where it was.</summary>
    internal Point ClickForCheck(string id)
    {
        var card = CardOf(id) ?? throw new InvalidOperationException("no such card in the gallery");
        TakeKeys();
        var kept = _selection.Keeps(_screen.View, id);
        _selection.Press(_screen.View, id);
        _cursor = _placed.TryGetValue(id, out var tile) ? tile.Tile : null;
        Sync();
        var at = new Point(Canvas.GetLeft(card) + (card.Width / 2), Canvas.GetTop(card) + (card.Height / 2));
        Clicked(id, kept, at);
        return at;
    }

    /// <summary>[S-16557] A press on the cards takes the keyboard out of the search box: the keys are the gallery's again.</summary>
    private void TakeKeys()
    {
        if (_search.HasKeys)
        {
            _commands.TakeKeys();
        }
    }

    private void EndPress()
    {
        _press = null;
        _banding = false;
        _band.Visibility = Visibility.Collapsed;
    }

    /// <summary>
    /// [S-14913] [S-17161] The wheel over the well scrolls the sheet shown, a step a notch; it never changes the category. Tilted
    /// (a horizontal wheel or a touchpad's swipe), with Shift, or over a sheet that only scrolls across, it scrolls across.
    /// </summary>
    private void OnWheel(object sender, PointerRoutedEventArgs e)
    {
        var props = e.GetCurrentPoint(_stage).Properties;
        var delta = props.MouseWheelDelta;
        if (delta != 0 && _following is null)
        {
            var notches = Math.Max(1, (int)Math.Round(Math.Abs(delta) / 120.0)) * WidgetGallery.Step;
            if (props.IsHorizontalMouseWheel)
            {
                ScrollAcross(_scrollX + (delta > 0 ? notches : -notches));
            }
            else if (e.KeyModifiers.HasFlag(Windows.System.VirtualKeyModifiers.Shift) || (MostScroll == 0 && MostScrollAcross > 0))
            {
                ScrollAcross(_scrollX + (delta > 0 ? -notches : notches));
            }
            else
            {
                ScrollTo(_scroll + (delta > 0 ? -notches : notches));
            }

            e.Handled = true;
        }
    }

    /// <summary>
    /// [S-14912] [S-17223] The widgets picked with <paramref name="id"/>: itself, every widget of the ready-made group it is of,
    /// or every widget of the curated group its card touches (owner, 2026-11-24: groups "by connecting the widgets in the editor
    /// together without space"): picked, dragged and placed as one block. While the owner edits, each widget alone.
    /// </summary>
    private IEnumerable<string> Mates(string id)
    {
        if (!_placed.TryGetValue(id, out var at) || _laid is not { } sheet)
        {
            return [id];
        }

        if (sheet.Tiles[at.Tile].Group is { } group && !Editing)
        {
            return _placed.Where(p => sheet.Tiles[p.Value.Tile].Group == group).OrderBy(p => p.Value.Tile).Select(p => p.Key);
        }

        return sheet.Tiles[at.Tile].Piece.Group is null ? [id] : _placed.Where(p => p.Value.Tile == at.Tile).Select(p => p.Key);
    }

    /// <summary>[S-14914] A pick holds whole pieces: a group's every widget with any one of them, in the screen's order.</summary>
    private void Whole()
    {
        var ids = _selection.Ids;
        var all = new List<string>();
        foreach (var id in ids)
        {
            foreach (var mate in Mates(id))
            {
                if (!all.Contains(mate, StringComparer.Ordinal))
                {
                    all.Add(mate);
                }
            }
        }

        if (all.Count != ids.Count)
        {
            _selection.Replace(ScreenViewId, SelectionRules.InView(_screen, all));
        }
    }

    /// <summary>[S-14914] The pick drawn: a card's corners; several, the frame's round them.</summary>
    private void Sync()
    {
        Whole();
        _selected.Clear();
        _selected.UnionWith(_selection.Ids);
        var framed = SelectionRules.Framed(editing: false, _cards.Select(c => (c, _selected.Contains(c.Model.Id), false)));
        _host.Framed = new HashSet<string>(framed.Select(c => c.Model.Id), StringComparer.Ordinal);
        foreach (var card in _cards)
        {
            card.ApplySelection();
        }

        if (framed.Count > 0)
        {
            var box = GridGeometry.PaintedCell(BlockGeometry.Bounds([.. framed.Select(c => c.LiveRect)]), _metrics, _raster);
            _marks.Frame.Show(box, _raster, false, false, cornersOnly: true);
        }
        else
        {
            _marks.Frame.Hide();
        }

#if GALLERY_EDITOR
        PlacePickGrip();
#endif
    }

    /// <summary>The gallery's cards' host: the display's screen and blurred wallpaper, the pick as the cards' selection, nothing persisted.</summary>
    private sealed class Host(Services.Ticker ticker, WidgetGalleryView gallery) : PreviewCardHost(ticker), IWidgetCardHost
    {
        protected override ScreenMetrics? Screen => gallery._metrics.IsUsable ? gallery._metrics : null;

        /// <summary>[S-16724] The quick toggles show this PC's own state.</summary>
        public bool ReadsLive => true;

        public override Backdrop? Backdrop => gallery._backdrop;
    }
}
