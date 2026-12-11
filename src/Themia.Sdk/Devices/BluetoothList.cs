using Themia.Core.Widgets;

namespace Themia.Sdk.Devices;

/// <summary>
/// [S-16660] [S-16664] The paired Bluetooth devices a page lists (a Bluetooth list's checklist, a Bluetooth device's choice): the
/// host's last pass over the radios, and when a new one comes, installed by the host once at start, as the drive list is.
/// </summary>
public static class BluetoothList
{
    private static Func<BluetoothSnapshot>? _now;
    private static Func<Action, IDisposable>? _watch;

    /// <summary>The host's last pass (Loading before the first, or with no host installed: a page lists none then).</summary>
    public static BluetoothSnapshot Now() => Volatile.Read(ref _now)?.Invoke() ?? BluetoothSnapshot.Of(BluetoothStatus.Loading);

    /// <summary>
    /// [S-16664] Be told after every pass the host makes (<paramref name="changed"/> on the UI thread, until the watch is disposed):
    /// a page built before the first pass came lists its devices then. It starts no pass of its own: the widgets' watches do.
    /// With no host installed (a test) nothing is ever told.
    /// </summary>
    public static IDisposable Watch(Action changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        return Volatile.Read(ref _watch)?.Invoke(changed) ?? Told.Never;
    }

    /// <summary>The host's Bluetooth service: its last pass and its passes. Once per process.</summary>
    internal static void Install(Func<BluetoothSnapshot> now, Func<Action, IDisposable> watch)
    {
        ArgumentNullException.ThrowIfNull(now);
        ArgumentNullException.ThrowIfNull(watch);
        if (Interlocked.CompareExchange(ref _now, now, null) is not null)
        {
            throw new InvalidOperationException("the Bluetooth list is installed once per process");
        }

        Volatile.Write(ref _watch, watch);
    }
}

/// <summary>A watch with no host behind it: nothing to let go of.</summary>
internal sealed class Told : IDisposable
{
    public static readonly Told Never = new();

    public void Dispose()
    {
        // ignore: nothing was watched.
    }
}
