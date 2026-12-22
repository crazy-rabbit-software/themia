using Microsoft.UI.Dispatching;
using Themia.App.Interop;
using Themia.App.Shell;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;

namespace Themia.App.Services;

/// <summary>[S-15662] What a gesture lands for one widget: its rect, its config (null: as it stands).</summary>
internal readonly record struct Landing(string Id, FracRect? Rect = null, WidgetConfig? Config = null);

/// <summary>
/// Mutations — the single write path — and the commands built on it: edit mode, views, import,
/// and opening the settings menu for a second start ([S-66]).
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>
    /// Apply a change and persist it. Every mutation goes through here.
    /// <para>
    /// [S-884] And so does the undo history: the change is committed to it, which records a step
    /// named <paramref name="undo"/> when the arrangement of the desktop changed and nothing otherwise.
    /// [S-5520] A null <paramref name="undo"/> is a change the system made, not the user (the desktop's
    /// files changed): adopted without a step. [S-5597] <paramref name="effect"/>: what the step did outside the
    /// state (a desktop delete's files), carried by it.
    /// </para>
    /// <para>
    /// [S-889] A change that throws is taken back whole by the writer (no step, nothing saved): see <see cref="TakenBack"/>.
    /// Returns false then.
    /// </para>
    /// <para>
    /// [S-19604] A preview a geometry write saved (<see cref="EditLayout"/>) is the view's layout from this change on, its
    /// adoption and the edit one step; taken back with a change that throws. Every preview is derived again after the change
    /// (<see cref="RefreshPreviews"/>). In a Debug build a change that moved a preview's boxes without saving it is a bug of
    /// its path (<paramref name="path"/>): it is taken back and logged.
    /// </para>
    /// </summary>
    public bool Mutate(Action<AppState> change, bool relayout = true, UndoAction? undo = UndoAction.Change, IUndoEffect? effect = null, [System.Runtime.CompilerServices.CallerMemberName] string path = "")
    {
        ArgumentNullException.ThrowIfNull(change);

        // [S-15666] What the change asks of the fences is looked up afresh; what was looked up before it is forgotten after.
        _writing++;
        var written = false;
        var marks = PreviewMarks();
        try
        {
            written = _writer.Write(
                state =>
                {
                    change(state);

                    // [S-19604] Debug: a preview moved and not saved is a write that skipped EditLayout.
                    GuardPreviews(marks, path);

                    // [S-15668] The change may show another view on a display: every surface's metrics are made again.
                    ForgetMetrics();

                    // [S-13022] [S-13023] Fences that show by a rule show it after every change, in the same step.
                    CollectFences(state);
                },
                undo,
                effect,
                SettleChange);
        }
        finally
        {
            _writing--;
            ForgetFences();
            if (_writing == 0)
            {
                _previews.Settle(written);
            }
        }

        if (!written)
        {
            TakenBack();
            return false;
        }

        CheckLayouts();

        // [S-19603] Every preview follows the layout it is made from as that stands now.
        RefreshPreviews();

        // [S-1583] A deleted or moved widget leaves the selection with the change that removed it.
        ChangeSelection(Selection.Prune(State));

        // [S-15660] The surfaces draw what the writes changed since they last drew (a change that asked for no relayout
        // waits in the writer for the next).
        if (relayout)
        {
            StateChanged?.Invoke(_writer.TakeChange());
        }

        return true;
    }

    /// <summary>
    /// [S-15662] The one way a gesture lands: the widgets of <paramref name="landings"/> take their rects and configs inside one
    /// change (<see cref="Mutate"/>, one undo step named <paramref name="undo"/>: a whole drag, a resize, a run of held arrows,
    /// [S-1972]), and the desktop icons among them land in a fence or out of one by where the held one lands ([S-13041], [S-16461],
    /// <see cref="DesktopFences.Land"/>) on <paramref name="surface"/>'s view; the surfaces draw what changed ([S-15660]: the
    /// moved cards laid again, a config applied again only where it changed). A card shows its gesture in its live rect alone
    /// until here; nothing writes the state outside this. A null <paramref name="surface"/> (a widget's page): the widgets
    /// wherever they are, no fence landing. [S-16461] <paramref name="held"/> is the widget the pointer held: its landing
    /// decides for every icon of the gesture whether they land in a fence (none: the first icon in reading order, the keys');
    /// [S-20461] <paramref name="pointer"/> is where the pointer let it go, a fraction of the display.
    /// </summary>
    internal bool Land(DesktopWindow? surface, IReadOnlyList<Landing> landings, UndoAction undo, string? held = null, (double X, double Y)? pointer = null)
    {
        ArgumentNullException.ThrowIfNull(landings);
        var viewId = surface?.CurrentViewId;
        var metrics = surface?.Metrics;
        return Mutate(
            state =>
            {
                var view = viewId is null ? null : state.FindView(viewId);
                // [S-19604] On the layout the surface shows (a preview saved by this landing). A widget's page has no
                // surface: its widget on every layout its view's displays show, else on the view's first saved layout.
                var layout = view is null || surface is null ? null : EditLayout(view, surface.Surface);
                if (surface is not null && layout is null)
                {
                    return;
                }

                foreach (var landing in landings)
                {
                    if ((layout is not null ? layout.Find(landing.Id) : PageLayout(landing.Id)?.Find(landing.Id)) is not { } widget)
                    {
                        continue;
                    }

                    // [S-13012] A rolled-up fence keeps its open height: the gesture moved or widened its title rows.
                    if (landing.Rect is { } rect)
                    {
                        widget.Rect = FenceCells.Landed(widget, rect);
                    }

                    if (landing.Config is { } config)
                    {
                        widget.Config = config;
                    }
                }

                if (layout is not null && metrics is { } screen && layout.Widgets.Any(w => w.Config is IHoldsDesktopItems))
                {
                    DesktopFences.Land(layout, [.. landings.Select(l => l.Id)], held, screen, DeskIconSize(screen), searched: SearchedFences, pointer: pointer);
                }
            },
            undo: undo);
    }

    /// <summary>
    /// [S-889] A change threw and the writer took it back whole. What the change put in force outside the state follows
    /// the state again (the desktop's icon size and layout, the app-wide fill, the sizings noted), the user is told, and every surface draws
    /// the state as it is: a card the change took away and the restore put back is a card again.
    /// </summary>
    private void TakenBack()
    {
        DesktopCell.Apply(State.Preferences.DesktopIconSize);
        DesktopCell.Apply(State.Preferences.DesktopIconLayout);
        DressIcons();
        WidgetGrounds.Apply(State.Design.Background);
        _sizings.NoteAll(State);

        Notices.Error(Str.Shell_Notice_ChangeTakenBack.Text(), Str.Shell_Notice_ChangeTakenBackBody.Text());

        ChangeSelection(Selection.Prune(State));
        ForgetMetrics();
        RefreshPreviews();

        // [S-15660] The writer took it back: drawn whole.
        StateChanged?.Invoke(_writer.TakeChange());
    }

    /// <summary>
    /// What follows every change in the same step, before its commit. True when the desktop's icons followed another
    /// icon size or layout, a setting no undo takes back: the change is adopted without a step.
    /// </summary>
    private bool SettleChange()
    {
        // [S-5593] [S-13972] Another desktop icon size or layout is in force before the sizings are read: every icon
        // refits below. The icons follow a setting, which no undo takes back: adopted without a step.
        var adopted = ApplyDesktopIconLook();

        // [S-19951] An icon a fence holds is sized and drawn by the fence's own item size and style: before the sizings are read.
        DressIcons();
        // [S-20060] Another app-wide fill is in force before the sizings are read: a list on another ground is held to its sizing there below.
        WidgetGrounds.Apply(State.Design.Background);

        // [S-19613] A ready-made view a settled display shows for the first time is bound to that display's grid, before
        // anything below writes geometry by the layouts' metrics.
        BindSeeds();

        // [S-2447] [S-20068] A widget the change gave another sizing keeps its size, or goes to the nearest that holds it, in this same mutation;
        // [S-854] on a display whose metrics have not settled, once they have.
        _sizings.Refit(State, SurfacesNow());

        // [S-11892] [S-19624] Every card on its display's grid lines: an edge stored off its line put on the nearest.
        SettleOnGrid();

        // [S-855] [S-6608] Every widget in reach of the area every display showing its view holds, and what a change of that
        // area (a view shown on another display, a taskbar moved or grown) would hide behind a taskbar moved clear, in the
        // same step ([S-854]: on settled metrics only); a widget the user hung over a taskbar stays there.
        SettleOnWorkAreas();

        // [S-13040] [S-13042] Every fence laid on its display's grid, its icons on its cells, in the same step.
        try
        {
            LayFences(State);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "laying the fences threw; their icons stay where they were", ex);
        }

        return adopted;
    }

    /// <summary>The sizing each widget had at the last mutation, by instance: what a config change is compared with ([S-2447]).</summary>
    private readonly SizingNotes _sizings = new();

    /// <summary>[S-11892] [S-19624] The cards of every shown view whose edges are off their display's grid lines put on them (<see cref="GridSettle"/>), loudly.</summary>
    private void SettleOnGrid()
    {
        if (GridSettle.Apply(State, SurfacesNow()) is { Count: > 0 } notes)
        {
            Log.Warn(Scope, $"{notes.Count} widget(s) off their display's grid lines, put on the nearest: {string.Join("; ", notes)}");
        }
    }

    /// <summary>[S-855] The widgets of every shown view settled on the area the displays showing it hold (<see cref="WorkAreaSettle"/>).</summary>
    private void SettleOnWorkAreas()
    {
        if (WorkAreaSettle.Apply(State, SurfacesNow()) is var moved and > 0)
        {
            Log.Info(Scope, $"{moved} widget(s) moved in reach, or clear of a taskbar a change of the work area would hide them behind");
        }
    }

    /// <summary>
    /// [S-15668] Every surface's kept metrics forgotten: what they are made of (which view each display shows, the displays
    /// and their work areas) may have changed.
    /// </summary>
    private void ForgetMetrics()
    {
        foreach (var window in _windows)
        {
            window.ForgetMetrics();
        }
    }

    /// <summary>
    /// [S-855] [S-19101] [S-19609] <paramref name="own"/> (the asking display's metrics) as <paramref name="viewId"/> lays
    /// out on it: the display's own screen in whole cells, nothing stretched, and the area new geometry may use the part of
    /// it every live display showing the same layout (the view, on a display of the same grid) holds on its visible desktop,
    /// so what is placed, moved or resized on one is never under another's taskbar. A display of another size shows another
    /// layout and shares nothing.
    /// </summary>
    internal ScreenMetrics SharedLayout(string viewId, ScreenMetrics own)
    {
        var grid = GridGeometry.GridDims(own);
        return GridGeometry.Shared(own, _windows
            .Where(w => w.IsAlive && string.Equals(w.CurrentViewId, viewId, StringComparison.Ordinal))
            .Select(w => w.OwnMetrics)
            .Where(m => GridGeometry.GridDims(m) == grid)
            .Append(own));
    }

    /// <summary>[S-19602] [S-19603] The previews the displays show: one per view and grid the view has no layout of.</summary>
    private readonly LayoutPreviews _previews = new();

    /// <summary>
    /// [S-19601] [S-19602] The layout <paramref name="surface"/> shows of <paramref name="view"/>, the view it shows: the
    /// view's layout of the display's grid, else the preview of that grid (<see cref="LayoutPreviews.Shown"/>, made from the
    /// nearest saved layout by the fit), held here and never stored. Displays of one size showing one view share it.
    /// </summary>
    internal ViewLayout ShownLayout(ViewState view, SurfaceMetrics surface)
        => _previews.Shown(view, new LayoutMetrics(surface.Screen, surface.DisplayScale, surface.Settled), DeskCellDip);

    /// <summary>
    /// [S-19604] The layout a gesture or command on <paramref name="surface"/> writes the boxes of, resolved inside its
    /// change (<see cref="Mutate"/>): the one it shows; a preview is saved here, the same object becoming the view's layout of
    /// that grid, so the edit and the saving are one undo step. Null where nothing may be written: the display's metrics have
    /// not settled ([S-854]), or the view is a design its display has yet to bind ([S-19613]).
    /// </summary>
    internal ViewLayout? EditLayout(ViewState view, SurfaceMetrics surface)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (!surface.Writable)
        {
            Log.Debug(Scope, $"nothing written on view '{view.Name}': its display's metrics have not settled");
            return null;
        }

        if (_writing == 0)
        {
            Log.Error(Scope, $"view '{view.Name}': a layout to edit asked outside a change");
        }

        BindSeeds();
        var shown = ShownLayout(view, surface);
        if (!_previews.IsPreview(shown))
        {
            return shown;
        }

        if (LayoutSeed.Design(view) is not null)
        {
            Log.Info(Scope, $"nothing written on view '{view.Name}': it waits to be bound to its first display");
            return null;
        }

        Log.Info(Scope, $"view '{view.Name}': the preview of {shown.Grid.Cols} x {shown.Grid.Rows} cells saved by its first edit");
        return _previews.Adopt(shown);
    }

    /// <summary>
    /// [S-19604] The layout a widget's page writes <paramref name="widgetId"/>'s box on (a change with no display): the layout
    /// a display showing its view shows where that is a saved one, else the view's first saved layout (<see cref="ViewState.FirstLayout"/>).
    /// </summary>
    private ViewLayout? PageLayout(string widgetId)
    {
        if (Find(widgetId)?.View is not { } view)
        {
            return null;
        }

        foreach (var surface in SurfacesNow())
        {
            if (view.Layouts.FirstOrDefault(l => LayoutScreens.Shows(surface, l)) is { } shown)
            {
                return shown;
            }
        }

        return view.FirstLayout;
    }

    /// <summary>
    /// [S-19613] Every ready-made view a settled display shows bound to that display's grid (<see cref="LayoutSeed.Bind"/>):
    /// the one write a display causes, once a view.
    /// </summary>
    private void BindSeeds()
    {
        if (LayoutSeed.Bind(State, SurfacesNow(), DeskCellDip) is { Count: > 0 } bound)
        {
            ForgetMetrics();
            Log.Info(Scope, $"bound to a display: {string.Join("; ", bound.Select(m => $"view '{m.View.Name}' {m.Grid.Cols} x {m.Grid.Rows} cells"))}");
        }
    }

    /// <summary>
    /// [S-19603] Every preview derived again from the layout it is made from, in place (the cards showing it keep their
    /// placements, at new boxes), on the metrics of a display that shows it; one no display shows any more is dropped.
    /// </summary>
    private void RefreshPreviews()
        => _previews.Refresh(State, PreviewMetrics, DeskCellDip);

    /// <summary>[S-19603] The metrics of the first live display that shows <paramref name="preview"/>, or null.</summary>
    private LayoutMetrics? PreviewMetrics(ViewLayout preview)
    {
        foreach (var window in _windows)
        {
            if (window.IsAlive && string.Equals(window.CurrentViewId, preview.View.Id, StringComparison.Ordinal) && window.Surface is var surface && surface.Grid == preview.Grid)
            {
                return new LayoutMetrics(surface.Screen, surface.DisplayScale, surface.Settled);
            }
        }

        return null;
    }

    /// <summary>[S-19604] Debug: every preview's boxes before a change, for <see cref="GuardPreviews"/>; empty in Release.</summary>
    private IReadOnlyList<(ViewLayout Preview, FracRect[] Boxes)> PreviewMarks()
    {
#if DEBUG
        return _previews.Marks();
#else
        return [];
#endif
    }

    /// <summary>
    /// [S-19604] Debug: a change that moved a preview's boxes without saving it wrote geometry past <see cref="EditLayout"/>:
    /// logged as an error naming its path and thrown, so the writer takes the change back whole; the previews are made again.
    /// </summary>
    [System.Diagnostics.Conditional("DEBUG")]
    private void GuardPreviews(IReadOnlyList<(ViewLayout Preview, FracRect[] Boxes)> marks, string path)
    {
        if (_previews.Moved(marks) is { Count: > 0 } moved)
        {
            _previews.Clear();
            var text = $"'{path}' moved a preview it did not save ({string.Join("; ", moved)}): taken back";
            Log.Error(Scope, text);
            throw new InvalidOperationException(text);
        }
    }

    /// <summary>[S-19601] Whether <paramref name="window"/> shows <paramref name="layout"/>, by the one rule (<see cref="LayoutScreens.Shows"/>).</summary>
    private static bool Shows(DesktopWindow window, ViewLayout layout)
        => window.IsAlive && LayoutScreens.Shows(window.Surface, layout);

    /// <summary>
    /// [S-19605] [S-19606] The metrics <paramref name="layout"/> is laid out on, by the one rule (<see cref="LayoutScreens.Of"/>):
    /// the display's that shows it, else its own grid's screen. What a widget added elsewhere is spread on.
    /// </summary>
    internal LayoutMetrics LayoutMetricsOf(ViewLayout layout) => LayoutScreens.Of(layout, SurfacesNow());

    /// <summary>
    /// [S-855] The metrics <paramref name="layout"/> is laid out on: those of the first live display showing it (every
    /// display showing it shares them, <see cref="SharedLayout"/>), or null where none shows it.
    /// </summary>
    private ScreenMetrics? MetricsOf(ViewLayout layout)
        => _windows.FirstOrDefault(w => Shows(w, layout))?.Metrics;

    /// <summary>
    /// [S-19600] Debug: every layout of every view holds every widget of its view exactly once after a change. One that does
    /// not is a bug of the change: logged and thrown at once, not met later as a card drawn twice or an undo that loses one.
    /// </summary>
    [System.Diagnostics.Conditional("DEBUG")]
    private void CheckLayouts()
    {
        if (State.Views.SelectMany(v => v.CheckInvariants()).ToList() is { Count: > 0 } problems)
        {
            var text = string.Join("; ", problems);
            Log.Error(Scope, $"a change broke how the layouts hold their views' widgets: {text}");
            throw new InvalidOperationException($"a change broke how the layouts hold their views' widgets: {text}");
        }
    }

    /// <summary>
    /// [S-854] The live surfaces, the primary first, as what writes geometry sees them: each with whether
    /// its metrics have settled.
    /// </summary>
    private List<SurfaceMetrics> SurfacesNow()
        => [.. _windows.Where(w => w.IsAlive).OrderByDescending(w => w.Monitor.IsPrimary).Select(w => w.Surface)];

    /// <summary>
    /// [S-854] A surface's metrics settled (its first layout at the real scale, or a display pass after a
    /// scale change): once every live surface has, what waited for real metrics runs on them: the refits
    /// a config change left waiting ([S-2447]), a read of the desktop that came in before ([S-5520]), and
    /// the desktop settled across the displays and onto the grid ([S-5560], [S-5589]), and a card that drifted off its
    /// display's grid lines put on them ([S-11892]).
    /// </summary>
    internal void SettleSurfaces()
    {
        if (_disposed || !SurfaceMetrics.AllSettled(SurfacesNow()))
        {
            return;
        }

        // [S-13040] A fence is laid on its display's icon grid at the real metrics (a start, another resolution or scale);
        // [S-855] a widget a change of the work area would hide behind a taskbar moves clear of it; [S-11892] a card off its
        // display's grid lines is put on them.
        if (_sizings.Waits(State) || State.Views.Exists(v => v.Widgets.Any(w => w.Config is IHoldsDesktopItems)) || LayoutSeed.Waits(State, SurfacesNow())
            || WorkAreaSettle.Waits(State, SurfacesNow()) || GridSettle.Waits(State, SurfacesNow()))
        {
            Mutate(_ => { }, undo: null);
        }

        if (_listingWaits is { } renames)
        {
            _listingWaits = null;
            OnDesktopListed(Files.HostDesktopItems.Instance.Items, renames);
            return;
        }

        SettleDesktopDisplays();
    }

    /// <summary>
    /// [S-41] Save a change made in place outside <see cref="Mutate"/> (a widget's own config, an alarm that switched
    /// itself off), without re-running layout: the card already shows it.
    /// </summary>
    public void SaveSoon() => _writer.SaveSoon();

    public void SetEditMode(bool enabled)
    {
        if (_editMode == enabled)
        {
            return;
        }

        _editMode = enabled;

        // [S-11908] A card being arranged lights nothing in the others.
        if (AppServices.Links is { } links)
        {
            links.Quiet = enabled;
        }

        // A ghost has nowhere to land outside edit mode: the surface stops taking clicks.
        if (!enabled)
        {
            CancelPlacement();
        }

        if (enabled)
        {
            EndPeeks();
        }

        EditModeChanged?.Invoke(enabled);

        if (!enabled)
        {
            _writer.SaveSoon();
        }

        Log.Info(Scope, enabled ? "entered edit mode" : "left edit mode");
    }

    /// <summary>
    /// [S-1998] The add menu from the keyboard (Ctrl+Alt+Shift+W anywhere, Ctrl+N in edit mode): edit
    /// mode on, a placement in progress dropped, and the menu opened on the display under the
    /// pointer, as a paste lands there ([S-74]). One path for both keys.
    /// </summary>
    public void OpenAddMenu()
    {
        if ((SurfaceUnderCursor() ?? _windows.FirstOrDefault()) is not { } surface)
        {
            Log.Warn(Scope, "no display to open the add menu on");
            return;
        }

        SetEditMode(true);

        if (Placing is not null)
        {
            CancelPlacement();
        }

        surface.OpenAddMenuFromKeys();
    }

    /// <summary>
    /// [S-66] Themia started again by hand: edit mode on (it stays on when it was), a placement in
    /// progress dropped, and the settings menu open at its first level on the main display (the
    /// primary monitor's), the keyboard in it. Never for a start at sign-in (<see cref="Core.Shell.SecondStart"/>).
    /// </summary>
    public void OpenSettingsOnStart()
    {
        if ((_windows.Find(w => w.Monitor.IsPrimary) ?? _windows.FirstOrDefault()) is not { } surface)
        {
            Log.Warn(Scope, "no display to open the settings menu on");
            return;
        }

        SetEditMode(true);

        if (Placing is not null)
        {
            CancelPlacement();
        }

        surface.OpenSettingsOnStart();
    }

    /// <summary>[S-19] Show a view on one display. See <see cref="AppState.ShowViewOn"/>.</summary>
    public void ShowView(string monitorId, string viewId)
        => Mutate(state => state.ShowViewOn(monitorId, viewId));

    /// <summary>Where the state file lives, for settings › Back up &amp; reset to show and open.</summary>
    public string StatePath => _store.Path;

    /// <summary>
    /// [S-497] Replace the whole state with an imported one, keeping what is there now beside the
    /// state file first. Returns null on success, otherwise why nothing was changed.
    /// <para>
    /// The backup is the in-memory state, not a copy of the file: a debounced save may not have
    /// landed yet, and "what you have now" is what is on screen. If the backup cannot be written the
    /// import does not happen — replacing the user's layout with nothing to go back to is exactly the
    /// loss the backup exists to prevent.
    /// </para>
    /// </summary>
    public string? ImportState(AppState incoming, out string backup) => ReplaceState(incoming, SettingsTransfer.ImportOccasion, out backup);

    /// <summary>
    /// Replace the whole state, keeping the current one beside the state file under
    /// <paramref name="occasion"/>'s name first (<paramref name="backup"/>): an import ([S-497]) or a reset ([S-892]). The undo
    /// history starts again: there is no step from one whole profile to another.
    /// </summary>
    private string? ReplaceState(AppState incoming, string occasion, out string backup)
    {
        ArgumentNullException.ThrowIfNull(incoming);

        backup = SettingsTransfer.BackupPath(_store.Path, DateTime.Now, occasion);
        if (SettingsTransfer.WriteFile(State, backup) is { } problem)
        {
            Log.Error(Scope, $"{occasion} cancelled: could not keep the current settings at {backup}");
            return Str.Shell_Notice_BackupFailed.Format(("reason", problem));
        }

        Select(null);
        Clipboard.Clear();

        // [S-5593] [S-13970] The incoming views were laid out at the incoming icon size and layout: they are put in force
        // as they are, so the mutation below fits nothing from the old box to theirs.
        DesktopCell.Apply(incoming.Preferences.DesktopIconSize);
        DesktopCell.Apply(incoming.Preferences.DesktopIconLayout);
        WidgetGrounds.Apply(incoming.Design.Background);

        var replaced = Mutate(state =>
        {
            SettingsTransfer.Apply(state, incoming);

            // Displays named in the file that are not connected keep their assignment ([S-18]);
            // the ones that are connected and unnamed get an existing view, as at startup ([S-1705]).
            DisplayPlan.AssignViews(state, DisplayViewKeys());

            // [S-498] [S-5522] The desktop's memory came with the views: the desktop as it is now is read against it in
            // the same step (a reset's empty known set lays every icon on the fresh views, as a new state does).
            ReconcileDesktopAfterStep();
        });

        // [S-889] The replacement threw and was taken back: the settings are the ones there were.
        if (!replaced)
        {
            Log.Error(Scope, $"{occasion} failed and was taken back; the settings are as they were");
            return Str.Shell_Notice_ChangeTakenBackBody.Text();
        }

        // The imported file carries its own per-display switches ([S-845]).
        ReconcileDisplays();
        _history?.Clear(State);
        Log.Info(Scope, $"replaced the settings ({occasion}); the previous ones are at {backup}");
        return null;
    }

    /// <summary>Delete a view and everything in it, repairing anything that pointed at it.</summary>
    public void DeleteView(string viewId)
    {
        if (State.Views.Count <= 1)
        {
            return; // the last view cannot go: a desktop with no view has nowhere to put a widget
        }

        // [S-902] One change: the view goes, and every reference to it is repaired with it. A display
        // left without an assignment is given an existing view again ([S-1705]) rather than
        // following whatever view happens to be active from then on.
        var name = State.FindView(viewId)?.Name;
        Mutate(state =>
        {
            if (ViewOps.Delete(state, viewId))
            {
                DisplayPlan.AssignViews(state, DisplayViewKeys());
            }
        }, undo: UndoAction.DeleteView);

        // [S-881] No confirmation: the notice offers the way back.
        if (name is not null && State.FindView(viewId) is null)
        {
            OfferUndo(Str.Shell_Undo_DeletedView.Format(("name", name)));
        }
    }

    /// <summary>
    /// [S-900] Duplicate a view and show the copy on <paramref name="monitorId"/> (when given), as
    /// the original did. Within the licence: the copy is one view and all of its widgets.
    /// </summary>
    public void DuplicateView(string viewId, string? monitorId)
    {
        if (State.FindView(viewId) is not { } source || !AllowCreate(source.Widgets.Count, 1))
        {
            return;
        }

        Mutate(state =>
        {
            if (ViewOps.Duplicate(state, viewId) is { } copy && monitorId is not null)
            {
                state.ShowViewOn(monitorId, copy.Id);
            }
        }, undo: UndoAction.DuplicateView);
    }

    /// <summary>
    /// [S-3541] A new, empty view at the end of the order, named "View n", shown on the display whose
    /// View menu asked for it. Within the licence ([S-1065]); a refusal says why in a notice and
    /// returns null.
    /// </summary>
    public string? AddView(string monitorId)
    {
        if (!AllowCreate(0, 1))
        {
            return null;
        }

        string? id = null;
        Mutate(state =>
        {
            // [S-19620] A new view's one layout is of the grid of the display it is made on, where that display has settled.
            var on = _windows.FirstOrDefault(w => w.IsAlive && string.Equals(w.Monitor.Id, monitorId, StringComparison.Ordinal));
            var grid = on is { Surface.Writable: true } ? GridGeometry.GridDims(on.OwnMetrics) : (GridSpace?)null;
            var created = ViewState.Create(Str.App_ViewN.Format(("n", state.Views.Count + 1)), grid is { } g && LayoutGrids.IsSane(g) ? g : null);
            state.Views.Add(created);
            id = created.Id;
            state.ShowViewOn(monitorId, created.Id);
        }, undo: UndoAction.AddView);

        return id;
    }

    /// <summary>[S-901] Move a view into another's place in the order.</summary>
    public void ReorderView(string draggedId, string targetId)
        => Mutate(state => ViewOps.Reorder(state.Views, draggedId, targetId), undo: UndoAction.ReorderView);
}
