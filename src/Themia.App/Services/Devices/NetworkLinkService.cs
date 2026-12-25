using System.Net.NetworkInformation;
using Microsoft.UI.Dispatching;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Windows.Networking.Connectivity;

namespace Themia.App.Services.Devices;

/// <summary>
/// [S-23220] [S-23222] This PC's saved Wi-Fi networks and its network adapters, read once for every icon that stands for one:
/// single-flight on the pool and only while one is watched, when Windows says a connection changed, and every
/// <see cref="Cadence"/> for the signal, which nothing tells of. UI thread only, except the read itself.
/// </summary>
internal sealed class NetworkLinkService : INetworkLinks
{
    private const string Scope = "network-links";

    /// <summary>How often the signal is read again; a change of connection is told of at once.</summary>
    internal static readonly TimeSpan Cadence = TimeSpan.FromSeconds(30);

    private static NetworkLinkService? _shared;

    private readonly DispatcherQueue _dispatcher;
    private readonly List<Watcher> _watchers = [];
    private readonly List<Watcher> _listeners = [];
    private WlanSession? _wlan;
    private IDisposable? _tick;
    private bool _busy;
    private bool _again;

    /// <summary>The network Windows is connecting to now, by its notices; null for none.</summary>
    private string? _connecting;

    /// <summary>[S-23222] The network the user asked for here: its failure is said, one of Windows' own attempts is not.</summary>
    private string? _asked;

    private NetworkLinkService(DispatcherQueue dispatcher) => _dispatcher = dispatcher;

    /// <summary>The one service, made on first use from the UI thread.</summary>
    public static NetworkLinkService Shared => _shared ??= new NetworkLinkService(
        DispatcherQueue.GetForCurrentThread() ?? throw new InvalidOperationException("the network service is made on the UI thread"));

    public NetworkLinksSnapshot Last { get; private set; } = NetworkLinksSnapshot.Of(NetworkLinksStatus.Loading);

    public IDisposable Watch(Ticker ticker, Action onChanged)
    {
        ArgumentNullException.ThrowIfNull(ticker);
        ArgumentNullException.ThrowIfNull(onChanged);
        var watcher = new Watcher(onChanged, Leave);
        _watchers.Add(watcher);
        if (_watchers.Count == 1)
        {
            _wlan = WlanSession.Open();
            _wlan?.Listen(OnNotice);
            NetworkChange.NetworkAddressChanged += OnAddresses;

            // The ticker fires at once on subscribe: that is the first read.
            _tick = ticker.SubscribeUnscoped(Cadence, Refresh);
        }

        return watcher;
    }

    /// <summary>[S-23223] Be told after every read that changed something, for a page: no watcher, it starts no read.</summary>
    public IDisposable Listen(Action told)
    {
        ArgumentNullException.ThrowIfNull(told);
        var listener = new Watcher(told, l => _listeners.Remove(l));
        _listeners.Add(listener);
        return listener;
    }

    /// <summary>[S-23222] Connect to the saved Wi-Fi network <paramref name="name"/>. A notice says when it does not come about.</summary>
    public async Task ConnectAsync(string name)
    {
        _asked = name;
        if (!await RunAsync(session => session.Connect(name)).ConfigureAwait(true))
        {
            Failed(name);
        }
    }

    /// <summary>[S-23222] Leave the Wi-Fi network <paramref name="name"/>, on the adapter that is on it.</summary>
    public async Task DisconnectAsync(string name)
    {
        if (!await RunAsync(session => ConnectedNow().Where(c => c.Name == name).ToList() is { Count: > 0 } on && on.All(c => session.Disconnect(c.Adapter))).ConfigureAwait(true))
        {
            Notices.Show(new Notice(NoticeKind.Info, Str.Desktop_Thing_NotDisconnected.Format(("name", name))));
        }

        Refresh();
    }

