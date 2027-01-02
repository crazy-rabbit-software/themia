using Themia.App.Interop;
using Themia.App.Services.Files;
using Themia.App.Shell;
using Microsoft.UI.Xaml.Input;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Files;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Windows.Foundation;
using Themia.Sdk.Bases.Head;
using Themia.Core.Storage;

namespace Themia.App.Services;

/// <summary>
/// [S-13000]..[S-13014] [S-13040]..[S-13044] The fences on the desktop, the host's side: what a fence widget asks
/// (<see cref="IDesktopFences"/>) carried out on the state through the one write path, by Core's rules
/// (<see cref="DesktopFences"/>); every fence laid on its display's grid at its own item size in every change ([S-19950]; its items are desktop
/// icons on cells of its body, <see cref="LayFences"/>); a move of icons let go landing them in or out of a fence by the one
/// drop computation (<see cref="Land"/>); making a fence on the locked desktop, from a rectangle drawn with the right
/// button ([S-13007]) or round the selected icons ([S-13008]). Never a file: a fence only changes where an item's icon
/// stands. UI thread.
/// </summary>
internal sealed partial class AppHost : IDesktopFences
{
    /// <summary>[S-13000] The fence kind: the one widget whose config holds desktop items, or null in a build without it.</summary>
    private static WidgetDescriptor? FenceKind
        => ModuleCatalog.Widgets.FirstOrDefault(d => typeof(IHoldsDesktopItems).IsAssignableFrom(d.ConfigType));

    /// <summary>[S-13000] What a fence asks of the desktop: this host.</summary>
    public IDesktopFences Fences => this;

    /// <summary>[S-11875] The box a free desktop icon of what <paramref name="surface"/> shows has on its widget grid, as fractions.</summary>
    internal static (double W, double H) DeskIconBox(DesktopWindow surface) => DeskIconSize(surface.Layout.View, surface.Metrics);

    /// <summary>
    /// [S-13042] [S-24951] The icon of the desktop item <paramref name="key"/> for a view that does not have it: taken off the view that
    /// does, as itself, or a new one where none has; the fence or the landing lays it. Inside a change.
    /// </summary>
    private WidgetInstance? FenceIcon(string key)
        => DesktopViews.Take(State, key) is { } there ? there
            : ItemKind is { } kind
            ? NewItemWidget(kind.Id, ItemOf(key), new FracRect(0, 0, 0, 0))
            : null;

    /// <summary>
    /// [S-13040] [S-13042] [S-13013] Every fence of every view laid on the grid of the display that shows the
    /// view, each at its own item size and style ([S-19950]; Core's <see cref="DesktopFences.Lay"/>), in the change being made (<see cref="Mutate"/>): a fence with a standing
    /// sort holds its items in that order first. A view no display shows keeps its icons' rects till it is shown; its
    /// fences still let go of an item whose icon left it.
    /// </summary>
    private void LayFences(AppState state)
    {
        foreach (var view in state.Views)
        {
            if (!view.Widgets.Any(w => w.Config is IHoldsDesktopItems))
            {
                continue;
            }

            foreach (var fence in view.Widgets.Select(w => w.Config).OfType<IHoldsDesktopItems>().SelectMany(FenceTabs.Of))
            {
                if (Sorted(fence, fence.Items) is var ordered && !ordered.SequenceEqual(fence.Items, DesktopItemKeys.Comparer))
                {
                    fence.Items = [.. ordered];
                }
            }

            // On its display's metrics; one no display shows on the screen it was made on.
            DesktopFences.Lay(view.Arrangement, DeskScreenOf(view.Arrangement), FenceShows);
        }
    }

    /// <summary>
    /// [S-19951] Every desktop icon of every view given its fence's look, or its view's while it is free ([S-24430])
    /// (<see cref="DesktopFences.Dress"/>), before a sizing is read or an icon drawn; the icons are drawn again with the next
    /// state change when one's is another.
    /// </summary>
    private void DressIcons()
    {
        foreach (var view in State.Views)
        {
            _iconsRedressed |= DesktopFences.Dress(view);
        }
    }

    /// <summary>[S-19951] An icon is drawn in another look since the icons were last repainted (<see cref="DressIcons"/>).</summary>
    private bool _iconsRedressed;

    /// <summary>[S-13013] <paramref name="items"/> as <paramref name="fence"/> keeps them: in its standing sort, or as they are.</summary>
    private IReadOnlyList<string> Sorted(IHoldsDesktopItems fence, IReadOnlyList<string> items)
        => fence.Sort is { } by && items.Count > 1 ? Order(items, by) : items;

