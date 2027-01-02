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
    /// [S-20895] The change works on each view as a display shows it (<see cref="ScaledArrangements.Open"/>, <see cref="EditArrangement"/>);
    /// what it leaves on a screen of another grid is written into the view's design in the same step (<see cref="SettleChange"/>),
    /// and every scaled arrangement is derived again after it (<see cref="RefreshScaled"/>). In a Debug build a change that
    /// moved a scaled arrangement's boxes without working on it is a bug of its path (<paramref name="path"/>): it is taken
    /// back and logged.
    /// </para>
    /// </summary>
    public bool Mutate(Action<AppState> change, bool relayout = true, UndoAction? undo = UndoAction.Change, IUndoEffect? effect = null, [System.Runtime.CompilerServices.CallerMemberName] string path = "")
    {
        ArgumentNullException.ThrowIfNull(change);

        // [S-15666] What the change asks of the fences is looked up afresh; what was looked up before it is forgotten after.
        _writing++;

        // [S-20901] A change the user made, itself or one inside it.
        _edits |= undo is not null;
        var written = false;
        var marks = ScaledMarks();
        try
        {
            written = _writer.Write(
                state =>
                {
                    OpenShown();
                    change(state);

                    // [S-20895] Debug: a scaled arrangement moved and not worked on is a write that skipped EditArrangement.
                    GuardScaled(marks, path);

                    // [S-15668] The change may show another view on a display: every surface's metrics are made again, and
                    // what follows works on that view as it is shown there.
                    ForgetMetrics();
                    OpenShown();

                    OneViewPerIcon(state);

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
                // [S-889] Nothing stays open after a change that threw.
                _scaled.Drop();
                _edits = false;
            }
        }

        if (!written)
        {
            TakenBack();
            return false;
        }

        CheckArrangements();

        // [S-24969] A display that shows another view now shows it whole.
        _hidden.Follow(State);

        // [S-20891] Every scaled arrangement follows its view's design as that stands now.
        _ = RefreshScaled(); // ignore: every surface is drawn after this whatever moved

        // [S-1583] A deleted or moved widget leaves the selection with the change that removed it.
        ChangeSelection(Selection.Prune(State));

        // [S-15660] The surfaces draw what the writes changed since they last drew (a change that asked for no relayout
        // waits in the writer for the next).
        if (relayout)
        {
            StateChanged?.Invoke(_writer.TakeChange());
        }
        else
        {
            // [S-921] [S-24773] The pause switch lays nothing out again, and applies at once all the same.
            // [S-25086] So does the key for the desktop over the windows.
            SyncGameModeWatch();
            SyncPeekKey();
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
                // [S-20895] On what the surface shows. A widget's page has no surface: its widget as the change works on its view.
                var layout = view is null || surface is null ? null : EditArrangement(view, surface.Surface);
                if (surface is not null && layout is null)
                {
                    return;
                }

                foreach (var landing in landings)
                {
                    if ((layout is not null ? layout.Find(landing.Id) : Find(landing.Id)?.View.Arrangement.Find(landing.Id)) is not { } widget)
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
                    DesktopFences.Land(layout, [.. landings.Select(l => l.Id)], held, screen, DeskIconSize(layout.View, screen), searched: ClosedFences(FenceIndex.Of(layout), landings.Select(l => l.Id)), pointer: pointer, tab: surface?.TabUnder(pointer));
                }
            },
            undo: undo);
    }

    /// <summary>
    /// [S-889] A change threw and the writer took it back whole. What the change put in force outside the state follows
    /// the state again (the desktop icons' looks, the app-wide fill, the sizings noted), the user is told, and every surface draws
    /// the state as it is: a card the change took away and the restore put back is a card again.
    /// </summary>
    private void TakenBack()
    {
        // Part of it may have marked already what it did.
        _everyView = EveryView.Of(State);
        DressIcons();
        WidgetGrounds.Apply(State.Design.Background);

        Notices.Error(Str.Shell_Notice_ChangeTakenBack.Text(), Str.Shell_Notice_ChangeTakenBackBody.Text());

        ChangeSelection(Selection.Prune(State));
        ForgetMetrics();
        _ = RefreshScaled(); // ignore: every surface is drawn after this whatever moved

        // [S-15660] The writer took it back: drawn whole.
        StateChanged?.Invoke(_writer.TakeChange());
    }

    /// <summary>
    /// What follows every change in the same step, before its commit.
    /// </summary>
    private void SettleChange()
    {
        // [S-24954] An icon whose view is gone goes to the view that took its place.
        FillViews();

        // [S-24431] A view whose icon size or layout changed has its icons in their new boxes before they are laid below.
        FollowIconLooks();

        // [S-19951] An icon a fence holds is sized and drawn by the fence's own item size and style.
        DressIcons();
        // [S-20060] Another app-wide fill is in force before anything below reads what a widget stands on.
        WidgetGrounds.Apply(State.Design.Background);

        // [S-11892] [S-19624] Every card on its display's grid lines: an edge stored off its line put on the nearest.
        SettleOnGrid();

        // [S-855] [S-6608] [S-20900] What the change edited in reach of the area every display showing its view holds, in the same
        // step ([S-854]: on settled metrics only); no other widget's box is written, and one hung over a taskbar stays there.
        SettleOnWorkAreas();

        // [S-13040] [S-13042] Every fence laid on its display's grid, its icons on its cells, in the same step.
        LayFencesOrSay();

        // [S-25103] The icons of a view with its icon grid on in its cells, round where everything stands now.
        KeepIconCells();

        // [S-20895] What the change left on a screen of another grid goes into the views' designs, once the outermost change
        // is done; a display of a design's own grid then settles it as any change.
        if (_writing == 1)
        {
            CloseShown();
            FollowEveryView();
            KeepIconCells();
            NoteHomes(State);
        }
    }

    /// <summary>[S-24620] The widgets that stand on every view, as the last change left them.</summary>
    private EveryView _everyView;

    /// <summary>
    /// [S-24620] What a change did to a widget that stands on every view is done to it on each, in the same step
    /// (<see cref="EveryView"/>); where one was put, its display's area holds it as it holds any widget.
    /// </summary>
    private void FollowEveryView()
    {
        // A second time where a fence that collects was put on a view: what is free there is its, and then on every view.
        for (var again = true; again;)
        {
            var placed = new List<(ViewState View, string WidgetId)>();
            if (EveryView.Follow(State, _everyView, placed))
            {
                DressIcons();
                SettleOnGrid();
                SettleOnWorkAreas();
                LayFencesOrSay();

                // [S-25076] What is free where the fence was put steps aside.
                foreach (var (view, id) in placed)
                {
                    _ = DesktopFences.StepAside(view.Arrangement, id, DeskScreenOf(view.Arrangement)); // ignore: an icon with no room stays under it
                }
            }

            _everyView = EveryView.Of(State);
            again = placed.Count > 0 && Collects(State);
        }
    }

    private void LayFencesOrSay()
    {
        try
        {
            LayFences(State);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "laying the fences threw; their icons stay where they were", ex);
        }
    }

    /// <summary>[S-20901] Whether the change under way is the user's (it has an undo step).</summary>
    private bool _edits;

    /// <summary>[S-20895] Every view worked on as the displays show it, from here to <see cref="CloseShown"/> or a drop.</summary>
    private void OpenShown() => _scaled.Open(State, SurfacesNow());

    /// <summary>[S-20895] What the change left on a scaled arrangement written into its view's design, each said in the log, and the designs settled on their own displays.</summary>
    private void CloseShown()
    {
        if (_scaled.Close(State, SurfacesNow(), _edits) is not { Count: > 0 } written)
        {
            return;
        }

        foreach (var (view, how) in written)
        {
            Log.Info(Scope, $"view '{view.Name}': an edit on another screen size written into its arrangement of {view.Design.Grid.Cols} x {view.Design.Grid.Rows} cells ({how})");
        }

        SettleOnGrid();
        SettleOnWorkAreas();
        LayFencesOrSay();
    }

    /// <summary>[S-11892] [S-19624] The cards of every shown view whose edges are off their display's grid lines put on them (<see cref="GridSettle"/>), loudly.</summary>
    private void SettleOnGrid()
    {
        if (GridSettle.Apply(State, SurfacesNow()) is { Count: > 0 } notes)
        {
            Log.Warn(Scope, $"{notes.Count} widget(s) off their display's grid lines, put on the nearest: {string.Join("; ", notes)}");
        }
    }

    /// <summary>[S-855] What the change edited in every shown view settled on the area the displays showing it hold (<see cref="WorkAreaSettle"/>).</summary>
    private void SettleOnWorkAreas()
    {
        if (WorkAreaSettle.Apply(State, SurfacesNow(), _scaled.Edited) is var moved and > 0)
        {
            Log.Info(Scope, $"{moved} edited widget(s) moved in reach");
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
    /// [S-855] [S-19101] <paramref name="own"/> (the asking display's metrics) as <paramref name="viewId"/> lays
    /// out on it: the display's own screen in whole cells, nothing stretched, and the area new geometry may use the part of
    /// it every live display showing the same arrangement (the view, on a display of the same grid) holds on its visible desktop,
    /// so what is placed, moved or resized on one is never under another's taskbar. A display of another size shows the
    /// view scaled to its own and shares nothing.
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

    /// <summary>[S-20891] What the displays of another grid than a view's design show of it, and the ones a change works on.</summary>
    private readonly ScaledArrangements _scaled;

    /// <summary>
    /// [S-20891] What <paramref name="surface"/> shows of <paramref name="view"/>, the view it shows: the view's design on a display
    /// of the design's grid, else the design scaled to this one's (<see cref="ScaledArrangements.On"/>), held here and never stored.
    /// Displays of one size showing one view share it.
    /// </summary>
    internal Arrangement ShownArrangement(ViewState view, SurfaceMetrics surface)
        => _scaled.On(view, new ArrangementMetrics(surface.Screen, surface.DisplayScale, surface.Settled));

    /// <summary>[S-20904] Whether a gesture on <paramref name="surface"/> has anything to settle.</summary>
    internal bool Settles(DesktopWindow surface) => State.FindView(surface.CurrentViewId) is { } view && _scaled.Settles(view, surface.Surface);

    /// <summary>[S-20904] Where the widgets a gesture on <paramref name="surface"/> has at <paramref name="places"/> will stand once it lands (<see cref="ScaledArrangements.Settle(ViewState, SurfaceMetrics, IReadOnlyDictionary{string, FracRect}, FencePreview?)"/>); null: there.</summary>
    internal SettledPlaces? Settle(DesktopWindow surface, IReadOnlyDictionary<string, FracRect> places, FencePreview? fences)
        => State.FindView(surface.CurrentViewId) is { } view ? _scaled.Settle(view, surface.Surface, places, fences) : null;

    /// <summary>
    /// [S-20895] The arrangement a gesture or command on <paramref name="surface"/> writes the boxes of, resolved inside its
    /// change (<see cref="Mutate"/>): the one it shows, which the view is worked on from here to the change's end. Null where
    /// nothing may be written: the display's metrics have not settled ([S-854]).
    /// </summary>
    internal Arrangement? EditArrangement(ViewState view, SurfaceMetrics surface)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (!surface.Writable)
        {
            Log.Debug(Scope, $"nothing written on view '{view.Name}': its display's metrics have not settled");
            return null;
        }

        if (_writing == 0)
        {
            Log.Error(Scope, $"view '{view.Name}': an arrangement to edit asked outside a change");
        }

        return _scaled.Edit(State, view, surface);
    }

    /// <summary>
    /// [S-20895] What a change that names no display works on of <paramref name="view"/> (<see cref="ScaledArrangements.Open"/>) and
    /// the screen it is laid out on: the design where a display shows it as it is or none shows the view, else what the first
    /// display that shows it shows.
    /// </summary>
    private (Arrangement Arrangement, ScreenMetrics Screen) WorkedOn(ViewState view)
    {
        var showing = SurfacesNow().Where(s => s.Writable && string.Equals(s.ViewId, view.Id, StringComparison.Ordinal)).ToList();
        var on = showing.Count == 0 || showing.Exists(s => ReferenceEquals(ShownArrangement(view, s), view.Design)) ? view.Design : ShownArrangement(view, showing[0]);
        return (on, ArrangementMetricsOf(on).Screen);
    }

    /// <summary>
    /// [S-20891] Every scaled arrangement derived again from its view's design, in place (the cards showing it keep their
    /// placements, at new boxes), on the metrics of a display that shows it; one no display shows any more is dropped. Whether a
    /// widget stands elsewhere for it or a display shows another arrangement.
    /// </summary>
    private bool RefreshScaled() => _scaled.Refresh(State, SurfacesNow());

    /// <summary>[S-20895] Debug: every scaled arrangement's boxes before a change, for <see cref="GuardScaled"/>; empty in Release.</summary>
    private IReadOnlyList<(Arrangement Scaled, FracRect[] Boxes)> ScaledMarks()
    {
#if DEBUG
        return _scaled.Marks();
#else
        return [];
#endif
    }

    /// <summary>
    /// [S-20895] Debug: a change that moved a scaled arrangement's boxes without working on it wrote geometry past
    /// <see cref="EditArrangement"/>, where nothing keeps it: logged as an error naming its path and thrown, so the writer takes
    /// the change back whole; the scaled ones are made again.
    /// </summary>
    [System.Diagnostics.Conditional("DEBUG")]
    private void GuardScaled(IReadOnlyList<(Arrangement Scaled, FracRect[] Boxes)> marks, string path)
    {
        if (_scaled.Moved(marks) is { Count: > 0 } moved)
        {
            _scaled.Clear();
            var text = $"'{path}' moved a scaled arrangement it did not work on ({string.Join("; ", moved)}): taken back";
            Log.Error(Scope, text);
            throw new InvalidOperationException(text);
        }
    }

    /// <summary>[S-20891] Whether <paramref name="window"/> shows <paramref name="layout"/> as it is, by the one rule (<see cref="ArrangementScreens.Shows"/>).</summary>
    private static bool Shows(DesktopWindow window, Arrangement layout)
        => window.IsAlive && ArrangementScreens.Shows(window.Surface, layout);

    /// <summary>
    /// [S-19605] The metrics <paramref name="layout"/> is laid out on, by the one rule (<see cref="ArrangementScreens.Of"/>):
    /// the display's that shows it, else the screen it was made on.
    /// </summary>
    internal ArrangementMetrics ArrangementMetricsOf(Arrangement layout) => ArrangementScreens.Of(layout, SurfacesNow());

    /// <summary>
    /// [S-855] The metrics <paramref name="layout"/> is laid out on: those of the first live display showing it (every
    /// display showing it shares them, <see cref="SharedLayout"/>), or null where none shows it.
    /// </summary>
    private ScreenMetrics? MetricsOf(Arrangement layout)
        => _windows.FirstOrDefault(w => Shows(w, layout))?.Metrics;

    /// <summary>
    /// [S-19600] Debug: every view's arrangement holds every widget of its view exactly once after a change. One that does
    /// not is a bug of the change: logged and thrown at once, not met later as a card drawn twice or an undo that loses one.
    /// </summary>
    [System.Diagnostics.Conditional("DEBUG")]
    private void CheckArrangements()
    {
        if (State.Views.SelectMany(v => v.CheckInvariants()).ToList() is { Count: > 0 } problems)
        {
            var text = string.Join("; ", problems);
            Log.Error(Scope, $"a change broke how the arrangements hold their views' widgets: {text}");
            throw new InvalidOperationException($"a change broke how the arrangements hold their views' widgets: {text}");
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
    /// scale change): once every live surface has, what waited for real metrics runs on them: a read
    /// of the desktop that came in before ([S-5520]), and the icons settled onto the grid ([S-5562], [S-5589]), and a card that drifted off its
    /// display's grid lines put on them ([S-11892]).
    /// </summary>
    internal void SettleSurfaces()
    {
        if (_disposed || !SurfaceMetrics.AllSettled(SurfacesNow()))
        {
            return;
        }

        // [S-20891] What was scaled on the metrics before the first layout knew no taskbar: scaled again on the real ones, and drawn.
        if (RefreshScaled())
        {
            StateChanged?.Invoke(StateChange.None);
        }

        // [S-13040] A fence is laid on its display's icon grid at the real metrics (a start, another resolution or scale);
        // [S-11892] a card off its display's grid lines is put on them. [S-20896] A taskbar that came or went writes nothing.
        if (State.Views.Exists(v => v.Widgets.Any(w => w.Config is IHoldsDesktopItems))
            || GridSettle.Waits(State, SurfacesNow()))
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

        // [S-25088] The desktop is arranged where it is, never over the windows.
        EndPeek(Core.Shell.PeekEnd.EditMode);
        _editMode = enabled;

        // [S-11908] A card being arranged lights nothing in the others.
        if (AppServices.Links is { } links)
        {
            links.Quiet = enabled;
        }

        // A ghost has nowhere to land outside edit mode: the surface stops taking clicks.
        // [S-24997] And only edit mode's clicks give a style.
        if (!enabled)
        {
            CancelPlacement();
            StopPainting();
        }

        if (enabled)
        {
            EndPeeks();

            // [S-24969] What is arranged is seen.
            if (_hidden.ShowAll())
            {
                SyncHidden();
            }

            License.AskAgainWhileLimited();
        }

        EditModeChanged?.Invoke(enabled);

        if (!enabled)
        {
            _writer.SaveSoon();

            // [S-23904] The galleries, the pages and the marks are gone by then.
            ReleaseSweep.WhenAtRest(_dispatcher);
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
    /// <param name="read">What the file holds beside the settings: [S-24566] the drawings of its widgets, [S-24714] the local data of a Themia 1 file.</param>
    /// <param name="reason">What the backup of the current settings is for: an import, or [S-24988] another backup restored.</param>
    public string? ImportState(AppState incoming, in ParseResult read, BackupReason reason, out string backup)
    {
        // Before the widgets that show it are built, and only once the current settings are kept.
        var old = read.FromThemiaOne;
        var problem = ReplaceState(incoming, reason, out backup, old is null ? null : () => TakeThemiaOne(old));
        if (problem is null)
        {
            // The cards that name them hear of them.
            TakeDrawings(read.Drawings);
        }

        return problem;
    }

    /// <summary>
    /// Replace the whole state, keeping the current one beside the state file under
    /// <paramref name="reason"/>'s name first (<paramref name="backup"/>): an import ([S-497]) or a reset ([S-892]). The undo
    /// history starts again: there is no step from one whole profile to another.
    /// </summary>
    /// <param name="kept">Run once the current settings are kept and before they are replaced.</param>
    private string? ReplaceState(AppState incoming, BackupReason reason, out string backup, Action? kept = null)
    {
        ArgumentNullException.ThrowIfNull(incoming);

        backup = string.Empty;
        if (_store.Backups.Keep(State, reason, out var saved) is { } problem)
        {
            Log.Error(Scope, $"{reason} cancelled: could not keep the current settings");
            return Str.Shell_Notice_BackupFailed.Format(("reason", problem));
        }

        backup = Path.GetFileName(saved?.Path) ?? string.Empty;
        kept?.Invoke();
        Select(null);
        Clipboard.Clear();

        WidgetGrounds.Apply(incoming.Design.Background);

        var replaced = Mutate(state =>
        {
            SettingsTransfer.Apply(state, incoming);

            // [S-24620] Another profile's: nothing of the one before was let go or deleted.
            _everyView = EveryView.Of(state);

            // [S-24957] Nor was an icon anywhere before: a layout that has one on several views is resolved in this step, the settings of before kept above.
            (_homes, _iconsDoubled) = (null, false);
            _returns.Clear();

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
            Log.Error(Scope, $"{reason} failed and was taken back; the settings are as they were");
            return Str.Shell_Notice_ChangeTakenBackBody.Text();
        }

        // The imported file carries its own per-display switches ([S-845]).
        ReconcileDisplays();
        _history?.Clear(State);
        Log.Info(Scope, $"replaced the settings ({reason}); the previous ones are at {backup}");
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
        if (State.FindView(viewId) is not { } source || !AllowCreate(Themia.Core.Licensing.LicenseUsage.Counted(source.Widgets.Select(static w => w.Config)), 1))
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
    /// [S-24399] <paramref name="made"/>, the view add-view mode showed (<see cref="NewViews"/>), at the end of the order and shown on the
    /// display that showed it. Within the licence ([S-1065]), <paramref name="widgets"/> the ones it brings besides the desktop's own
    /// icons; a refusal says why in a notice. Whether it was added.
    /// </summary>
    public bool AddView(string monitorId, ViewState made, int widgets)
    {
        ArgumentNullException.ThrowIfNull(made);
        if (!AllowCreate(widgets, 1))
        {
            return false;
        }

        Mutate(state =>
        {
            state.Views.Add(made);
            state.ShowViewOn(monitorId, made.Id);
        }, undo: UndoAction.AddView);
        return true;
    }

    /// <summary>[S-901] Move a view into another's place in the order.</summary>
    public void ReorderView(string draggedId, string targetId)
        => Mutate(state => ViewOps.Reorder(state.Views, draggedId, targetId), undo: UndoAction.ReorderView);
}
