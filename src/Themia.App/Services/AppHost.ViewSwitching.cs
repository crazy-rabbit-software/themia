using Themia.App.Interop;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk.WinUI;

namespace Themia.App.Services;

/// <summary>
/// [S-904] [S-25035]..[S-25040] Another view by key, wheel, swipe, or by holding what is dragged at a display's side edge. Which key,
/// how far a swipe and where an edge is are Core's (<see cref="ViewKeys"/>, <see cref="ViewSwipe"/>, <see cref="ViewEdge"/>); the switch
/// is the view bar's own.
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>[S-25040] The view each display showed before the gesture held now took it to another.</summary>
    private readonly Dictionary<string, string> _turned = new(StringComparer.Ordinal);

    /// <summary>[S-25039] The edge what is held is at: its display and side.</summary>
    private (DesktopWindow Surface, int Side)? _edge;

    /// <summary>What is held was away from every edge: a widget picked up at one does not switch before it was off it.</summary>
    private bool _edgeArmed;

    private HeldTimer? _edgeWait;
    private DesktopWindow? _edgeSource;

    /// <summary>[S-25035] A view key on <paramref name="surface"/>, which has the keyboard, and keeps it. False where there is no such view.</summary>
    internal bool SwitchByKey(DesktopWindow surface, ViewKey key)
    {
        var viewId = key.Number > 0 ? ViewOps.ForShortcut(State.Views, key.Number) : ViewBarRules.StepOn(State, surface.Monitor.Id, key.Step);
        if (viewId is null)
        {
            return false;
        }

        TurnDisplay(surface, viewId, from: null);

        // The icon or widget that had the keys may have gone with its view.
        if (!EditMode && !ReferenceEquals(KeyboardSurface, surface))
        {
            DesktopTakeKeys(surface);
        }

        surface.KeepFocus();
        return true;
    }

    /// <summary>[S-25036] [S-25037] The wheel or a swipe at <paramref name="from"/> (the surface's DIPs): <paramref name="steps"/> views on.</summary>
    internal void SwitchBySteps(DesktopWindow surface, int steps, Windows.Foundation.Point from)
    {
        if (steps != 0 && ViewBarRules.StepOn(State, surface.Monitor.Id, steps) is { } viewId)
        {
            TurnDisplay(surface, viewId, from);
        }
    }

    private void TurnDisplay(DesktopWindow surface, string viewId, Windows.Foundation.Point? from)
    {
        var held = _windows.Where(w => w.Moves).ToList();
        if (held.Count > 0)
        {
            _ = _turned.TryAdd(surface.Monitor.Id, surface.CurrentViewId); // ignore: the first is the one to go back to
        }

        surface.SwitchFrom(from, viewId);

        // [S-25040] The pointer did not move, what is under it did.
        held.ForEach(w => w.HoldAgain());
    }

    /// <summary>
    /// [S-25039] A step of the move <paramref name="source"/> holds, its pointer at <paramref name="at"/> on the screen: at a side edge
    /// that is no way to another display a wait begins, and at its end the display under the pointer shows its next view.
    /// </summary>
    internal void HoldAtEdge(DesktopWindow source, Win32.Point at)
    {
        _edgeSource = source;
        var surface = SurfaceAt(at.X, at.Y);
        var side = surface is null || State.Views.Count < 2 ? 0
            : ViewEdge.Side(surface.Monitor.Info.Bounds, surface.Monitor.Info.WorkArea, _windows.Select(w => w.Monitor).Concat(_displays).Select(d => d.Info.Bounds), at.X, at.Y, surface.BandScale);
        if (side == 0)
        {
            _edgeArmed = true;
            _edge = null;
            _edgeWait?.Stop();
            return;
        }

        if (!_edgeArmed || _edge == (surface!, side))
        {
            return;
        }

        _edge = (surface!, side);
        (_edgeWait ??= new HeldTimer(_dispatcher, OnEdgeWaited)).Start(EdgeTime(ViewEdge.First));
    }

    private void OnEdgeWaited()
    {
        if (_edge is not { Surface: { IsAlive: true } surface } edge || _edgeSource is not { HoldsWidgets: true } source)
        {
            EndEdgeHold();
            return;
        }

        if (ViewBarRules.StepOn(State, surface.Monitor.Id, edge.Side) is not { } viewId)
        {
            return;
        }

        TurnDisplay(surface, viewId, from: null);
        if (_edge == edge && source.HoldsWidgets)
        {
            _edgeWait!.Start(EdgeTime(ViewEdge.Next));
        }
    }

    /// <summary>How long a wait at the edge takes.</summary>
    private static TimeSpan EdgeTime(TimeSpan time)
#if DEBUG
        => EdgeStillForCheck ? TimeSpan.FromHours(1) : time;
#else
        => time;
#endif

#if DEBUG
    /// <summary>Debug checks only: a wait ends by <see cref="EdgeWaitedForCheck"/> alone, so a busy PC turns no view more than asked.</summary>
    internal static bool EdgeStillForCheck { get; set; }

    /// <summary>Debug checks only: the wait at the edge is over. False when there was none.</summary>
    internal bool EdgeWaitedForCheck()
    {
        if (_edgeWait is not { IsRunning: true } wait)
        {
            return false;
        }

        wait.Stop();
        OnEdgeWaited();
        return true;
    }
#endif

    /// <summary>[S-25039] Nothing is held any more: no wait, and nothing to go back to ([S-25040]: whoever goes back took it before, <see cref="TakeTurned"/>).</summary>
    internal void EndEdgeHold()
    {
        _edgeWait?.Stop();
        (_edge, _edgeSource, _edgeArmed) = (null, null, false);
        _turned.Clear();
    }

    /// <summary>[S-25040] The views the displays showed before the gesture that ends now took them to others; asked once.</summary>
    internal IReadOnlyList<KeyValuePair<string, string>> TakeTurned()
    {
        List<KeyValuePair<string, string>> turned = [.. _turned];
        _turned.Clear();
        return turned;
    }

    /// <summary>[S-25040] The gesture was given up: its displays show what they showed before it.</summary>
    internal void TurnBack(IReadOnlyList<KeyValuePair<string, string>> turned)
    {
        foreach (var (display, viewId) in turned)
        {
            if (State.FindView(viewId) is not null && _windows.Find(w => w.IsAlive && w.Monitor.Id == display) is { } surface && surface.CurrentViewId != viewId)
            {
                surface.SwitchFrom(null, viewId);
            }
        }

        if (turned.Count > 0)
        {
            Log.Debug(Scope, $"a drag given up: {turned.Count} display(s) back on their view");
        }
    }
}