    /// <summary>
    /// [S-20220] What letting go on <paramref name="surface"/> of the widgets of <paramref name="landed"/> (id to where the move has
    /// it) would give its fences, <paramref name="held"/> the one the pointer holds: the drop's own decision
    /// (<see cref="DesktopFences.Preview"/>), read and never written. Null with no fence there or no icon moving.
    /// </summary>
    internal FencePreview? FencePreview(DesktopWindow surface, IReadOnlyDictionary<string, FracRect> landed, string? held, (double X, double Y)? pointer)
    {
        if (FencesOf(surface.Layout) is not { HasFences: true } fences || surface.Metrics is not { IsUsable: true } screen
            || DesktopFences.Preview(fences, landed, held, screen, DeskIconSize(surface.Layout.View, screen), ClosedFences(fences, landed.Keys), FenceShows, Sorted, pointer, surface.TabUnder(pointer)) is not { } preview)
        {
            return null;
        }

        // [S-25127] What no fence takes here would be free: refused where one takes it back.
        var free = preview.Free.Keys.Select(id => surface.Layout.Find(id)?.Config).OfType<IDesktopItemConfig>().Select(DesktopItemKeys.Of);
        return preview with { Refused = TakenBack(surface.Layout, free) };
    }

    /// <summary>[S-24268] Where the icons of <paramref name="surface"/>'s fences stand in the boxes <paramref name="sized"/> a resize still held shows them in (<see cref="DesktopFences.Resized"/>); null with no fence among them.</summary>
    internal FencePreview? FenceResized(DesktopWindow surface, IReadOnlyDictionary<string, FracRect> sized)
        => FencesOf(surface.Layout) is { HasFences: true } fences && surface.Metrics is { IsUsable: true } screen
            ? DesktopFences.Resized(fences, sized, screen, FenceShows)
            : null;

    /// <summary>[S-20461] The rolled-up fence of <paramref name="surface"/>, or one open for now, at <paramref name="pointer"/> that takes icons, and whether on its title bar.</summary>
    internal (FenceOn Fence, bool OnHead)? RolledUnder(DesktopWindow surface, (double X, double Y) pointer)
        => FencesOf(surface.Layout) is { HasFences: true } fences
            ? DesktopFences.RolledUnder(fences, pointer.X, pointer.Y, surface.Metrics, new HashSet<string>(StringComparer.Ordinal), SearchedFences) : null;

    /// <summary>[S-20222] What an icon held over <paramref name="fence"/> is drawn in: the fence's look on what its items stand on, [S-20463] <paramref name="onTitle"/> of it rolled up the icon alone; over none its view's, <paramref name="view"/>.</summary>
    internal HeldIconLook HeldLook(ViewState view, FenceOn? fence, bool onTitle)
        => fence is { } on
            ? new HeldIconLook(onTitle ? DesktopLook.OnTitle(on.Fence) : DesktopLook.Of(on.Fence), HostDesktopItems.SurfaceOf(ItemLook.OnFence(State.Design, on.Widget, Shell.DesignApplier.IsDark)))
            : new HeldIconLook(view.IconLook, null);

    /// <summary>[S-13013] A fence's standing sort: its items in the order of <paramref name="by"/>, by Core's one sort (<see cref="DesktopSort.Order"/>).</summary>
    private IReadOnlyList<string> Order(IReadOnlyList<string> keys, DesktopSortBy by)
    {
        if (!Enum.IsDefined(by))
        {
            return keys;
        }

        return [.. DesktopSort.Order(keys.Select(ItemOf), by, SortFacts).Select(item => item.Key)];
    }

    /// <summary>
    /// [S-13041] The one drop computation as a move on <paramref name="surface"/> asks it: where the held icon lands, on the
    /// free desktop or a fence's cell (<see cref="DesktopFences.DropCell"/>); null when the move is not one of icons alone
    /// (a fence or a card among <paramref name="moving"/> lands on the grid as any widget).
    /// </summary>
    internal Func<FracRect, FracRect>? DropCellFor(DesktopWindow surface, IReadOnlyCollection<WidgetInstance> moving)
    {
        var layout = surface.Layout;
        if (!layout.Widgets.Any(w => w.Config is IHoldsDesktopItems) || moving.Any(w => w.Config is not IDesktopItemConfig))
        {
            return null;
        }

        var metrics = surface.Metrics;
        var ids = new HashSet<string>(moving.Select(w => w.Id), StringComparer.Ordinal);

        // [S-15666] Every step of the move asks it: the view's fences as last looked up.
        return landing => FencesOf(layout) is var fences ? DesktopFences.DropCell(fences, landing, metrics, ids, ClosedFences(fences, ids)) : landing;
    }

    /// <summary>[S-13042] Which widgets of <paramref name="layout"/> the surface draws no card for now: the icons its fences do not show.</summary>
    internal HashSet<string> FenceHidden(Arrangement layout, ScreenMetrics metrics)
        => FencesOf(layout) is { HasFences: true } fences ? DesktopFences.Hidden(fences, metrics, FenceShows) : [];

