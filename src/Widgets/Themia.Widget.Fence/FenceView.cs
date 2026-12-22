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
/// the name, how many items, a click rolls it up, the search icon at its end, [S-10921]) over its body, a region of the desktop icon grid. Its items are not drawn here: each is a desktop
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
internal sealed partial class FenceView : Grid, IWidgetView, IWidgetKeys, IWidgetSurfaceAware, IWidgetContextActions, IWidgetTopEdge, IWidgetGrounds, IWidgetCorners
{
    private const string Scope = "fence";

    private readonly IWidgetHost _host;

    /// <summary>[S-20210] What the fence stands on, as its card tells: Transparent, its items stand a block apart on cards of their own.</summary>
    private WidgetGround _ground = WidgetGround.Card;

    /// <summary>[S-20210] The boxes last told the card (<see cref="Grounds"/>).</summary>
    private IReadOnlyList<DipRect>? _grounds;

    /// <summary>
    /// [S-18800] The title bar: the head base (the name, the count and the chevron after it, the search icon at its end; [S-14263]
    /// its hairline on its foot, ink the layout dump sees, so nothing reads as room under the title).
    /// </summary>
    private readonly HeadView _titleBar = new();
    private readonly TextBlock _count = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly FontIcon _chevron = Family.Glyph(Glyphs.ChevronDown, FamilyShape.Icon, ColourRole.TextSecondary);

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
    private readonly Border _emptyRow = new() { VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false };

    /// <summary>[S-13043] Where the body stands in its rows when it has more than it shows: a thin thumb at its right edge ([S-19958] a Horizontal list's along its foot).</summary>
    private readonly Border _thumb = new() { IsHitTestVisible = false };

    private IWidgetSurface? _surface;
    private FenceConfig _config = new();
    private bool _attached;

    /// <summary>[S-10913] The fence opened by the pointer resting on it (hover peek): it rolls up again when the pointer leaves.</summary>
    private bool _peeking;

    /// <summary>[S-10913] While peeking with the pointer over one of the fence's icons: the window's root, heard for the pointer leaving the fence.</summary>
    private UIElement? _peekWatch;

    /// <summary>[S-1881] The handler on the root, held: <c>RemoveHandler</c> removes only the delegate object that was added.</summary>
    private readonly PointerEventHandler _peekMoved;

    /// <summary>[S-10912] A click on the title that a double-click may follow: the double-click takes its roll-up back.</summary>
    private bool _titleToggled;

    public FenceView(IWidgetHost host)
    {
        _host = host;
        _peekMoved = OnPeekMoved;
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        _count.VerticalAlignment = VerticalAlignment.Center;
        _chevron.VerticalAlignment = VerticalAlignment.Center;

        // [S-19959] The head's own rule for what follows the title ([S-18800], a tool line's fold): the count, an informing
        // label, gives way before the title is cut, then the chevron, in a line button's box.
        _chevron.Width = FamilyShape.LineButton;
        var trail = new LineParts();
        trail.Add(LinePartKind.Label, _count);
        trail.Add(LinePartKind.Button, _chevron);
        _titleBar.Trail = trail;

        // [S-10921] The search icon searches the fence's items: the host lays the icons it finds ([S-18810]); a search
        // fence's files and a picture's items are the view's own.
        _titleBar.Searched += OnSearched;
        _titleBar.Keys = on => _surface?.RequestTextInput(on);

        // [S-14315] The title bar is the fence's first row: a band from the card's left edge to its right on its top, its
        // own padding round the name (12 at the sides, the name centred in its grid rows as a row's text is in its band).
        Children.Add(_titleBar);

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
        _emptyRow.Child = _empty;
        ItemMark.Mark(_emptyRow);
        _body.Children.Add(_emptyRow);
        _body.Children.Add(_thumb);
        SetRow(_body, 1);
        Children.Add(_body);

        SizeChanged += (_, _) =>
        {
            OnRollSized();
            Layout();
        };
    }

