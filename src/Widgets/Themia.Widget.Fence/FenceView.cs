using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.Fence;

/// <summary>
/// [S-10900]..[S-10915] [S-13040] A fence as Fences draws one, in Themia's look: its own title bar (the head base, [S-18800]:
/// the name, a click rolls it up, the search icon at its end, [S-10921]) and its body, a region of the desktop icon grid. Its items are not drawn here: each is a desktop
/// icon the host lays on a cell of the body (the owner, 2026-11-19: "the fence should basically just be a helper to align
/// the icon on the underlying engine"), so it looks, selects, drags and drops exactly as a free icon does. The title bar is
/// whole rows of the widget grid and the body whole icon boxes (<see cref="IDesktopFences.Cells"/>, <see cref="FenceGrid"/>).
/// <para>
/// What the fence draws in its body is what is no desktop icon: the files a search fence finds ([S-13023]) and a picture's
/// items (the sample, a render's states), in the same cells by the same layout. What is the fence's own (rolling up, the
/// title, the body's band, drops of files into it) is asked of <see cref="IDesktopFences"/>. A press on the title bar is the
/// card's (it moves the fence, its icons with it); a press on its empty body starts the desktop's band.
/// </para>
/// <para>
/// Split by concern: this file owns the lifecycle, the title bar and the body; <c>.Items.cs</c> the cells it draws (a
/// search's files, a picture's items); <c>.Drop.cs</c> drops of files into the fence.
/// </para>
/// </summary>
internal sealed partial class FenceView : Grid, IWidgetView, IWidgetKeys, IWidgetSurfaceAware, IWidgetContextActions, IWidgetTopEdge, IWidgetGrounds, IWidgetCorners, IWidgetHoldsIcons
{
    private const string Scope = "fence";

    private readonly IWidgetHost _host;

    /// <summary>[S-20210] What the fence stands on, as its card tells: Transparent, its items stand a block apart on cards of their own.</summary>
    private WidgetGround _ground = WidgetGround.Card;

    /// <summary>[S-20210] The boxes last told the card (<see cref="Grounds"/>).</summary>
    private IReadOnlyList<DipRect>? _grounds;

    /// <summary>[S-18800] [S-20290] The title bar on the head base and the body beside it: the fence owns the card's top edge, and a drag of the desktop's icons holds it open.</summary>
    private readonly HeadFrame _frame;

    private HeadView Head => _frame.Head;

    /// <summary>The body: the cells drawn here (a search's files, a picture's items) on a canvas clipped to it.</summary>
    private readonly Grid _body = new() { Background = Fluent.Clear() };

    /// <summary>[S-20214] The item background under every item the body shows, its own cells and the desktop's icons over it alike; under the thumb.</summary>
    private readonly Canvas _fills = new() { IsHitTestVisible = false };

    private readonly Canvas _canvas = new() { Name = InlineFit.ListName, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = true };
    private readonly TextBlock _empty = Family.Text(FamilyType.Caption, ColourRole.TextTertiary);

    /// <summary>
    /// [S-14264] The empty sentence's row: the body's first row of boxes, edge to edge, the sentence centred in it, so an
    /// empty fence's room stands under it as whole rows (WR-1, WR-5), as a list's empty sentence is its first row.
    /// </summary>
    /// <summary>[S-24102] Turns beside "Searching…" while the fence's own search is out.</summary>
    private readonly BusyMark _looking = ToolLine.Busy();

    private readonly Border _emptyRow = new() { VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false };

    /// <summary>[S-13043] Where the body stands in its rows when it has more than it shows: a thin thumb at its right edge ([S-19958] a Horizontal list's along its foot).</summary>
    private readonly Border _thumb = new() { IsHitTestVisible = false };

    private IWidgetSurface? _surface;
    private FenceConfig _config = new();
    private bool _attached;

