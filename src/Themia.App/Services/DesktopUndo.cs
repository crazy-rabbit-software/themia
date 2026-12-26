using Themia.App.Services.Files;
using Themia.Core.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;

namespace Themia.App.Services;

/// <summary>
/// [S-5597] Ctrl+Z after a desktop delete: the items the delete sent to the Recycle Bin are put back from it to their
/// paths, as Explorer's own Undo Delete, and their icons stand where they stood (the step's layout brings them back,
/// <see cref="DesktopReconcile.Plan"/> keeps them till the items are listed again); Ctrl+Y recycles them again. The
/// step is the undo log's own ([S-885]), its files its <see cref="DesktopDeleteStep"/>; the rules are Core's
/// (<see cref="DesktopDeleteUndo"/>), the bin the host's (<see cref="RecycleBinItems"/>).
/// </summary>
/// <param name="state">The state as it is now.</param>
/// <param name="history">The one undo log; null before the desktop is up.</param>
/// <param name="owner">The window the shell's prompts stand over.</param>
internal sealed class DesktopUndo(Func<AppState> state, Func<LayoutHistory?> history, Func<nint> owner)
{
    private const string Scope = "host";

    /// <summary>How many reads of the desktop a delete's record or an undo's wait outlives without its items showing up.</summary>
    private const int Reads = 3;

    private const string RestoreNoticeKey = "desktop-restore";

    /// <summary>[S-5597] A delete asked for and not yet seen in a read of the desktop, and how many reads it has left.</summary>
    private (DesktopDeleteStep Step, int Left)? _pendingDelete;

    /// <summary>[S-5597] The keys an undo is putting back from the bin, not listed yet; null while none.</summary>
    private HashSet<string>? _restoring;

    private int _restoringReads;

    /// <summary>[S-5597] A redo's items the shell did not recycle again: known no more, so the next reconcile gives them their icons back.</summary>
    private List<string>? _survivors;

    /// <summary>[S-5597] The undo's or redo's file side declined the step (the shell's delete was cancelled): no notice of a step.</summary>
    public bool Refused { get; set; }

    /// <summary>[S-13102] The renames handed to the shell and not yet heard in a read of the desktop ([S-23206]: Tab may leave several): old and new key, and how many reads each has left.</summary>
    private readonly List<(string Old, string New, int Left)> _pendingRenames = [];

    /// <summary>[S-13102] Renames handed to the shell now: one step of the undo log once a read of the desktop hears them.</summary>
    public void ExpectRenames(IEnumerable<(string Old, string New)> pairs) => _pendingRenames.AddRange(pairs.Select(p => (p.Old, p.New, Reads)));

    /// <summary>[S-13102] The shell did not rename an item to <paramref name="renamed"/>: nothing to hear.</summary>
    public void ForgetRename(string renamed) => _pendingRenames.RemoveAll(r => DesktopItemKeys.Comparer.Equals(r.New, renamed));

    /// <summary>[S-5597] The keys an undo is putting back now, without counting a read; null while none.</summary>
    public IReadOnlySet<string>? Waiting => _restoring;

    /// <summary>
    /// [S-13102] The step of the desktop's own file operation that this read of the desktop shows done: the rename waiting,
    /// when <paramref name="plan"/> hears it; else the arrivals a paste, a drop or New › Folder brought (their landing
    /// <paramref name="spots"/> name the command), copied, moved or made. Null when the read shows none.
    /// </summary>
    public DesktopFileStep? FileStepOf(DesktopPlan plan, IReadOnlyList<DesktopLandingSpot?> spots)
    {
        bool Heard((string Old, string New, int Left) rename)
            => plan.Renames.Any(r => DesktopItemKeys.Comparer.Equals(r.Old, rename.Old) && string.Equals(r.New, rename.New, StringComparison.Ordinal));
        var heard = _pendingRenames.FindAll(Heard);
        _pendingRenames.RemoveAll(r => heard.Contains(r) || r.Left <= 1);
        for (var i = 0; i < _pendingRenames.Count; i++)
        {
            _pendingRenames[i] = _pendingRenames[i] with { Left = _pendingRenames[i].Left - 1 };
        }

        if (heard.Count > 0)
        {
            return DesktopFileUndo.Renamed([.. heard.Select(r => (r.Old, r.New))]);
        }

        DesktopLandingHint? hint = null;
        var arrived = new List<string>();
        for (var i = 0; i < spots.Count && i < plan.Arrivals.Count; i++)
        {
            if (spots[i]?.Hint is { Undo: not null } from && (hint is null || ReferenceEquals(hint, from)))
            {
                hint = from;
                arrived.Add(plan.Arrivals[i].Key);
            }
        }

        if (hint?.Undo is not { } kind || DesktopFileUndo.Record(kind, arrived, hint.Sources) is not { } step)
        {
            return null;
        }

        // [S-23885] The rest of what one command brings, seen by a later read: still that command's one step.
        if (_landedStep is { } first && ReferenceEquals(first.Hint, hint)
            && new DesktopFileStep(kind, [.. first.Step.Changes, .. step.Changes]) is var whole && history()?.Extend(first.Step, whole) == true)
        {
            _landedStep = (hint, whole);
            return null;
        }

        _landedStep = (hint, step);
        return step;
    }