    /// <summary>[S-13042] The icons <paramref name="fenceId"/> of <paramref name="layout"/> holds, by widget id: they move with it.</summary>
    internal IEnumerable<string> FenceIconsOf(Arrangement layout, string fenceId)
        => FencesOf(layout).Members.Where(m => string.Equals(m.Value.Fence.Widget.Id, fenceId, StringComparison.Ordinal)).Select(m => m.Key);

    /// <summary>
    /// [S-15666] <paramref name="layout"/>'s fences looked up once and kept until the state changes (every <see cref="Mutate"/>
    /// and undo step forgets them, <see cref="ForgetFences"/>), or until the layout's widget list is another: a drag step, the
    /// paint order and what the fences hide read them without walking the layout. Inside a change, looked up afresh.
    /// </summary>
    internal FenceIndex FencesOf(Arrangement layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (_writing > 0)
        {
            return FenceIndex.Of(layout);
        }

        if (_fenceIndexes.TryGetValue(layout, out var kept) && ReferenceEquals(kept.Widgets, layout.Widgets) && kept.Count == layout.Widgets.Count)
        {
            return kept.Index;
        }

        var index = FenceIndex.Of(layout);
        _fenceIndexes[layout] = (index, layout.Widgets, layout.Widgets.Count);
        return index;
    }

    /// <summary>[S-15666] The layouts' fences as last looked up, with the widget list and count they were looked up from.</summary>
    private readonly Dictionary<Arrangement, (FenceIndex Index, IReadOnlyList<WidgetInstance> Widgets, int Count)> _fenceIndexes = new(ReferenceEqualityComparer.Instance);

    /// <summary>[S-15666] How deep changes are being written: what is asked of the fences then is looked up afresh.</summary>
    private int _writing;

    /// <summary>[S-15666] Forget every view's fences as looked up: the state changed.</summary>
    private void ForgetFences() => _fenceIndexes.Clear();

    /// <summary>
    /// [S-13041] [S-13047] Whether a shell drag of the desktop's icons over <paramref name="widgetId"/> of <paramref name="layout"/> is
    /// the desktop's drop: a fence, or an icon a fence holds (<see cref="DesktopFences.FenceAt"/>: the fence takes the icons by its
    /// cells, as the move does), unless it is a search's.
    /// </summary>
    internal bool FenceTakesDeskDrag(Arrangement layout, string widgetId)
        => FencesOf(layout).FenceAt(widgetId) is { } fence && fence.Fence.Source != FenceSource.Search;

    /// <summary>
    /// [S-13012] [S-20162] Roll a widget with a head up to it or let it down, on every screen that shows its view (<see cref="RollUps.Roll"/>:
    /// its config alone; the arrangement keeps its open box, [S-19610]). Not an undo step: a look, as Fences' own roll-up; its
    /// card stands in its head's rows while it is rolled up, and a fence's icons go from the surface.
    /// </summary>
    public void RollUp(string widgetId, bool rolledUp) => Roll(widgetId, config => RollUps.Roll(config, rolledUp));

    /// <summary>
    /// [S-20163] A rolled-up widget stands open for now (its head's search, the pointer over it), or that ends
    /// (<see cref="RollUps.Peek"/>): drawn and laid as open, stored as rolled up.
    /// </summary>
    public void Peek(string widgetId, bool open) => Roll(widgetId, config => RollUps.Peek(config, open));

    /// <summary>[S-20163] Edit mode begins: what stood open for now is rolled up again, so a gesture there takes the box it stands in for good.</summary>
    private void EndPeeks()
    {
        foreach (var id in State.Views.SelectMany(v => v.Widgets).Where(w => w.Config is IHeaded { Head.Peeking: true }).Select(w => w.Id).ToList())
        {
            Peek(id, open: false);
        }
    }

    /// <summary>
    /// [S-13028] [S-20162] The one way a widget rolls: <paramref name="change"/> on its config (false: nothing to do), a fence's icons
    /// laid with it, and each display that shows its view gliding its card from the box it stood in.
    /// </summary>
    private void Roll(string widgetId, Func<HeadConfig, bool> change)
    {
        var view = State.Views.FirstOrDefault(v => v.Widgets.Any(w => string.Equals(w.Id, widgetId, StringComparison.Ordinal)));
        if (view?.Widgets.First(w => string.Equals(w.Id, widgetId, StringComparison.Ordinal)).Config is not IHeaded { Head: { } config })
        {
            return;
        }

        var before = _windows.Where(w => w.IsAlive && string.Equals(w.CurrentViewId, view.Id, StringComparison.Ordinal))
            .Select(w => (Surface: w, Rect: w.CardFor(widgetId)?.LiveRect)).ToList();
        var changed = false;
        if (!Mutate(_ => changed = change(config), relayout: false, undo: null) || !changed)
        {
            return;
        }

        // Open for now is in no stored config, so the marks see no change of the card's: it is named.
        StateChanged?.Invoke(_writer.TakeChange().With(StateChange.None with { Configs = new HashSet<string>([widgetId], StringComparer.Ordinal) }));
        foreach (var (surface, rect) in before)
        {
            if (rect is { } from)
            {
                surface.GlideCard(widgetId, from);
            }
        }
    }

