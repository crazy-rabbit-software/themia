using Themia.Core.Widgets;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-1389] [S-4863] The Recycle Bin as a widget asks for it (<see cref="IWidgetHost.RecycleBin"/>):
/// the host's one process-wide answer (how full the bin is, asked when the shell says it changed,
/// never on a clock) and Windows' own empty, so any number of widgets showing the bin cost one query
/// and agree on whether an empty is under way. UI thread throughout.
/// </summary>
public interface IRecycleBin
{
    /// <summary>The last answer, or null when none has come back yet.</summary>
    RecycleBinState? Current { get; }

    /// <summary>Windows is emptying the bin (its dialog may be up): a second empty is not offered.</summary>
    bool Emptying { get; }

    /// <summary>Raised on the UI thread when <see cref="Current"/> or <see cref="Emptying"/> changes.</summary>
    event Action? Changed;

    /// <summary>Show the bin: changes are followed from now on, a missing or stale answer is asked for once. Dispose to stop (twice is once).</summary>
    IDisposable Watch();

    /// <summary>
    /// [S-21690] The bin's items as last listed, in no order; null before the first answer. A failed listing keeps the last one.
    /// </summary>
    IReadOnlyList<RecycleBinItem>? Items { get; }

    /// <summary>[S-21690] Raised on the UI thread when <see cref="Items"/> changes.</summary>
    event Action? ItemsChanged;

    /// <summary>
    /// [S-21690] Follow the bin's items: listed off the UI thread once now where the last list is missing or stale, and again when the
    /// shell says the bin changed, never on a clock. A large bin takes a while: hold it only while items are shown. Dispose to stop
    /// (twice is once).
    /// </summary>
    IDisposable WatchItems();

    /// <summary>[S-21691] Put one item (<see cref="RecycleBinItem.Id"/>) back where it was deleted from, as the bin's own Restore does. Never throws.</summary>
    Task<RecycleBinRestore> RestoreAsync(string id);

    /// <summary>Empty the bin on every drive the way Explorer does, Windows asking first. Does nothing unless an empty is offered; never throws.</summary>
    Task EmptyAsync();
}