    /// <summary>[S-23885] The step the last command's files are recorded in, and what named them.</summary>
    private (DesktopLandingHint Hint, DesktopFileStep Step)? _landedStep;

    /// <summary>[S-5597] A delete of <paramref name="icons"/>' files is asked for now: the record its step will carry.</summary>
    public void ExpectDelete(IReadOnlyList<DeskIcon> icons, bool permanent)
    {
        _pendingDelete = permanent
            ? null
            : DesktopDeleteUndo.Record([.. icons.Where(i => i.Kind == DeskIconKind.Item).Select(i => new DeletedDesktopItem(i.Key, i.Value))], DateTimeOffset.UtcNow) is { } step
                ? (step, Reads)
                : null;
    }

    /// <summary>
    /// [S-5597] The part of the waiting delete that <paramref name="plan"/> sees gone: the record of the step that takes
    /// their icons away, or null (it is no step of the user's then).
    /// </summary>
    public DesktopDeleteStep? DeletedBy(DesktopPlan plan)
    {
        if (_pendingDelete is not { } pending)
        {
            return null;
        }

        var gone = state().Views.SelectMany(v => v.Widgets)
            .Where(w => plan.Gone.Contains(w.Id))
            .Select(w => (w.Config as IDesktopItemConfig)?.Item)
            .OfType<string>()
            .ToHashSet(DesktopItemKeys.Comparer);
        var deleted = pending.Step.Items.Where(i => gone.Contains(i.Key)).ToList();
        if (deleted.Count == 0)
        {
            _pendingDelete = pending.Left > 1 ? (pending.Step, pending.Left - 1) : null;
            return null;
        }

        _pendingDelete = null;
        Log.Info(Scope, $"{deleted.Count} desktop item(s) went to the Recycle Bin: one undo step");
        return new DesktopDeleteStep(deleted, pending.Step.DeletedAt);
    }

    /// <summary>[S-5597] The keys still being put back for this read of the desktop; those it lists have come.</summary>
    public HashSet<string>? Restoring(IReadOnlyList<DesktopItem> listing)
    {
        if (_restoring is not { } waiting)
        {
            return null;
        }

        waiting.ExceptWith(listing.Select(i => i.Key));
        if (waiting.Count == 0 || --_restoringReads < 0)
        {
            if (waiting.Count > 0)
            {
                Log.Warn(Scope, $"{waiting.Count} item(s) put back from the Recycle Bin did not show up on the desktop");
            }

            _restoring = null;
            return null;
        }

        return waiting;
    }

    /// <summary>[S-5597] [S-13102] A step's file side, before its layout comes back. False declines the step.</summary>
    public bool Run(IUndoEffect effect, bool undo)
    {
        if (effect is DesktopFileStep files)
        {
            return RunFileStep(files, undo);
        }

        if (effect is OwnIconNameStep name)
        {
            // [S-5584] The icon gone meanwhile: the step's layout is all there is to take back.
            _ = name.Apply(state(), undo);
            return true;
        }

        if (effect is not DesktopDeleteStep step)
        {
            return true;
        }

        try
        {
            return undo ? PutBack(step) : RecycleAgain(step);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a desktop delete's files could not be undone or redone", ex);
            return true;
        }
    }

    /// <summary>
    /// [S-5597] Undo: each item the bin holds put back to its path through the bin's Restore; one whose copy is gone or
    /// whose path is taken is left, and said. The step is always taken: what was not put back loses its icon again.
    /// </summary>
    private bool PutBack(DesktopDeleteStep step)
    {
        var plan = DesktopDeleteUndo.Plan(step, RecycleBinItems.List() ?? [], Exists);
        var putting = new HashSet<string>(DesktopItemKeys.Comparer);
        var left = plan.Skipped.Count;
        foreach (var (item, from) in plan.Restore)
        {
            if (RecycleBinItems.Restore(from.Id, owner()) == RecycleBinRestore.Done)
            {
                putting.Add(item.Key);
            }
            else
            {
                left++;
            }
        }

        Log.Info(Scope, $"undo of a desktop delete: {putting.Count} item(s) put back, {left} left ({string.Join(", ", plan.Skipped.Select(s => s.Why))})");
        if (putting.Count > 0)
        {
            HostDesktopItems.Instance.Refresh();
            (_restoring ??= new HashSet<string>(DesktopItemKeys.Comparer)).UnionWith(putting);
            _restoringReads = Reads;
        }

        if (left > 0)
        {
            Notices.Show(new Notice(NoticeKind.Warning, Str.Desktop_Restore_Skipped.Plural(left))
            {
                Message = Str.Desktop_Restore_SkippedBody.Text(),
                Key = RestoreNoticeKey,
            });
        }

        return true;
    }

