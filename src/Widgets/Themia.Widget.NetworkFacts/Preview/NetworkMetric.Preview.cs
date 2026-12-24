using Themia.App.Services.SystemData;
using Themia.App.Widgets.Details;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Readings;

namespace Themia.Widget.NetworkFacts;

/// <summary>Debug renders only (Preview/, [S-11850]): the states of a network fact, made up from nothing of any machine.</summary>
internal sealed partial class NetworkMetricPart
{
    private const long Mb = 1L << 20;

    public override IReadOnlyList<PreviewRead> PreviewReads => [.. States.Where(s => s.State != "gone" || key != NetworkDetailRules.PublicAddressKey)];

    /// <summary>A public address has no adapter of its own to be gone.</summary>
    private IReadOnlyList<PreviewRead> States =>
    [
        Shown("reading", () => new NetworkRead(null, new Dictionary<string, string>(), default)),
        Shown("offline", () => Made([]) with { Span = Hour(3600, 0) }),
        Shown("gone", () => Made([Wifi()]) with { Adapter = "dock", AdapterName = "Ethernet" }),
        Shown("noanswer", () => Made([Wifi() with { LinkBitsPerSecond = 0 }]) with { Addresses = new Dictionary<string, string>(), Public = new PublicAddressReading(PublicAddressState.Failed) }),
        Shown("started", () => Made([Wifi() with { Down = 800 * 1024 }], (long)Hour(90, Mb).Moved) with { Span = Hour(90, Mb), Running = TimeSpan.FromSeconds(90) }),
        Shown("idle", () => Made([Wifi() with { Down = 0, Up = 0 }]) with { Span = Hour(3600, 0) }),
        Shown("slow", () => Made([Wifi() with { LinkBitsPerSecond = 6_500_000, Down = 700 * 1024 }]) with { Span = Hour(3600, 750 * 1024) }),
        Shown("busy", () => Made([Wifi() with { Down = 108 * Mb, Up = 888 * 1024 }], 888_888 * Mb) with { Span = Hour(3600, 108 * Mb), Public = new PublicAddressReading(PublicAddressState.Known, "2001:db8:85a3:1f2:ae3:8a2e:370:7334") }),
    ];

    private PreviewRead Shown(string state, Func<NetworkRead> read) => new(state, () => NetworkCards.Of(Strings.Current, key, read()));

    private static InterfaceRate Wifi() => new("wifi", "Wi-Fi", 3 * Mb, 300 * 1024, 0, 0, AdapterMedium.Wireless, LinkBitsPerSecond: 1_200_000_000);

    private static NetworkRead Made(IReadOnlyList<InterfaceRate> adapters, long moved = 7000 * Mb) => new(
        new ThroughputSample(adapters.Sum(a => a.Down), adapters.Sum(a => a.Up), adapters, moved, moved / 11),
        new Dictionary<string, string> { ["wifi"] = "192.168.1.42" },
        new PublicAddressReading(PublicAddressState.Known, "203.0.113.24")) { Running = TimeSpan.FromHours(7) };

    /// <summary>The last <paramref name="seconds"/> at <paramref name="rate"/> bytes a second.</summary>
    private static MeterSpan Hour(int seconds, double rate)
    {
        var track = new MeterSpanTrack(MeterTiming.MaxSpanSeconds, 1);
        track.Take([.. Enumerable.Range(0, seconds).Select(i => rate * (0.7 + (0.3 * Math.Sin(i / 240d))))], seconds);
        return track.Read();
    }
}
