using Themia.App.Interop;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.App.Services;

/// <summary>
/// [S-1587] The placement session: one or many widgets following the pointer across every display
/// until a click drops them. Everything that produces or moves widgets goes through it — Add widget,
/// paste, Duplicate, Move — so none of them drops a widget at a spot the user did not point at.
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>What is being placed, while the user is choosing where it goes; otherwise null.</summary>
    public PlacementPayload? Placing { get; private set; }

    /// <summary>Raised when placement starts, ends or is cancelled.</summary>
    public event Action? PlacementChanged;

    /// <summary>[S-16408] A placement landed (what was placed, the surface it landed on), after its widgets are selected.</summary>
    public event Action<PlacementPayload, DesktopWindow>? Placed;

    /// <summary>[S-1594] Escape while placing, wherever the keyboard is. Created on the first placement, disposed with the host.</summary>
    private PlacementKeyWatcher? _placementKeys;

    /// <summary>[S-421] Start placing a new widget of <paramref name="kind"/> (a kind, or [S-16683] its preset) at its default size.</summary>
    public void BeginPlacement(WidgetPick kind)
    {
        var natural = SizeFit.Of(kind).Natural;
        BeginPlacement(PlacementPayload.ForNew(kind, natural.Width, natural.Height));
    }

    /// <summary>
    /// [S-421]/[S-1587] Start placing. Nothing is added, removed or moved yet: a ghost of the payload
    /// follows the pointer across every display and the change happens only once the user clicks.
    /// <para>
    /// The widget's page is deliberately not opened. Adding a widget and configuring it
    /// are two decisions, and a menu appearing over the very spot the user was about to click is
    /// the fastest way to lose the first one.
    /// </para>
    /// </summary>
    public void BeginPlacement(PlacementPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        // [S-1065] Refused before the ghost appears, not after the user has aimed it.
        if (!AllowCreate(payload.Creates))
        {
            return;
        }

        SetEditMode(true);
        StopPainting();
        Select(null);
        Placing = payload;
        PlacementKeys()?.Arm();
        PlacementChanged?.Invoke();
        Log.Info(Scope, $"placing: {payload.Mode} of {payload.Count} widget(s)");
    }

    /// <summary>
    /// Abandon placement without changing anything — a cut stays on the clipboard, a moved widget
    /// stays where it was ([S-1590]). Safe to call when nothing is being placed.
    /// </summary>
    public void CancelPlacement()
    {
        if (Placing is null)
        {
            return;
        }

        Placing = null;
        _placementKeys?.Disarm();
        PlacementChanged?.Invoke();
    }

    /// <summary>
    /// [S-422]/[S-1586] Land the payload on the display it was dropped on, in that display's view, as
    /// its ghost showed it with the pointer at (<paramref name="xFrac"/>, <paramref name="yFrac"/>).
    /// Returns whether anything landed.
    /// </summary>
    public bool CompletePlacement(DesktopWindow surface, double xFrac, double yFrac)
    {
        ArgumentNullException.ThrowIfNull(surface);

        if (Placing is not { } payload)
        {
            return false;
        }

        var plan = payload.Plan(xFrac, yFrac, surface.Metrics, surface.SizesNow);

        // Placement ends before the mutation lands, so the relayout it triggers already sees the
        // surface back in its ordinary edit state rather than drawing a ghost over the new cards.
        Placing = null;
        _placementKeys?.Disarm();
        PlacementChanged?.Invoke();

        if (!Land(plan, surface, UndoActions.ForPlacement(payload.Mode)))
        {
            return false;
        }

        Clipboard.OnPlaced(payload);
        Log.Info(Scope, $"placed: {payload.Mode} of {payload.Count} widget(s) on {surface.Monitor.GdiName}");
        Placed?.Invoke(payload, surface);
        return true;
    }

    /// <summary>[S-24141] Enter while a placement waits for its click: it lands where its ghost stands, on whichever display that is.</summary>
    public bool LandAimed() => _windows.Find(w => w.Aimed)?.LandAimed() == true;

    /// <summary>
    /// Apply a plan to the view <paramref name="target"/> shows in one mutation, on the layout it edits, and select what
    /// landed. Shared by a placement click and a drag handed to another display ([S-1591]), so both land by exactly the same
    /// rules. [S-25040] With a <paramref name="held"/> widget and where the pointer let it go (fractions of the display), the icons a
    /// drag brought land in the fence there, as those of a drag on one view do.
    /// </summary>
    public bool Land(PastePlan plan, DesktopWindow target, UndoAction undo = UndoAction.Move, string? held = null, (double X, double Y)? pointer = null)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(target);
        var viewId = target.CurrentViewId;

        // [S-1065] Checked again on landing: a paste on another display may have used the room, and
        // a move whose originals were deleted meanwhile adds them back. All or nothing.
        if (!AllowPaste(plan))
        {
            return false;
        }

        Mutate(
            state =>
            {
                Place(state, plan, viewId, target);
                if (held is not null && target.Metrics is { IsUsable: true } screen && state.FindView(viewId) is { } view
                    && EditArrangement(view, target.Surface) is { } layout && layout.Widgets.Any(w => w.Config is IHoldsDesktopItems))
                {
                    // ignore: how many
                    _ = Themia.Core.Desktop.DesktopFences.Land(layout, plan.Roots, held, screen, DeskIconSize(view, screen), ClosedFences(Themia.Core.Desktop.FenceIndex.Of(layout), plan.Roots), pointer, target.TabUnder(pointer));
                }
            },
            undo: undo);

        var landedIn = State.FindView(viewId)?.Id ?? State.ActiveView().Id;
        SelectMany(landedIn, plan.Roots);
        return true;
    }

    /// <summary>
    /// [S-21767] "Show as desktop icon" on a list's drive or device: an icon that stands for it at the first free place of the
    /// view <paramref name="target"/> shows, one undo step; where nothing is free, in the corner over what is there.
    /// </summary>
    public bool ShowThing(DeskThing thing, DesktopWindow target)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return PlaceIcons([new Themia.Core.Desktop.IconOffer(string.Empty, thing.Name, Themia.Core.Desktop.IconGroup.Own) { Thing = thing }], target).Count > 0;
    }

    /// <summary>
    /// [S-23460] Own icons placed at the next free places of the view <paramref name="target"/> shows, one undo step; where
    /// nothing is free, in the corner over what is there. Returns the new widgets' ids; none when none was placed.
    /// </summary>
    public IReadOnlyList<string> PlaceIcons(IReadOnlyList<Themia.Core.Desktop.IconOffer> icons, DesktopWindow target)
    {
        ArgumentNullException.ThrowIfNull(icons);
        ArgumentNullException.ThrowIfNull(target);
        if (ItemKind is not { } kind || !target.Surface.Writable || State.FindView(target.CurrentViewId) is not { } view)
        {
            Log.Debug(Scope, "no desktop icon put: the display has not settled");
            return [];
        }

        var screen = target.Metrics;
        var size = DeskIconSize(view, screen);
        var taken = DesktopGrid.Occupied(ShownArrangement(view, target.Surface));
        var made = new List<WidgetInstance>(icons.Count);
        foreach (var icon in icons)
        {
            var rect = DesktopGrid.Arrive(taken, size, null, null, screen, IconCells.Of(view.IconLaw, screen)) ?? new FracRect(0, 0, size.W, size.H);
            taken.Add(rect);
            made.Add(NewIconWidget(kind.Id, icon, rect));
        }

        string[] ids = [.. made.Select(w => w.Id)];
        var plan = new PastePlan(made, ids, []);
        if (ids.Length == 0 || !AllowPaste(plan))
        {
            return [];
        }

        Mutate(state => Place(state, plan, view.Id, target), undo: UndoAction.Add);
        return ids;
    }

    /// <summary>[S-1586] A plan landed on the view a display shows; [S-24804] an icon among it is seen there.</summary>
    private void Place(AppState state, PastePlan plan, string viewId, DesktopWindow target)
    {
        state.ApplyPlacement(plan, viewId, view => EditArrangement(view, target.Surface));
        ShowHiddenView(viewId);
        DesktopViews.ShowFor(state, target.Monitor.Id, plan.Added.Select(w => w.Config));
    }

    private PlacementKeyWatcher? PlacementKeys()
    {
        if (_placementKeys is null && !_disposed)
        {
            try
            {
                _placementKeys = new PlacementKeyWatcher(_dispatcher, CancelPlacement);
            }
            catch (Exception ex)
            {
                Log.Error(Scope, "could not start watching for Escape; a placement cancels by a right-click, or Escape on a surface that has the keyboard", ex);
            }
        }

        return _placementKeys;
    }

    private void StopPlacementKeys()
    {
        _placementKeys?.Dispose();
        _placementKeys = null;
    }
}
