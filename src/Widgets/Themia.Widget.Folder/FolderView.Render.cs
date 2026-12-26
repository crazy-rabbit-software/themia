using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml;
using Themia.App.Services;
using Themia.App.Services.Files;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Folder;
using Windows.Foundation;

namespace Themia.App.Widgets;

/// <summary>
/// [S-1323] Drawing, on the family's blocks ([S-6711], [S-6713]): the header's parts, the path, the
/// ladder, the rows (the item base's row, the details' its table row, with the file's own icon) and the desktop icon cells ([S-19962]),
/// icons, the Status row.
/// </summary>
internal partial class FolderView
{
    private readonly List<ItemVisual> _visuals = [];
    private readonly List<IDisposable> _hovers = [];

    /// <summary>[S-1326] [S-18820] The head (root [S-18800]): the folder's name, the ring, the git badge, at most two buttons, the search icon.</summary>
    private readonly HeadFrame _frame = new();

    private HeadView Head => _frame.Head;

    private LineParts _parts = null!;
    private ProgressRing _busy = null!;
    private TextBlock _noteText = null!;
    private Border _backButton = null!;
    private Border _upButton = null!;
    private Border _sortButton = null!;
    private Border _crumbHost = null!;
    private StackPanel _crumbs = null!;
    private Grid _columnHeader = null!;
    private ScrollViewer _scroll = null!;
    private Grid _scrollContent = null!;
    private Panel _items = null!;
    private Canvas _overlay = null!;
    private SelectionLabel _fullName = null!;
    private KitStatePanel _status = null!;

    /// <summary>[S-24243] What stands in the list's place while a search has found nothing yet: how far it is, and rows to come.</summary>
    private Grid? _searching;
    private TextBlock? _searchedText;
    private ScrollFade? _fade;

    /// <summary>What the list is laid in: the card, and on a Transparent one its rows' own insets beside it ([S-20851]).</summary>
    private WidgetArea _area;

    /// <summary>The card's box under its top inset.</summary>
    private WidgetArea _card;
    private FolderPlan? _plan;
    private string _itemsKey = string.Empty;
    private IReadOnlyList<FolderEntry> _shown = [];
    private int _total;
    private int _renderGeneration;
    private string _search = string.Empty;

    /// <summary>One drawn item: what it shows, and the elements a selection or a late icon changes.</summary>
    private sealed class ItemVisual
    {
        public required FolderEntry Entry { get; init; }

        public required int Index { get; init; }

        public required Border Root { get; init; }

        /// <summary>[S-6627] The selection's mark: behind the row or the cell, over all of it and over its item fill.</summary>
        public required Border Chrome { get; init; }

        /// <summary>Dimmed while the item is cut; the row itself carries the scroll fade's opacity.</summary>
        public required FrameworkElement Content { get; init; }

        /// <summary>[S-6631] The icon slot: the kind's glyph until the shell's icon (or a thumbnail) comes.</summary>
        public required IconSlot Icon { get; init; }

        /// <summary>The name: what a rename's box stands in for ([S-1331], [S-13950]).</summary>
        public required TextBlock Name { get; init; }

        /// <summary>A cell, not a row: its name may be shown in full when selected ([S-6629]).</summary>
        public bool Tile { get; init; }

        /// <summary>The row's one list item, which an age, a count or a repository's state that comes in later is written to; null for a cell.</summary>
        public ItemView? Row { get; init; }

        /// <summary>[S-22200] What a list's item says now.</summary>
        public FileFacts? Facts { get; set; }

        public bool Hovered { get; set; }

        public bool DropTarget { get; set; }
    }

    // ---- chrome ---------------------------------------------------------------------------------

    private void BuildChrome()
    {
        var body = _frame.Body;
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        // [S-1323] The path: a row of 28 at the side inset.
        _crumbs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S1, VerticalAlignment = VerticalAlignment.Center };
        _crumbHost = new Border
        {
            Child = _crumbs,
            Height = FolderLayout.BreadcrumbHeight,
            Padding = Family.SideInset,
            Visibility = Visibility.Collapsed,
        };
        SetRow(_crumbHost, 0);

        // [S-7034] The details table's titles: a Caption line over the columns, as the kit's table.
        _columnHeader = new Grid
        {
            Height = FolderLayout.ColumnHeaderHeight,
            Padding = new Thickness(FamilySpace.Inset, 0, FamilySpace.Inset, 0),
            Visibility = Visibility.Collapsed,
            Background = Family.Brush(ColourRole.Clear),
        };
        SetRow(_columnHeader, 1);

        _items = new LanePanel();

        // [S-6629] The layer a selected tile's full name is laid on, over the items.
        _overlay = new Canvas { IsHitTestVisible = false };
        _fullName = new SelectionLabel(_overlay);

        // Clear, not null: the empty area below the items must still take presses (the
        // background menu, a click that clears the selection) and drops.
        _scrollContent = new Grid { Background = Family.Brush(ColourRole.Clear), Children = { _items, _overlay } };

        _scroll = new ScrollViewer
        {
            Content = _scrollContent,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalScrollMode = ScrollMode.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        SetRow(_scroll, 2);

        // [S-1887] Rows are built as the list scrolls toward them, and when the tile grows.
        _scroll.ViewChanged += (_, _) => RealizeMore();
        _scroll.SizeChanged += (_, _) =>
        {
            FillViewport();
            RealizeMore();
        };

        // [S-1334] [S-6714] [S-15779] A folder with nothing to show says which state it is in the kit's state row where its
        // first item would be, its rows kept empty under it (WR-10).
        // [S-18670] The message stands in the list's place under the tool line, its box the list's (it keeps the inset inside):
        // the panel stands the inset lower to take back the message's own lift onto a card's top edge (HeadView.Under).
        _status = new KitStatePanel(_widgetHost) { Visibility = Visibility.Collapsed };
        SetRow(_status, 2);

        FillHead();

        // [S-20842] The list's own forms say where the title bar stands (FolderForms); the frame keeps it there.
        _frame.Least(static () => OneSize.FormsDecide);
        _frame.Add(_crumbHost);
        _frame.Add(_columnHeader);
        _frame.Add(_scroll);
        _frame.Message(_status);
        _frame.SmallFace(_small, size => FolderForms.IsSmall(_config, size.Width, size.Height, _card.Grid()));
        Children.Add(_frame);

        _fade = new ScrollFade(_scroll, _items);
        AttachInput();
    }

