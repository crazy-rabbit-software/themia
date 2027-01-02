using Themia.Core.Geometry;
using Themia.Core.Licensing;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>What a placement does when it lands.</summary>
public enum PlacementMode
{
    /// <summary>A new widget of one kind, from the picker ([S-421]).</summary>
    Create = 0,

    /// <summary>Fresh copies with fresh ids: paste of a copy, Duplicate ([S-1589]).</summary>
    Copy = 1,

    /// <summary>The same widgets, same ids, somewhere else: paste of a cut, Move ([S-1590]).</summary>
    Move = 2,
}

/// <summary>
/// One outline of a placement ghost: where a widget will be drawn, and what it is. [S-13708] A snapshot's carries its config
/// too, so a desktop icon's ghost is drawn as that icon is on the desktop; a new widget's and a ready-made group's have none.
/// </summary>
public readonly record struct GhostOutline(FracRect Rect, WidgetId Kind, WidgetConfig? Config = null);

/// <summary>
/// What a placement landing does, worked out before anything is mutated ([S-75]).
/// </summary>
/// <param name="Added">
/// The widgets to put into the target view, in order. For a copy, fresh instances with fresh ids;
/// for a move, snapshots carrying the originals' ids — <see cref="WidgetTransfer.ApplyPlacement"/>
/// moves the live original in their place when it still exists.
/// </param>
/// <param name="Roots">The ids of the placed widgets: what is selected afterwards.</param>
/// <param name="RemoveIds">
/// For a move, the originals to take out of whatever view they are in; empty for a copy or a new widget.
/// </param>
public sealed record PastePlan(
    IReadOnlyList<WidgetInstance> Added,
    IReadOnlyList<string> Roots,
    IReadOnlyList<string> RemoveIds)
{
    /// <summary>
    /// [S-20891] For a copy, each new widget's id to the id of the widget it is a copy of: a paste into the originals' view
    /// is placed on its other layouts at the originals there (<see cref="WidgetTransfer.ApplyPlacement"/>). Empty otherwise.
    /// </summary>
    public IReadOnlyDictionary<string, string> CopiedFrom { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>
    /// [S-1065] How many widgets ([S-24774] icons are none) the plan adds on balance: what it adds, less what it only moves
    /// (an added id that is one of the originals it removes). A move therefore adds nothing; a move
    /// whose originals were deleted meanwhile puts them back, and counts.
    /// </summary>
    public int NetAdded(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        var removed = WidgetTransfer.RemovalBlock(state, RemoveIds);
        return LicenseUsage.Counted(Added.Where(w => !removed.Contains(w.Id)).Select(static w => w.Config));
    }
}

/// <summary>
/// [S-1587]..[S-1590] The one thing a placement session carries: a new widget of one kind, or a
/// snapshot of one or many existing widgets with their configs and their layout relative to each
/// other. Every command that produces or moves widgets — Add widget, paste, Duplicate, Move, a drag
/// handed to another display — goes through it, so each of them shows the same ghost and lands by
/// the same rules.
/// <para>
/// The snapshot is taken when the session starts (or when a copy is taken, [S-72]), so the ghost
/// shows what was picked even if the originals change while it is being aimed. A move lands the
/// live originals, not the snapshot, whenever they still exist.
/// </para>
/// </summary>
public sealed class PlacementPayload
{
    /// <summary>Snapshots with their original ids, in view order.</summary>
    private readonly List<WidgetInstance> _widgets;

    private readonly List<string> _roots;

    private readonly double _newWidthDip;
    private readonly double _newHeightDip;

    /// <summary>[S-2471] The ready-made group a <see cref="PlacementMode.Create"/> payload places, or null.</summary>
    private readonly ReadyMadeGroup? _readyMade;

    private PlacementPayload(PlacementMode mode, WidgetPick? pick, List<WidgetInstance> widgets, List<string> roots, double widthDip, double heightDip, ReadyMadeGroup? readyMade = null)
    {
        _readyMade = readyMade;
        Mode = mode;
        NewPick = pick;
        _widgets = widgets;
        _roots = roots;
        _newWidthDip = widthDip;
        _newHeightDip = heightDip;
    }

    public PlacementMode Mode { get; }

    /// <summary>The kind a <see cref="PlacementMode.Create"/> payload makes; null otherwise.</summary>
    public WidgetId? NewKind => NewPick?.Kind;

    /// <summary>[S-16683] What a <see cref="PlacementMode.Create"/> payload makes: the kind, or its preset; null otherwise.</summary>
    public WidgetPick? NewPick { get; }

    /// <summary>[S-2471] The ready-made group a <see cref="PlacementMode.Create"/> payload places; null otherwise.</summary>
    public ReadyMadeGroup? ReadyMade => _readyMade;

    /// <summary>
    /// [S-77] The widget the pointer holds, for a drag handed to another display: its centre goes to
    /// the pointer and the rest keep their offsets. Null centres the whole block ([S-74]).
    /// </summary>
    public string? AnchorId { get; init; }

    /// <summary>
    /// [S-14916] The point of the snapshots' block the pointer held when it was picked up (fractions of the display their
    /// rects are on): the block moves by the pointer's travel from there, so it starts exactly where it stood and goes
    /// cell by cell (owner, 2026-11-21: "the dragging is smooth and does not transition visibly somewhere"). Null: the
    /// block is centred on the pointer (a paste, [S-74]) or the held widget is (<see cref="AnchorId"/>).
    /// </summary>
    public (double X, double Y)? HeldAt { get; private init; }

    /// <summary>The snapshots (empty for a new widget).</summary>
    public IReadOnlyList<WidgetInstance> Widgets => _widgets;

    /// <summary>
    /// [S-19340] The screen (DIPs) the snapshots' rects are fractions of: the made-on screen of the view they were taken
    /// from, the display's own for the widget gallery's cards. Landing on a view made on another, each keeps its size in
    /// DIPs of content and is fitted to that arrangement's grid (<see cref="Carry"/>). Null: carried as they are.
    /// </summary>
    public SizeDip? Basis { get; private init; }

    /// <summary>
    /// [S-13710] The names of the unplaced desktop icons this payload places (a drag off the icon gallery), in its order; empty for anything else. Placing one on a view copies no file: the hint names it
    /// (<see cref="PlacementHint.Verb"/>).
    /// </summary>
    public IReadOnlyList<string> IconNames { get; private init; } = [];

    /// <summary>The ids of the snapshots, in view order (empty for a new widget).</summary>
    public IReadOnlyList<string> RootIds => _roots;

    /// <summary>How many widgets the user picked: one for a new widget, otherwise the snapshots.</summary>
    public int Count => _readyMade is { } recipe ? recipe.Widgets.Count : NewKind is not null ? 1 : _roots.Count;

    /// <summary>[S-1065] How many widgets ([S-24774] icons are none) starting this session would create, for the gate before the ghost appears.</summary>
    public int Creates => Mode switch
    {
        PlacementMode.Create => _readyMade?.Widgets.Count ?? (NewKind is { } kind ? LicenseUsage.Counted([WidgetInstance.Create(kind, default).Config]) : Counted),
        PlacementMode.Copy => Counted,
        _ => 0,
    };

    private int Counted => LicenseUsage.Counted(_widgets.Select(static w => w.Config));

    /// <summary>
    /// What the only root is, for the hint ("Click to place Clock"); null for several. [S-16684] A preset's widget is named
    /// as its preset ("Click to place Wi-Fi").
    /// </summary>
    public WidgetPick? SinglePick => NewPick ?? (_roots.Count == 1 && Find(_roots[0]) is { } only ? WidgetPick.Of(only.Config) : null);

    /// <summary>Whether a widget is one of the originals this payload was taken from.</summary>
    public bool Holds(string? id) => id is not null && _widgets.Exists(w => string.Equals(w.Id, id, StringComparison.Ordinal));

    /// <summary>
    /// [S-2471] A ready-made group: every one of its widgets new, as one block at the boxes the recipe
    /// gives them, landing as loose widgets selected together ([S-2475]). One placement, one undo step.
    /// </summary>
    public static PlacementPayload ForReadyMade(ReadyMadeGroup recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        return new(PlacementMode.Create, null, [], [], 0, 0, readyMade: recipe);
    }

    /// <summary>[S-421] A new widget of <paramref name="pick"/> (a kind, or [S-16683] its preset) at its default size in pixels.</summary>
    public static PlacementPayload ForNew(WidgetPick pick, double widthDip, double heightDip)
        => new(PlacementMode.Create, pick, [], [], widthDip, heightDip);

    /// <summary>
    /// [S-1588] A snapshot of the picked widgets of one layout of a view, in its order, with their original ids.
    /// Null when none of the ids is in the view.
    /// </summary>
    public static PlacementPayload? FromView(Arrangement layout, IEnumerable<string> ids, PlacementMode mode, string? anchorId = null)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(ids);

        if (mode == PlacementMode.Create)
        {
            throw new ArgumentException("a payload taken from a view copies or moves; it does not create", nameof(mode));
        }

        // [S-21751] A fence takes its own icons with it: they are widgets of this view, and no listing makes them anew elsewhere.
        var picked = ids.ToList();
        var roots = SelectionRules.InView(layout, [.. picked, .. Desktop.DesktopFences.OwnIconsOf(layout, picked)]);
        if (roots.Count == 0)
        {
            return null;
        }

        var widgets = roots
            .Select(id => layout.Find(id)!)
            .Select(w =>
            {
                var snapshot = w.Clone();
                snapshot.Id = w.Id;
                return snapshot;
            })
            .ToList();

        // [S-21751] A fence's snapshot holds the snapshots of its own icons.
        Desktop.DesktopFences.Rekey([.. roots.Select((id, i) => (layout.Find(id)!.Config, widgets[i].Config))], moved: true);

        return new PlacementPayload(mode, null, widgets, roots, 0, 0)
        {
            AnchorId = anchorId is not null && roots.Contains(anchorId) ? anchorId : null,
            Basis = layout.Extent,
        };
    }

    /// <summary>
    /// [S-13705] [S-13710] Icons of Add icon's page placed as new item widgets: <paramref name="holder"/>'s widgets (one per icon,
    /// laid as one block), fresh ids on every landing as a copy's, named by <paramref name="names"/>. Null when it holds none.
    /// </summary>
    public static PlacementPayload? ForIcons(Arrangement holder, IReadOnlyList<string> names, (double X, double Y)? held = null)
    {
        ArgumentNullException.ThrowIfNull(holder);
        ArgumentNullException.ThrowIfNull(names);
        return FromView(holder, [.. holder.Widgets.Select(w => w.Id)], PlacementMode.Copy) is { } made
            ? new PlacementPayload(made.Mode, null, made._widgets, made._roots, 0, 0) { IconNames = names, Basis = made.Basis, HeldAt = held }
            : null;
    }

    /// <summary>
    /// [S-14916] Widgets picked up off the widget gallery (<paramref name="gallery"/>: its screen as a view of new widgets
    /// on their cells), <paramref name="ids"/> of them, held at (<paramref name="heldX"/>, <paramref name="heldY"/>): new
    /// widgets (fresh ids on every landing, one Add step, placed as "Place Clock"), laid as one block at the cells they
    /// stood on, which follows the pointer from where it held them. Null when none of the ids is on the screen.
    /// [S-19341] <paramref name="basis"/> is the screen the gallery's cards stand on (the display's own, at no view's zoom):
    /// on a view made on another screen they come out at their size in that view's layout, held where the pointer held them.
    /// </summary>
    public static PlacementPayload? ForGallery(Arrangement gallery, IEnumerable<string> ids, double heldX, double heldY, SizeDip? basis = null)
    {
        ArgumentNullException.ThrowIfNull(gallery);
        ArgumentNullException.ThrowIfNull(ids);
        return FromView(gallery, ids, PlacementMode.Copy) is { } made
            ? new PlacementPayload(PlacementMode.Create, null, made._widgets, made._roots, 0, 0) { HeldAt = (heldX, heldY), Basis = basis ?? gallery.Extent }
            : null;
    }

    /// <summary>
    /// [S-11807] [S-14912] The box a new widget of <paramref name="kind"/> (<paramref name="widthDip"/> × <paramref name="heightDip"/>
    /// DIPs at scale 1) takes on <paramref name="screen"/> at its corner: with <paramref name="sizes"/> its Natural at the
    /// display's content scale rounded up to whole cells and held to its sizing there; without, the DIPs as they are. What
    /// the ghost of a new widget draws, and what the widget gallery stands each card at.
    /// </summary>
    public static FracRect NewSize(WidgetPick kind, double widthDip, double heightDip, ScreenMetrics screen, PlacementSizes? sizes)
    {
        var rect = FracRect.FromDips(0, 0, widthDip, heightDip, screen);
        if (sizes is not { } grid || !screen.IsUsable)
        {
            return rect;
        }

        var cell = FracRect.FromDips(0, 0, widthDip * grid.Scale, heightDip * grid.Scale, screen);
        var (cols, rows) = GridGeometry.GridDims(screen);
        var (w, h) = (GridFit.Up(cell.W, cols), GridFit.Up(cell.H, rows));
        if (ModuleCatalog.TryGet(kind.Kind, out _) && SizeFit.Limits(SizeFit.Of(kind), screen, grid.Scale) is { } limits)
        {
            // [S-2446] Its sizing held on the display's whole cells, as it is painted.
            w = limits.Width.Range(w);
            h = limits.Height.Range(h);
        }

        return rect with { W = w, H = h };
    }

    /// <summary>
    /// [S-423]/[S-1585] What the ghost draws with the pointer at a point of a display. [S-11807] With
    /// <paramref name="sizes"/> a new widget comes in whole grid cells, as the desktop then shows it;
    /// [S-11809] a ready-made group is fitted to the display's sizes as one block on the grid.
    /// </summary>
    public IReadOnlyList<GhostOutline> Outlines(double xFrac, double yFrac, ScreenMetrics screen, PlacementSizes? sizes = null)
    {
        if (NewPick is { } kind)
        {
            // [S-16684] Its new config with it: the ghost names a preset as itself.
            var (rect, delta) = NewLayout(kind, xFrac, yFrac, screen, sizes);
            return [new GhostOutline(BlockGeometry.Land(rect, delta, screen), kind.Kind, kind.Preset is null ? null : kind.CreateConfig())];
        }

        if (_readyMade is { } recipe)
        {
            var (boxes, delta) = ReadyMadeLayout(recipe, xFrac, yFrac, screen, sizes);
            return [.. recipe.Widgets.Select((w, i) => w.Pick is { } pick
                ? new GhostOutline(BlockGeometry.Land(boxes[i], delta, screen), pick.Kind, pick.Preset is null ? null : pick.CreateConfig())
                : throw new InvalidOperationException($"'{recipe.Id}' names a widget this build does not have ('{w.Kind}')"))];
        }

        var (rects, at) = Layout(xFrac, yFrac, screen, sizes);
        return [.. _widgets.Select((w, i) => new GhostOutline(BlockGeometry.Land(rects[i], at, screen), w.Kind, w.Config))];
    }

    /// <summary>
    /// [S-422]/[S-1586] What landing with the pointer at a point of a display would do. Planned from
    /// the same layout as <see cref="Outlines"/>, so the widgets land exactly where the ghost was.
    /// A copy gets fresh ids every time, so one copy can be placed again and again.
    /// </summary>
    public PastePlan Plan(double xFrac, double yFrac, ScreenMetrics screen, PlacementSizes? sizes = null)
    {
        if (NewPick is { } kind)
        {
            var (rect, delta) = NewLayout(kind, xFrac, yFrac, screen, sizes);
            var widget = WidgetInstance.Create(kind, BlockGeometry.Land(rect, delta, screen));
            DevicePlaces.StartHere(widget.Config);
            return new PastePlan([widget], [widget.Id], []);
        }

        if (_readyMade is { } recipe)
        {
            // [S-2471] Built where the ghost was: each widget's rect is its box moved by the block's translation.
            var (boxes, delta) = ReadyMadeLayout(recipe, xFrac, yFrac, screen, sizes);
            if (ReadyMadeGroups.Build(recipe, screen) is not { } widgets)
            {
                return new PastePlan([], [], []);
            }

            for (var i = 0; i < widgets.Count; i++)
            {
                widgets[i].Rect = BlockGeometry.Land(boxes[i], delta, screen);
            }

            return new PastePlan(widgets, [.. widgets.Select(w => w.Id)], []);
        }

        var (carried, at) = Layout(xFrac, yFrac, screen, sizes);
        var move = Mode == PlacementMode.Move;

        var ids = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var w in _widgets)
        {
            ids[w.Id] = move ? w.Id : Guid.NewGuid().ToString("n");
        }

        var added = _widgets.Select((w, i) =>
        {
            var copy = w.Clone();
            copy.Id = ids[w.Id];
            copy.Rect = BlockGeometry.Land(carried[i], at, screen);
            return copy;
        }).ToList();
        Desktop.DesktopFences.Rekey([.. _widgets.Select((w, i) => (w.Config, added[i].Config))], move);

        return new PastePlan(added, [.. _roots.Select(r => ids[r])], move ? [.. _roots] : [])
        {
            CopiedFrom = move ? new Dictionary<string, string>(StringComparer.Ordinal) : ids.ToDictionary(pair => pair.Value, pair => pair.Key, StringComparer.Ordinal),
        };
    }

    /// <summary>
    /// The snapshots' rects on <paramref name="screen"/>'s layout (in their order) and the block's translation: the whole
    /// payload moves by that one translation. [S-19340] Taken from a layout of another screen, they are carried onto this
    /// one first (<see cref="Carry"/>), about the held point.
    /// </summary>
    private (IReadOnlyList<FracRect> Rects, BlockGeometry.Delta At) Layout(double xFrac, double yFrac, ScreenMetrics screen, PlacementSizes? sizes)
    {
        var rects = Carried(screen, sizes);
        // [S-14916] Held at a point: that point goes to the pointer, so the block moves by the pointer's travel alone.
        var anchor = HeldAt is { } point ? new FracRect(point.X, point.Y, 0, 0)
            : AnchorId is not null && _widgets.FindIndex(w => string.Equals(w.Id, AnchorId, StringComparison.Ordinal)) is var held and >= 0 ? rects[held] : BlockGeometry.Bounds(rects);
        return (rects, BlockGeometry.PlaceAt(rects, anchor, xFrac, yFrac, screen));
    }

    /// <summary>The last carry of the snapshots, for the layout and sizes it was made for: the ghost asks on every pointer move.</summary>
    private (ScreenMetrics Screen, PlacementSizes? Sizes, IReadOnlyList<FracRect> Rects)? _carried;

    /// <summary>[S-19340] The snapshots' rects on <paramref name="screen"/>'s layout: carried from <see cref="Basis"/> about the held point (or the block's corner).</summary>
    private IReadOnlyList<FracRect> Carried(ScreenMetrics screen, PlacementSizes? sizes)
    {
        if (!Differs(Basis, screen))
        {
            return [.. _widgets.Select(w => w.Rect)];
        }

        if (_carried is { } cached && cached.Screen == screen && cached.Sizes == sizes)
        {
            return cached.Rects;
        }

        var bounds = BlockGeometry.Bounds([.. _widgets.Select(w => w.Rect)]);
        var rects = Carry(_widgets, Basis, screen, HeldAt ?? (bounds.X, bounds.Y), sizes?.Scale ?? 1);
        _carried = (screen, sizes, rects);
        return rects;
    }

    /// <summary>
    /// [S-19340] Whether a layout of <paramref name="from"/> needs carrying onto <paramref name="to"/>'s: a known screen
    /// of another size (a layout of no known screen is carried as it is).
    /// </summary>
    private static bool Differs(SizeDip? from, ScreenMetrics to)
        => from is { } made && double.IsFinite(made.Width) && double.IsFinite(made.Height) && made.Width > 0 && made.Height > 0 && to.IsUsable
            && (Math.Abs(made.Width - to.Width) > Lattice.Epsilon || Math.Abs(made.Height - to.Height) > Lattice.Epsilon);

    /// <summary>
    /// [S-19340] Widgets taken from a layout of the screen <paramref name="from"/> (DIPs: their rects are fractions of it)
    /// put onto the layout of <paramref name="to"/>, by the sizing rule (content decides the size): each keeps its size
    /// in DIPs of content and its offset from <paramref name="pivot"/> (a fraction of the source layout, which stays
    /// where it is), then the boxes are fitted as one block on <paramref name="to"/>'s grid (<see cref="GridFit.Layout"/>:
    /// whole cells, each held to its kind's sizing there at <paramref name="scale"/>, the edges they shared still shared).
    /// Never the raw fractions, which would make a widget larger or smaller with the screen it came from. The same screen
    /// (or none known): the rects as they are.
    /// </summary>
    private static IReadOnlyList<FracRect> Carry(IReadOnlyList<WidgetInstance> widgets, SizeDip? from, ScreenMetrics to, (double X, double Y) pivot, double scale)
    {
        if (!Differs(from, to) || from is not { } made)
        {
            return [.. widgets.Select(w => w.Rect)];
        }

        var (kx, ky) = (made.Width / to.Width, made.Height / to.Height);
        var boxes = widgets.Select(w => new FracRect(
            pivot.X + ((w.Rect.X - pivot.X) * kx),
            pivot.Y + ((w.Rect.Y - pivot.Y) * ky),
            w.Rect.W * kx,
            w.Rect.H * ky)).ToList();
        var s = double.IsFinite(scale) && scale > 0 ? scale : 1;
        return GridFit.Layout(boxes, [.. widgets.Select(w => SizeFit.Limits(w, to, WidgetScale.For(w, s)))], to);
    }

    /// <summary>[S-2471] A ready-made group: its boxes on this display, the block's translation for the point.</summary>
    private (IReadOnlyList<FracRect> Boxes, BlockGeometry.Delta At) ReadyMadeLayout(ReadyMadeGroup recipe, double xFrac, double yFrac, ScreenMetrics screen, PlacementSizes? sizes)
    {
        var boxes = ReadyMadeBoxes(recipe, screen, sizes);
        return (boxes, BlockGeometry.PlaceAt(boxes, BlockGeometry.Bounds(boxes), xFrac, yFrac, screen));
    }

    /// <summary>The last layout of the ready-made group's boxes, for the display and sizes it was made for: the ghost asks on every pointer move.</summary>
    private (ScreenMetrics Screen, PlacementSizes Sizes, IReadOnlyList<FracRect> Boxes)? _laidBoxes;

    /// <summary>
    /// [S-2471] The recipe's boxes on <paramref name="screen"/>, from the group's corner. [S-11809] Fitted
    /// to the display's <paramref name="sizes"/> as one block (<see cref="GridFit.Layout"/>), never widget
    /// by widget: each box asks for its card's DIPs at the content scale plus the gap and is held to its
    /// sizing there (on the grid, [S-11808], in whole cells), every shared edge still shared, so the
    /// members meet as the recipe says at any scale, gap and display, and the desktop paints each where
    /// it landed. No sizes (a caller that knows none): the recipe's own boxes.
    /// </summary>
    private IReadOnlyList<FracRect> ReadyMadeBoxes(ReadyMadeGroup recipe, ScreenMetrics screen, PlacementSizes? sizes)
    {
        var boxes = recipe.Widgets.Select(w => ReadyMadeGroups.Rect(w.Box, screen)).ToList();
        if (sizes is not { } fit || !screen.IsUsable)
        {
            return boxes;
        }

        if (_laidBoxes is { } cached && cached.Screen == screen && cached.Sizes == fit)
        {
            return cached.Boxes;
        }

        var laid = ReadyMadeGroups.Laid(recipe, screen, fit);
        _laidBoxes = (screen, fit, laid);
        return laid;
    }

    /// <summary>
    /// [S-11] A new widget: its default size on this display, centred on the point. [S-11807] With
    /// <paramref name="sizes"/> its Natural rounded up to whole cells and held to its sizing there.
    /// </summary>
    private (FracRect Rect, BlockGeometry.Delta At) NewLayout(WidgetPick kind, double xFrac, double yFrac, ScreenMetrics screen, PlacementSizes? sizes)
    {
        var rect = NewSize(kind, _newWidthDip, _newHeightDip, screen, sizes);
        return (rect, BlockGeometry.PlaceAt([rect], rect, xFrac, yFrac, screen));
    }

    private WidgetInstance? Find(string? id)
        => id is null ? null : _widgets.Find(w => string.Equals(w.Id, id, StringComparison.Ordinal));
}
