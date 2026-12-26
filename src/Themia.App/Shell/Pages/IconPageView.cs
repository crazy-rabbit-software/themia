using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Services.Devices;
using Themia.App.Widgets;
using Themia.Core.Desktop;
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
using Windows.System;
using G = Themia.Sdk.Kit.ShellMetrics.WidgetGallery;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>[S-13700] [S-23460] What a page of Add icon shows now: its icons, each group's together.</summary>
internal sealed record IconPageModel(IReadOnlyList<IconOffer> Icons)
{
    /// <summary>[S-24145] The name of the view the page's display shows: what the desktop's own icons listed here are not on.</summary>
    public string View { get; init; } = string.Empty;

    /// <summary>
    /// [S-13707] The box the desktop gives an icon on the page's display, in DIPs (<see cref="UnplacedItems.Dips"/> of the
    /// desktop's own box): the cell each icon is drawn in, as on the desktop.
    /// </summary>
    public SizeDip Box { get; init; }

    /// <summary>[S-24040] How each icon is drawn in that box: the desktop's icon size, in the layout the gallery's switch shows.</summary>
    public DesktopLook Look { get; init; } = DesktopLook.Default;
}

/// <summary>What a page of Add icon does, given by its display.</summary>
/// <param name="Read">The page's model as the desktop, this PC and the view are now.</param>
/// <param name="Drag">
/// [S-13705] [S-24140] These icons follow the pointer from where the grip took them: held by its button, landing where it lets go, or
/// (<c>false</c>) clicked or taken by Enter, the next click landing them.
/// </param>
/// <param name="Icon">The shell's icon of a desktop item at so many physical pixels.</param>
/// <param name="Things">[S-23460] What of this PC its icons stand for and show.</param>
internal sealed record IconPageCommands(
    Func<IconPageModel> Read,
    Action<IReadOnlyList<string>, IconGrip, bool> Drag,
    Func<DesktopItem, int, Task<ImageSource?>> Icon,
    ThingFeeds Things);

/// <summary>
/// [S-13700]..[S-13713] [S-23460]..[S-23462] A page of Add icon, in the gallery's well: the icons to place, each the desktop's own icon view (<c>.Icons.cs</c>)
/// at the desktop's icon size in the box the desktop gives it, box against box, each group a column of its own under its heading
/// (<see cref="IconOffers.Lay"/>, [S-24150]), one that is selected or pointed at with the corner marks of edit mode (<see cref="IconMarks"/>): what is
/// seen is what is placed (owner, 2026-11-19: "it should show the icons exactly how they would look like on the desktop"). One the
/// view has already carries a check ([S-23461]). They are selected as files are (<see cref="ItemSelection"/>: click,
/// Ctrl/Shift+click, the desktop's band from empty room ([S-13714]), the arrows by where the icons stand, Ctrl+A), painted in the
/// desktop icon's selection look, dragged off onto the desktop to place them where they are let go, or taken by a click or Enter and
/// placed by the next click ([S-24140]). The gallery's search narrows them (<see cref="Filter"/>). Drawn again from <see cref="IconPageCommands.Read"/> each time
/// the state, the desktop or this PC's things changed (<see cref="Refresh"/>).
/// </summary>
internal sealed partial class IconPageView : Grid, IDisposable
{
    private const string Scope = "icon-page";

    private readonly IconPageCommands _commands;

    /// <summary>The page's parts, top to bottom: the icons, or the note where there is none.</summary>
    private readonly StackPanel _stack = new() { Padding = new Thickness(G.WellPad) };

    /// <summary>[S-13714] The desktop's band while one is drawn from empty room of the icons' area.</summary>
    private readonly Border _band = new() { IsHitTestVisible = false, Visibility = Visibility.Collapsed };