    /// <summary>
    /// [S-20250] The head's parts and search; where it stands is the frame's (root [S-20290]), every other part of the view in the
    /// rows of the frame's body.
    /// </summary>
    private void FillHead()
    {
        // [S-1326] [S-6710] [S-18820] The head on the card's top edge (root [S-18800]): the folder's name as its title, the busy
        // ring, the git badge as its informing label and at most two buttons, wanted by FolderLayout.Header and folded by the
        // tool line's rule, then the search icon, which turns the head into the search ([S-1326], root [S-18803]).
        _parts = new LineParts();
        var parts = _parts;
        _busy = parts.Add(LinePartKind.Busy, ToolLine.Busy());
        _noteText = parts.Add(LinePartKind.Label, ToolLine.Note(string.Empty));
        _backButton = parts.Add(LinePartKind.Button, ToolLine.Button(Glyphs.Back, Str.Common_Back.Text(), GoBack));
        _upButton = parts.Add(LinePartKind.Button, ToolLine.Button(Glyphs.MoveUp, FolderStr.WidgetsB_Folder_UpTip.Text(), GoUp));
        _sortButton = parts.Add(LinePartKind.Button, ToolLine.Button(Glyphs.Sort, FolderStr.WidgetsB_Folder_ReverseTip.Text(), () => Edit(c => c.Descending = !c.Descending)));
        foreach (var part in new FrameworkElement[] { _busy, _noteText, _backButton, _upButton, _sortButton })
        {
            parts.Want(part, false);
        }

        Head.Trail = parts;

        // [S-13606] [S-13607] The search's keys: Enter or Down opens the first item shown; Escape closes it.
        Head.Searched += OnSearchTyped;
        Head.PickFirst = () =>
        {
            if (_shown.Count > 0)
            {
                OpenEntry(_shown[0]);
            }
        };
    }

    // ---- the ladder -----------------------------------------------------------------------------

    /// <inheritdoc />
    public void ApplySize(WidgetArea area)
    {
        _card = area;
        _area = area;
        Lay();
    }

    /// <summary>
    /// [S-1323] One layout pass: the plan for this size, the chrome it shows, and a rebuild of the
    /// items only when what they look like changed (a resize that keeps the same columns and cells
    /// moves nothing).
    /// </summary>
    private void Lay()
    {
        if (!_area.IsMeasured)
        {
            return;
        }

        var plan = PlanNow();
        ApplyChrome(plan);

        if (ItemsKey(plan) != _itemsKey)
        {
            Render();
        }
    }

    /// <summary>[S-20842] The plan of the card's size: its form first, the head standing or gone with it.</summary>
    private FolderPlan PlanNow()
    {
        var form = FormNow();

        // [S-20851] On a Transparent card rows run their inset past its edges, so their words line up with it; cells of icons, whose
        // first stands on the edge, and a list drawn as one item stay in it, the head then edge to edge over them.
        var rows = _bare && IsList && _config.Style != FolderStyle.Grid;
        _area = rows ? _card with { Width = _card.Width + (2 * FamilySpace.Inset) } : _card;
        var side = rows ? -FamilySpace.Inset : 0;
        _frame.Margin = _frame.Margin with { Left = side, Right = side };
        _frame.Apart = _bare && !rows;
        _small.MaxHeight = FolderForms.FaceTall(_card.Width, _card.Height + FamilySpace.Inset, _card.Grid());
        _frame.Size(_area);
        return _plan = FolderLayout.Plan(_area, _config, _shown.Count, _shown.Any(e => !e.IsDirectory), Navigates, _place?.Git is not null, form, _nameWidth, ColumnWidth);
    }

    private string ItemsKey(FolderPlan plan)
    {
        var grid = plan.Grid is { } g ? $"{g.Columns}|{Math.Round(g.Width)}|{g.Icon}|{g.Named}" : "-";

        // [S-16976] The table's columns are laid across the card's width: a wider card lays its rows again.
        var table = _config.Style == FolderStyle.Details ? Math.Round(_area.Width).ToString(System.Globalization.CultureInfo.InvariantCulture) : "-";
        return $"{_config.Style}|{plan.Modified}|{plan.Lanes}|{plan.Paths}|{string.Join(',', plan.Columns)}|{grid}|{table}";
    }

    private void ApplyChrome(FolderPlan plan)
    {
        _crumbHost.Visibility = plan.Breadcrumb ? Visibility.Visible : Visibility.Collapsed;
        var cells = _area.Grid(XamlRoot?.RasterizationScale ?? 1);
        _columnHeader.Visibility = plan.ColumnHeader ? Visibility.Visible : Visibility.Collapsed;

        // [S-14102] The path's and the titles' bands end on grid lines, so the rows under them start on one.
        _crumbHost.Height = FolderLayout.CrumbBand(cells, plan.Place);
        _columnHeader.Height = FolderLayout.HeaderBand(cells, FolderLayout.OverTitles(cells, plan.Breadcrumb, plan.Place));

        // [S-6712] [S-6713] [S-14816] The items from their top to the card's foot: rows, or cells from the card's left edge,
        // touching, the last line in sight cut by the foot.
        var height = FolderLayout.ItemsHeight(_area, plan.ColumnHeader, plan.Breadcrumb, rows: true, plan.Place);
        if (plan.Grid is not null)
        {
            _scroll.Padding = new Thickness(0);
            _scroll.Height = height;
        }
        else
        {
            // [S-12807] [S-14810] The list's rows at their one fixed size from the items' top, the viewport the card's room,
            // the last row in sight cut by its foot; each on whole device pixels.
            var reach = FolderLayout.Reach(height, _area.Grid(XamlRoot?.RasterizationScale ?? 1), FolderLayout.RowOf(_config));
            if (reach != _rowReach)
            {
                _rowReach = reach;
                _rowPitch = reach.Pitch;
                foreach (var row in _items.Children.OfType<Border>().Where(b => b.Tag is int))
                {
                    row.Height = reach.Height((int)row.Tag / plan.Lanes);
                }
            }

            _scroll.Padding = new Thickness(0);
            _scroll.Height = reach.Room;
        }

        FillViewport();
        ApplyHeader();
    }

    /// <summary>
    /// [S-6412] The content is at least the viewport tall, so the empty space under a short listing
    /// takes presses (the background menu, a click that clears) down to the bottom.
    /// </summary>
    private void FillViewport()
        => _scrollContent.MinHeight = Math.Max(0, _scroll.ActualHeight - _scroll.Padding.Top - _scroll.Padding.Bottom);

    /// <summary>[S-1326] The head's buttons and git label, by the plan and by what history allows.</summary>
    private void ApplyHeader()
    {
        // Re-planned here rather than read from the last pass: the git badge's rung depends on a status
        // that arrives after the listing, and must not wait for the next resize to appear.
        var header = _area.IsMeasured ? FolderLayout.Header(_config, Navigates, _place?.Git is not null) : FolderHeaderPlan.None;

        _parts.Want(_backButton, header.Back);
        Enable(_backButton, _place?.History.CanGoBack == true);
        _parts.Want(_upButton, header.Up);
        Enable(_upButton, _place?.History.CanGoUp == true);
        _parts.Want(_sortButton, header.Sort);
        ToolTipService.SetToolTip(_sortButton, _config.Descending ? FolderStr.WidgetsB_Folder_OrderDescTip.Text() : FolderStr.WidgetsB_Folder_OrderAscTip.Text());

        // [S-22204] The git badge stands in the phrase's place, and keeps its tooltip there; only where the kind of list has it.
        var badge = header.Git ? _source.Note : null;
        ApplyPhrase(badge is null);
        if (badge is { } note)
        {
            _noteText.Text = note.Text;
            ToolTipService.SetToolTip(_noteText, note.Tip);
            _parts.Want(_noteText, true);
        }
        else
        {
            _parts.Want(_noteText, false);
        }
    }

