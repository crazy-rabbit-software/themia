using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;

namespace Themia.App.Services;

/// <summary>
/// Notices, undo and the start-up guard: the host's side of [S-880]..[S-893].
/// <list type="bullet">
/// <item>[S-880] Notices go to the display under the pointer (the one the user is looking at).</item>
/// <item>[S-884] The undo history sits beside <see cref="Mutate"/>, the single write path: every
/// mutation is committed to it, and so is the end of a drag or resize, which writes geometry in place.</item>
/// <item>[S-890] The crash-loop guard counts the start before the surfaces are built and clears the
/// count once they have laid out; a start after repeated failures pauses every widget.</item>
/// <item>[S-892] Reset all settings: the current ones kept beside the state file, then the first-run desktop.</item>
/// </list>
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>Notices that offer to undo replace one another, and the "Undid …" that follows them.</summary>
    private const string UndoNoticeKey = "undo";

    /// <summary>[S-884] The one undo history, the writer's (<see cref="StateWriter.History"/>).</summary>
    private LayoutHistory? _history => _writer.History;
    private StartWatch? _start;

    /// <summary>[S-890] Safe mode's notice while it stands, so it goes when the last paused widget is started ([S-20081]).</summary>
    private Notice? _safeNotice;

    /// <summary>[S-3509] There is a step to undo: the edit bar's Undo is live.</summary>
    public bool CanUndo => _history?.CanUndo ?? false;

    /// <summary>[S-3509] There is a step to redo: the edit bar's Redo is live.</summary>
    public bool CanRedo => _history?.CanRedo ?? false;

    /// <summary>[S-890] This start is a safe one: widgets are paused until the user starts them.</summary>
    public bool SafeMode => _start?.Safe ?? false;

    // -----------------------------------------------------------------------------------------
    // Start-up
    // -----------------------------------------------------------------------------------------

    /// <summary>[S-890] Count this start and connect the notice pipeline; before any surface exists.</summary>
    private void BeginStartGuard()
    {
        Notices.Connect(_dispatcher, RouteNotice);

        _start = new StartWatch(new BootGuard(Path.Combine(Path.GetDirectoryName(_store.Path) ?? string.Empty, BootGuard.FileName)), paused: Restarted is { Paused: true });
        WatchFrames();
        WidgetCard.StartPaused = SafeMode;
    }

    /// <summary>
    /// [S-884]/[S-890] The surfaces exist: the undo history starts from the desktop as built, and
    /// the start counts as good once every surface has laid its cards out — or, in safe mode, says
    /// why nothing is running.
    /// </summary>
    private void AfterSurfacesBuilt()
    {
        _writer.StartHistory();

        // [S-24322] The starting layout is up only because the user's could not be read: said, since what is changed now is not kept.
        if (_store.IsUnread)
        {
            Notices.Show(new Notice(NoticeKind.Warning, Str.Shell_Notice_LayoutUnreadTitle.Text())
            {
                Message = Str.Shell_Notice_LayoutUnreadBody.Text(),
                Sticky = true,
            });
        }

        if (SafeMode)
        {
            PauseLog.Shared.Began(PauseReason.SafeMode, "the last starts never finished; every widget waits for Start");
            _safeNotice = new Notice(NoticeKind.Warning, Str.Shell_Notice_PausedTitle.Text())
            {
                Message = Str.Shell_Notice_PausedBody.Format(("tab", Str.Common_General.Text())),
                Action = new NoticeAction(Str.Shell_Notice_StartWidgets.Text(), StartPausedWidgets),
                Sticky = true,
            };
            Notices.Show(_safeNotice);
            return;
        }

        NoteSurfaces();
    }

    /// <summary>
    /// [S-20080] A surface laid out, closed or was held: the start is good once none of the surfaces up now still
    /// waits. Read fresh, so one that closed before it was drawn (a display change at sign-in) is simply not asked.
    /// </summary>
    internal void NoteSurfaces() => _start?.Surfaces(_windows.Select(w => w.HasLaidOut));

    /// <summary>[S-890] The user asked: start every paused widget, and count the start as good if they come up.</summary>
    private void StartPausedWidgets()
    {
        WidgetCard.StartPaused = false;
        foreach (var window in _windows)
        {
            window.StartPausedCards();
        }

        // Attach runs synchronously in StartPausedCards: reaching here means none of them took the
        // process down, so the next start is an ordinary one.
        EndSafeModeIfStarted();
    }

    /// <summary>
    /// [S-20081] A paused widget was started, by its own Start or with all the others: with none left paused safe mode
    /// is over, so no view switched to and no widget added comes up paused, and nor does the next start.
    /// </summary>
    internal void EndSafeModeIfStarted()
    {
        if (_start?.Started(_windows.Sum(w => w.PausedCards)) != true)
        {
            return;
        }

        WidgetCard.StartPaused = false;
        PauseLog.Shared.Ended(PauseReason.SafeMode, "every widget here was started");

        if (_safeNotice is { } notice)
        {
            _safeNotice = null;
            foreach (var window in _windows)
            {
                window.DismissNotice(notice.Id);
            }
        }
    }

    // -----------------------------------------------------------------------------------------
    // Notices
    // -----------------------------------------------------------------------------------------

    /// <summary>[S-880] The display the user is looking at: the one under the pointer, else the first one up.</summary>
    private void RouteNotice(Notice notice)
    {
        var surface = SurfaceUnderCursor() is { IsAlive: true } under ? under : _windows.FirstOrDefault(w => w.IsAlive);
        surface?.ShowNotice(notice);
    }

    // -----------------------------------------------------------------------------------------
    // Undo
    // -----------------------------------------------------------------------------------------

    /// <summary>[S-887] The system changed the layout (a view made for a new display): adopt it, do not offer it as an undo.</summary>
    private void AdoptLayout() => _history?.Rebase(State);

    /// <summary>[S-885] Ctrl+Z.</summary>
    public void Undo() => Step(undo: true);

    /// <summary>[S-885] Ctrl+Y or Ctrl+Shift+Z.</summary>
    public void Redo() => Step(undo: false);

    private void Step(bool undo)
    {
        if (_history is null)
        {
            return;
        }

        // A ghost on screen is the step in progress: backing out of it is what Ctrl+Z means then.
        if (undo && Placing is not null)
        {
            CancelPlacement();
            return;
        }

        // [S-5597] A step that did something outside the state (a desktop delete's files) does that first.
        DeskUndo.Refused = false;
        var action = undo ? _history.Undo(State, effect => DeskUndo.Run(effect, undo: true)) : _history.Redo(State, effect => DeskUndo.Run(effect, undo: false));
        if (DeskUndo.Refused)
        {
            return;
        }

        if (action is not { } done)
        {
            Notices.Show(new Notice(NoticeKind.Info, undo ? Str.Shell_Undo_NothingToUndo.Text() : Str.Shell_Undo_NothingToRedo.Text()) { Key = UndoNoticeKey });
            return;
        }

        // A view taken away by the undo leaves its display without one: give it an existing one, as
        // at startup ([S-1705]), without making that an undo step of its own.
        DisplayPlan.AssignViews(State, DisplayViewKeys());
        ForgetMetrics();
        ForgetFences();

        // [S-20891] The scaled arrangements follow the views as the step left them, and what follows works on the views as shown.
        _ = RefreshScaled(); // ignore: every surface is drawn after this whatever moved
        try
        {
            OpenShown();

            // [S-5520] A widget the step brought back whose item has gone from the desktop goes again ([S-5597]: one being put back stays).
            DeskUndo.ForgetSurvivors();

            // [S-24951] An icon the step brought back to its view leaves the one it went to since.
            OneViewPerIcon(State);
            ReconcileDesktopAfterStep();

            // [S-855] What the step brought back is clear of the taskbars of the displays showing it now.
            SettleOnWorkAreas();

            // [S-19951] What the step brought back or let go wears its fence's look, or the desktop's.
            DressIcons();
            CloseShown();
            FollowEveryView();
            NoteHomes(State);
        }
        finally
        {
            // [S-20895] No view is left working on a scaled arrangement, whatever threw.
            _scaled.Drop();
        }

        _ = RefreshScaled(); // ignore: every surface is drawn after this whatever moved
        _history.Rebase(State);

        // [S-15660] The step restored the state outside a write: the writer marks it again and the surfaces draw it whole.
        _writer.Rebase();
        _writer.SaveSoon();
        ChangeSelection(Selection.Prune(State));
        StateChanged?.Invoke(_writer.TakeChange());

        var version = _history.Version;
        Notices.Show(new Notice(NoticeKind.Info, undo ? UndoText.Undid(done) : UndoText.Redid(done))
        {
            Key = UndoNoticeKey,
            Action = new NoticeAction(undo ? Str.Shell_Undo_Redo.Text() : Str.Shell_Undo_Undo.Text(), () => StepIfCurrent(version, undo: !undo)),
        });
    }

    /// <summary>
    /// [S-881] Tell the user what a destructive command did and offer to take it back. The offer is
    /// good only while nothing else has changed the layout ([S-885] <see cref="LayoutHistory.Version"/>).
    /// </summary>
    private void OfferUndo(string title)
    {
        if (_history is null)
        {
            return;
        }

        var version = _history.Version;
        Notices.Show(new Notice(NoticeKind.Info, title)
        {
            Key = UndoNoticeKey,
            Action = new NoticeAction(Str.Shell_Undo_Undo.Text(), () => StepIfCurrent(version, undo: true)),
        });
    }

    private void StepIfCurrent(long version, bool undo)
    {
        if (_history?.Version != version)
        {
            Notices.Show(new Notice(NoticeKind.Info, Str.Shell_Undo_Stale.Text())
            {
                Message = Str.Shell_Undo_StaleBody.Format(("keys", KeyChordText.Format(KeyChord.Ctrl(ChordKey.Z)))),
                Key = UndoNoticeKey,
            });
            return;
        }

        Step(undo);
    }

    // -----------------------------------------------------------------------------------------
    // Reset
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// [S-892] Return every setting to a fresh profile's: the first-run desktop ([S-893]), default
    /// appearance and preferences. The current settings are kept beside the state file first, and
    /// (<paramref name="backup"/>) and if they cannot be, nothing is reset. Accounts, notes, tasks
    /// and habits are their own files and are left alone. Returns null on success, otherwise why
    /// nothing changed: settings › Back up &amp; reset says which under its line ([S-3578]).
    /// </summary>
    public string? ResetAll(out string backup) => ReplaceState(AppState.CreateDefault(), BackupReason.Reset, out backup);
}
