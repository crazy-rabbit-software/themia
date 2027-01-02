using Themia.App.Shell;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.WinUI;

namespace Themia.App.Services;

/// <summary>
/// [S-25050]..[S-25065] The tabs of a fence's frame, the host's side: what a title bar, a menu, a key or a drag asks of them, carried out on the
/// state by Core's rules (<see cref="DesktopFences"/>), each one change and one undo step. Showing another tab is a look: no step.
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>[S-25058] How long something is held over a tab before it is shown: long enough to pass over it.</summary>
    private static readonly TimeSpan TabOpens = TimeSpan.FromMilliseconds(600);

    private HeldTimer? _tabOpening;
    private string? _heldOverTab;

    /// <inheritdoc />
    public void ShowTab(string tabId)
    {
        if (DesktopFences.Find(State, tabId) is { Fence.Shown: false } at)
        {
            // ignore: false where it is shown already
            Mutate(state => { _ = DesktopFences.ShowTab(at.Layout, tabId); }, undo: null);
        }
    }

    /// <summary>[S-25060] The tab beside the shown one of the fence <paramref name="fenceId"/> (or of the one that holds the icon of that id). False where it has one alone.</summary>
    internal bool StepTab(string? fenceId, bool back)
    {
        if (FenceIdOf(fenceId) is not { } id || DesktopFences.Find(State, id) is not { } at)
        {
            return false;
        }

        var tabs = FenceTabs.Of((IHoldsDesktopItems)at.Fence.Widget.Config);
        if (tabs.Count < 2)
        {
            return false;
        }

        var next = tabs[(tabs.ToList().IndexOf((IHoldsDesktopItems)at.Fence.Widget.Config) + (back ? tabs.Count - 1 : 1)) % tabs.Count];
        ShowTab(FenceTabs.Key(at.Fence.Widget.Id, next.TabId));
        return true;
    }

    /// <inheritdoc />
    public void HoldOverTab(string? tabId)
    {
        if (string.Equals(tabId, _heldOverTab, StringComparison.Ordinal))
        {
            return;
        }

        _heldOverTab = tabId;
        _tabOpening?.Stop();
        if (tabId is not null)
        {
            (_tabOpening ??= new HeldTimer(_dispatcher, () =>
            {
                // A rolled-up frame takes what is dropped on its tab; it opens for nobody's drag.
                if (_heldOverTab is { } held && DesktopFences.Find(State, held) is { } at && !RollUps.IsUp(at.Fence.Widget.Config))
                {
                    ShowTab(held);
                    _windows.Where(w => w.IsAlive).ToList().ForEach(w => w.TabOpened());
                }
            })).Start(TabOpens);
        }
    }

    /// <inheritdoc />
    public void AddTab(string fenceId)
    {
        if (FenceKind is not { } kind || DesktopFences.Find(State, fenceId) is not { } at || !AllowCreate(1))
        {
            return;
        }

        var id = at.Fence.Widget.Id;
        // ignore: false where the fence went meanwhile
        Mutate(state => { _ = kind.CreateDefault() is IHoldsDesktopItems made && DesktopFences.AddTab(at.Layout, id, made); }, undo: UndoAction.Add);
    }

    /// <inheritdoc />
    public void MoveTab(string tabId, int to)
    {
        if (DesktopFences.Find(State, tabId) is { } at)
        {
            Mutate(state => { _ = DesktopFences.MoveTab(at.Layout, tabId, to); }, undo: UndoAction.Change); // ignore: false where it stands there already
        }
    }

    /// <inheritdoc />
    public void SeparateTab(string tabId) => SeparateTab(tabId, null, null);

    /// <summary>[S-25055] The tab is a fence on its own, at <paramref name="box"/> of what <paramref name="on"/> shows; none given: beside its frame.</summary>
    internal void SeparateTab(string tabId, FracRect? box, DesktopWindow? on)
    {
        if (DesktopFences.Find(State, tabId) is not { } at)
        {
            return;
        }

        string? made = null;
        Mutate(
            _ =>
            {
                if ((on is null ? FenceLayout(at.Layout.View) : EditArrangement(at.Layout.View, on.Surface)) is { } layout && layout.Find(at.Fence.Widget.Id) is { } frame)
                {
                    made = DesktopFences.Separate(layout, tabId, box ?? DesktopFences.Beside(layout, frame, on?.Metrics ?? DeskScreenOf(layout)))?.Id;
                }
            },
            undo: UndoAction.Change);
        if (made is not null && EditMode)
        {
            Select(made);
        }
    }

    /// <inheritdoc />
    public void RemoveTab(string tabId)
    {
        if (DesktopFences.Find(State, tabId) is not { } at)
        {
            return;
        }

        var (view, count) = (at.Layout.View, at.Fence.Fence.Items.Count);
        Mutate(
            _ =>
            {
                if (DesktopFences.PutBackTab(view, tabId, DeskScreenOf(view.Arrangement), DeskCellOf(view)) is var left and > 0)
                {
                    Log.Info(Scope, $"{left} icon(s) of a removed tab found no free spot and stay where it kept them");
                }
            },
            undo: UndoAction.Delete);
        OfferUndo(count > 0 ? Str.Desktop_Fence_Removed.Plural(count) : Str.Shell_Undo_DeletedWidgets.Plural(1));
    }

    /// <summary>
    /// [S-25052] The fences <paramref name="ids"/> of what <paramref name="surface"/> shows join the frame <paramref name="into"/>, before its tab at
    /// <paramref name="gap"/>; <paramref name="show"/>: the first that joins is shown. The frame is selected then.
    /// </summary>
    internal void CombineFences(DesktopWindow surface, string into, IReadOnlyList<string> ids, int gap, bool show)
    {
        var view = State.ViewForMonitor(surface.Monitor.Id);
        var joined = 0;
        Mutate(
            state => joined = EditArrangement(view, surface.Surface) is { } layout ? DesktopFences.Combine(state, layout, into, ids, show, gap) : 0,
            undo: UndoAction.Change);
        if (joined > 0)
        {
            Select(into);
            Log.Info(Scope, $"{joined} fence(s) joined another as tabs");
        }
    }

    /// <summary>[S-25052] The tab <paramref name="tabId"/>, dragged out of its frame onto another's title bar, stands there before the tab at <paramref name="gap"/>.</summary>
    internal void MoveTabInto(DesktopWindow surface, string tabId, string into, int gap)
    {
        var view = State.ViewForMonitor(surface.Monitor.Id);
        Mutate(
            state =>
            {
                if (EditArrangement(view, surface.Surface) is { } layout && layout.Find(into) is { } to && DesktopFences.Separate(layout, tabId, to.Rect) is { } single)
                {
                    _ = DesktopFences.Combine(state, layout, into, [single.Id], show: true, gap); // ignore: how many
                }
            },
            undo: UndoAction.Change);
        Select(into);
    }

    /// <summary>[S-25052] The fences among edit mode's selection, as <paramref name="surface"/> shows them, in the view's order.</summary>
    internal IReadOnlyList<string> SelectedFences(DesktopWindow surface)
        => [.. surface.Layout.Widgets.Where(w => w.Config is IHoldsDesktopItems && Selection.Contains(w.Id)).Select(w => w.Id)];

    /// <summary>[S-25052] "Combine as tabs" on the menu of <paramref name="opened"/>: the other selected fences join it, or the first of them where it is none.</summary>
    internal void CombineSelected(DesktopWindow surface, WidgetInstance opened)
    {
        var fences = SelectedFences(surface);
        if (fences.Count > 1)
        {
            CombineFences(surface, fences.Contains(opened.Id) ? opened.Id : fences[0], fences, int.MaxValue, show: false);
        }
    }
}