    /// <summary>[S-13028] The roll-up the body was last drawn for; null before the first.</summary>
    private bool? _shownRolled;

    /// <summary>[S-13028] Rolled up and the card still gliding down to its title bar: the body stays till it is there.</summary>
    private bool _rolling;

    /// <summary>[S-13028] The card reached its title bar's height: the rolled-up body goes.</summary>
    private void OnRollSized()
    {
        if (_rolling && ActualHeight <= Cells.Title + 1)
        {
            _rolling = false;
            _body.Visibility = Visibility.Collapsed;
        }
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
            return new FenceCellsDip(title, box, new SizeDip(gap, gap));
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
        if (ground == _ground && (_grounds is not null) == Apart)
        {
            return;
        }

        _ground = ground;

        // The head's own rule follows an item list (HeadView.Over); the fence has none, so it states the same two edges: the title
        // on the card's, the search icon's button ending on it.
        var side = HeadLayout.SideInset(Apart);
        _titleBar.Padding = new Thickness(side, 0, side + HeadLayout.ButtonOverhang - HeadLayout.Overhang(Apart), 0);
        _titleBar.InvalidateMeasure();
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

    private bool Apart => ItemLayout.Apart(ItemLook.Kind, _ground);

    /// <summary>[S-20210] Tell the card where the items' cards stand now, when that is another than it was told.</summary>
    private void TellGrounds(FenceGrid.Layout layout, int count, List<DipRect> boxes)
    {
        List<DipRect>? grounds = null;
        if (Apart)
        {
            grounds = [.. boxes];
            if (count == 0 && !_config.RolledUp && layout.Rows > 0)
            {
                grounds.Add(new DipRect(0, Cells.Title, layout.Width, layout.CellHeight));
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
        Strings.Changed += OnLanguage;
        _titleBar.Tapped += OnTitleTapped;
        _titleBar.DoubleTapped += OnTitleDoubleTapped;
        _body.PointerPressed += OnBodyPressed;
        _body.PointerWheelChanged += OnBodyWheel;
        PointerEntered += OnPointerEntered;
        PointerExited += OnPointerExited;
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
        Strings.Changed -= OnLanguage;
        _titleBar.Tapped -= OnTitleTapped;
        _titleBar.DoubleTapped -= OnTitleDoubleTapped;
        _body.PointerPressed -= OnBodyPressed;
        _body.PointerWheelChanged -= OnBodyWheel;
        PointerEntered -= OnPointerEntered;
        PointerExited -= OnPointerExited;
        WatchPeek(false);
        _titleBar.EndRename(null);
        _titleBar.CloseSearch();
        CancelSearch();
        _searchedFor = null;
        ClearCells();
    }

    private void OnLanguage(Locale locale)
    {
        _titleBar.Relabel();
        Render();
    }

    /// <summary>The listing or the selection changed: the count may be another, a search's files their looks.</summary>
    private void OnDeskChanged() => Render();

    // ---- keys ([S-13011]) ---------------------------------------------------------------------------

    /// <summary>The keys with the lease are the desktop's, from this fence (so a paste or a new folder lands here); F2 with no item of it focused renames the fence.</summary>
    public bool HandleKey(WidgetKey key)
    {
        if (key == WidgetKey.Escape || !Acts || HeadBusy)
        {
            return false;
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
    private bool HeadBusy => _titleBar.Renaming || _titleBar.Searching;

    public bool KeepsSelectionWhenLeft => true;

    // ---- the card's menu ([S-10911]) ---------------------------------------------------------------

    /// <summary>[S-10911] The fence's own commands on its card's menu: Paste and New folder into it, Rename, Roll up, Remove fence.</summary>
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
                    new(Glyphs.Rename, FenceStr.Fence_Rename.Text(), OpenTitleBox),
                    new(_config.RolledUp ? Glyphs.ChevronDown : Glyphs.ChevronUp, (_config.RolledUp ? FenceStr.Fence_Unroll : FenceStr.Fence_RollUp).Text(), () => Fences.RollUp(id, !_config.RolledUp)),
                    new(Glyphs.Delete, FenceStr.Fence_Remove.Text(), () => _ = RemoveAsync(id)),
                ];
            }

            return
            [
                new(Glyphs.Paste, Str.CtxMenu_Paste.Text(), () => Fences.Paste(id)),
                new(Glyphs.NewFolder, Str.Shell_Files_NewFolder.Text(), () => Fences.NewFolder(id)),
                new(Glyphs.Rename, FenceStr.Fence_Rename.Text(), OpenTitleBox),
                new(_config.RolledUp ? Glyphs.ChevronDown : Glyphs.ChevronUp, (_config.RolledUp ? FenceStr.Fence_Unroll : FenceStr.Fence_RollUp).Text(), () => Fences.RollUp(id, !_config.RolledUp)),
                new(Glyphs.Delete, FenceStr.Fence_Remove.Text(), () => _ = RemoveAsync(id)),
            ];
        }
    }

    /// <summary>
    /// [S-13009] Remove fence: never a file. With items, it asks first ("Put the 3 items back on the desktop?", Put back
    /// the action); the answer leaves them where it stood, Cancel keeps the fence. An empty fence goes at once.
    /// </summary>
    private async Task RemoveAsync(string id)
    {
        try
        {
            var count = _config.Items.Count;
            if (count == 0 || await ConfirmFlyout.AskAsync(_titleBar, FenceStr.Fence_PutBack.Plural(count), FenceStr.Fence_PutBack_Action.Text()).ConfigureAwait(true))
            {
                Fences.Remove(id, putBack: true);
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "removing a fence failed", ex);
        }
    }

    // ---- the title bar ([S-10910], [S-10912], [S-10913]) ------------------------------------------

    /// <summary>[S-10912] A click on the title rolls the fence up or unrolls it (the setting's); one that peeked it open keeps it open.</summary>
    private void OnTitleTapped(object sender, TappedRoutedEventArgs e)
    {
        _titleToggled = false;
        if (!Acts || HeadBusy || WidgetId is not { } id)
        {
            return;
        }

        if (_peeking)
        {
            _peeking = false;
            WatchPeek(false);
            return;
        }

        if (_config.RollUpOnClick)
        {
            _titleToggled = true;
            Fences.RollUp(id, !_config.RolledUp);
        }
    }

    /// <summary>[S-10910] A double-click on the title renames the fence (the click before it rolled nothing for good: taken back).</summary>
    private void OnTitleDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if (!Acts || HeadBusy || WidgetId is not { } id)
        {
            return;
        }

        e.Handled = true;
        if (_titleToggled)
        {
            _titleToggled = false;
            Fences.RollUp(id, !_config.RolledUp);
        }

        OpenTitleBox();
    }