    /// <summary>[S-13043] The fence's body by whole rows: its icons move by a row's boxes, on the grid. Not an undo step: a look.</summary>
    public void Scroll(string fenceId, int rows) => Scroll(fenceId, rows, null);

    /// <summary>
    /// [S-13043] [S-19610] The fence's body by whole rows from the row <paramref name="on"/> shows (the view's scroll clamped to
    /// the fence's box on the layout that display shows); no display: the first that shows the fence's view.
    /// </summary>
    internal void Scroll(string fenceId, int rows, DesktopWindow? on)
    {
        if (rows == 0 || DesktopFences.Find(State, fenceId) is not { } at)
        {
            return;
        }

        var surface = on ?? _windows.FirstOrDefault(w => w.IsAlive && string.Equals(w.CurrentViewId, at.Layout.View.Id, StringComparison.Ordinal));
        if (surface is null || surface.Metrics is not { IsUsable: true } screen || surface.Layout.Find(fenceId) is not { } shown)
        {
            return;
        }

        // [S-19610] From the row this layout shows (the view's scroll clamped to its box), by whole rows, kept in its rows.
        var fence = at.Fence.Fence;
        var layout = FenceCells.Of(shown, fence, screen).Clamped(fence.Items.Count);
        var to = (layout with { Scroll = layout.Scroll + rows }).Clamped(fence.Items.Count).Scroll;
        if (to != layout.Scroll)
        {
            Mutate(_ => fence.Scroll = to, undo: null);
        }
    }

    /// <summary>
    /// [S-13043] The mouse wheel over a fence (its body, or one of its icons) on <paramref name="surface"/> at
    /// <paramref name="dip"/>: its body scrolls a row each notch. False where no fence is under the point.
    /// </summary>
    internal bool FenceWheel(DesktopWindow surface, Point dip, int delta)
    {
        var metrics = surface.Metrics;
        if (delta == 0 || !metrics.IsUsable)
        {
            return false;
        }

        var (x, y) = Fraction(dip, metrics);
        foreach (var on in DesktopFences.On(ShownArrangement(State.ViewForMonitor(surface.Monitor.Id), surface.Surface)).Reverse())
        {
            var r = on.Widget.Rect;
            if (on.Shown && !RollUps.IsUp(on.Fence) && on.Fence.Source != FenceSource.Search && x >= r.X && x < r.X + r.W && y >= r.Y && y < r.Y + r.H)
            {
                Scroll(on.Widget.Id, delta > 0 ? -1 : 1, surface);
                return true;
            }
        }

        return false;
    }

    /// <summary>[S-18810] What each fence's head searches for now, by the fence's id: a look, never stored.</summary>
    private readonly Dictionary<string, string> _fenceSearches = new(StringComparer.Ordinal);

    /// <summary>[S-18810] The fences whose head's search holds words (they take no drop), null while none does.</summary>
    private IReadOnlySet<string>? SearchedFences => _fenceSearches.Count == 0 ? null : _fenceSearches.Keys.ToHashSet(StringComparer.Ordinal);

    /// <summary>[S-24898] The fences of <paramref name="fences"/> that take no drop of the icons among the widgets <paramref name="moving"/> (<see cref="DesktopFences.Closed"/>).</summary>
    private IReadOnlySet<string>? ClosedFences(FenceIndex fences, IEnumerable<string> moving)
        => DesktopFences.Closed(fences, moving.Select(id => fences.Layout.Find(id)?.Config).OfType<IDesktopItemConfig>().Select(DesktopItemKeys.Of), ItemOf, SearchedFences);

    /// <summary>[S-24898] Whether <paramref name="fence"/> keeps none of <paramref name="drag"/>'s files: its rules do not match every one that has a name already.</summary>
    private static bool Refuses(FenceOn fence, WidgetDrag drag)
        => drag.Items.Any(item => !FenceRules.Takes(fence.Fence.Source, fence.Fence.Rules, item) && !fence.Fence.Items.Contains(item.Key, DesktopItemKeys.Comparer));

