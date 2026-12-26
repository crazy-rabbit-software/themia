using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Themia.Sdk.Kit;

/// <summary>
/// [S-24181] What is drawn now, each with what is remembered of it, never keeping it: a <see cref="ConditionalWeakTable{TKey,TValue}"/> to
/// go through. The table alone also names keys nothing holds any more while they wait to be finalized; such a text throws at the first touch,
/// and everything after it is missed. Going through this one names only what something still holds.
/// </summary>
internal sealed class LiveTable<TKey, TValue>
    where TKey : class
{
    /// <summary>The weak reference is a short one: emptied the moment nothing holds the key, before it is finalized.</summary>
    private readonly ConditionalWeakTable<TKey, Entry> _all = [];

    private sealed record Entry(WeakReference<TKey> Held, TValue Value);

    public void Set(TKey key, TValue value) => _all.AddOrUpdate(key, new Entry(new WeakReference<TKey>(key), value));

    public bool TryGet(TKey key, [MaybeNullWhen(false)] out TValue value)
    {
        if (_all.TryGetValue(key, out var entry))
        {
            value = entry.Value;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>Everything something still holds, with what is remembered of it.</summary>
    public IEnumerable<(TKey Key, TValue Value)> Live()
    {
        foreach (var (_, entry) in _all)
        {
            if (entry.Held.TryGetTarget(out var key))
            {
                yield return (key, entry.Value);
            }
        }
    }
}
