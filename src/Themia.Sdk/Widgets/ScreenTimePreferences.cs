namespace Themia.Core.Widgets;

/// <summary>
/// [S-3322] What every screen-time widget leaves out: the hidden apps. One set for the machine, not one per widget, so every
/// screen-time widget on a view adds up to the same figures. Kept with the history in <c>usage_stats.json</c> ([S-459]): app
/// keys are what the user did with their day, so they never travel with a layout, an export or a copied widget. No limits
/// ([S-457] retired, owner 2026-12-11: "remove app limit functionality").
/// </summary>
public sealed class ScreenTimePreferences
{
    /// <summary>[S-455] App keys left out of every widget.</summary>
    public HashSet<string> Hidden { get; } = new(StringComparer.Ordinal);

    public bool IsEmpty => Hidden.Count == 0;

    public ScreenTimePreferences Copy()
    {
        var copy = new ScreenTimePreferences();
        copy.Hidden.UnionWith(Hidden);
        return copy;
    }

    /// <summary>
    /// [S-3322] The preferences, cleaned the way a file is read: no blank keys, keys trimmed. A hand-edited file is repaired
    /// here, never half-applied.
    /// </summary>
    public static ScreenTimePreferences From(IEnumerable<string>? hidden)
    {
        var clean = new ScreenTimePreferences();
        foreach (var key in hidden ?? [])
        {
            if (!string.IsNullOrWhiteSpace(key))
            {
                clean.Hidden.Add(key.Trim());
            }
        }

        return clean;
    }
}
