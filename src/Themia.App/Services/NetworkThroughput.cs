using System.Net.NetworkInformation;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;

namespace Themia.App.Services;

/// <summary>
/// [S-1190] Throughput across the machine's adapters, per adapter and in total, with session totals —
/// from the BCL's interface statistics (the same counters as <c>GetIfTable2</c>, with no P/Invoke
/// surface to keep AOT-safe).
/// <para>
/// Read by the system hub alone, once per due tick for every network widget ([S-2501]), so no tile
/// measures a rate over the few milliseconds since another one's read, and the session totals are the
/// process's, not a tile's. [S-22622] Off the UI thread, one read at a time.
/// </para>
/// </summary>
internal static class NetworkThroughput
{
    private const string Scope = "metrics";

    private static readonly ThroughputTracker Tracker = new();
    private static readonly Lock Reading = new();

    /// <summary>
    /// [S-23905] How many reads one walk of the adapters serves. Finding them (their names, states and addresses) is what a read
    /// costs, five times what their byte counters do, and it changes when a cable or a network does.
    /// </summary>
    private const int ReadsPerWalk = 10;

    /// <summary>The adapters that count, from the last walk; null asks for a walk.</summary>
    private static List<Adapter>? _adapters;
    private static int _reads;
    private static bool _heard;

    /// <summary>One counted adapter, with what of it does not move from second to second.</summary>
    private sealed record Adapter(NetworkInterface Nic, string Id, string Name, AdapterMedium Medium, string Description, long Speed);

    /// <summary>
    /// This tick's sample: totals, each counted adapter busiest first, and the session totals. Null
    /// when Windows would not report the statistics; an empty adapter list is "no connection".
    /// </summary>
    public static ThroughputSample? Read()
    {
        lock (Reading)
        {
            return ReadOne();
        }
    }

    private static ThroughputSample? ReadOne()
    {
        var now = Environment.TickCount64;
        var counters = new List<InterfaceCounters>(4);

        try
        {
            foreach (var adapter in Adapters())
            {
                var stats = adapter.Nic.GetIPStatistics();
                counters.Add(new InterfaceCounters(adapter.Id, adapter.Name, stats.BytesReceived, stats.BytesSent, adapter.Medium, adapter.Description, adapter.Speed));
            }
        }
        catch (NetworkInformationException ex)
        {
            // An adapter of the last walk may be gone: the next read finds them again.
            _adapters = null;
            Log.Warn(Scope, "could not read interface statistics", ex);
            return null;
        }
        catch (PlatformNotSupportedException ex)
        {
            Log.Warn(Scope, "interface statistics unsupported", ex);
            return null;
        }

        // Monotonic, not DateTime.Now: a clock correction between two samples would divide a real
        // byte delta by a nonsense interval.
        return Tracker.Update(counters, now);
    }

    /// <summary>The adapters that count: walked again every <see cref="ReadsPerWalk"/> reads, and at once after Windows said an address changed.</summary>
    private static List<Adapter> Adapters()
    {
        if (!_heard)
        {
            // Never given back: one handler for as long as the app runs, and it only drops the list.
            NetworkChange.NetworkAddressChanged += static (_, _) => Volatile.Write(ref _adapters, null);
            _heard = true;
        }

        if (Volatile.Read(ref _adapters) is { } known && ++_reads < ReadsPerWalk)
        {
            return known;
        }

        _reads = 0;
        var all = NetworkInterface.GetAllNetworkInterfaces();
        var names = all.Select(n => n.Name).ToList();
        var found = new List<Adapter>(4);
        foreach (var nic in all)
        {
            // [S-1192] Loopback and tunnels are the machine talking to itself; a capture mirror
            // or a filter binding re-reports the adapter beneath it.
            if (NetworkRules.Counts(
                    nic.OperationalStatus == OperationalStatus.Up,
                    nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel,
                    nic.Name,
                    nic.Description)
                && !NetworkRules.IsFilterBinding(nic.Name, names))
            {
                found.Add(new Adapter(nic, nic.Id, nic.Name, NetworkRules.MediumOf((int)nic.NetworkInterfaceType), nic.Description, Math.Max(0, nic.Speed)));
            }
        }

        Volatile.Write(ref _adapters, found);
        return found;
    }
}