    /// <summary>[S-13713] The page lit as a drop target while desktop icons dragged over it would land on it.</summary>
    private readonly Border _dropMark = new() { IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    private readonly ItemSelection _selection = new(DesktopItemKeys.Comparer);
    private readonly IconGrid _icons = new();

    /// <summary>[S-13707] The icons' corner marks, as the desktop's icons show them in edit mode, over the icons.</summary>
    private readonly IconMarks _marks = new();

    /// <summary>[S-24043] What the icons draw past their boxes, over them all: icon only's name while one is pointed at, as on the desktop ([S-13975]).</summary>
    private readonly Canvas _hangs = new() { IsHitTestVisible = false };

    private readonly Border _desk;

    /// <summary>[S-17164] How tall the room the page stands in is, DIPs (the gallery's well); 0: as tall as its icons.</summary>
    private double _fill;
    private readonly TextBlock _note = Fluent.Text(FamilyType.Body, "TextFillColorSecondaryBrush");
    private readonly Border _noteCard;
    private readonly Dictionary<string, Cell> _cells = new(DesktopItemKeys.Comparer);
    private readonly List<Cell> _shown = [];
    private readonly Ticker _ticker;
    private readonly IconDesk _iconDesk;
    private readonly IconPreviewHost _iconHost;

    /// <summary>[S-13707] The desktop icon's kind (the one whose config is an <see cref="IDesktopItemConfig"/>), or null in a build without it.</summary>
    private readonly WidgetDescriptor? _kind = ModuleCatalog.Widgets.FirstOrDefault(d => typeof(IDesktopItemConfig).IsAssignableFrom(d.ConfigType));
    private readonly IDisposable? _following;
    private readonly List<(IconGroup Group, Heading Label)> _headings = [];
    private IconPageModel _model = new([]);
    private string _filter = string.Empty;
    private bool _disposed;

    /// <summary>[S-24028] The icon the pointer is on.</summary>
    private string? _pointed;

    /// <summary>The icon a press is on, where it began, where on the icon, and whether Ctrl or Shift made it one that only selects.</summary>
    private (string Key, Windows.Foundation.Point At, IconGrip Grip, bool Extending)? _press;

    /// <summary>
    /// [S-13714] [S-1581] A press on empty room of the icons' area: the one rubber band's gesture (<see cref="BandGesture"/>,
    /// from where it began, in the icons' DIPs; drawn once past the dead zone, until let go) and how its band combines.
    /// </summary>
    private (BandGesture Gesture, BandMode Mode)? _emptyPress;

    /// <summary>One icon: its box, at once; the desktop's own icon view in it, a few a frame ([S-23864]); the check of one the view has ([S-23461]).</summary>
    private sealed record Cell(string Key, Grid Root, FrameworkElement Placed)
    {
        public FrameworkElement? View { get; set; }
    }

    /// <summary>[S-23864] The icons' views still to be made, in the order shown: a desktop of hundreds opens as fast as one of ten.</summary>
    private readonly FrameBuild<(Cell Cell, IconOffer Item)> _build;

    /// <summary>Done when the last icon's view stands: a render's settle waits for it.</summary>
    private TaskCompletionSource? _building;

    public IconPageView(IconPageCommands commands)
    {
        _commands = commands ?? throw new ArgumentNullException(nameof(commands));
        _build = new(b => MakeView(b.Cell, b.Item), OnSlice);
        var dispatcher = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread() ?? throw new InvalidOperationException("the page is built on the UI thread");
        _ticker = new Ticker(dispatcher);
        _iconDesk = new IconDesk(this, Services.Files.HostDesktopItems.Instance);
        _iconHost = new IconPreviewHost(new CardWidgetHost(new PreviewCardHost(_ticker)), _iconDesk, commands.Things);
        Children.Add(_stack);

        // [S-13713] Lit over the whole page while icons dragged onto it would leave the view: the one item look's drop target.
        _dropMark.CornerRadius = new CornerRadius(P.CardRadius);
        _dropMark.BorderThickness = new Thickness(SelectionLook.Rows.Border);
        SelectionChrome.Paint(_dropMark, new SelectionCue(Selected: false, Hovered: false, DropTarget: true));
        Children.Add(_dropMark);

        // [S-13707] The icons on the gallery's own ground, the desktop's wallpaper, their corner marks over them; [S-13714] the band over all.
        _icons.Arranged = DrawMarks;
        SelectionChrome.PaintBand(_band);
        _desk = new Border
        {
            // The band on a canvas: drawn over the icons' area, it never asks for room of its own (no layout cycle).
            Child = new Grid { Children = { _icons, _marks.Halos, _marks.Inks, _hangs, new Canvas { IsHitTestVisible = false, Children = { _band } } } },
            Background = Fluent.Clear(),
            IsTabStop = true,
            UseSystemFocusVisuals = true,
        };
        AutomationProperties.SetName(_desk, Str.IconGallery_Add.Text());
        _desk.KeyDown += OnKey;
        _desk.GotFocus += (_, _) => Paint();
        _desk.LostFocus += (_, _) => Paint();
        _desk.PointerPressed += OnEmptyPressed;
        _desk.PointerMoved += OnEmptyMoved;
        _desk.PointerReleased += OnEmptyReleased;
        _desk.PointerCaptureLost += (_, _) => EndBand();
        _stack.Children.Add(_desk);

        _note.TextWrapping = TextWrapping.Wrap;
        _noteCard = Card(new Border { Child = _note, Padding = new Thickness(P.IconAt, P.EndInset, P.EndInset, P.EndInset) });
        _stack.Children.Add(_noteCard);

        if (_kind is null)
        {
            Log.Error(Scope, "this build has no desktop icon kind; the page draws no icon");
        }

        Refresh();
        if (commands.Things.Live)
        {
            _following = commands.Things.Watch(_ticker, Refresh);
        }
    }

    /// <summary>[S-13702] The words typed into the gallery's search: only the icons they find are shown.</summary>
    public string Filter
    {
        get => _filter;
        set
        {
            if (!string.Equals(_filter, value, StringComparison.Ordinal))
            {
                _filter = value;
                Draw();
            }
        }
    }

    /// <summary>[S-24042] The first icon of the topmost row in sight with the page scrolled <paramref name="offset"/> down; null at the page's top.</summary>
    internal string? TopAt(double offset)
        => _icons.Sheet.TopAt(offset - _stack.Padding.Top) is { } at && at < _shown.Count ? _shown[at].Key : null;

    /// <summary>[S-24042] How far down the page the row of the icon <paramref name="key"/> starts; its top for none.</summary>
    internal double PlaceOf(string? key)
        => key is not null && _shown.FindIndex(c => DesktopItemKeys.Comparer.Equals(c.Key, key)) is >= 0 and var at ? _stack.Padding.Top + _icons.Sheet.RowOf(at) : 0;

    /// <summary>[S-2327] The keyboard into the icons (Down from the search).</summary>
    public bool FocusIcons() => _shown.Count > 0 && _desk.Focus(FocusState.Keyboard);

    /// <summary>[S-13706] The page is drawn again: the desktop and the view as they are now; the selection keeps what is still listed.</summary>
    public void Refresh()
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            _model = _commands.Read();
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "the icons to add could not be read; the page shows none", ex);
            _model = new([]);
        }

        Draw();
    }

    /// <summary>
    /// [S-13713] Desktop icons dragged over the page would land on it (true), or not now: the page lit in the one item look's drop
    /// target ([S-6627]), or not.
    /// </summary>
    public void DropOver(bool over)
    {
        if (!_disposed)
        {
            _dropMark.Visibility = over ? Visibility.Visible : Visibility.Collapsed;
        }
    }