    /// <summary>
    /// [S-5597] Redo: the items that are back at their paths recycled again through the shell's delete, as the first
    /// time. Declined where the shell deleted none of them (its prompt cancelled); one it left keeps its icon.
    /// </summary>
    private bool RecycleAgain(DesktopDeleteStep step)
    {
        var there = step.Items.Where(i => Exists(i.Path)).ToList();
        if (there.Count == 0)
        {
            return true;
        }

        step.DeletedAt = DateTimeOffset.UtcNow;
        if (!ShellContextMenu.InvokeVerb([.. there.Select(i => i.Path)], "delete", owner()))
        {
            Log.Warn(Scope, "the shell did not delete the desktop items again; the redo is not taken");
            Refused = true;
            return false;
        }

        HostDesktopItems.Instance.Refresh();
        var survivors = there.Where(i => Exists(i.Path)).Select(i => i.Key).ToList();
        if (survivors.Count == there.Count)
        {
            Log.Info(Scope, "the desktop items were not deleted again (the prompt was cancelled); the redo is not taken");
            Refused = true;
            return false;
        }

        _survivors = survivors.Count > 0 ? survivors : null;
        return true;
    }

    /// <summary>[S-5597] A redo's survivors known no more: the reconcile after the step gives them their icons back.</summary>
    public void ForgetSurvivors()
    {
        if (_survivors is not { } survivors)
        {
            return;
        }

        _survivors = null;
        var gone = survivors.ToHashSet(DesktopItemKeys.Comparer);
        state().Desktop.Known = [.. state().Desktop.Known.Where(key => !gone.Contains(key))];
    }

    private static bool Exists(string path) => File.Exists(path) || Directory.Exists(path);

    /// <summary>
    /// [S-13102] A desktop file step taken back (or done again): its plan's operations through the shell's own file
    /// operations (their prompts and conflict dialogs, the Recycle Bin for what goes), the items they bring kept where the
    /// step's layout puts them till they are listed ([S-5597]'s wait), and a notice for what had to be left. The step is
    /// always taken: what could not be undone keeps or loses its icon with the next read.
    /// </summary>
    private bool RunFileStep(DesktopFileStep step, bool undo)
    {
        var plan = undo ? DesktopFileUndo.Undo(step, Exists) : DesktopFileUndo.Redo(step, Exists);
        Log.Info(Scope, $"{(undo ? "undo" : "redo")} of a desktop {step.Kind}: {plan.Actions.Count} operation(s), {plan.Left} left");
        if (plan.Expected.Count > 0)
        {
            (_restoring ??= new HashSet<string>(DesktopItemKeys.Comparer)).UnionWith(plan.Expected);
            _restoringReads = Reads;
        }

        foreach (var action in plan.Actions)
        {
            _ = RunFileActionAsync(action);
        }

        if (plan.Left > 0)
        {
            Notices.Show(new Notice(NoticeKind.Warning, Str.Desktop_Restore_Skipped.Plural(plan.Left))
            {
                Message = Str.Desktop_Restore_SkippedBody.Text(),
                Key = RestoreNoticeKey,
            });
        }

        return true;
    }

    /// <summary>[S-13102] One operation of an undo or a redo, through the shell (or, for a folder made again, the file system); logged when it does not go through.</summary>
    private async Task RunFileActionAsync(DesktopFileAction action)
    {
        try
        {
            var ops = HostFileOps.Instance;
            var outcome = action.Op switch
            {
                DesktopFileOp.Recycle => await ops.RecycleAsync([action.Path]).ConfigureAwait(true),
                DesktopFileOp.MoveInto when action.Folder is { } folder => await ops.MoveAsync([action.Path], folder).ConfigureAwait(true),
                DesktopFileOp.CopyInto when action.Folder is { } folder => await ops.CopyAsync([action.Path], folder).ConfigureAwait(true),
                DesktopFileOp.Rename when action.Name is { } name => await ops.RenameAsync(action.Path, name).ConfigureAwait(true),
                DesktopFileOp.MakeFolder => MakeFolder(action.Path),
                _ => FileOpOutcome.Failed,
            };
            if (outcome != FileOpOutcome.Done)
            {
                Log.Warn(Scope, $"an undo's {action.Op} on the desktop did not go through ({outcome})");
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"an undo's {action.Op} on the desktop failed", ex);
        }
    }

    /// <summary>[S-13102] A redo of New › Folder: the folder made again under its own name (empty, as it was made).</summary>
    private static FileOpOutcome MakeFolder(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
            HostDesktopItems.Instance.Refresh();
            return FileOpOutcome.Done;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Log.Warn(Scope, "a redo could not make its folder on the desktop again", ex);
            return FileOpOutcome.Failed;
        }
    }

    /// <summary>[S-13103] What the background menu's Undo line names now: the step Ctrl+Z would take back, while it is one of the desktop's file steps.</summary>
    public DesktopUndoName? Offered()
        => history() is { } log ? DesktopFileUndo.Offered(log.NextUndo, log.NextUndoEffect) : null;
}
