using Themia.App.Services;
using Themia.Sdk.Devices;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-23220] This PC's saved Wi-Fi networks and its network adapters as a widget reaches them (<see cref="IWidgetHost.Networks"/>):
/// the host's one read, made again when Windows says a connection changed and on a slow cadence for the signal. UI thread only.
/// </summary>
public interface INetworkLinks
{
    /// <summary>The last read; <see cref="NetworkLinksStatus.Loading"/> until the first is in.</summary>
    NetworkLinksSnapshot Last { get; }

    /// <summary>Watch them: <paramref name="onChanged"/> runs on the UI thread after each read that changed something. Dispose to let go.</summary>
    IDisposable Watch(Ticker ticker, Action onChanged);
}