#if DEBUG
    /// <summary>The icons drawn now, in their order, and how many of them carry the check of one the view has, for a check.</summary>
    internal IReadOnlyList<string> KeysForCheck => [.. _shown.Select(c => c.Key)];

    internal int PlacedForCheck => _shown.Count(c => c.Placed.Visibility == Visibility.Visible);

    /// <summary>The icons of <paramref name="group"/> drawn now, for a check.</summary>
    internal IReadOnlyList<string> KeysOf(IconGroup group) => [.. _shown.Zip(_icons.Groups).Where(c => c.Second == group).Select(c => c.First.Key)];

    /// <summary>[S-24145] The heading over <paramref name="group"/> and its count, for a check; null: no such group is shown.</summary>
    internal (string Words, string? Count)? HeadingOf(IconGroup group) => _headings.Find(h => h.Group == group) is { Label: { } label } ? label.Said : null;

    /// <summary>[S-23864] How many icons' views are drawn, for a check.</summary>
    internal int DrawnForCheck => _shown.Count(c => c.View is not null);

    /// <summary>[S-24040] The boxes the icons stand in, in their order, and what each group's heading takes, for a check.</summary>
    internal IconSheet SheetForCheck => _icons.Sheet;

    /// <summary>[S-24040] The icon whose key the keyboard stands on, and what is selected, for a check.</summary>
    internal string? FocusForCheck => _selection.Focus;

    internal IReadOnlyList<string> SelectedForCheck => _selection.Selected;

    /// <summary>[S-24040] A check's hand: a key pressed on the icons.</summary>
    internal bool DebugKey(WidgetKey key) => Move(key, shift: false);

    /// <summary>[S-13713] Whether the page is lit as a drop target now (a check's question).</summary>
    internal bool DropShown => _dropMark.Visibility == Visibility.Visible;

    /// <summary>A render's hand: these items selected as Ctrl+clicks select them.</summary>
    internal void DebugSelect(IReadOnlyList<string> keys)
    {
        foreach (var key in keys)
        {
            _selection.Click(_selection.IndexOf(key), ctrl: true, shift: false);
        }

        Paint();
    }
