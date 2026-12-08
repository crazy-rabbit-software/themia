namespace Themia.Sdk.Devices;

/// <summary>
/// [S-17620] The peripherals' batteries a page lists (the Device batteries list's checklist): the host's last read, installed by
/// the host once at start, as the drive and Bluetooth lists are. Its own list, not the Bluetooth one: it holds device
/// containers and game controllers too, which no Bluetooth pass sees.
/// </summary>
public static class DeviceBatteryList
{
    private static Func<DeviceBatterySnapshot>? _now;

    /// <summary>The host's last read (Loading before the first, or with no host installed: a page lists none then).</summary>
    public static DeviceBatterySnapshot Now() => Volatile.Read(ref _now)?.Invoke() ?? DeviceBatterySnapshot.Loading;

    /// <summary>The host's battery source. Once per process.</summary>
    internal static void Install(Func<DeviceBatterySnapshot> now)
    {
        ArgumentNullException.ThrowIfNull(now);
        if (Interlocked.CompareExchange(ref _now, now, null) is not null)
        {
            throw new InvalidOperationException("the device battery list is installed once per process");
        }
    }
}