    /// <summary>[S-22204] The title bar's phrase, over the whole list and not what a search keeps of it.</summary>
    private void ApplyPhrase(bool shows)
    {
        var phrase = shows && _source.Snapshot.Status == FolderListingStatus.Ok ? ItemFact.Of(_source.Phrase(Listed())) : null;
        Head.PhraseFigure = _source.PhraseFigure(phrase);
        Head.Phrase = phrase;
    }

    /// <summary>A line button that cannot act now (no way back, at the root): its glyph in the disabled role ([S-1940]).</summary>
    private static void Enable(Border button, bool can)
    {
        if (button.Child is FontIcon glyph)
        {
            glyph.Foreground = Family.Brush(can ? ColourRole.TextSecondary : ColourRole.TextDisabled);
        }

        button.IsHitTestVisible = can;
    }

    // ---- drawing --------------------------------------------------------------------------------

    /// <summary>
    /// Draw what is in hand: filter, order, plan, items. Every state without items says which state it
    /// is; a blank tile is indistinguishable from a broken one.
    /// </summary>
    private void Render()
    {
        if (_detached)
        {
            return;
        }

        LinkDrive();

        var found = _source.Found(_search);
        if (_renaming is { } typing && found.Any(e => string.Equals(e.FullPath, typing.Visual.Entry.FullPath, StringComparison.OrdinalIgnoreCase)))
        {
            // [S-23821] The name being typed is the user's: what changed in the folder is drawn once it is given or taken back.
            _renderOwed = true;
            return;
        }

        _renderOwed = false;
        _total = found.Count(e => _config.ListsHidden || !e.Hidden);
        _shown = FolderRules.Arrange(found, _config.Sort, _config.Descending, _config.ListsHidden, RenderCap);
        _selection.SetOrder([.. _shown.Select(e => e.FullPath)]);

        MeasureTable();

        // [S-20166] Rolled up, the head shows some of what the folder holds, in the order it stands.
        var listed = _shown;
        Head.Overview([.. listed.Take(HeadOverview.Most).Select(e => e.FullPath)], (i, side) => OverviewIcon(listed[i], side));

        if (_area.IsMeasured)
        {
            ApplyChrome(PlanNow());
        }

        ClearItems();
        BuildColumnHeader();
        UpdateCrumbs();

        var status = _source.Snapshot.Status;
        ShowFace();
        ShowSearching(status);
        if (status == FolderListingStatus.Ok && _shown.Count == 0)
        {
            ShowMessage(StatusKind.Empty, _search.Length > 0
                ? FolderStr.WidgetsB_Folder_NoMatches.Text()
                : _source.Nothing,
                FileMessages.Shorter(status, folder: _place is not null && _search.Length == 0));
            return;
        }

        if (_searching is not null || Waits(status))
        {
            _status.Hide();
            _scroll.Visibility = Visibility.Collapsed;
            _columnHeader.Visibility = Visibility.Collapsed;
            _itemsKey = string.Empty;
            return;
        }

        if (status != FolderListingStatus.Ok)
        {
            ShowMessage(status is FolderListingStatus.Loading or FolderListingStatus.Empty ? StatusKind.Empty : StatusKind.Problem,
                _source.Message(status),
                FileMessages.Shorter(status, folder: _place is not null),
                FileMessages.Way(status, _config.Use.HasFlag(FileListUse.Edit)) switch
                {
                    FileWay.Retry => new ItemStateAction(Str.Common_Retry.Text(), _source.Refresh) { Glyph = Glyphs.Refresh },
                    FileWay.Choose => new ItemStateAction(FolderStr.Folder_Choose.Text(), () => _surface?.RequestSetup()) { Glyph = Glyphs.Folder },
                    _ => null,
                });
            return;
        }

        _status.Hide();
        _scroll.Visibility = Visibility.Visible;

        EnsureItemsPanel();

        var plan = _plan;
        var generation = ++_renderGeneration;
        _renderedAt = _source.Now;
        var scale = XamlRoot?.RasterizationScale ?? 1.0;

        // [S-1887] What is in view (or where the scroll is about to be put back) and one viewport
        // more; the rest is a spacer until the list scrolls toward it.
        var (extent, columns) = ItemExtent();
        RealizeTo(FolderRealize.Target(_shown.Count, 0, _restoreScroll ?? 0, Viewport(), extent, columns, _selection.FocusIndex));

        _itemsKey = plan is null ? string.Empty : ItemsKey(plan);
        RefreshSelectionVisuals();
        RefreshDims();
        _fade?.Refresh();
        LoadImages(generation, scale, 0);

        if (_restoreScroll is { } offset)
        {
            _restoreScroll = null;
            _scroll.UpdateLayout();
            _scroll.ChangeView(null, offset, null, disableAnimation: true);
        }

        if (_renameAfterLoad is { } renamed)
        {
            RealizeThrough(IndexOf(renamed));
        }

        if (_renameAfterLoad is { } renamedNow && _visuals.FirstOrDefault(v => string.Equals(v.Entry.FullPath, renamedNow, StringComparison.OrdinalIgnoreCase)) is { } target)
        {
            _renameAfterLoad = null;
            _selection.SelectOnly(renamedNow);
            RefreshSelectionVisuals();
            BeginRename(target);
        }
    }

    /// <summary>[S-12807] [S-14810] A list row's height: 28 at its optimal, its one fixed size.</summary>
    private double _rowPitch = FolderLayout.RowHeight;

    /// <summary>[S-14810] The list's rows as laid: each at its size on whole device pixels.</summary>
    private RowReach _rowReach = new(FolderLayout.RowHeight);


    /// <summary>When the items on screen were drawn: the clock their "modified" cells read.</summary>
    private DateTimeOffset _renderedAt;

    /// <summary>[S-1887] The spacer standing for the items not built yet, or the "+N more" row; always last.</summary>
    private FrameworkElement? _tail;

    /// <summary>[S-1887] One item's pitch and how many sit side by side, as the plan lays them.</summary>
    private (double Extent, int Columns) ItemExtent()
        => _plan?.Grid is { } grid
            ? (grid.Height, Math.Max(1, grid.Columns))
            : (_rowPitch, _plan?.Lanes ?? 1);

    /// <summary>The DIPs of list in view: the scroller's once it is measured, the tile's before.</summary>
    private double Viewport() => _scroll.ViewportHeight > 0 ? _scroll.ViewportHeight : _area.Height;