    /// <summary>[S-10913] The pointer rests on a rolled-up fence: it opens while the pointer is over it.</summary>
    private void OnPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        WatchPeek(false);
        if (Acts && _config.RolledUp && _config.HoverPeek && WidgetId is { } id && !_peeking)
        {
            _peeking = true;
            Fences.RollUp(id, false);
        }
    }

    /// <summary>
    /// [S-10913] The pointer left a fence it peeked open: it rolls up again (unless a drag or a rename holds it). Onto one of
    /// its own icons (drawn over the card) it has not left: the window's root is heard till the pointer leaves the fence.
    /// </summary>
    private void OnPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (!_peeking)
        {
            return;
        }

        if (Inside(e.GetCurrentPoint(this).Position))
        {
            WatchPeek(true);
            return;
        }

        EndPeek();
    }

    /// <summary>[S-10913] Roll a peeked fence up again, unless its rename box or a drag holds it.</summary>
    private void EndPeek()
    {
        WatchPeek(false);
        if (_peeking && WidgetId is { } id && !HeadBusy && !Fences.DeskDragRunning)
        {
            _peeking = false;
            Fences.RollUp(id, true);
        }
    }

    private bool Inside(Windows.Foundation.Point at) => at.X >= 0 && at.Y >= 0 && at.X < ActualWidth && at.Y < ActualHeight;

    /// <summary>[S-10913] Hear the window's root (every pointer move, handled or not) while the pointer is over the fence's icons.</summary>
    private void WatchPeek(bool on)
    {
        if (_peekWatch is { } watched)
        {
            watched.RemoveHandler(PointerMovedEvent, _peekMoved);
            _peekWatch = null;
        }

        if (on && XamlRoot?.Content is UIElement root)
        {
            root.AddHandler(PointerMovedEvent, _peekMoved, handledEventsToo: true);
            _peekWatch = root;
        }
    }

    private void OnPeekMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!Inside(e.GetCurrentPoint(this).Position))
        {
            EndPeek();
        }
    }

    /// <summary>
    /// [S-10910] [S-18802] The title becomes the head's box (F2, a double-click, the menu's Rename): Enter or a click elsewhere
    /// keeps it, Escape takes it back. [S-13950] The box stands in the title's own box (its line, its type, its text edge): the
    /// title bar keeps its height and the count, the chevron and the search icon stay where they are.
    /// </summary>
    private void OpenTitleBox()
    {
        if (_titleBar.Renaming || (!Acts && !_fixture.On))
        {
            return;
        }

        _titleBar.Rename(_config.Name.Length > 0 ? _config.Name : FenceStr.Fence_Label.Text(), kept =>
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
        => _titleBar.Query.Length == 0
            ? _config.Items.Count
            : _config.Items.Count(key => HeadSearch.Matches(_titleBar.Query, _host.DesktopItems.Find(key)?.Name ?? DesktopItemKeys.FallbackName(key)));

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

    /// <summary>
    /// [S-14315] The title bar's height: its grid rows, never past the card's foot. Rolled up, the card is the title bar
    /// alone (on the desktop its rows exactly; a picture lays it at the sizing's 28 unfitted), so the bar, the fence's first
    /// row, is never cut by its own card.
    /// </summary>
    private double TitleHeight() => double.IsFinite(_room) && _room > 0 ? Math.Min(Cells.Title, _room) : Cells.Title;

    /// <summary>[S-14315] The height the card gives the view, as the last measure was given it (its own box may be taller).</summary>
    private double _room = double.PositiveInfinity;

    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size availableSize)
    {
        _room = availableSize.Height;
        _titleBar.Band = TitleHeight();

        return base.MeasureOverride(availableSize);
    }

    /// <summary>[S-10901] [S-10902] The title bar and the body as the config and the desktop say now.</summary>
    private void Render()
    {
        var all = ShownItems();
        var items = HeadSearch.Filter(all, _titleBar.Query, item => [item.Name]);
        var total = Searches || _fixture.On ? all.Count : _config.Items.Count;
        var count = Searches || _fixture.On ? items.Count : FoundCount();
        _titleBar.Title = HeadLayout.Title(_config.Name, FenceStr.Fence_Label.Text());
        _count.Text = FenceStr.Fence_Count.Plural(total);
        _titleBar.InvalidateMeasure();
        _chevron.Glyph = _config.RolledUp ? Glyphs.ChevronDown : Glyphs.ChevronUp;
        _titleBar.Divided = !_config.RolledUp;
        _titleBar.Band = TitleHeight();

        // [S-13028] Rolled up just now, the body stays while the card's foot glides up over it (its row the title bar's
        // leftover), so what it draws is covered rather than gone at once; it goes when the card is down to its title bar
        // (OnRollSized). Let down, it is there at once and the foot glides down to show it. The empty sentence, centred,
        // would stand over the title bar in a row of no height: it goes while rolled up.
        _rolling = _config.RolledUp && (_rolling || (_shownRolled == false && _attached && !_fixture.On));
        _shownRolled = _config.RolledUp;
        _body.Visibility = !_config.RolledUp || _rolling ? Visibility.Visible : Visibility.Collapsed;
        _empty.Text = total > 0 && count == 0 ? Str.Kit_HeadNoMatch.Text() : Searches && !_fixture.On ? SearchEmptyText() : FenceStr.Fence_Empty.Text();
        _emptyRow.Visibility = count == 0 && !_config.RolledUp ? Visibility.Visible : Visibility.Collapsed;
        SyncCells(items);
        Layout();
        PaintCells();
    }

    /// <summary>[S-10921] How many items the body lays now: what the search finds (all while nothing is typed).</summary>
    private int LaidCount() => Searches || _fixture.On ? _shown.Count : FoundCount();

    /// <summary>[S-13040] The body's cells in the fence's DIPs: under the title bar, whole icon boxes, from the scroll given.</summary>
    private FenceGrid.Layout CellLayout(int count, int scroll = 0)
    {
        var cells = Cells;
        return FenceGrid.Body(ItemLook.Kind, 0, 0, Math.Max(0, ActualWidth), _config.RolledUp ? 0 : Math.Max(0, ActualHeight - cells.Title), cells.Box.Width, cells.Box.Height, scroll, cells.Gap.Width, cells.Gap.Height)
            .Clamped(count);
    }

    /// <summary>
    /// [S-13040] [S-13043] The cells it draws (a search's files, a picture's items) on the body's grid, and the thumb that
    /// says where the body stands in its rows (a fence of desktop icons: its config's scroll, the host's).
    /// </summary>
    private void Layout()
    {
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

        // [S-14264] In a List's row, 30 at its lowest, the sentence is one line; in a taller box it wraps.
        _empty.MaxLines = ItemLook.IsRow ? 1 : 0;
        _emptyRow.Height = layout.CellHeight;
        _canvas.Width = Math.Max(0, ActualWidth);
        _canvas.Height = Math.Max(0, layout.Height);
        _canvas.Clip = new Microsoft.UI.Xaml.Media.RectangleGeometry { Rect = new Windows.Foundation.Rect(0, 0, _canvas.Width, _canvas.Height) };

        var steps = layout.Steps(count);
        if (layout.Rows > 0 && steps > layout.Page)
        {
            // [S-19958] Down the right edge over the rows it shows; a Horizontal list's along the foot of its line.
            var track = layout.Line ? (layout.Columns * layout.PitchX) - layout.GapX : (layout.Rows * layout.PitchY) - layout.GapY;
            var length = Math.Max(FamilySpace.S3, track * layout.Page / steps);
            var at = (track - length) * layout.Scroll / Math.Max(1, steps - layout.Page);
            (_thumb.Width, _thumb.Height) = layout.Line ? (length, FamilySpace.S1) : (FamilySpace.S1, length);
            _thumb.HorizontalAlignment = layout.Line ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            _thumb.VerticalAlignment = VerticalAlignment.Top;
            _thumb.Margin = layout.Line ? new Thickness(at, layout.CellHeight - FamilySpace.S1, 0, 0) : new Thickness(0, at, 0, 0);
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
        var shown = _config.RolledUp ? 0 : Math.Min(layout.Shown, Math.Max(0, count - layout.First));
        return [.. Enumerable.Range(layout.First, shown).Select(layout.Cell).Select(c => new DipRect(c.X, Cells.Title + c.Y, c.W, c.H))];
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
            var fill = new Grid();
            ItemFill.Paint(fill, ItemRole.Row);
            _fills.Children.Add(fill);
        }

        for (var i = 0; i < boxes.Count; i++)
        {
            var fill = (Grid)_fills.Children[i];
            (fill.Width, fill.Height) = (boxes[i].Width, boxes[i].Height);
            fill.CornerRadius = Apart ? _corners : default;
            Canvas.SetLeft(fill, boxes[i].X);
            Canvas.SetTop(fill, boxes[i].Y - Cells.Title);
        }
    }
}
