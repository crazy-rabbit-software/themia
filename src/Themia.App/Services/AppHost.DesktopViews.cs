using Themia.App.Services.Files;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Sdk;

namespace Themia.App.Services;

/// <summary>
/// [S-24803] [S-24950]..[S-24957] The desktop icons of each view and display, carried out. The rules are Core's (<see cref="DesktopViews"/>,
/// <see cref="DesktopHomes"/>).
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>[S-24950] Which view has each desktop item, as the last change left it; null while nothing is known (another profile).</summary>
    private DesktopHomes? _homes;

    /// <summary>[S-24957] The layout is one of before an icon had one view, and is not brought over yet (<see cref="BringIconsHome"/>).</summary>
    private bool _iconsDoubled;

    /// <summary>[S-24956] The places of files gone a moment ago.</summary>
    private readonly DesktopReturns _returns = new();

    /// <summary>The displays Themia is on, the main one first.</summary>
    private List<string> DeskDisplays => [.. _windows.Where(w => w.IsAlive).OrderByDescending(w => w.Monitor.IsPrimary).Select(w => w.Monitor.Id)];

    /// <summary>[S-24952] The view new desktop items appear in now.</summary>
    private ViewState ArrivalView(AppState state) => DesktopViews.ForArrivals(state, DeskDisplays);

    /// <summary>[S-24950] The state's icons as they are now, for the next change to be compared with.</summary>
    private void NoteHomes(AppState state) => _homes = DesktopHomes.Of(state);

    /// <summary>[S-24951] Inside every change, first of what follows it: an icon that joined a view leaves the one it was on.</summary>
    private void OneViewPerIcon(AppState state)
    {
        // [S-25078] A fence that is no longer on every view goes from the others first, with its icons there.
        EveryView.LetGo(state, _everyView);
        if (!_iconsDoubled && DesktopHomes.Follow(state, _homes, ArrivalView(state).Id) is var left and > 0)
        {
            Log.Info(Scope, $"{left} desktop icon(s) left a view for the one they are on now");
        }

        _everyView = EveryView.Agree(state, _everyView);
    }

    /// <summary>
    /// [S-24957] A layout of before an icon had one view, brought over once, as soon as the displays and the desktop are known: the layout
    /// kept first as one of the backups ([S-24985]), then each icon to its one view. Not an undo step. A copy that
    /// cannot be written leaves the layout as it is until the desktop is read again. Cut short anywhere, the next start finds either the old layout,
    /// and does it again, or the new one.
    /// </summary>
    private void BringIconsHome()
    {
        if (!_iconsDoubled)
        {
            return;
        }

        if (_store.Backups.Keep(State, BackupReason.Upgrade, out var kept) is { } problem)
        {
            Log.Error(Scope, $"the desktop icons stay on every view for now: the layout could not be kept ({problem})");
            return;
        }

        Log.Info(Scope, $"each desktop icon goes to one view; the layout of before is {Path.GetFileName(kept?.Path) ?? "not kept, nothing is stored here"}");

        _iconsDoubled = false;
        _homes = null;
        if (!Mutate(static _ => { }, undo: null))
        {
            _iconsDoubled = true;
            return;
        }

        Notices.Show(new Notice(NoticeKind.Info, Str.Desktop_OneView_Title.Text()) { Message = Str.Desktop_OneView_Body.Text(), Key = "one-view" });
    }

    /// <summary>
    /// [S-24958] The icons of <paramref name="keys"/> to the view <paramref name="viewId"/>, in one undo step, with a notice that
    /// takes it back: where the view is on no display they are out of sight now.
    /// </summary>
    internal void MoveToView(string viewId, IReadOnlyCollection<string> keys)
    {
        // [S-24960] Into a fence there that collects it, each may go; one that would be free there may not where a fence takes it back.
        if (State.FindView(viewId) is not { } there)
        {
            return;
        }

        var fences = FencesOf(there.Arrangement);
        if (TakenBack(there.Arrangement, keys.Where(key => DesktopFences.TakesBack(fences, [], [key], HostDesktopItems.Instance.Find) is null)) is { } refused)
        {
            SayTakenBack(refused);
            return;
        }

        // [S-24969] What is put on a view is seen there.
        ShowHiddenView(viewId);
        var moved = 0;
        Mutate(
            state =>
            {
                if (state.FindView(viewId) is not { } to)
                {
                    return;
                }

                moved = DesktopViews.MoveTo(state, to, keys, DeskScreenOf(to.Arrangement));

                // [S-24804] Seen where they went: only when no display shows that view's icons.
                var shown = _windows.Where(w => w.IsAlive && w.CurrentViewId == viewId).Select(w => w.Monitor.Id).ToList();
                if (moved > 0 && !shown.Exists(id => DesktopViews.IconsOn(state, id)))
                {
                    shown.ForEach(id => DesktopViews.ShowIcons(state, id, on: true));
                }
            },
            undo: UndoAction.Move);
        if (moved > 0 && State.FindView(viewId) is { } view)
        {
            OfferUndo(Str.Desktop_MovedToView.Format(("view", view.Name)));
        }
    }

    /// <summary>The primary display's metrics (else the first live display's): where a view no display shows is laid out.</summary>
    private ScreenMetrics DeskPrimaryScreen
        => (_windows.FirstOrDefault(w => w.IsAlive && w.Monitor.IsPrimary) ?? _windows.FirstOrDefault(w => w.IsAlive))?.Metrics ?? default;

    /// <summary>
    /// [S-19605] The metrics <paramref name="layout"/> is laid out on (<see cref="ArrangementMetricsOf"/>): the display's that shows
    /// it, else the screen it was made on, so what is written there stays on its own lines.
    /// </summary>
    private ScreenMetrics DeskScreenOf(Arrangement layout) => ArrangementMetricsOf(layout).Screen;

    /// <summary>[S-24803] Show the desktop's icons on a display, or none of them (its card's switch, the desktop's View menu).</summary>
    public void ShowDesktopIcons(string displayId, bool on)
    {
        Mutate(state => DesktopViews.ShowIcons(state, displayId, on));
        SettingsOutdated?.Invoke();
    }
}