    /// <summary>
    /// [S-1887] Build items, in order, until <paramref name="count"/> are built, then put the tail back:
    /// the spacer for the rest, or the "+N more" row once everything is built. Returns how many were
    /// built before, so the caller can finish the new ones.
    /// </summary>
    private int RealizeTo(int count)
    {
        var from = _visuals.Count;
        var target = Math.Min(count, _shown.Count);

        if (target <= from && from > 0)
        {
            return from;
        }

        if (_tail is not null)
        {
            _items.Children.Remove(_tail);
            _tail = null;
        }

        var plan = _plan;
        for (var i = from; i < target; i++)
        {
            var visual = plan?.Grid is { } grid
                ? BuildTile(_shown[i], i, grid)
                : BuildRow(_shown[i], i, plan, _renderedAt);

            HookItem(visual);
            _visuals.Add(visual);
            _items.Children.Add(visual.Root);
        }

        var (extent, columns) = ItemExtent();
        if (_visuals.Count < _shown.Count)
        {
            // Not hit-testable, not an item (no int Tag): the tile panel lays it under the tiles.
            _tail = new Border { Height = FolderRealize.SpacerHeight(_shown.Count, _visuals.Count, extent, columns), IsHitTestVisible = false };
        }
        else if (plan is not null && _source.More(_total - _shown.Count) is { } more)
        {
            _tail = MoreRow(more.Text, more.Tip, more.Open);
        }

        if (_tail is not null)
        {
            _items.Children.Add(_tail);
        }

        return from;
    }

    /// <summary>[S-1887] The list scrolled or grew: build what has come within a viewport of the view.</summary>
    private void RealizeMore()
    {
        if (_detached || _visuals.Count >= _shown.Count || _scroll.Visibility != Visibility.Visible)
        {
            return;
        }

        var (extent, columns) = ItemExtent();
        Finish(RealizeTo(FolderRealize.Target(_shown.Count, _visuals.Count, _scroll.VerticalOffset, Viewport(), extent, columns, _selection.FocusIndex)));
    }

    /// <summary>[S-1887] Make sure the item at <paramref name="index"/> is built (the keyboard cursor, a rename).</summary>
    private void RealizeThrough(int index)
    {
        if (_detached || index < _visuals.Count || index >= _shown.Count)
        {
            return;
        }

        var (extent, columns) = ItemExtent();
        Finish(RealizeTo(FolderRealize.Target(_shown.Count, _visuals.Count, _scroll.VerticalOffset, Viewport(), extent, columns, index)));
    }

    /// <summary>Paint, dim and load the icons of the items built from <paramref name="from"/> on.</summary>
    private void Finish(int from)
    {
        if (from >= _visuals.Count)
        {
            return;
        }

        for (var i = from; i < _visuals.Count; i++)
        {
            Paint(_visuals[i]);
        }

        RefreshDims();
        _fade?.Refresh();
        LoadImages(_renderGeneration, XamlRoot?.RasterizationScale ?? 1.0, from);
    }