    /// <summary>[S-18810] Which of a fence's items its search finds, by the item's name; null while no fence searches.</summary>
    private Func<string, string, bool>? FenceShows => _fenceSearches.Count == 0 ? null : (fenceId, key)
        => !_fenceSearches.TryGetValue(FenceTabs.WidgetOf(fenceId), out var query)
            || Themia.Sdk.Bases.Head.HeadSearch.Matches(query, ItemOf(key).Name);

    /// <summary>
    /// [S-18810] A fence's head searches: its icons laid again (the ones found on its first cells, the others drawn by no
    /// surface). A look: no undo step, the query kept in memory only.
    /// </summary>
    public void Search(string fenceId, string query)
    {
        var words = (query ?? string.Empty).Trim();
        var had = _fenceSearches.TryGetValue(fenceId, out var before);
        if (words.Length == 0 ? !had : had && string.Equals(before, words, StringComparison.Ordinal))
        {
            return;
        }

        if (words.Length == 0)
        {
            _fenceSearches.Remove(fenceId);
        }
        else
        {
            _fenceSearches[fenceId] = words;
        }

        if (DesktopFences.Find(State, fenceId) is not null)
        {
            Mutate(_ => { }, undo: null);
        }
    }

    /// <inheritdoc />
    public void Rename(string fenceId, string name)
    {
        if (DesktopFences.Find(State, fenceId) is not { } at)
        {
            return;
        }

        var clean = new string([.. (name ?? string.Empty).Where(c => !char.IsControl(c))]).Trim();
        if (!string.Equals(clean, at.Fence.Fence.Name, StringComparison.Ordinal))
        {
            Mutate(_ => at.Fence.Fence.Name = clean, undo: UndoAction.Change);
        }
    }

    /// <inheritdoc />
    public bool SeveralViews => State.Views.Count > 1;

    /// <inheritdoc />
    public void ShowOnEveryView(string fenceId, bool on)
    {
        if (DesktopFences.Find(State, fenceId)?.Fence.Fence is IOnEveryView fence && fence.EveryView != on)
        {
            Mutate(_ => fence.EveryView = on, undo: UndoAction.Change);
        }
    }

    /// <summary>
    /// [S-13009] A fence goes, never a file: its items stay on its view's free desktop where it showed them, the ones it did
    /// not show at the free spots nearest its corner ([S-11876]). One undo step whose undo brings the fence back with its items (its config, holding them, comes back with it,
    /// [S-13010]).
    /// </summary>
    public void Remove(string fenceId)
    {
        if (DesktopFences.Find(State, fenceId) is not { } at)
        {
            return;
        }

        var (view, widget) = (at.Layout.View, at.Fence.Widget);
        var count = DesktopFences.AllOf((IHoldsDesktopItems)widget.Config).Count();
        Mutate(_ => PutBackFenceItems(view, widget.Id), undo: UndoAction.Delete);
        OfferUndo(count > 0 ? Str.Desktop_Fence_Removed.Plural(count) : Str.Shell_Undo_DeletedWidgets.Plural(1));
    }

    /// <summary>
    /// [S-13009] The fence <paramref name="fenceId"/> leaves <paramref name="view"/>, its items back on its free desktop
    /// where it stood (<see cref="DesktopFences.PutBack"/>). Inside the caller's change.
    /// </summary>
    private void PutBackFenceItems(ViewState view, string fenceId)
    {
        if (DesktopFences.PutBack(view, fenceId, DeskScreenOf(view.Arrangement), DeskCellOf(view)) is var left and > 0)
        {
            Log.Info(Scope, $"{left} icon(s) of a removed fence found no free spot and stay where it kept them");
        }
    }

    /// <summary>
    /// [S-13042] Put desktop items into a fence, at its end (a fence with a standing sort takes them into its order): each
    /// leaves the free desktop and any other fence of the fence's view; one with no icon on that view gets one. The one way
    /// to place an icon into a fence from elsewhere (the unplaced items' page, a command). One undo step; false when the fence
    /// is gone or takes nothing (a search fence).
    /// </summary>
    public bool PlaceInFence(string fenceId, IReadOnlyList<string> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        if (DesktopFences.Find(State, fenceId) is not { } at || at.Fence.Fence.Source == FenceSource.Search)
        {
            return false;
        }

        var listed = keys.Where(key => HostDesktopItems.Instance.Find(key) is not null).ToList();
        if (listed.Count == 0)
        {
            return false;
        }

        Mutate(_ =>
        {
            if (FenceLayout(at.Layout.View) is { } layout)
            {
                DesktopFences.MoveIn(layout, fenceId, listed, at.Fence.Fence.Items.Count, FenceIcon);
            }
        }, undo: UndoAction.Move);
        return true;
    }

