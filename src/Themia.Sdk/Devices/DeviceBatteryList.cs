namespace Themia.Sdk.Devices;

/// <summary>
/// [S-17620] The peripherals' batteries a page lists (the Device batteries list's checklist): the host's last read, and when a new
/// one comes ([S-17624]), installed by the host once at start, as the drive and Bluetooth lists are. Its own list, not the
/// Bluetooth one: it holds device containers and game controllers too, which no Bluetooth pass sees.
/// </summary>
public static class DeviceBatteryList
{
    private static Func<DeviceBatterySnapshot>? _now;
    private static Func<Action, IDisposable>? _watch;

    /// <summary>The host's last read (Loading before the first, or with no host installed: a page lists none then).</summary>
    public static DeviceBatterySnapshot Now() => Volatile.Read(ref _now)?.Invoke() ?? DeviceBatterySnapshot.Loading;

    /// <summary>
    /// [S-17624] Be told after every read the host makes (<paramref name="changed"/> on the UI thread, until the watch is disposed):
    /// a page built before the first read came lists its devices then. It starts no read of its own: the widgets' watches do.
    /// With no host installed (a test) nothing is ever told.
    /// </summary>
    public static IDisposable Watch(Action changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        return Volatile.Read(ref _watch)?.Invoke(changed) ?? Told.Never;
    }

    /// <summary>The host's battery source: its last read and its reads. Once per process.</summary>
    internal static void Install(Func<DeviceBatterySnapshot> now, Func<Action, IDisposable> watch)
    {
        ArgumentNullException.ThrowIfNull(now);
        ArgumentNullException.ThrowIfNull(watch);
        if (Interlocked.CompareExchange(ref _now, now, null) is not null)
        {
            throw new InvalidOperationException("the device battery list is installed once per process");
        }

        Volatile.Write(ref _watch, watch);
    }
}