    public FenceView(IWidgetHost host)
    {
        _host = host;
        _frame = new HeadFrame(ownsTopEdge: true);

        // [S-10921] The search icon searches the fence's items: the host lays the icons it finds ([S-18810]); a search
        // fence's files and a picture's items are the view's own. [S-10910] Its title is its name, renamed in place.
        Head.Searched += OnSearched;
        Head.Renames = OpenTitleBox;
        Head.PickFirst = PickFound;
        Children.Add(_frame);

        _empty.HorizontalAlignment = HorizontalAlignment.Center;
        _empty.VerticalAlignment = VerticalAlignment.Center;
        _empty.TextAlignment = TextAlignment.Center;
        _empty.TextWrapping = TextWrapping.Wrap;
        _empty.TextTrimming = TextTrimming.CharacterEllipsis;
        _empty.Margin = new Thickness(FamilySpace.S3, 0, FamilySpace.S3, 0);
        _empty.IsHitTestVisible = false;
        _thumb.Background = Family.Brush(ColourRole.TextTertiary);
        _body.Children.Add(_fills);
        _body.Children.Add(_canvas);
        Grid.SetColumn(_empty, 1);
        _looking.Margin = new Thickness(FamilySpace.S3, 0, 0, 0);
        _emptyRow.Child = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) } },
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { _looking, _empty },
        };
        ItemMark.Mark(_emptyRow);
        _body.Children.Add(_emptyRow);
        _body.Children.Add(_thumb);
        _frame.Least(static () => OneSize.FormsDecide);
        _frame.Add(_body);

        // [S-24885] The highlight's wash is for the ink on its card.
        ActualThemeChanged += (_, _) => PaintCells();
        SizeChanged += (_, _) => Layout();
    }

    /// <summary>[S-10901] The title bar is the card's top edge: the card adds no inset above it.</summary>
    public bool OwnsTopEdge => true;

    /// <summary>The fence's widget id: what it is asked by. Null in a render.</summary>
    private string? WidgetId => _surface?.WidgetId;

    /// <summary>Whether gestures act: on the desktop, outside edit mode, never in a preview.</summary>
    private bool Acts => _attached && _surface?.EditMode != true && _surface?.IsPreview != true && !_fixture.On && !_host.IsPreview && WidgetId is not null;

    private IDesktopFences Fences => _host.DesktopItems.Fences;

    /// <summary>
    /// [S-13040] The title bar's height and an icon box, in DIPs: the host's for the fence's display (whole grid rows, the box of
    /// the fence's own item size and style, [S-19950]); [S-14263] in a picture the same on the card's grid (<see cref="FenceGrid.OnGrid"/>), so its
    /// body starts on a grid line and its boxes are whole cells, as on the desktop.
    /// </summary>
    private FenceCellsDip Cells
    {
        get
        {
            if (WidgetId is { } id && !_fixture.On && !_host.IsPreview)
            {
                return Fences.Cells(id);
            }

            var grid = ItemGrids.Of(this);
            var (title, box) = FenceGrid.OnGrid(ItemLook.Cell, grid);
            var gap = FenceGrid.GapOf(ItemLook.Kind, _ground) * grid.Pitch;
            return new FenceCellsDip(_config.Head.Place == HeadPlace.Hidden ? 0 : title, box, new SizeDip(gap, gap));
        }
    }

    public void Bind(IWidgetSurface surface) => _surface = surface;

    /// <inheritdoc />
    public event Action? GroundsChanged;

    /// <summary>
    /// [S-20210] The boxes the card paints a card under while the fence is Transparent: each cell the body shows an item on (the
    /// desktop's icons stand over them), an empty fence's sentence its first row's; none rolled up. Null on its card.
    /// </summary>
    public IReadOnlyList<DipRect>? Grounds => _grounds;

    /// <summary>
    /// [S-20210] The card tells what the fence stands on. [S-20217] Transparent, the title bar has no card under it and runs edge
    /// to edge over the items' cards, as every list's head ([S-19904]).
    /// </summary>
    public void ApplyGround(WidgetGround ground)
    {
        _frame.Ground = ground;
        if (ground == _ground && (_grounds is not null) == Apart)
        {
            return;
        }

        _ground = ground;
        _grounds = Apart ? [] : null;
        Layout();
    }

    /// <summary>[S-20219] The card's corners, which the cells the fence draws take while they stand on cards of their own.</summary>
    public void ApplyCorners(CornerRadius corners)
    {
        if (_corners != corners)
        {
            _corners = corners;
            PaintCells();
            Layout();
        }
    }

    private CornerRadius _corners;

    /// <summary>[S-20850] How far a round corner of the card reaches along its edges.</summary>
    private double Corner => Math.Max(_corners.TopRight, _corners.BottomRight);

    /// <summary>[S-20291] Where the body starts in the fence: under its title bar, or on its top edge with the bar at the foot or hidden.</summary>
    private double BodyTop => _config.Head.Place == HeadPlace.Bottom ? 0 : Bar;

    private bool Apart => ItemLayout.Apart(ItemLook.Kind, _ground);

    /// <summary>[S-20210] Tell the card where the items' cards stand now, when that is another than it was told.</summary>
    private void TellGrounds(FenceGrid.Layout layout, int count, List<DipRect> boxes)
    {
        List<DipRect>? grounds = null;
        if (Apart)
        {
            // [S-20844] In a form without icon boxes it is one card, all of it.
            grounds = !FenceForms.HoldsIcons(_form) ? [new DipRect(0, 0, Math.Max(0, ActualWidth), Math.Max(0, ActualHeight))] : [.. boxes];
            if (count == 0 && !RollUps.IsUp(_config) && layout.Rows > 0)
            {
                grounds.Add(new DipRect(0, BodyTop, layout.Width, layout.CellHeight));
            }
        }

        if (grounds is null ? _grounds is not null : _grounds is null || !_grounds.SequenceEqual(grounds))
        {
            _grounds = grounds;
            GroundsChanged?.Invoke();
        }
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        Detach();
        _attached = true;
        _host.DesktopItems.Changed += OnDeskChanged;
        _host.DesktopItems.IconDrawn += OnIconDrawn;
        Strings.Changed += OnLanguage;
        _frame.Attach(_surface);
        _body.PointerPressed += OnBodyPressed;
        _body.PointerWheelChanged += OnBodyWheel;
        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as FenceConfig ?? new FenceConfig();
        Render();

        // [S-13023] A search fence searches when shown, and again when its rules or query changed.
        SearchIfNeeded();
    }

    public void Detach()
    {
        if (!_attached)
        {
            return;
        }

        _attached = false;
        _host.DesktopItems.Changed -= OnDeskChanged;
        _host.DesktopItems.IconDrawn -= OnIconDrawn;
        Strings.Changed -= OnLanguage;
        _body.PointerPressed -= OnBodyPressed;
        _body.PointerWheelChanged -= OnBodyWheel;
        _frame.Detach();
        CancelSearch();
        _searchedFor = null;
        ClearCells();
    }

    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Render();
    }

    /// <summary>The listing or the selection changed: the overview's icons may be others, a search's files their looks.</summary>
    private void OnDeskChanged() => Render();

    /// <summary>[S-21778] An own icon of the fence was drawn another picture: the small ones drawn before are out of date.</summary>
    private void OnIconDrawn(string key)
    {
        if (_config.Items.Contains(key, DesktopItemKeys.Comparer))
        {
            Render();
        }
    }

    // ---- keys ([S-13011]) ---------------------------------------------------------------------------

    /// <summary>The keys with the lease are the desktop's, from this fence (so a paste or a new folder lands here); F2 with no item of it focused renames the fence.</summary>
    public bool HandleKey(WidgetKey key)
    {
        // [S-24250] The user is done with the fence: the files selected in it are let go (its icons are the desktop's one selection).
        if (key == WidgetKey.Escape && _picks.Clear())
        {
            PaintCells();
        }

        if (key == WidgetKey.Escape || !Acts || HeadBusy)
        {
            return false;
        }

        // [S-25060] Another tab, of a search fence too.
        if (key is WidgetKey.NextTab or WidgetKey.PreviousTab)
        {
            if (NextTab(back: key == WidgetKey.PreviousTab) is not { } next)
            {
                return false;
            }

            PickTab(next);
            return true;
        }

        // [S-13023] A search fence's files are its own: its keys work on them.
        if (Searches && key != WidgetKey.Rename)
        {
            return FoundKey(key);
        }

        if (_host.DesktopItems.Key(key, SelectionInput.ShiftHeld(), WidgetId))
        {
            return true;
        }

        if (key == WidgetKey.Rename)
        {
            OpenTitleBox();
            return true;
        }

        return false;
    }

    public bool HandleText(char character) => Acts && !HeadBusy && !Searches && _host.DesktopItems.Type(character);

    /// <summary>[S-10910] [S-10921] The head's box has the keys (a rename, a search): the fence's keys wait.</summary>
    private bool HeadBusy => Head.Renaming || Head.Searching;

    // ---- the card's menu ([S-10911]) ---------------------------------------------------------------

    /// <summary>[S-10911] The fence's own commands on its card's menu: Paste into it and Rename (the bar's), New folder in it, Remove fence.</summary>
    public IReadOnlyList<WidgetAction> ContextActions
    {
        get
        {
            if (!Acts || WidgetId is not { } id)
            {
                return [];
            }

            // [S-13023] A search fence holds no file: nothing is pasted or made in it; it searches again.
            if (Searches)
            {
                return
                [
                    new(Glyphs.Refresh, Str.Common_Refresh.Text(), () => SearchIfNeeded(again: true)),
                    .. Renaming,
                    .. _frame.Actions,
                    .. Everywhere(id),
                    .. TabActions(id),
                    new(Glyphs.Delete, FenceStr.Fence_Remove.Text(), () => _ = RemoveAsync(id), MenuSection.Remove),
                ];
            }

            return
            [
                new(Glyphs.Paste, Str.CtxMenu_Paste.Text(), () => Fences.Paste(id)),
                new(Glyphs.NewFolder, Str.Shell_Files_NewFolder.Text(), () => Fences.NewFolder(id)),
                .. Renaming,
                .. _frame.Actions,
                .. Everywhere(id),
                .. TabActions(id),
                new(Glyphs.Delete, FenceStr.Fence_Remove.Text(), () => _ = RemoveAsync(id), MenuSection.Remove),
            ];
        }
    }

    /// <summary>[S-10911] Rename, while there is a title bar to rename in.</summary>
    private WidgetAction[] Renaming => !HasBar ? [] : [new(Glyphs.Rename, FenceStr.Fence_Rename.Text(), OpenTitleBox)];

    /// <summary>[S-25075] Show on every view, or back on this one alone: where there are several. Its page has the switch too, by the owner's own word.</summary>
    private WidgetAction[] Everywhere(string id)
        => !Fences.SeveralViews ? []
            : [new(Glyphs.View, (_config.EveryView ? FenceStr.Fence_ThisView : FenceStr.Fence_EveryView).Text(), () => Fences.ShowOnEveryView(id, !_config.EveryView))];

    /// <summary>
    /// [S-13009] Remove fence: never a file. With items, it asks first ("Put the 3 items back on the desktop?", Put back
    /// the action); the answer leaves them where it stood, Cancel keeps the fence. An empty fence goes at once.
    /// </summary>
    private async Task RemoveAsync(string id)
    {
        try
        {
            // [S-25056] The whole frame: what every tab holds.
            var count = FenceTabs.Of(_config).Sum(tab => tab.Items.Count);
            if (count == 0 || await ConfirmDialog.AskAsync(this, FenceStr.Fence_PutBack.Plural(count), FenceStr.Fence_PutBack_Action.Text()).ConfigureAwait(true))
            {
                Fences.Remove(id);
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "removing a fence failed", ex);
        }
    }

    // ---- the title bar ([S-10910]; rolling up is the head base's, [S-20160]) -------------------------

    /// <summary>
    /// [S-10910] [S-18802] The title becomes the head's box (F2, a double-click, the menu's Rename): Enter or a click elsewhere
    /// keeps it, Escape takes it back. [S-13950] The box stands in the title's own box (its line, its type, its text edge): the
    /// title bar keeps its height and the chevron and the search icon stay where they are.
    /// </summary>
    private void OpenTitleBox()
    {
        if (Head.Renaming || !HasBar || (!Acts && !_fixture.On))
        {
            return;
        }

        Head.Rename(_config.Name.Length > 0 ? _config.Name : FenceStr.Fence_Label.Text(), kept =>
        {
            if (kept is not null && !_fixture.On && WidgetId is { } id)
            {
                Fences.Rename(id, HeadLayout.CleanTitle(kept, FenceStr.Fence_Label.Text()));
            }
        }, takeKeys: !_fixture.On);
    }

    /// <summary>
    /// [S-10921] The head's search changed: a fence of desktop icons asks the host to lay the icons it finds ([S-18810]); a
    /// search fence's files and a picture's items are filtered here, in the same cells.
    /// </summary>
    private void OnSearched(string query)
    {
        if (!Searches && !_fixture.On && WidgetId is { } id)
        {
            Fences.Search(id, query);
        }

        Render();
    }

    /// <summary>[S-10921] The fence's own items the search finds: the stored order, every one while nothing is typed.</summary>
    private int FoundCount()
        => Head.Query.Length == 0
            ? _config.Items.Count
            : _config.Items.Count(key => HeadSearch.Matches(Head.Query, Fences.ItemOf(key).Name));

    /// <summary>
    /// [S-13020] A left press on the fence's empty body (between its icons, past its last) starts the desktop's band there,
    /// as on empty desktop: it selects this fence's icons (and the free icons and other fences' it reaches) by the
    /// desktop's rules. Never the card's move: the fence moves by its title bar.
    /// </summary>
    private void OnBodyPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!Acts)
        {
            return;
        }

        e.Handled = true;

        // [S-13023] A search fence's files are in no desktop selection: a press on its empty body clears its own.
        if (Searches)
        {
            if (_picks.Clear())
            {
                PaintCells();
            }

            return;
        }

        if (WidgetId is { } id && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _ = Fences.Band(id, e);
        }
    }

    /// <summary>
    /// [S-13043] The wheel over a search fence's body scrolls its files by whole rows. A fence of desktop icons is scrolled by
    /// the surface (the wheel over its icons reaches it there too), so its icons move a row of the grid at once.
    /// </summary>
    private void OnBodyWheel(object sender, PointerRoutedEventArgs e)
    {
        if (!Searches || !Acts)
        {
            return;
        }

        var delta = e.GetCurrentPoint(this).Properties.MouseWheelDelta;
        var layout = CellLayout(_shown.Count);
        var to = (layout with { Scroll = _foundScroll + (delta > 0 ? -1 : 1) }).Clamped(_shown.Count).Scroll;
        e.Handled = true;
        if (to != _foundScroll)
        {
            _foundScroll = to;
            Layout();
        }
    }

    // ---- drawing ------------------------------------------------------------------------------------

    /// <summary>[S-10901] [S-10902] The title bar and the body as the config and the desktop say now.</summary>
    private void Render()
    {
        var all = ShownItems();
        var items = HeadSearch.Filter(all, Head.Query, item => [item.Name]);
        var total = Searches || _fixture.On ? all.Count : _config.Items.Count;
        var count = Searches || _fixture.On ? items.Count : _previewed ?? FoundCount();

        // [S-14315] The title bar is its display's title rows, never past the card's foot (the frame's rule).
        _frame.Band = Cells.Title;
        Head.Title = HeadLayout.Title(_config.Name, FenceStr.Fence_Label.Text());
        ShowTabs();
        (Head.Phrase, Head.PhraseFigure) = FenceFilter.Words(_config.Source, _config.Rules);

        // [S-20166] Rolled up, some of what it holds: the desktop's items by what their icons are drawn from ([S-21778]), else what it draws itself.
        var held = Searches || _fixture.On ? all : [.. _config.Items.Take(HeadOverview.Most).Select(Fences.ItemOf)];
        Head.Overview([.. held.Take(HeadOverview.Most).Select(i => i.Drawn)], (i, side) => OverviewIcon(held[i], side));

        // The empty sentence, centred, would stand over the title bar in a row of no height: it goes while rolled up.
        _empty.Text = total > 0 && count == 0 ? Str.Kit_HeadNoMatch.Text() : Searches && !_fixture.On ? SearchEmptyText() : FenceStr.Fence_Empty.Text();
        var looking = _searching && count == 0 && total == 0;
        _looking.IsActive = looking;
        _looking.Visibility = looking ? Visibility.Visible : Visibility.Collapsed;
        _emptyRow.Visibility = count == 0 && !RollUps.IsUp(_config) ? Visibility.Visible : Visibility.Collapsed;
        SyncCells(items);
        Layout();
        PaintCells();
    }

    /// <summary>[S-10921] How many items the body lays now: what the search finds (all while nothing is typed), [S-20220] what a move held over it would leave.</summary>
    private int LaidCount() => Searches || _fixture.On ? _shown.Count : _previewed ?? FoundCount();

    /// <summary>[S-20461] The light of a drop target over the title bar: made when an icon is first held on it.</summary>
    private Border? _taken;

    /// <inheritdoc />
    public void PreviewTaken(bool taken)
    {
        if (taken && _taken is null)
        {
            _taken = new Border { IsHitTestVisible = false, BorderThickness = new Thickness(SelectionLook.Rows.Border) };
            SelectionChrome.Paint(_taken, new SelectionCue(Selected: false, Hovered: false, DropTarget: true));
            Children.Add(_taken);
        }

        if (_taken is { } light)
        {
            light.Height = !FenceForms.HoldsIcons(_form) ? ActualHeight : Cells.Title;
            light.VerticalAlignment = _config.Head.Place == HeadPlace.Bottom ? VerticalAlignment.Bottom : VerticalAlignment.Top;
            light.CornerRadius = _corners;
            light.Visibility = taken ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    /// <summary>[S-20220] How many items a move still held would leave in the fence; null while none does.</summary>
    private int? _previewed;

    /// <inheritdoc />
    public void PreviewCount(int? count)
    {
        if (_previewed != count)
        {
            _previewed = count;
            Render();
        }
    }

    /// <summary>[S-13040] The body's cells in its own DIPs, beside the title bar: whole icon boxes, from the scroll given.</summary>
    private FenceGrid.Layout CellLayout(int count, int scroll = 0)
    {
        var cells = Cells;
        return FenceGrid.Body(ItemLook.Kind, 0, 0, Math.Max(0, ActualWidth), !FenceForms.HoldsIcons(_form) || RollUps.IsUp(_config) ? 0 : Math.Max(0, ActualHeight - Bar), cells.Box.Width, cells.Box.Height, scroll, cells.Gap.Width, cells.Gap.Height)
            .Clamped(count);
    }

    /// <summary>
    /// [S-13040] [S-13043] The cells it draws (a search's files, a picture's items) on the body's grid, and the thumb that
    /// says where the body stands in its rows (a fence of desktop icons: its config's scroll, the host's).
    /// </summary>
    private void Layout()
    {
        Stand();
        var count = LaidCount();
        var layout = CellLayout(count, Searches ? _foundScroll : _fixture.On ? 0 : _config.Scroll);
        if (Searches)
        {
            _foundScroll = layout.Scroll;
        }

        for (var i = 0; i < _shown.Count; i++)
        {
            if (_cells.TryGetValue(_shown[i], out var view))
            {
                var (x, y, w, h) = layout.Cell(i);
                view.Root.Visibility = layout.Shows(i) ? Visibility.Visible : Visibility.Collapsed;
                Canvas.SetLeft(view.Root, x);
                Canvas.SetTop(view.Root, y);
                view.Root.Width = w;
                view.Root.Height = h;

                // [S-5614] As the desktop's own icons: the name wraps in the box as drawn, two neighbours' names a step apart.
                view.Name.MaxWidth = ItemLook.NameWidth(w);
            }
        }

        // [S-14264] In a List's row, 30 at its lowest, the sentence is one line; in a taller box, and in a List too narrow for
        // it on one line, it wraps.
        _empty.MaxLines = 0;
        _empty.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        var oneLine = ItemLook.IsRow && _empty.DesiredSize.Width <= ActualWidth;
        _empty.MaxLines = oneLine ? 1 : 0;
        _emptyRow.Height = ItemLook.IsRow && !oneLine ? Math.Min(layout.Height, 2 * layout.CellHeight) : layout.CellHeight;
        if (!FenceForms.HoldsIcons(_form))
        {
            _emptyRow.Height = Math.Max(0, ActualHeight - Bar);
        }

        _canvas.Width = Math.Max(0, ActualWidth);
        _canvas.Height = Math.Max(0, layout.Height);
        _canvas.Clip = new Microsoft.UI.Xaml.Media.RectangleGeometry { Rect = new Windows.Foundation.Rect(0, 0, _canvas.Width, _canvas.Height) };

        var steps = layout.Steps(count);
        if (layout.Rows > 0 && steps > layout.Page)
        {
            // [S-19958] Down the right edge over the rows it shows; a Horizontal list's along the foot of its line. [S-20850] Never in a
            // round corner of the card: clear of it at each end no title bar stands at, and beside the boxes where no card is under them.
            var along = layout.Line ? (layout.Columns * layout.PitchX) - layout.GapX : (layout.Rows * layout.PitchY) - layout.GapY;
            var (clearStart, clearEnd) = Apart ? (0, 0) : layout.Line
                ? (BodyTop + layout.CellHeight > ActualHeight - Corner ? Corner : 0, along > ActualWidth - Corner ? Corner : 0)
                : (BodyTop > 0 ? 0 : Corner, Math.Max(0, Corner - Math.Max(0, ActualHeight - BodyTop - along)));
            var track = Math.Max(FamilySpace.S3, along - clearStart - clearEnd);
            var length = Math.Max(FamilySpace.S3, track * layout.Page / steps);
            var at = clearStart + ((track - length) * layout.Scroll / Math.Max(1, steps - layout.Page));
            (_thumb.Width, _thumb.Height) = layout.Line ? (length, FamilySpace.S1) : (FamilySpace.S1, length);
            var beside = Apart && !layout.Line;
            _thumb.HorizontalAlignment = layout.Line || beside ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            _thumb.VerticalAlignment = VerticalAlignment.Top;
            _thumb.Margin = layout.Line ? new Thickness(at, layout.CellHeight - FamilySpace.S1, 0, 0)
                : new Thickness(beside ? Math.Max(0, (layout.Columns * layout.PitchX) - layout.GapX - FamilySpace.S1) : 0, at, 0, 0);
            _thumb.Visibility = Visibility.Visible;
        }
        else
        {
            _thumb.Visibility = Visibility.Collapsed;
        }

        var boxes = ItemBoxes(layout, count);
        FillItems(boxes);
        TellGrounds(layout, count, boxes);
    }

    /// <summary>[S-20210] The boxes of the items the body shows, in the fence's DIPs; none rolled up.</summary>
    private List<DipRect> ItemBoxes(FenceGrid.Layout layout, int count)
    {
        var shown = RollUps.IsUp(_config) ? 0 : Math.Min(layout.Shown, Math.Max(0, count - layout.First));
        return [.. Enumerable.Range(layout.First, shown).Select(layout.Cell).Select(c => new DipRect(c.X, BodyTop + c.Y, c.W, c.H))];
    }

    /// <summary>
    /// [S-20214] The fence's item background under each item, the row fill of its card's palette (Default: nothing drawn). The
    /// fence's and not the icon's to draw: it stays inside the fence's round corners and under its thumb.
    /// </summary>
    private void FillItems(List<DipRect> boxes)
    {
        while (_fills.Children.Count > boxes.Count)
        {
            _fills.Children.RemoveAt(_fills.Children.Count - 1);
        }

        while (_fills.Children.Count < boxes.Count)
        {
            // In the tree first: painted outside it, a fill wears the app's layer until it loads, not this card's.
            var fill = new Grid();
            _fills.Children.Add(fill);
            ItemFill.Paint(fill, ItemRole.Row);
        }

        for (var i = 0; i < boxes.Count; i++)
        {
            var fill = (Grid)_fills.Children[i];
            (fill.Width, fill.Height) = (boxes[i].Width, boxes[i].Height);
            fill.CornerRadius = Apart ? _corners : default;
            Canvas.SetLeft(fill, boxes[i].X);
            Canvas.SetTop(fill, boxes[i].Y - BodyTop);
        }
    }
}