    /// <summary>
    /// [S-20895] Inside a change that puts items into a fence of <paramref name="view"/>: what the display showing the view shows (the one under
    /// the pointer first), or the view's design with no display; null where it may not be written.
    /// </summary>
    private Arrangement? FenceLayout(ViewState view)
    {
        var surface = SurfaceUnderCursor() is { } under && string.Equals(under.CurrentViewId, view.Id, StringComparison.Ordinal)
            ? under
            : _windows.FirstOrDefault(w => w.IsAlive && string.Equals(w.CurrentViewId, view.Id, StringComparison.Ordinal));
        return surface is null ? view.Arrangement : EditArrangement(view, surface.Surface);
    }

    /// <inheritdoc />
    public DropEffect DropFiles(string fenceId, Themia.App.Widgets.IWidgetDrag drag)
    {
        ArgumentNullException.ThrowIfNull(drag);
        return DesktopFences.Find(State, fenceId) is { } at && drag is Themia.App.Widgets.WidgetDrag files && SurfaceShowing(at.Layout.View, drag) is { } surface
            ? DropDeskFiles(surface, files, surface.ToContent(drag.ScreenX, drag.ScreenY), Refuses(at.Fence, files) ? null : fenceId)
            : DropEffect.None;
    }

    /// <inheritdoc />
    public DropEffect FilesOver(string fenceId, Themia.App.Widgets.IWidgetDrag drag, string title)
    {
        ArgumentNullException.ThrowIfNull(drag);
        if (DesktopFences.Find(State, fenceId) is not { } at || drag is not Themia.App.Widgets.WidgetDrag files)
        {
            return DropEffect.None;
        }

        // [S-24898] What its rules do not match lands on the desktop beside it, and the caption says so.
        return DeskFilesOver(at.Layout.View, files, Refuses(at.Fence, files) && DesktopFolders.Own() is { } desktop ? FolderPath.DisplayName(desktop) : title);
    }

    /// <summary>The display that shows <paramref name="view"/> under the drag, else the first that shows it.</summary>
    private DesktopWindow? SurfaceShowing(ViewState view, Themia.App.Widgets.IWidgetDrag drag)
    {
        var showing = _windows.Where(w => w.IsAlive && string.Equals(w.CurrentViewId, view.Id, StringComparison.Ordinal)).ToList();
        return showing.Find(w => w.Monitor.Bounds is var b && drag.ScreenX >= b.Left && drag.ScreenX < b.Right && drag.ScreenY >= b.Top && drag.ScreenY < b.Bottom)
            ?? showing.FirstOrDefault();
    }

    /// <inheritdoc />
    public void Paste(string fenceId) => _ = PasteAsync(fence: fenceId);

    /// <summary>[S-13005] New › Folder from a fence: made in the desktop folder, landing in the fence with its rename box open ([S-5552]).</summary>
    public void NewFolder(string fenceId)
    {
        if (DesktopFences.Find(State, fenceId) is not { } at || DesktopFolders.Own() is not { } desktop)
        {
            return;
        }

        if (HostFileOps.Instance.NewFolder(desktop) is not { } created || Path.GetFileName(created) is not { Length: > 0 } name)
        {
            Log.Warn(Scope, "a new folder for a fence was not made");
            return;
        }

        ExpectLanding(new DesktopLandingHint(at.Layout.View.Id, null, null, [name], Renames: true, Fence: fenceId) { Undo = DesktopFileUndoKind.NewFolder });
    }

    // ---- making a fence ([S-13007], [S-13008]) ----------------------------------------------------

    /// <summary>
    /// [S-13007] The rectangle drawn with the right button on empty desktop of <paramref name="surface"/> (its corners in the
    /// surface's DIPs) was let go: Fences' small menu, "Create fence here", opens at the release; its line makes a fence
    /// on that rectangle, snapped to the grid. Outside edit mode only: the locked desktop is where fences are made.
    /// </summary>
    public bool FenceRectDrawn(DesktopWindow surface, Point start, Point end)
    {
        if (FenceKind is null || EditMode)
        {
            return false;
        }

        var metrics = surface.Metrics;
        if (!metrics.IsUsable)
        {
            return false;
        }

        var drawn = Fraction(start, end, metrics);
        if (!surface.OfferArea(end, FenceCreateEntries(() => CreateFence(surface, drawn, []))))
        {
            Log.Warn(Scope, "the menu to create a fence did not open");
            return false;
        }

        return true;
    }

    /// <summary>[S-13007] Fences' small menu after a drawn rectangle: its one line. Static: the menu render draws it too.</summary>
    internal static List<ItemMenuEntry> FenceCreateEntries(Action create) => [new(Glyphs.Group, Str.Desktop_Fence_CreateHere.Text(), create)];

