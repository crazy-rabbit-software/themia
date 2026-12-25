using Themia.Core.Widgets;

namespace Themia.Sdk.Devices;

/// <summary>[S-23220] How the last read of this PC's networks went.</summary>
public enum NetworkLinksStatus
{
    /// <summary>None is in yet.</summary>
    Loading = 0,

    Ok = 1,

    Failed = 2,
}

/// <summary>[S-23220] This PC's Wi-Fi.</summary>
public enum WifiRadio
{
    /// <summary>It has none (or Windows' Wi-Fi service is not running).</summary>
    None = 0,

    /// <summary>Switched off, in Windows or by a key.</summary>
    Off = 1,

    On = 2,
}

/// <summary>[S-23220] One Wi-Fi network Windows has saved.</summary>
/// <param name="Name">The name of its saved profile, the network's own; what it is known by, matched exactly.</param>
/// <param name="Connected">This PC is on it now.</param>
/// <param name="Connecting">Windows is connecting to it now.</param>
/// <param name="Bars">Its signal as Windows' own bars, 0 to 5, while connected; null where Windows gives none.</param>
/// <param name="Adapter">[S-23772] The id of the adapter that is on it (<see cref="NetworkAdapterEntry.Id"/>), while connected.</param>
public readonly record struct WifiNetwork(string Name, bool Connected, bool Connecting = false, int? Bars = null, string? Adapter = null);

/// <summary>
/// [S-23220] One read of this PC's networks: the saved Wi-Fi ones and the network adapters. What is in range is not in it: Windows
/// answers that only with access to the location, which Themia does not ask for.
/// </summary>
public sealed record NetworkLinksSnapshot(NetworkLinksStatus Status, WifiRadio Radio, IReadOnlyList<WifiNetwork> Wifi, IReadOnlyList<NetworkAdapterEntry> Adapters)
{
    public static NetworkLinksSnapshot Of(NetworkLinksStatus status) => new(status, WifiRadio.None, [], []);

    /// <summary>The saved network <paramref name="name"/>, or null.</summary>
    public WifiNetwork? Saved(string name)
    {
        foreach (var network in Wifi)
        {
            if (string.Equals(network.Name, name, StringComparison.Ordinal))
            {
                return network;
            }
        }

        return null;
    }

    /// <summary>Whether <paramref name="other"/> says the same, so a read that changed nothing tells nobody.</summary>
    public bool SameAs(NetworkLinksSnapshot other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Status == other.Status && Radio == other.Radio && Wifi.SequenceEqual(other.Wifi) && Adapters.SequenceEqual(other.Adapters);
    }
}

/// <summary>
/// [S-23223] The networks an icon's page offers: the host's last read and when a new one comes, installed by the host once at start,
/// as <see cref="BluetoothList"/> is.
/// </summary>
public static class NetworkLinkList
{
    private static Func<NetworkLinksSnapshot>? _now;
    private static Func<Action, IDisposable>? _watch;

    /// <summary>The host's last read (Loading before the first, or with no host installed).</summary>
    public static NetworkLinksSnapshot Now() => Volatile.Read(ref _now)?.Invoke() ?? NetworkLinksSnapshot.Of(NetworkLinksStatus.Loading);

    /// <summary>Be told after every read that changed something, on the UI thread, until disposed. It starts no read of its own.</summary>
    public static IDisposable Watch(Action changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        return Volatile.Read(ref _watch)?.Invoke(changed) ?? Told.Never;
    }

    internal static void Install(Func<NetworkLinksSnapshot> now, Func<Action, IDisposable> watch)
    {
        ArgumentNullException.ThrowIfNull(now);
        ArgumentNullException.ThrowIfNull(watch);
        if (Interlocked.CompareExchange(ref _now, now, null) is not null)
        {
            throw new InvalidOperationException("the network list is installed once per process");
        }

        Volatile.Write(ref _watch, watch);
    }
}
