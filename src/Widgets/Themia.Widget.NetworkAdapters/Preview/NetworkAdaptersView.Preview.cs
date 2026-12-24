using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.Widget.NetworkAdapters;

/// <summary>
/// Debug renders only: <c>sample</c> is the host's sample PC's adapters (<c>--machine sample</c>: the view has no sample of its own);
/// <c>idle</c> a PC whose adapters move nothing, one without an address, one with a long name; <c>none</c> no adapter to show.
/// </summary>
internal sealed partial class NetworkAdaptersView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "idle", "none"];

    public Task ShowPreviewStateAsync(string state)
    {
        _held = state switch
        {
            "idle" => (true,
                new ThroughputSample(0, 0,
                [
                    new InterfaceRate("{E}", "Ethernet", 0, 0, 0, 0, AdapterMedium.Ethernet, LinkBitsPerSecond: 1_000_000_000),
                    new InterfaceRate("{T}", "Thunderbolt Networking Dock 2", 0, 0, 12L << 20, 3L << 20, AdapterMedium.Ethernet),
                    new InterfaceRate("{W}", "Wi-Fi", 0, 0, 2_861L << 20, 318L << 20, AdapterMedium.Wireless, LinkBitsPerSecond: 1_201_000_000),
                ], 0, 0),
                new Dictionary<string, string> { ["{E}"] = "192.168.1.40", ["{W}"] = "192.168.1.42" }),
            "none" => (true, new ThroughputSample(0, 0, [], 0, 0), new Dictionary<string, string>()),
            _ => default,
        };
        Show();
        return Task.CompletedTask;
    }
}