    /// <summary>
    /// [S-13008] [S-24965] "Create fence from selection": a fence of <paramref name="keys"/>, the icons the menu was opened for, on
    /// the view it opened on, near them where it covers nothing (<see cref="DesktopFences.RoundSelection"/>), holding them in their order.
    /// </summary>
    private void CreateFenceFromSelection(IReadOnlyList<string> keys)
    {
        var surface = _windows.FirstOrDefault(w => w.IsAlive && w.Hwnd == _deskMenuAt.Owner) ?? KeyboardSurface ?? DesktopKeysSurface;
        _ = FenceOf(surface, keys, _desk.Focus, surface is null ? default : MenuPointIn(surface)); // ignore: outside edit mode nothing selects a fence
    }

    /// <summary>[S-25163] The desktop icons among edit mode's selection, as <paramref name="surface"/> shows them; none where no fence can be made.</summary>
    internal IReadOnlyList<string> SelectedIcons(DesktopWindow surface)
        => FenceKind is null ? [] : DesktopPicks.KeysOf(surface.Layout, Selection.Contains, DeskKey);

    /// <summary>
    /// [S-25163] The same in edit mode, of the icons among the selected, from the menu of <paramref name="opened"/> at <paramref name="at"/>
    /// (DIPs of <paramref name="surface"/>). The fence is selected then, as whatever else is added there.
    /// </summary>
    internal void CreateFenceFromSelection(DesktopWindow surface, WidgetInstance opened, Point at)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(opened);
        if (!surface.Metrics.IsUsable)
        {
            return;
        }

