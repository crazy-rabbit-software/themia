using Microsoft.UI.Dispatching;
using Themia.Core.Diagnostics;

namespace Themia.App.Services;

/// <summary>
/// [S-1882] Hand the memory of widgets taken off a surface back as soon as they go, not whenever the
/// collector next happens to run.
/// <para>
/// A widget card is a few managed wrappers over a large native tree: the XAML elements, their
/// composition visuals, text layouts and bitmaps. The native side is released only when the wrappers
/// are collected, and the collector runs on <i>managed</i> allocation, of which a widget layer makes
/// almost none. So a view switch left every card of the old view alive natively until some later
/// collection, and switching through views piled them up: the process grew by about 100 MB per pass
/// over the showcase views and never came back down. One collection after the pass that released the
/// cards, at low priority so the new view is laid out and drawn first, frees them in one go. Requests
/// in a burst (a view switch on two displays, a multi-delete) share one collection.
/// </para>
/// <para>
/// [S-23904] That collection takes the cards; what the change left behind it does not: the collector keeps the memory of a burst
/// (a gallery's cards, a wallpaper decoded at the display's size) committed for the next one, which on a desktop that
/// only ticks never comes, and what a finalizer lets go is free only at the collection after. So once
/// <see cref="RestAfter"/> has passed with nothing built, released or arranged, one more collection compacts what is left and gives the rest back to
/// Windows.
/// </para>
/// </summary>
internal static class ReleaseSweep
{
    private const string Scope = "memory";

    /// <summary>[S-23904] How long nothing has changed before the desktop counts as at rest: a collection that stops every thread for some tens of milliseconds runs where nobody waits.</summary>
    private static readonly TimeSpan RestAfter = TimeSpan.FromSeconds(6);

    /// <summary>A sweep is queued and has not run yet. UI thread only.</summary>
    private static bool _queued;

    private static HeldTimer? _rest;

    /// <summary>[S-23904] Whether the user is arranging the desktop: the end of it asks again. UI thread only.</summary>
    public static Func<bool> Busy { get; set; } = static () => false;

    /// <summary>[S-23904] What was built, released or arranged is done with: give what it left behind back once the desktop has been at rest. UI thread only.</summary>
    public static void WhenAtRest(DispatcherQueue dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        _rest ??= new HeldTimer(dispatcher, Rest);
        _rest.Start(RestAfter);
    }

    private static void Rest()
    {
        if (!Busy())
        {
            _ = Task.Run(GiveBack); // ignore: it logs what it throws
        }
    }

    /// <summary>
    /// Twice, because a XAML object's native half goes with its finalizer: the first collection finds the wrappers, the second what they held.
    /// Off the UI thread, which would wait for finalizers that need it.
    /// </summary>
    private static void GiveBack()
    {
        try
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: false);
            GC.WaitForPendingFinalizers();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "giving unused memory back failed", ex);
        }
    }

    /// <summary>Cards were taken off a surface: collect once the dispatcher has nothing more urgent to do.</summary>
    public static void Request(DispatcherQueue dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);

        if (_queued)
        {
            return;
        }

        _queued = dispatcher.TryEnqueue(DispatcherQueuePriority.Low, Sweep);
    }

    private static void Sweep()
    {
        _queued = false;

        // Not blocking: a background collection, so the surface keeps drawing while it runs. The
        // finalizers it queues release the native trees.
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: false);
    }
}