    private int IndexOf(string path)
    {
        for (var i = 0; i < _shown.Count; i++)
        {
            if (string.Equals(_shown[i].FullPath, path, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// [S-1334] [S-6714] [S-15779] The kit's state row where the first item would be (the kind's glyph for a plain state, the
    /// warning for a problem), the list's rows under it kept empty at their one size: the face stays, why in one line (WR-10).
    /// </summary>
    private void ShowMessage(StatusKind kind, string text, IReadOnlyList<string> shorter, ItemStateAction? way = null)
    {
        _status.Show(new ItemListState(kind, text, way) { Shorter = shorter });
        _scroll.Visibility = Visibility.Collapsed;
        _columnHeader.Visibility = Visibility.Collapsed;
        _itemsKey = string.Empty;
    }

    /// <summary>A list is rows in its columns ([S-21600]); the grid views are a <see cref="TilePanel"/>. The fade follows the panel.</summary>
    private void EnsureItemsPanel()
    {
        var wantTiles = _plan?.Grid is not null;

        if (wantTiles == _items is TilePanel)
        {
            if (_items is TilePanel tiles && _plan?.Grid is { } g)
            {
                tiles.Set(g);
            }
            else if (_items is LanePanel lanes)
            {
                lanes.Lanes = _plan?.Lanes ?? 1;
            }

            return;
        }

        _fade?.Dispose();
        _scrollContent.Children.Remove(_items);

        _items = wantTiles && _plan?.Grid is { } grid
            ? new TilePanel(grid)
            : new LanePanel { Lanes = _plan?.Lanes ?? 1 };

        _scrollContent.Children.Insert(0, _items);
        _fade = new ScrollFade(_scroll, _items);
    }

    private void ClearItems()
    {
        foreach (var hover in _itemHovers)
        {
            hover.Dispose();
        }

        _itemHovers.Clear();
        _fullName.Hide();
        _visuals.Clear();
        _items.Children.Clear();
        _tail = null;
        _renaming = null;
    }

    // ---- rows -----------------------------------------------------------------------------------

    /// <summary>
    /// [S-6711] [S-21594] A row: the one list item (<see cref="ItemView"/>), the file's own icon its lead, in the list's item size the
    /// name, the date modified at the end and what the source says of the file under it, or the table's row with its columns
    /// as cells. The selection's mark lies behind the whole row, so marking it moves nothing.
    /// </summary>
    private ItemVisual BuildRow(FolderEntry entry, int index, FolderPlan? plan, DateTimeOffset now)
    {
        var details = _config.Style == FolderStyle.Details;
        var density = _config.Drawn();
        var icon = IconBox(entry, details ? FolderLayout.Lead : ItemLeads.Side(ItemLeadKind.Picture, density));

        // [S-17332] [S-16976] The file's icon slot (loaded and primed below) in its lead.
        var view = new ItemView(_widgetHost, details ? ItemStyle.Table : ItemDensities.Style(density), listed: true) { Divided = index >= (plan?.Lanes ?? 1) };
        // One slot for the row's life: asked for again at another side, a new ground for it threw, the slot still being the old one's.
        var ground = new Grid { Children = { icon } };
        view.Lead.Own = (_, side) =>
        {
            icon.Side = side;
            return ground;
        };
        var facts = details ? null : FactsOf(entry, now);
        if (facts is null)
        {
            view.Show(
                new Item(entry.FullPath, FileNamesDisplay(entry), LeadOf(entry)) { Cells = CellsOf(entry, now) },
                new ItemDraw([], default, Columns: plan?.Table ?? [], Inner: TableInner()));
        }
        else
        {
            view.Show(RowOf(entry, index, facts), new ItemDraw([], default));
        }

        var name = view.TitleText;

        // [S-6412] As wide as its text: a press on the rest of the row selects, never drags the item out.
        name.HorizontalAlignment = HorizontalAlignment.Left;

        // [S-6627] The whole row is the item's mark, as the desktop marks the whole icon and name.
        var chrome = SelectionChrome.Wrap(new Grid());

        var visual = new ItemVisual
        {
            Entry = entry,
            Index = index,
            Root = new Border { Height = _rowReach.Height(index / (plan?.Lanes ?? 1)), Child = new Grid { Children = { chrome, view } }, Tag = index },
            Chrome = chrome,
            Content = view,
            Icon = icon,
            Name = name,
            Row = view,
            Facts = facts,
        };

        WidgetItems.Mark(visual.Root); // [S-814] a press here is the item's, not the background's
        ItemMark.Mark(visual.Root);
        ItemFill.Paint(visual.Root, ItemRole.Row); // [S-6513] the item layer at rest; the selection is laid over it
        Prime(visual);
        ToolTipService.SetToolTip(visual.Root, Tip(entry));
        return visual;
    }

    /// <summary>An item's tooltip: its path, and its cloud state where it has one ([S-1324]).</summary>
    private static string Tip(FolderEntry entry)
        => CloudBadges.State(entry.Attributes) is var cloud && cloud != CloudState.None
            ? $"{entry.FullPath}{Environment.NewLine}{CloudBadges.Describe(cloud)}"
            : entry.FullPath;

    private static ItemLead LeadOf(FolderEntry entry) => new(entry.IsDirectory ? Glyphs.Folder : Glyphs.File, Key: entry.FullPath);

    /// <summary>[S-22200] What a list's item says of a file.</summary>
    private FileFacts FactsOf(FolderEntry entry, DateTimeOffset now)
    {
        var modified = _plan?.Modified == true ? FolderFormatting.Modified(entry.Modified, now) : string.Empty;
        var scattered = _place is null;
        return new FileFacts(
            scattered && modified.Length > 0 ? FileTimes.Brief(entry.Modified, now) : modified,
            SizeOf(entry),
            scattered ? _source.FolderOf(entry) : string.Empty,
            scattered ? _source.PathOf(entry) : string.Empty,
            modified,
            CloudBadges.State(entry.Attributes) == CloudState.CloudOnly ? CloudBadges.Describe(CloudState.CloudOnly) : string.Empty)
        {
            Hold = modified.Length == 0 ? string.Empty : scattered ? FileTimes.Ages() : FileTimes.Dates(),
            SizeHold = FileItems.Sizes(Strings.Current, !scattered, _widgetHost.FileIcons.CountCap),
        };
    }

    /// <summary>[S-22200] A file as the one list item, in the item size and the width of its column.</summary>
    private Item RowOf(FolderEntry entry, int index, FileFacts facts)
    {
        var density = _config.Drawn();
        var scattered = _place is null;
        return new Item(entry.FullPath, FileNamesDisplay(entry), LeadOf(entry), End: FileItems.End(facts, scattered, density), Strong: IsStrong(index))
        {
            Lines = FileItems.Lines(facts, scattered, density, _area.Width / Math.Max(1, _plan?.Lanes ?? 1)),
        };
    }

    /// <summary>The file opened last, where the list says it first.</summary>
    private bool IsStrong(int index) => index == 0 && _config is { DatesOpening: true, Sort: FolderSort.Modified, Descending: true };

    /// <summary>A file's size, or how many items a folder has; null while that is not counted yet.</summary>
    private string? SizeOf(FolderEntry entry) => entry.IsDirectory
        ? CountOf(entry) is var (known, count) && known ? FileItems.Items(count, _widgetHost.FileIcons.CountCap) ?? string.Empty : null
        : FolderFormatting.Size(entry);

    /// <summary>What each folder in the list was counted to (null: it could not be), kept over a redraw so its line does not empty.</summary>
    private readonly Dictionary<string, int?> _counts = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>[S-11850] The sample's own counts, by a folder's name: its folders are empty on the disk.</summary>
    private IReadOnlyDictionary<string, int>? _sampleCounts;

    private (bool Known, int? Count) CountOf(FolderEntry entry)
        => _sampleCounts is { } sample ? (true, sample.TryGetValue(entry.Name, out var held) ? held : null)
            : (_counts.TryGetValue(entry.FullPath, out var count), count);

    /// <summary>[S-22205] What a row says of time and size, written again where it reads otherwise now: nothing is built or moved.</summary>
    private void Reword(ItemVisual visual, DateTimeOffset now)
    {
        if (visual.Row is not { } row || _renaming is not null)
        {
            return;
        }

        if (visual.Facts is not { } facts)
        {
            for (var i = 0; i < _config.DetailColumns.Count; i++)
            {
                row.SetCell(i, CellText(visual.Entry, _config.DetailColumns[i], now));
            }
        }
        else if (FactsOf(visual.Entry, now) is var next && next != facts)
        {
            visual.Facts = next;
            row.Show(RowOf(visual.Entry, visual.Index, next), new ItemDraw([], default));
        }
    }

    /// <summary>[S-22205] Time went on: every age and date in sight, the phrase and the small card.</summary>
    private void OnAged()
    {
        if (_detached || _source.Snapshot.Status != FolderListingStatus.Ok)
        {
            return;
        }

        _renderedAt = _source.Now;
        foreach (var visual in _visuals)
        {
            Reword(visual, _renderedAt);
        }

        ApplyHeader();
        ShowFace();
    }

    /// <summary>[S-22208] Whether a list that is being read says nothing yet: its title bar alone for a second, then that it loads.</summary>
    private bool Waits(FolderListingStatus status)
    {
        if (status != FolderListingStatus.Loading)
        {
            _wait?.Stop();
            _waited = false;
            return false;
        }

        if (_waited)
        {
            return false;
        }

        _wait ??= new HeldTimer(DispatcherQueue, () =>
        {
            _waited = true;
            if (!_detached && _source.Snapshot.Status == FolderListingStatus.Loading)
            {
                Render();
            }
        });

        if (!_wait.IsRunning)
        {
            _wait.Start(TimeSpan.FromSeconds(1));
        }

        return true;
    }

    private HeldTimer? _wait;
    private bool _waited;

    /// <summary>
    /// [S-24243] A search that has found nothing yet says how far it is in the first row, the search's rows ([S-24101]) under it where its files
    /// will stand; gone with the first file or the search's end.
    /// </summary>
    private void ShowSearching(FolderListingStatus status)
    {
        if (status != FolderListingStatus.Loading || _source.Progress is not { Length: > 0 } progress)
        {
            if (_searching is { } gone)
            {
                _frame.Body.Children.Remove(gone);
                (_searching, _searchedText) = (null, null);
            }

            return;
        }

        if (_searching is null)
        {
            _searchedText = Family.Text(FamilyType.Caption, ColourRole.TextSecondary, progress);
            _searchedText.VerticalAlignment = VerticalAlignment.Center;
            _searchedText.TextTrimming = TextTrimming.CharacterEllipsis;
            _searching = new Grid
            {
                IsHitTestVisible = false,
                RowDefinitions = { new RowDefinition { Height = GridLength.Auto }, new RowDefinition() },
            };
            var waiting = new WaitingRows(Family.SideInset, _rowPitch);
            SetRow(waiting, 1);
            _searching.Children.Add(new Border { Child = _searchedText, Height = FolderLayout.RowHeight, Padding = Family.SideInset });
            _searching.Children.Add(waiting);
            SetRow(_searching, 2);
            _frame.Add(_searching);
        }

        _searchedText!.Text = progress;
    }

    /// <summary>[S-1320] [S-16976] A table row's cells, one for each chosen column; the last that stands ends the row ([S-6411]).</summary>
    private ItemCell[] CellsOf(FolderEntry entry, DateTimeOffset now)
    {
        var last = _plan?.Table is { Count: > 0 } table ? table[^1].Cell : -1;
        return [.. _config.DetailColumns.Select((column, i) => new ItemCell(
            CellText(entry, column, now),
            column == FolderColumn.Cloud ? CloudBadges.State(entry.Attributes) == CloudState.CloudOnly ? Glyphs.Cloudy : string.Empty : null,
            FolderColumns.AlignsRight(column, last: i == last)))];
    }

    /// <summary>[S-16976] The table row's width inside its side insets: the card's, the rows running edge to edge.</summary>
    private double TableInner() => Math.Max(0, _area.Width - (2 * FamilySpace.Inset));

    private readonly TextRuler _ruler = new();

    /// <summary>[S-22206] How wide the table's longest name is, and what the longest value or title of each chosen column needs.</summary>
    private double _nameWidth;

    private readonly Dictionary<FolderColumn, double> _widths = [];

    private void MeasureTable()
    {
        _widths.Clear();
        _nameWidth = 0;
        if (_config.Style != FolderStyle.Details)
        {
            return;
        }

        var now = _source.Now;
        // A spare DIP: a text is laid on whole pixels, and at 1.5 a box of its own width can round to less than it needs.
        _nameWidth = Widest(_shown.Select(FileNamesDisplay), FamilyType.Body) + 1;
        foreach (var column in _config.DetailColumns)
        {
            var title = _ruler.Wide(TitleOf(column), FamilyType.Caption);
            _widths[column] = column switch
            {
                // A column with nothing to say is none.
                FolderColumn.Cloud => _shown.Any(e => CloudBadges.State(e.Attributes) == CloudState.CloudOnly) ? FolderColumns.Width(column) : 0,
                FolderColumn.Git when _place?.Git is null => 0,
                FolderColumn.Folder => title,
                _ => Math.Max(title, Widest(_shown.Select(e => CellText(e, column, now)), FamilyType.Caption)),
            };
        }

        // The longest by its letters are the few worth measuring: a list may hold a thousand.
        double Widest(IEnumerable<string> texts, TypeStep step)
            => texts.Distinct(StringComparer.Ordinal).OrderByDescending(HeroFit.Ems).Take(Measured).Select(t => _ruler.Wide(t, step)).DefaultIfEmpty().Max();
    }

    /// <summary>How many of a column's texts are measured for its widest.</summary>
    private const int Measured = 8;

    /// <summary>What <paramref name="column"/> takes: what it keeps at least, more where a value needs it; 0: it has nothing to say.</summary>
    private double ColumnWidth(FolderColumn column)
        => _widths.TryGetValue(column, out var needs) && needs > 0 ? Math.Max(FolderColumns.Width(column, _area.Width >= FolderColumns.PathFrom), needs)
            : 0;

    /// <summary>A column's title, with the order's arrow where the list stands by it.</summary>
    private string TitleOf(FolderColumn column) => Ordered(FolderColumns.Title(column, _config.DatesOpening), SortOf(column));

    private string Ordered(string title, FolderSort? sort) => sort is { } by && by == _config.Sort ? $"{title} {(_config.Descending ? "↓" : "↑")}" : title;

    private static FolderSort? SortOf(FolderColumn column) => column switch
    {
        FolderColumn.Size => FolderSort.Size,
        FolderColumn.Modified => FolderSort.Modified,
        _ => null,
    };

    private string CellText(FolderEntry entry, FolderColumn column, DateTimeOffset now) => column switch
    {
        FolderColumn.Size => SizeOf(entry) ?? string.Empty,
        FolderColumn.Modified => FolderFormatting.Modified(entry.Modified, now),
        FolderColumn.Type => _widgetHost.FileIcons.TypeName(entry),
        FolderColumn.Git => GitCode(entry),
        FolderColumn.Folder => _source.PathOf(entry) is var path && _area.Width >= FolderColumns.PathFrom && _ruler.Wide(path, FamilyType.Caption) <= ColumnWidth(FolderColumn.Folder) ? path : _source.FolderOf(entry),
        _ => string.Empty,
    };

    private string GitCode(FolderEntry entry)
    {
        if (_place?.Git is not { } git)
        {
            return string.Empty;
        }

        var relative = Path.GetRelativePath(git.Root, entry.FullPath);
        return relative.StartsWith("..", StringComparison.Ordinal) ? string.Empty : git.Summary.Code(relative, entry.IsDirectory);
    }

    private void RefreshGitCells()
    {
        foreach (var visual in _visuals)
        {
            if (visual.Facts is null)
            {
                Reword(visual, _renderedAt);
            }
        }
    }

    private string FileNamesDisplay(FolderEntry entry)
        => Themia.Core.Files.FileNames.Display(entry.Name, entry.IsDirectory, _config.Extensions);

    /// <summary>
    /// The row after the last file: the "+N more" past the render cap that opens the folder in Explorer, where all of it is,
    /// or what else the source says there ([S-20268]). One Caption line where the names start; one that opens something is lit under the pointer.
    /// </summary>
    private Border MoreRow(string text, string tip, Action? open)
    {
        var words = Family.Text(FamilyType.Caption, ColourRole.TextSecondary, text);
        words.VerticalAlignment = VerticalAlignment.Center;
        words.TextTrimming = TextTrimming.CharacterEllipsis;
        var start = _plan?.Grid is null ? FolderLayout.NameStartOf(_config) + FamilySpace.Inset : FamilySpace.Inset;
        var row = new Border { Child = words, Height = FolderLayout.RowHeight, Padding = new Thickness(start, 0, FamilySpace.Inset, 0) };
        ToolTipService.SetToolTip(row, tip.Length > 0 ? tip : text);
        if (open is null)
        {
            return row;
        }

        ItemFill.Paint(row, ItemRole.Row);
        row.Tapped += (_, args) =>
        {
            args.Handled = true;
            open();
        };
        _itemHovers.Add(Fluent.Hover(row));
        return row;
    }

    // ---- tiles ----------------------------------------------------------------------------------

    /// <summary>
    /// [S-19962] A cell, laid as a desktop icon of the folder's item size and style is (<see cref="DesktopCellLayout"/>): the
    /// file's icon (or the picture's thumbnail) and its name in Caption, two lines under the icon or beside it (the whole name
    /// shows on selection, [S-6629]); icon only draws no name. The whole cell is its mark.
    /// </summary>
    private ItemVisual BuildTile(FolderEntry entry, int index, CellGrid grid)
    {
        var icon = IconBox(entry, grid.Icon);
        var look = _plan?.Look ?? FolderLayout.Look(_config);
        var name = Family.Text(FamilyType.Caption, ColourRole.TextPrimary, grid.Named ? FileNamesDisplay(entry) : string.Empty);
        name.TextWrapping = TextWrapping.WrapWholeWords;
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        name.MaxLines = look.NameLines(2);
        name.MaxWidth = look.NameWidth(grid.Width);
        name.TextAlignment = DesktopCellLayout.NameAlignment(look.Drawn);
        var beside = look.Drawn == DesktopIconLayout.Beside;
        name.HorizontalAlignment = beside ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        name.VerticalAlignment = beside ? VerticalAlignment.Center : VerticalAlignment.Top;
        name.Visibility = grid.Named ? Visibility.Visible : Visibility.Collapsed;
        icon.HorizontalAlignment = HorizontalAlignment.Center;
        var cell = new StackPanel { Children = { icon, name } };
        DesktopCellLayout.Arrange(cell, look);

        // [S-6627] The cell, icon and name, is the item's mark.
        var chrome = SelectionChrome.Wrap(new Grid());

        var visual = new ItemVisual
        {
            Entry = entry,
            Index = index,
            Root = new Border
            {
                Child = new Grid { Children = { chrome, cell } },
                CornerRadius = Family.Radius,
                Tag = index,
            },
            Chrome = chrome,
            Content = cell,
            Icon = icon,
            Name = name,
            Tile = true,
        };

        WidgetItems.Mark(visual.Root); // [S-814] a press here is the item's, not the background's
        ItemMark.Mark(visual.Root);
        ItemFill.Paint(visual.Root, ItemRole.Row); // [S-6513] the item layer at rest; the selection is laid over it
        Prime(visual);
        ToolTipService.SetToolTip(visual.Root, grid.Named ? Tip(entry) : $"{entry.Name}\n{Tip(entry)}");
        return visual;
    }

    /// <summary>[S-6631] The icon slot: the kind's glyph at once (secondary, the lead's role), the shell's icon (or a thumbnail) over it when it arrives.</summary>
    private static IconSlot IconBox(FolderEntry entry, double size)
    {
        var glyph = Family.Glyph(entry.IsDirectory ? Glyphs.Folder : Glyphs.File, size, ColourRole.TextSecondary);
        glyph.HorizontalAlignment = HorizontalAlignment.Center;
        return new IconSlot(size, glyph) { VerticalAlignment = VerticalAlignment.Center };
    }

    /// <summary>[S-20166] An item's icon in the rolled-up head's overview, as its row leads with it.</summary>
    private IconSlot OverviewIcon(FolderEntry entry, double side)
    {
        var icon = IconBox(entry, side);
        var pixels = IconPixels(side);
        if (_widgetHost.FileIcons.TryIcon(entry, pixels, out var image) && image is not null)
        {
            icon.Show(image);
        }
        else
        {
            _ = icon.LoadAsync(() => _widgetHost.FileIcons.IconAsync(entry, pixels));
        }

        return icon;
    }

    /// <summary>Paint a cached icon at once, so a redraw does not flash glyphs.</summary>
    private void Prime(ItemVisual visual)
    {
        var pixels = IconPixels(visual.Icon.Side);

        if (_widgetHost.FileIcons.TryIcon(visual.Entry, pixels, out var image) && image is not null)
        {
            visual.Icon.Show(image);
        }
    }

    private int IconPixels(double size) => (int)Math.Round(size * (XamlRoot?.RasterizationScale ?? 1.0));

    /// <summary>[S-22207] The part of a row's picture its round corner is.</summary>
    private const double ThumbnailCorner = 8;

    /// <summary>
    /// Icons, thumbnails and item counts, each set when it arrives — on the items of the
    /// render that asked for it, never on a later render's.
    /// </summary>
    private async void LoadImages(int generation, double scale, int from)
    {
        try
        {
            var visuals = _visuals.Skip(from).ToArray();
            var counts = _plan?.Grid is null && _sampleCounts is null;

            foreach (var visual in visuals)
            {
                if (generation != _renderGeneration || _detached)
                {
                    return;
                }

                var pixels = (int)Math.Round(visual.Icon.Side * scale);

                if (visual.Icon.Source is null)
                {
                    var icon = await _widgetHost.FileIcons.IconAsync(visual.Entry, pixels).ConfigureAwait(true);

                    if (generation != _renderGeneration)
                    {
                        return;
                    }

                    if (icon is not null)
                    {
                        visual.Icon.Show(icon);
                    }
                }

                if (await _widgetHost.FileIcons.ThumbnailAsync(visual.Entry, pixels).ConfigureAwait(true) is { } thumb
                    && generation == _renderGeneration)
                {
                    if (!visual.Tile)
                    {
                        // [S-22207] A row's picture is a square cut from the middle, its corners round.
                        visual.Icon.Image.Stretch = Stretch.UniformToFill;
                        visual.Icon.CornerRadius = new CornerRadius(visual.Icon.Side / ThumbnailCorner);
                    }

                    visual.Icon.Show(thumb);
                }

                if (counts && visual.Entry.IsDirectory)
                {
                    var count = await _widgetHost.FileIcons.CountAsync(visual.Entry).ConfigureAwait(true);

                    if (generation == _renderGeneration)
                    {
                        _counts[visual.Entry.FullPath] = count;
                        Reword(visual, _renderedAt);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            // async void: nothing may escape to the dispatcher.
            Themia.Core.Diagnostics.Log.Error(Scope, "icons could not be loaded", ex);
        }
    }

    // ---- the details header and the breadcrumb ----------------------------------------

    private void BuildColumnHeader()
    {
        _columnHeader.Children.Clear();
        _columnHeader.ColumnDefinitions.Clear();

        if (_plan is not { ColumnHeader: true } plan)
        {
            return;
        }

        // [S-16976] The titles over the table row's own columns: the name's over the title, each column's over its cell.
        var columns = plan.Table;
        var inner = TableInner();
        foreach (var column in columns)
        {
            if (column.Part == ItemPart.Title)
            {
                AddHeaderCell(Str.Folder_ColName.Text(), column, inner, FolderSort.Name, TextAlignment.Left);
            }
            else if (column.Cell >= 0)
            {
                var of = _config.DetailColumns[column.Cell];
                AddHeaderCell(FolderColumns.Title(of, _config.DatesOpening), column, inner, SortOf(of), FolderColumns.AlignsRight(of, last: column == columns[^1]) ? TextAlignment.Right : TextAlignment.Left);
            }
        }
    }

    /// <summary>A column title (Caption, secondary); a sortable one sorts on click and turns the order round on a second ([S-1322]).</summary>
    private void AddHeaderCell(string title, ItemColumn column, double inner, FolderSort? sort, TextAlignment alignment)
    {
        var text = Family.Text(FamilyType.Caption, ColourRole.TextSecondary, Ordered(title, sort));
        text.TextAlignment = alignment;
        text.HorizontalAlignment = alignment == TextAlignment.Right ? HorizontalAlignment.Right : HorizontalAlignment.Left;

        // [S-12815] The titles stand on their band's foot, right over the first row (WR-1: nothing between the first item
        // and what stands over it), as the kit's table titles do.
        text.VerticalAlignment = VerticalAlignment.Center;

        var cell = new Border
        {
            Child = text,
            Background = Family.Brush(ColourRole.Clear),
            Margin = new Thickness(column.X, 0, Math.Max(0, inner - column.Right), 0),
            HorizontalAlignment = alignment == TextAlignment.Right ? HorizontalAlignment.Right : HorizontalAlignment.Left,
        };

        if (sort is { } key)
        {
            cell.Tapped += (_, args) =>
            {
                args.Handled = true;
                Edit(c =>
                {
                    c.Descending = c.Sort == key && !c.Descending;
                    c.Sort = key;
                });
            };
        }

        _columnHeader.Children.Add(cell);
    }

    /// <summary>
    /// [S-1323] The path, tail first as Explorer's address bar keeps it: the folders above in Body
    /// secondary, the shown one primary, 16 chevrons (tertiary) between them, 4 apart.
    /// </summary>
    private void UpdateCrumbs()
    {
        _crumbs.Children.Clear();

        if (_plan is not { Breadcrumb: true } || CurrentPath.Length == 0)
        {
            return;
        }

        // [S-2056] A preview's folder named as its breadcrumb should read, its crumbs still opening the real folders.
        IReadOnlyList<(string Label, string Path)> crumbs = _crumbAlias is { } alias && CurrentPath.StartsWith(alias.Real, StringComparison.OrdinalIgnoreCase)
            ? [.. FolderHistory.Crumbs(alias.Shown + CurrentPath[alias.Real.Length..]).Select(c => (c.Label,
                c.Path.StartsWith(alias.Shown, StringComparison.OrdinalIgnoreCase) ? alias.Real + c.Path[alias.Shown.Length..] : c.Path))]
            : FolderHistory.Crumbs(CurrentPath);

        // The tail is what matters; leading crumbs give way first, as Explorer's address bar does.
        var budget = _area.Width - (2 * FamilySpace.Inset);
        var shown = new List<(string Label, string Path)>();
        var step = FamilyShape.Icon + (2 * FamilySpace.S1);

        for (var i = crumbs.Count - 1; i >= 0; i--)
        {
            var cost = (HeroFit.Ems(crumbs[i].Label) * FamilyType.Body.FontSize) + step;

            if (cost > budget && shown.Count > 0)
            {
                break;
            }

            budget -= cost;
            shown.Insert(0, crumbs[i]);
        }

        for (var i = 0; i < shown.Count; i++)
        {
            if (i > 0)
            {
                _crumbs.Children.Add(Family.Glyph(Glyphs.ChevronRight, FamilyShape.Icon, ColourRole.TextTertiary));
            }

            var (label, path) = shown[i];
            var last = i == shown.Count - 1;
            var crumb = new Border
            {
                Child = Family.Text(FamilyType.Body, last ? ColourRole.TextPrimary : ColourRole.TextSecondary, label),
                CornerRadius = Family.Radius,
                VerticalAlignment = VerticalAlignment.Center,
            };

            ItemFill.Paint(crumb, ItemRole.Row);

            if (!last)
            {
                crumb.Tapped += (_, args) =>
                {
                    args.Handled = true;

                    if (Navigates)
                    {
                        NavigateTo(path);
                    }
                    else
                    {
                        _widgetHost.FileOps.Open(path);
                    }
                };
                _itemHovers.Add(Fluent.Hover(crumb));
            }

            ToolTipService.SetToolTip(crumb, path);
            _crumbs.Children.Add(crumb);
        }
    }

    /// <summary>[S-1329] Cut items faded as the desktop fades them, while the cut is still on the clipboard.</summary>
    private void RefreshDims()
    {
        var pending = _widgetHost.FileClipboard.CutStillPending();

        foreach (var visual in _visuals)
        {
            visual.Content.Opacity = pending && _widgetHost.FileClipboard.IsCut(visual.Entry.FullPath) ? SelectionLook.Faded : 1;
        }
    }

    // ---- the panels -------------------------------------------------------------------------

    /// <summary>
    /// [S-21600] The list's rows in its columns, across and then down, each as tall as it says; what is no item (the spacer, the
    /// "+N more" row) under them at full width.
    /// </summary>
    private sealed partial class LanePanel : Panel
    {
        private int _lanes = 1;

        public int Lanes
        {
            get => _lanes;
            set
            {
                if (value != _lanes)
                {
                    _lanes = Math.Max(1, value);
                    InvalidateMeasure();
                }
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
            foreach (var child in Children)
            {
                child.Measure(new Size(child is FrameworkElement { Tag: int } ? width / _lanes : width, double.PositiveInfinity));
            }

            return new Size(width, Lay(width, arrange: false));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            _ = Lay(finalSize.Width, arrange: true);
            return finalSize;
        }

        private double Lay(double width, bool arrange)
        {
            var (at, top, line) = (0, 0.0, 0.0);
            foreach (var child in Children)
            {
                var item = child is FrameworkElement { Tag: int };
                var lane = item ? at++ % _lanes : 0;
                if (lane == 0)
                {
                    (top, line) = (top + line, 0);
                }

                if (arrange)
                {
                    var (left, right) = item ? (Math.Round(width * lane / _lanes), Math.Round(width * (lane + 1) / _lanes)) : (0, width);
                    child.Arrange(new Rect(left, top, right - left, child.DesiredSize.Height));
                }

                line = Math.Max(line, child.DesiredSize.Height);
            }

            return top + line;
        }
    }

    /// <summary>
    /// [S-6713] [S-14816] The grid views' layout: each cell's box at its one size, touching, from the card's left edge and
    /// the items' top, as many columns as the plan says, every edge on a whole device pixel.
    /// </summary>
    private sealed partial class TilePanel : Panel
    {
        private CellGrid _grid;

        public TilePanel(CellGrid grid) => Set(grid);

        public void Set(CellGrid grid)
        {
            _grid = grid;
            InvalidateMeasure();
        }

        private int Columns => Math.Max(1, _grid.Columns);

        protected override Size MeasureOverride(Size availableSize)
        {
            var tiles = 0;
            var extra = 0.0;

            foreach (var child in Children)
            {
                if (child is FrameworkElement { Tag: int })
                {
                    child.Measure(new Size(_grid.Width, _grid.Height));
                    tiles++;
                }
                else
                {
                    // The "+N more" row sits under the tiles at full width.
                    child.Measure(new Size(_grid.Left(Columns), double.PositiveInfinity));
                    extra += child.DesiredSize.Height;
                }
            }

            var rows = (tiles + Columns - 1) / Columns;
            return new Size(_grid.Left(Columns), _grid.Top(rows) + extra);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var i = 0;
            var rows = 0;

            foreach (var child in Children)
            {
                if (child is FrameworkElement { Tag: int })
                {
                    var row = i / Columns;
                    var column = i % Columns;
                    var (x, y0) = (_grid.Left(column), _grid.Top(row));
                    child.Arrange(new Rect(x, y0, _grid.Left(column + 1) - x, _grid.Top(row + 1) - y0));
                    rows = row + 1;
                    i++;
                }
            }

            var y = _grid.Top(rows);

            foreach (var child in Children)
            {
                if (child is not FrameworkElement { Tag: int })
                {
                    child.Arrange(new Rect(0, y, finalSize.Width, child.DesiredSize.Height));
                    y += child.DesiredSize.Height;
                }
            }

            return finalSize;
        }
    }
}