    /// <summary>Run <paramref name="act"/> on the pool in the watched session, or one of its own.</summary>
    private async Task<bool> RunAsync(Func<WlanSession, bool> act)
    {
        var held = _wlan;
        try
        {
            return await Task.Run(() =>
            {
                if (held is not null)
                {
                    return act(held);
                }

                using var own = WlanSession.Open();
                return own is not null && act(own);
            }).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "Windows' Wi-Fi service failed a command", ex);
            return false;
        }
    }

    private void Failed(string name)
    {
        _asked = null;
        Notices.Show(new Notice(NoticeKind.Info, Str.Desktop_Thing_NotJoined.Format(("name", name))));
    }

    /// <summary>A notice of the Wi-Fi service, on a thread of Windows'.</summary>
    private void OnNotice(WlanNotice notice) => _dispatcher.TryEnqueue(() =>
    {
        try
        {
            switch (notice.Code)
            {
                case WlanNative.AcmConnectionStart:
                    _connecting = notice.Profile;
                    break;
                case WlanNative.AcmConnectionComplete or WlanNative.AcmConnectionAttemptFail:
                    _connecting = null;
                    if (_asked is { } asked && string.Equals(asked, notice.Profile, StringComparison.Ordinal))
                    {
                        _asked = null;
                        if (!notice.Succeeded)
                        {
                            Failed(asked);
                        }
                    }

                    break;
                case WlanNative.AcmDisconnected or WlanNative.AcmProfileChange or WlanNative.AcmProfileNameChange
                    or WlanNative.AcmInterfaceArrival or WlanNative.AcmInterfaceRemoval:
                    break;
                default:
                    return;
            }

            Refresh();
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a change of the Wi-Fi was not taken", ex);
        }
    });

    private void OnAddresses(object? sender, EventArgs args) => _dispatcher.TryEnqueue(Refresh);

    private void Refresh()
    {
        if (_watchers.Count == 0)
        {
            return;
        }

        if (_busy)
        {
            _again = true;
            return;
        }

        _busy = true;
        _ = ReadAsync(_wlan, _connecting);
    }

    private async Task ReadAsync(WlanSession? wlan, string? connecting)
    {
        NetworkLinksSnapshot read;
        try
        {
            read = await Task.Run(() => Read(wlan, connecting)).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "this PC's networks could not be read", ex);
            read = NetworkLinksSnapshot.Of(NetworkLinksStatus.Failed);
        }

        _busy = false;
        if (_watchers.Count == 0)
        {
            return;
        }

        if (!read.SameAs(Last))
        {
            Last = read;
            foreach (var watcher in _watchers.Concat(_listeners).ToArray())
            {
                watcher.Tell();
            }
        }

        if (_again)
        {
            _again = false;
            Refresh();
        }
    }

    private static NetworkLinksSnapshot Read(WlanSession? wlan, string? connecting)
    {
        var (radio, saved) = wlan?.Read() ?? (WifiRadio.None, []);
        var on = radio == WifiRadio.On ? ConnectedNow() : [];
        return new(NetworkLinksStatus.Ok, radio,
            [.. saved.Select(name =>
            {
                var here = on.FindIndex(c => string.Equals(c.Name, name, StringComparison.Ordinal));
                return new WifiNetwork(name, here >= 0, here < 0 && string.Equals(connecting, name, StringComparison.Ordinal), here >= 0 ? on[here].Bars : null, here >= 0 ? on[here].Adapter.ToString("B") : null);
            })],
            NetworkAdapterWalk.Now());
    }

    /// <summary>The Wi-Fi networks this PC is on: the name, the adapter and the bars, as Windows' connections have them (no access to the location needed).</summary>
    private static List<(string Name, Guid Adapter, int? Bars)> ConnectedNow()
    {
        var on = new List<(string, Guid, int?)>();
        foreach (var profile in NetworkInformation.GetConnectionProfiles())
        {
            if (profile.IsWlanConnectionProfile && profile.GetNetworkConnectivityLevel() != NetworkConnectivityLevel.None)
            {
                on.Add((profile.WlanConnectionProfileDetails.GetConnectedSsid() is { Length: > 0 } ssid ? ssid : profile.ProfileName, profile.NetworkAdapter.NetworkAdapterId, profile.GetSignalBars()));
            }
        }

        return on;
    }

    private void Leave(Watcher watcher)
    {
        _watchers.Remove(watcher);
        if (_watchers.Count > 0)
        {
            return;
        }

        NetworkChange.NetworkAddressChanged -= OnAddresses;
        _tick?.Dispose();
        _tick = null;
        _wlan?.Dispose();
        _wlan = null;
        _connecting = null;
        _again = false;
        Last = NetworkLinksSnapshot.Of(NetworkLinksStatus.Loading);
    }

    private sealed class Watcher(Action told, Action<Watcher> leave) : IDisposable
    {
        private bool _disposed;

        public void Tell()
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                told();
            }
            catch (Exception ex)
            {
                Log.Error(Scope, "an icon failed to take a new read of the networks", ex);
            }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                leave(this);
            }
        }
    }
}