        var point = Fraction(at, at, surface.Metrics);
        if (FenceOf(surface, SelectedIcons(surface), DeskKey(opened), (point.X, point.Y)) is { } made)
        {
            Select(made);
        }
    }

    /// <summary>A fence of <paramref name="keys"/> on what <paramref name="surface"/> shows, the menu opened on <paramref name="opened"/> at <paramref name="at"/> (fractions). Its id; null when none was made.</summary>
    private string? FenceOf(DesktopWindow? surface, IReadOnlyList<string> keys, string? opened, (double X, double Y) at)
    {
        if (keys.Count == 0 || FenceKind is not { } kind || surface is null || !surface.Metrics.IsUsable)
        {
            return null;
        }

        var view = State.ViewForMonitor(surface.Monitor.Id);
        var layout = ShownArrangement(view, surface.Surface);
        var widget = WidgetInstance.Create(kind.Id, default);
        if (widget.Config is IHoldsDesktopItems fence
            && DesktopFences.RoundSelection(layout, keys, opened, at, fence, FenceCells.GroundOf(widget), surface.Metrics, view.Arrangement.Grid == layout.Grid ? 0 : 1) is { } rect)
        {
            widget.Rect = rect;
            AddFence(surface, widget, DesktopFences.AsTheyStand(layout, keys));
            return widget.Id;
        }

        return null;
    }

    /// <summary>Where the last desktop menu opened, as fractions of <paramref name="surface"/>.</summary>
    private (double X, double Y) MenuPointIn(DesktopWindow surface)
    {
        var bounds = surface.Monitor.Bounds;
        return bounds.Width > 0 && bounds.Height > 0
            ? (Math.Clamp((_deskMenuAt.X - bounds.Left) / (double)bounds.Width, 0, 1), Math.Clamp((_deskMenuAt.Y - bounds.Top) / (double)bounds.Height, 0, 1))
            : (0, 0);
    }

    /// <summary>[S-13007] A new fence on <paramref name="surface"/>'s view at <paramref name="rect"/>, snapped, holding <paramref name="keys"/>. One undo step.</summary>
    private void CreateFence(DesktopWindow surface, FracRect rect, IReadOnlyList<string> keys)
    {
        if (FenceKind is not { } kind || !surface.Metrics.IsUsable)
        {
            return;
        }

        var sizing = kind.SizingOn(WidgetGrounds.Of(WidgetGrounds.AppWide, new FillChoice(), null), kind.CreateDefault());
        if (DesktopFences.FromRect(rect, sizing.Min, surface.Metrics) is not { } snapped)
        {
            return;
        }

        var widget = WidgetInstance.Create(kind.Id, snapped);

        // [S-20845] A new one on whole icon boxes; every size after that is the user's.
        if (widget.Config is IHoldsDesktopItems made)
        {
            widget.Rect = FenceCells.Boxed(snapped, surface.Metrics, made, FenceCells.GroundOf(widget));
        }

        AddFence(surface, widget, keys);
    }

    /// <summary>[S-13007] [S-13008] The new fence <paramref name="widget"/> put on <paramref name="surface"/>'s view, holding <paramref name="keys"/>. One undo step.</summary>
    private void AddFence(DesktopWindow surface, WidgetInstance widget, IReadOnlyList<string> keys)
    {
        var view = State.ViewForMonitor(surface.Monitor.Id);
        Mutate(_ =>
        {
            // [S-20895] Made on what the display shows.
            if (EditArrangement(view, surface.Surface) is not { } layout)
            {
                return;
            }

            view.Add(widget);
            if (keys.Count > 0)
            {
                DesktopFences.MoveIn(layout, widget.Id, keys, 0, FenceIcon);

                // [S-24965] Made with no room for it, it stands over none of the free icons all the same.
                DesktopFences.StepAside(layout, widget.Id, surface.Metrics);
            }

            // [S-24804] Made here, it is seen here.
            ShowHiddenView(view.Id);
            DesktopViews.ShowFor(State, surface.Monitor.Id, [widget.Config]);
        }, undo: UndoAction.Add);
        Log.Info(Scope, $"a fence was made with {keys.Count} item(s)");
    }

    /// <summary>
    /// [S-13019] A fence's title bar and cells in the DIPs of its card's content, on the first display that shows its view.
    /// A card on a display asks through its surface (<see cref="Cells(string, ScreenMetrics?)"/>, [S-19345]).
    /// </summary>
    public FenceCellsDip Cells(string fenceId) => Cells(fenceId, null);

    /// <summary>
    /// [S-13019] [S-19345] A fence's title bar and cells in the DIPs of its card's content on the display whose view metrics
    /// are <paramref name="on"/> (null: the first display showing its view): the layout's DIPs, each axis as long as that
    /// display draws its cells (<see cref="FenceCells.InContent"/>).
    /// </summary>
    internal FenceCellsDip Cells(string fenceId, ScreenMetrics? on)
    {
        if (DesktopFences.Find(State, fenceId) is not { } at || (on ?? MetricsOf(at.Layout)) is not { IsUsable: true } screen)
        {
            return NoFences.NewFenceCells;
        }

        var (title, box) = FenceCells.InContent(screen, at.Fence.Fence);
        return new FenceCellsDip(title, box, FenceCells.GapInContent(screen, at.Fence.Fence, FenceCells.GroundOf(at.Fence.Widget)));
    }

    /// <inheritdoc />
    public bool Band(string fenceId, PointerRoutedEventArgs press)
    {
        ArgumentNullException.ThrowIfNull(press);
        if (EditMode || (SurfaceUnderCursor() ?? _windows.FirstOrDefault(w => w.IsAlive && w.Draws(fenceId))) is not { } surface)
        {
            return false;
        }

        return surface.BeginDesktopBandFrom(press);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<FoundFile>> SearchAsync(FenceRuleSet rules, FenceQuery query, CancellationToken token)
        => FileSearch.FindAsync(rules, query, token);

    /// <summary>
    /// [S-13022] [S-13023] Every fence shown as its source says, in the change being made (<see cref="Mutate"/>): collecting
    /// fences take in what their rules match, a search fence holds nothing; what they let go lands on its view's free
    /// desktop at the first free spots (<see cref="DesktopFences.LetGo"/>). Nothing before the desktop is read.
    /// </summary>
    private void CollectFences(AppState state) => _ = Collects(state); // ignore: what it moved is settled with the change

    /// <summary><see cref="CollectFences"/>; whether there was anything to run on that it had not run on.</summary>
    private bool Collects(AppState state)
    {
        if (ItemKind is not { } kind || !HostDesktopItems.Instance.HasListing || DesktopFences.CollectStamp(state) is not { } stamp)
        {
            _collected = null;
            return false;
        }

        // [S-15666] Run on this listing and these fences already: nothing to do.
        var listing = HostDesktopItems.Instance.Items;
        if (_collected is { } last && ReferenceEquals(last.Listing, listing) && string.Equals(last.Stamp, stamp, StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var (layout, keys) in DesktopFences.Collect(state, listing, FenceIcon, ItemOf))
        {
            var items = keys.Where(key => DesktopItemKeys.IsOwn(key) || HostDesktopItems.Instance.Find(key) is not null).Select(ItemOf).ToList();
            var left = DesktopFences.LetGo(layout, items, null, null, DeskScreenOf(layout), (DeskCellOf(layout.View).Width, DeskCellOf(layout.View).Height),
                (item, rect) => NewItemWidget(kind.Id, item, rect));
            if (left.Count > 0)
            {
                Log.Info(Scope, $"{left.Count} item(s) a fence let go found no free spot; Add widget lists them");
            }
        }

        _collected = (listing, DesktopFences.CollectStamp(state));
        return true;
    }

    /// <summary>[S-15666] The listing and the fences' stamp the last collect ran on (<see cref="DesktopFences.CollectStamp"/>).</summary>
    private (IReadOnlyList<DesktopItem> Listing, string? Stamp)? _collected;
}