#endif

    /// <summary>The page goes: its icons let go of the desktop, and the ticker stops.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _emptyPress = null;
        _build.Drop();
        EndBuilding();
        _following?.Dispose();
        foreach (var cell in _cells.Values)
        {
            DropCell(cell);
        }

        _cells.Clear();
        _shown.Clear();
        _icons.Children.Clear();
        _ticker.Dispose();
    }

    /// <summary>[S-6626] The selection is drawn active while the page has the keyboard or holds a selection.</summary>
    private bool Active => _desk.FocusState != FocusState.Unfocused || _selection.Count > 0;

    /// <summary>[S-13702] [S-13707] The icons of what the search matches, in their cells; the selection kept over them.</summary>
    private void Draw()
    {
        if (_disposed)
        {
            return;
        }

        var icons = IconOffers.Matching(_model.Icons, _filter, _model.View);
        _selection.SetOrder([.. icons.Select(i => i.Key)]);
        SyncCells(icons);

        _desk.Visibility = _shown.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        _noteCard.Visibility = icons.Count > 0 || _model.Icons.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        _note.Text = Str.AddMenu_NoResults.Format(("query", _filter.Trim()));
        Fill();
        Paint();
    }

    /// <summary>[S-17164] The room the page stands in, DIPs tall (the gallery's well): the icons' area reaches its foot, so a band starts anywhere in it.</summary>
    internal double FillHeight
    {
        get => _fill;
        set
        {
            _fill = Math.Max(0, value);
            Fill();
        }
    }

    private void Fill()
        => _icons.MinHeight = _icons.Page = _fill > 0 ? Math.Max(0, Math.Floor(_fill - _stack.Padding.Top - _stack.Padding.Bottom)) : 0;

    /// <summary>
    /// [S-13707] One icon per offer shown, in the desktop's box at the icon size in force: kept for one still there, made for a
    /// new one, taken down for one gone; laid in the order shown.
    /// </summary>
    private void SyncCells(IReadOnlyList<IconOffer> icons)
    {
        var keep = new HashSet<string>(icons.Select(i => i.Key), DesktopItemKeys.Comparer);
        foreach (var gone in _cells.Keys.Where(k => !keep.Contains(k)).ToList())
        {
            DropCell(_cells[gone]);
            _cells.Remove(gone);
        }

        var box = _model.Box;
        _icons.Box = box;
        _shown.Clear();
        var groups = new List<IconGroup>(icons.Count);
        var bare = new List<(Cell, IconOffer)>();
        foreach (var item in icons)
        {
            if (!_cells.TryGetValue(item.Key, out var cell))
            {
                if (MakeCell(item) is not { } made)
                {
                    continue;
                }

                cell = made;
                _cells[item.Key] = cell;
            }

            cell.Root.Width = box.Width;
            cell.Root.Height = box.Height;
            if (cell.View is { } view)
            {
                (view.Width, view.Height) = (box.Width, box.Height);
                Wear(view);
            }
            else
            {
                bare.Add((cell, item));
            }

            PlaceMark(cell.Placed);
            cell.Placed.Visibility = item.Placed ? Visibility.Visible : Visibility.Collapsed;
            AutomationProperties.SetName(cell.Root, item.Name);
            AutomationProperties.SetHelpText(cell.Root, item.Placed ? Str.IconGallery_Placed.Text() : string.Empty);
            _shown.Add(cell);
            groups.Add(item.Group);
        }

        // The children follow the order shown; the ones that stay are not taken off and put back unless it changed.
        var headed = groups.Distinct().ToList();
        if (!_headings.Select(h => h.Group).SequenceEqual(headed))
        {
            _headings.Clear();
            _headings.AddRange(headed.Select(g => (g, new Heading())));
        }

        foreach (var (group, label) in _headings)
        {
            // [S-24145] The desktop's own icons waiting here are counted.
            label.Say(IconOffers.Heading(group, _model.View), group == IconGroup.Desktop ? groups.Count(g => g == group) : 0);
        }

        IReadOnlyList<UIElement> children = [.. _shown.Select(c => (UIElement)c.Root), .. _headings.Select(h => (UIElement)h.Label)];
        if (!_icons.Children.SequenceEqual(children))
        {
            _icons.Children.Clear();
            foreach (var child in children)
            {
                _icons.Children.Add(child);
            }
        }

        _icons.Groups = groups;
        _icons.InvalidateMeasure();

        _build.Start(bare);
        if (bare.Count == 0)
        {
            EndBuilding();
        }
        else if (_building is null)
        {
            _building = new TaskCompletionSource();
            _ = Services.LoadWatch.Of(_building.Task);
        }
    }

    private void OnSlice(IReadOnlyList<(Cell Cell, IconOffer Item)> made, bool last)
    {
        Paint();
        if (last)
        {
            EndBuilding();
        }
    }

    private void EndBuilding()
    {
        _building?.TrySetResult();
        _building = null;
    }

    /// <summary>[S-13707] The desktop's icon view for <paramref name="item"/> in its box, attached as the desktop attaches it.</summary>
    private void MakeView(Cell cell, IconOffer item)
    {
        if (_kind is null)
        {
            return;
        }

        try
        {
            var view = ModuleHost.CreateView(_kind.Id, _iconHost);
            (view.Width, view.Height) = (_model.Box.Width, _model.Box.Height);
            cell.Root.Children.Insert(0, view);
            cell.View = view;
            if (view is IWidgetView widget)
            {
                widget.Attach(_ticker, AppHost.NewIconWidget(_kind.Id, item, default, item.Key).Config);
            }

            Wear(view);
            if (view is IWidgetOverhang { Overhang: { } part })
            {
                _hangs.Children.Add(part);
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a desktop icon could not be drawn on Add icon; it shows the rest", ex);
        }
    }

    /// <summary>[S-24040] <paramref name="view"/> drawn in the page's look, whatever the desktop's layout is.</summary>
    private void Wear(FrameworkElement view) => (view as IDesktopIconView)?.PreviewLook(new HeldIconLook(_model.Look, null));

    /// <summary>An icon's box and the press it takes; its view follows (<see cref="MakeView"/>).</summary>
    private Cell? MakeCell(IconOffer item)
    {
        if (_kind is null)
        {
            return null;
        }

        var root = new Grid { Background = Fluent.Clear(), Tag = item.Key };
        var placed = PlacedMark();
        root.Children.Add(placed);
        var key = item.Key;

        // The view marks its right-clicks handled (they are the desktop's there): the page hears them anyway.
        root.AddHandler(PointerPressedEvent, new PointerEventHandler((_, e) => OnPressed(key, root, e)), handledEventsToo: true);
        root.PointerMoved += (_, e) => OnMoved(root, e);
        root.PointerReleased += (_, e) => OnReleased(key, root, e);
        root.PointerCaptureLost += (_, _) => _press = null;
        root.PointerEntered += (_, _) => Point(key);
        root.PointerExited += (_, _) => Point(null, key);
        return new Cell(key, root, placed);
    }

    /// <summary>[S-23461] The check on an icon the view has already: the accent's, placed by <see cref="PlaceMark"/>.</summary>
    private static Border PlacedMark()
    {
        var mark = new Border
        {
            Width = ShellMetrics.Bar.Badge,
            Height = ShellMetrics.Bar.Badge,
            CornerRadius = new CornerRadius(ShellMetrics.Bar.BadgeRadius),
            Background = Family.Brush(ColourRole.Accent),
            VerticalAlignment = VerticalAlignment.Top,
            Child = new FontIcon
            {
                Glyph = Glyphs.Done,
                FontSize = ShellMetrics.Bar.Badge - ShellMetrics.Bar.BadgeOut,
                Foreground = ThemeBrush.Of("TextOnAccentFillColorPrimaryBrush", Colors.White),
            },
        };
        ToolTipService.SetToolTip(mark, Str.IconGallery_Placed.Text());
        return mark;
    }

    /// <summary>[S-24040] The check at its box's top end; with the name beside the icon at the icon's own corner, or it would stand on a long name.</summary>
    private void PlaceMark(FrameworkElement mark)
    {
        var look = _model.Look;
        var beside = look.Drawn == DesktopIconLayout.Beside;
        mark.HorizontalAlignment = beside ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        var across = DesktopCell.BesideInset + look.IconSide + Fluent.Space1 - ShellMetrics.Bar.Badge;
        var down = Math.Max(0, ((_model.Box.Height - look.IconSide) / 2) - Fluent.Space1);
        mark.Margin = beside ? new Thickness(across, down, 0, 0) : new Thickness(Fluent.Space2);
    }

    private void DropCell(Cell cell)
    {
        if (cell.View is IWidgetOverhang { Overhang: { } part })
        {
            _ = _hangs.Children.Remove(part);
        }

        try
        {
            (cell.View as IWidgetView)?.Detach();
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "a desktop icon on Add icon could not let go", ex);
        }
    }

    /// <summary>[S-6621] A left press selects as a file's does (Ctrl toggles, Shift the range); it may become a drag.</summary>
    private void OnPressed(string key, UIElement cell, PointerRoutedEventArgs e)
    {
        if (!e.GetCurrentPoint(cell).Properties.IsLeftButtonPressed)
        {
            return;
        }

        var ctrl = (e.KeyModifiers & VirtualKeyModifiers.Control) != 0;
        var shift = (e.KeyModifiers & VirtualKeyModifiers.Shift) != 0;
        _selection.Press(_selection.IndexOf(key), ctrl, shift);
        var on = e.GetCurrentPoint(cell).Position;
        var grip = new IconGrip(key, on.X / Math.Max(1, _model.Box.Width), on.Y / Math.Max(1, _model.Box.Height));
        _press = (key, e.GetCurrentPoint(this).Position, grip, ctrl || shift);
        _ = cell.CapturePointer(e.Pointer);
        _ = _desk.Focus(FocusState.Pointer);
        Paint();
        e.Handled = true;
    }

    /// <summary>[S-13705] Past the drag's dead zone the press drags what it acts on off the page, onto the desktop.</summary>
    private void OnMoved(UIElement cell, PointerRoutedEventArgs e)
    {
        if (_press is not { } press || !e.GetCurrentPoint(cell).Properties.IsLeftButtonPressed)
        {
            return;
        }

        var now = e.GetCurrentPoint(this).Position;
        if (!CardGestures.Travelled(now.X - press.At.X, now.Y - press.At.Y))
        {
            return;
        }

        _press = null;
        cell.ReleasePointerCapture(e.Pointer);
        e.Handled = true;
        Take(press.Grip, held: true);
    }

    /// <summary>
    /// [S-13705] [S-24140] What a press on the gripped icon acts on (all that is selected with it) follows the pointer. [S-2346] The
    /// gallery steps aside for the placement: never inside the pointer's own event on it.
    /// </summary>
    private void Take(IconGrip grip, bool held)
    {
        _selection.CancelPress();
        var keys = UnplacedItems.Acting(_selection.Selected, grip.Key);
        if (!DispatcherQueue.TryEnqueue(() => Do(() => _commands.Drag(keys, grip, held))))
        {
            Log.Warn(Scope, "placing icons off Add icon could not be started");
        }
    }

    /// <summary>[S-24140] Let go where it was pressed: the click takes the icon, with Ctrl or Shift it only selected.</summary>
    private void OnReleased(string key, UIElement cell, PointerRoutedEventArgs e)
    {
        if (_press is not { } press)
        {
            return;
        }

        _press = null;
        cell.ReleasePointerCapture(e.Pointer);
        if (press.Extending)
        {
            _selection.Release(_selection.IndexOf(key));
        }
        else
        {
            Take(press.Grip, held: false);
        }

        Paint();
        e.Handled = true;
    }

    /// <summary>
    /// [S-6623] [S-13707] The icons' keys as the desktop's: the arrows to the nearest icon that way ([S-24027]),
    /// Page Up/Down, Home/End, Ctrl+A, Ctrl+Space; Enter takes the selection as a click does ([S-24140]).
    /// </summary>
    private void OnKey(object sender, KeyRoutedEventArgs e)
    {
        var shift = SelectionInput.ShiftHeld();
        var ctrl = (Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control) & Windows.UI.Core.CoreVirtualKeyStates.Down) != 0;
        if (WidgetKeys.FromVirtualKey((int)e.Key, shift, ctrl, alt: false) is not { } key)
        {
            return;
        }

        if (key == WidgetKey.Enter)
        {
            if (_selection.Count > 0 && !e.KeyStatus.WasKeyDown)
            {
                Take(IconGrip.Middle(_selection.Selected), held: false);
            }

            e.Handled = true;
            return;
        }

        e.Handled = Move(key, shift) || e.Handled;
    }

    /// <summary>The arrows and the rest of the keys that move or change the selection; the icon they land on is brought into sight.</summary>
    private bool Move(WidgetKey key, bool shift)
    {
        var box = _model.Box;
        var pageRows = Math.Max(1, (int)((XamlRoot?.Size.Height ?? box.Height) * ShellMetrics.Flyout.MostShare / Math.Max(1, box.Height)));
        // [S-24027] The arrows go by where the icons stand; Page Up and Down along a column's icons.
        var at = _selection.FocusIndex;
        int? to = at < 0 ? null : key switch
        {
            WidgetKey.Up or WidgetKey.FocusUp => _icons.Sheet.Beside(at, down: false),
            WidgetKey.Down or WidgetKey.FocusDown => _icons.Sheet.Beside(at, down: true),
            WidgetKey.Left or WidgetKey.FocusLeft => _icons.Sheet.Across(at, right: false),
            WidgetKey.Right or WidgetKey.FocusRight => _icons.Sheet.Across(at, right: true),
            _ => null,
        };
        var used = to is { } next
            ? _selection.MoveTo(next, shift, focusOnly: key is WidgetKey.FocusUp or WidgetKey.FocusDown or WidgetKey.FocusLeft or WidgetKey.FocusRight)
            : _selection.Key(key, shift, 1, pageRows);
        if (used)
        {
            Paint();
            if (_selection.Focus is { } focus && _cells.TryGetValue(focus, out var cell))
            {
                Motion.SystemMotion.Reveal(cell.Root);
            }
        }

        return used;
    }

    /// <summary>[S-13707] Every icon paints the selection as the page has it, in the desktop icon's look, its marks too.</summary>
    private void Paint()
    {
        if (_disposed)
        {
            return;
        }

        _iconDesk.Paint();
        DrawMarks();
    }

    /// <summary>
    /// [S-13707] [S-24028] The corner marks round the box of the icon pointed at, neutral, and of each selected one, in the accent, as the
    /// desktop draws an icon's in edit mode (<see cref="IconMarks"/>); the rest stand plain.
    /// </summary>
    private void DrawMarks()
    {
        if (_disposed)
        {
            return;
        }

        var laid = _icons.Laid;
        var boxes = new List<(DipRect Box, bool Selected)>(Math.Min(laid.Count, _shown.Count));
        for (var i = 0; i < laid.Count && i < _shown.Count; i++)
        {
            if (_shown[i].View is IWidgetOverhang { Overhang: { } part })
            {
                Canvas.SetLeft(part, laid[i].X);
                Canvas.SetTop(part, laid[i].Y);
            }

            var (key, selected) = (_shown[i].Key, _selection.IsSelected(_shown[i].Key));
            if (selected || DesktopItemKeys.Comparer.Equals(key, _pointed))
            {
                boxes.Add((laid[i], selected));
            }
        }

        var scale = XamlRoot?.RasterizationScale ?? 1.0;
        _marks.Draw(boxes, scale);
    }

    /// <summary>[S-24028] The pointer came to the icon <paramref name="key"/>, or left <paramref name="from"/>.</summary>
    private void Point(string? key, string? from = null)
    {
        if (key is null && !DesktopItemKeys.Comparer.Equals(_pointed, from))
        {
            return;
        }

        _pointed = key;
        DrawMarks();
    }

    /// <summary>
    /// [S-13714] A left press on empty room of the icons' area (a press on an icon is the icon's): the keyboard here, and a band
    /// once it travels past the desktop's dead zone (<see cref="SelectionBand.Threshold"/>); Ctrl toggles, Shift adds, as the
    /// desktop's band combines (<see cref="SelectionBand.Mode"/>).
    /// </summary>
    private void OnEmptyPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!e.GetCurrentPoint(_desk).Properties.IsLeftButtonPressed || _shown.Count == 0)
        {
            return;
        }

        var ctrl = (e.KeyModifiers & VirtualKeyModifiers.Control) != 0;
        var shift = (e.KeyModifiers & VirtualKeyModifiers.Shift) != 0;
        var at = Inside(e.GetCurrentPoint(_icons).Position);
        _emptyPress = (new BandGesture(at.X, at.Y), SelectionBand.Mode(ctrl, shift));
        _ = _desk.CapturePointer(e.Pointer);
        _ = _desk.Focus(FocusState.Pointer);
        e.Handled = true;
    }

    /// <summary>[S-13714] The pointer held from empty room moved: past the dead zone the band follows it and selects what it touches.</summary>
    private void OnEmptyMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_emptyPress is null || !e.GetCurrentPoint(_desk).Properties.IsLeftButtonPressed)
        {
            return;
        }

        Band(e.GetCurrentPoint(_icons).Position);
        e.Handled = true;
    }

    /// <summary>[S-6620] [S-13714] Let go: a band leaves what it selected; a click on empty room with no key held clears the selection.</summary>
    private void OnEmptyReleased(object sender, PointerRoutedEventArgs e)
    {
        if (_emptyPress is not { } press)
        {
            return;
        }

        var banded = press.Gesture.Drawn;
        _desk.ReleasePointerCapture(e.Pointer);
        EndBand();
        if (!banded && press.Mode == BandMode.Replace && _selection.Clear())
        {
            Paint();
        }

        e.Handled = true;
    }

    /// <summary>
    /// [S-6624] [S-13714] The band to <paramref name="now"/> (the icons' DIPs), kept inside the icons' area: the desktop's band in
    /// its look (<see cref="SelectionChrome.PaintBand"/>), selecting each icon whose box it touches at all, live
    /// (<see cref="SelectionBand.Hits"/>, <see cref="ItemSelection.Band"/>).
    /// </summary>
    private void Band(Windows.Foundation.Point now)
    {
        if (_emptyPress is not { } press)
        {
            return;
        }

        now = Inside(now);
        var gesture = press.Gesture.Moved(now.X, now.Y);
        if (!gesture.Drawn)
        {
            return;
        }

        if (!press.Gesture.Drawn)
        {
            _selection.BeginBand(press.Mode);
            _emptyPress = press with { Gesture = gesture };
        }

        var band = gesture.To(now.X, now.Y);
        Canvas.SetLeft(_band, band.Left);
        Canvas.SetTop(_band, band.Top);
        _band.Width = band.Width;
        _band.Height = band.Height;
        _band.Visibility = Visibility.Visible;

        var laid = _icons.Laid;
        var count = Math.Min(laid.Count, _shown.Count);
        var boxes = new List<ItemBox>(count);
        for (var i = 0; i < count; i++)
        {
            boxes.Add(new ItemBox(laid[i].X, laid[i].Y, laid[i].Width, laid[i].Height));
        }

        _selection.Band(SelectionBand.Hits(band, boxes).Select(i => _selection.IndexOf(_shown[i].Key)));
        Paint();
    }

    /// <summary>[S-13714] The band goes; what it selected stays.</summary>
    private void EndBand()
    {
        if (_emptyPress is { Gesture.Drawn: true })
        {
            _selection.EndBand();
        }

        _emptyPress = null;
        _band.Visibility = Visibility.Collapsed;
    }

    /// <summary>A point of the icons' area: one outside it held at its edge.</summary>
    private Windows.Foundation.Point Inside(Windows.Foundation.Point at)
        => new(Math.Clamp(at.X, 0, Math.Max(0, _icons.Area.Width)), Math.Clamp(at.Y, 0, Math.Max(0, _icons.Area.Height)));

    /// <summary>
    /// [S-24150] A group's heading: it stands on the wallpaper, so it is drawn as the icons' names are; [S-24145] with a count beside it
    /// where the group has one.
    /// </summary>
    private sealed partial class Heading : StackPanel
    {
        private readonly WallpaperLabel _words = new(FamilyType.BodyStrong) { Wraps = false, MaxLines = 1, Alignment = TextAlignment.Left, VerticalAlignment = VerticalAlignment.Center };

        private readonly CountPill _count = new() { VerticalAlignment = VerticalAlignment.Center };

        public Heading()
        {
            Orientation = Orientation.Horizontal;
            Spacing = Fluent.Space2;
            VerticalAlignment = VerticalAlignment.Bottom;
            Margin = new Thickness(Fluent.Space1, 0, Fluent.Space1, Fluent.Space1);
            IsHitTestVisible = false;
            Children.Add(_words);
            Children.Add(_count);
        }

        public (string Words, string? Count) Said => (_words.Text, _count.Visibility == Visibility.Visible ? _count.Text : null);

        public void Say(string words, int count)
        {
            _words.Text = words;
            _count.Text = UnplacedItems.Badge(count);
            _count.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
            AutomationProperties.SetName(_count, count > 0 ? Str.Unplaced_Badge.Plural(count) : string.Empty);
        }
    }

    /// <summary>A page card: the cards' fill and rim, radius 4.</summary>
    private static Border Card(UIElement child) => new()
    {
        Child = child,
        Background = ShellBrush.Of(ShellRole.CardFill),
        BorderBrush = ShellBrush.Of(ShellRole.CardStroke),
        BorderThickness = new Thickness(FamilyShape.Hairline),
        CornerRadius = new CornerRadius(P.CardRadius),
        Padding = new Thickness(Fluent.Space1),
    };

    private static void Do(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "an action of Add icon failed", ex);
        }
    }

    /// <summary>
    /// [S-13707] [S-24150] The icons in the desktop's boxes, each group a column under its heading
    /// (<see cref="IconOffers.Lay"/>), at the width it is given; as tall as they stand. Its children are the icons, then the
    /// headings. Each arrange hands its cells on (<see cref="Arranged"/>).
    /// </summary>
    private sealed partial class IconGrid : Panel
    {
        /// <summary>A heading's room: the gallery's, a step further from the icons over it.</summary>
        private const double Heading = G.Heading + Fluent.Space2;

        public SizeDip Box { get; set; }

        private double _page;

        /// <summary>[S-24150] How much of the page is in sight at once: the columns fill it before it scrolls.</summary>
        public double Page
        {
            get => _page;
            set
            {
                if (_page != value)
                {
                    _page = value;
                    InvalidateMeasure();
                }
            }
        }

        /// <summary>The group of each icon, in the icons' order.</summary>
        public IReadOnlyList<IconGroup> Groups { get; set; } = [];

        /// <summary>Where the children were last laid.</summary>
        public IconSheet Sheet { get; private set; } = new([], [], 0);

        /// <summary>The cells the icons were last laid in, in their order.</summary>
        public IReadOnlyList<DipRect> Laid => Sheet.Cells;

        /// <summary>[S-13714] The area the children were last laid in (the band's room).</summary>
        public Windows.Foundation.Size Area { get; private set; }

        /// <summary>Called after an arrange that laid the children in other cells or another area, once <see cref="Laid"/> and <see cref="Area"/> hold them.</summary>
        public Action? Arranged { get; set; }

        protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size availableSize)
        {
            var width = double.IsFinite(availableSize.Width) ? availableSize.Width : Groups.Count * Box.Width;
            for (var i = 0; i < Children.Count; i++)
            {
                Children[i].Measure(i < Groups.Count ? new Windows.Foundation.Size(Box.Width, Box.Height) : new Windows.Foundation.Size(width, Heading));
            }

            return new Windows.Foundation.Size(width, Lay(width).Height);
        }

        protected override Windows.Foundation.Size ArrangeOverride(Windows.Foundation.Size finalSize)
        {
            var sheet = Lay(finalSize.Width);
            for (var i = 0; i < Children.Count; i++)
            {
                var cell = i < sheet.Cells.Count ? sheet.Cells[i] : sheet.Headings[i - sheet.Cells.Count].Box;
                Children[i].Arrange(new Windows.Foundation.Rect(cell.X, cell.Y, cell.Width, cell.Height));
            }

            if (!Laid.SequenceEqual(sheet.Cells) || Area != finalSize)
            {
                Sheet = sheet;
                Area = finalSize;
                Arranged?.Invoke();
            }

            return finalSize;
        }

        /// <summary>[S-24150] The sheet at <paramref name="width"/>: a heading's room as wide as its words were measured.</summary>
        private IconSheet Lay(double width)
        {
            List<IconGroup> headed = [.. Groups.Distinct()];
            return IconOffers.Lay(Groups, width, Page, Box, Heading, g => Children[Groups.Count + headed.IndexOf(g)].DesiredSize.Width);
        }
    }
}
