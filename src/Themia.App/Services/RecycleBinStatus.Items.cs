using System.Diagnostics;
using Themia.App.Services.Files;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;

namespace Themia.App.Services;

/// <summary>
/// [S-21690] [S-21691] The Recycle Bin's items beside its one answer, and putting one back. The list is the shell's
/// (<see cref="RecycleBinItems.List"/>), walked on a thread of its own, one for every widget: only while a widget shows items
/// (<see cref="WatchItems"/>), only when the shell says the bin changed, never two at once, and never sooner after the last than
/// <see cref="RecycleBinPace"/> says. A record already read is kept, so a change costs the walk and the new records alone.
/// UI thread throughout; no name or path is ever logged.
/// </summary>
internal static partial class RecycleBinStatus
{
    private static int _itemWatchers;
    private static bool _itemsStale = true;
    private static bool _listing;

    /// <summary>The records of the last list by their copy's path. Replaced whole, so the listing thread reads one nobody changes.</summary>
    private static Dictionary<string, RecycledItem> _records = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>[S-21690] The items as last listed; null before the first answer.</summary>
    public static IReadOnlyList<RecycleBinItem>? Items { get; private set; }

    /// <summary>[S-21690] Raised on the UI thread when <see cref="Items"/> changes.</summary>
    public static event Action? ItemsChanged;

    /// <summary>[S-21690] Follow the items, a missing or stale list asked for once. Dispose to stop (twice is once).</summary>
    public static IDisposable WatchItems()
    {
        _itemWatchers++;
        ListItems();
        return new ItemWatcher();
    }

    private static void ItemsStale()
    {
        _itemsStale = true;
        ListItems();
    }

    private static void ListItems()
    {
        if (_itemsStale && _itemWatchers > 0 && !_listing)
        {
            _ = ListItemsAsync();
        }
    }

    /// <summary>One list, the pause after it, and one more if the bin changed meanwhile.</summary>
    private static async Task ListItemsAsync()
    {
        _listing = true;
        _itemsStale = false;
        var known = _records;
        var began = Stopwatch.GetTimestamp();
        try
        {
            var listed = await OnOwnThreadAsync(() => RecycleBinItems.List(known)).ConfigureAwait(true);
            var took = Stopwatch.GetElapsedTime(began);
            if (listed is not null)
            {
                Log.Debug(Scope, $"{listed.Count} item(s) listed in {took.TotalMilliseconds:0} ms");
                Take(listed);
            }

            await Task.Delay(RecycleBinPace.Pause(took)).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "listing the Recycle Bin failed", ex);
        }
        finally
        {
            _listing = false;
        }

        ListItems();
    }

    private static void Take(IReadOnlyList<RecycledItem> listed)
    {
        var records = new Dictionary<string, RecycledItem>(listed.Count, StringComparer.OrdinalIgnoreCase);
        foreach (var item in listed)
        {
            records[item.Id] = item;
        }

        var same = Items is not null && records.Count == _records.Count && records.Keys.All(_records.ContainsKey);
        _records = records;
        if (same)
        {
            return;
        }

        Items = [.. records.Values.Select(i => i.Shown())];
        ItemsChanged?.Invoke();
    }

    /// <summary>
    /// [S-21691] Put one item back as the bin's Restore does, on a thread of its own (the shell may ask about a name that is taken).
    /// The list and the answer are asked again after it. Never throws.
    /// </summary>
    public static async Task<RecycleBinRestore> RestoreAsync(string id)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        RecycleBinRestore outcome;
        try
        {
            outcome = await OnOwnThreadAsync(() => RecycleBinItems.Restore(id, 0)).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            // Reached from a click: nothing above may see it.
            Log.Error(Scope, "putting an item back from the Recycle Bin failed", ex);
            outcome = RecycleBinRestore.Refused;
        }

        BinChanged();
        return outcome;
    }

    private sealed class ItemWatcher : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                _itemWatchers--;
            }
        }
    }
}
