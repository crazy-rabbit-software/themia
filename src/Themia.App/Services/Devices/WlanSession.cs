using System.Runtime.InteropServices;
using Themia.Core.Diagnostics;
using Themia.Sdk.Devices;

namespace Themia.App.Services.Devices;

/// <summary>[S-23220] What Windows' Wi-Fi service said of a connection.</summary>
/// <param name="Profile">The saved network it is of; empty where the notice is of none.</param>
internal readonly record struct WlanNotice(uint Code, string Profile, bool Succeeded);

/// <summary>[S-23220] [S-23222] A session with Windows' Wi-Fi service: its saved networks, its radio, connecting and leaving. Any thread.</summary>
internal sealed unsafe class WlanSession : IDisposable
{
    private const string Scope = "wlan";

    private static Action<WlanNotice>? _told;

    private readonly WlanHandle _handle;

    private WlanSession(WlanHandle handle) => _handle = handle;

    /// <summary>A session, or null on a PC whose Wi-Fi service is not there or not running.</summary>
    public static WlanSession? Open()
    {
        try
        {
            var result = WlanNative.WlanOpenHandle(WlanNative.ClientVersion, 0, out _, out var handle);
            if (result == WlanNative.Ok)
            {
                return new WlanSession(handle);
            }

            handle.Dispose();
            if (result != WlanNative.ServiceNotActive)
            {
                Log.Warn(Scope, $"Windows' Wi-Fi service did not answer (error {result})");
            }
        }
        catch (DllNotFoundException ex)
        {
            Log.Debug(Scope, $"this Windows has no Wi-Fi service: {ex.Message}");
        }

        return null;
    }

    /// <summary>Be told of every connection begun, made, failed or ended until the session is closed; <paramref name="told"/> runs on a thread of Windows'.</summary>
    public void Listen(Action<WlanNotice> told)
    {
        Volatile.Write(ref _told, told);
        var result = WlanNative.WlanRegisterNotification(_handle, WlanNative.SourceAcm, ignoreDuplicate: true, &OnNotice, 0, 0, 0);
        if (result != WlanNative.Ok)
        {
            Log.Warn(Scope, $"Windows' Wi-Fi service tells of no changes (error {result}); they are seen at the next read");
        }
    }

    [UnmanagedCallersOnly]
    private static void OnNotice(WlanNative.NotificationData* data, void* context)
    {
        try
        {
            if (data is null || data->Source != WlanNative.SourceAcm)
            {
                return;
            }

            var profile = string.Empty;
            var succeeded = true;
            if (data->Code is WlanNative.AcmConnectionStart or WlanNative.AcmConnectionComplete or WlanNative.AcmConnectionAttemptFail or WlanNative.AcmDisconnected
                && data->Data is not null && data->Size >= sizeof(WlanNative.ConnectionData))
            {
                var connection = (WlanNative.ConnectionData*)data->Data;
                profile = Text(connection->Profile);
                succeeded = data->Code != WlanNative.AcmConnectionAttemptFail && connection->Reason == WlanNative.Ok;
            }

            Volatile.Read(ref _told)?.Invoke(new WlanNotice(data->Code, profile, succeeded));
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a notice of Windows' Wi-Fi service was not taken", ex);
        }
    }

    /// <summary>The Wi-Fi of this PC, and the names of its saved networks in Windows' order, each once.</summary>
    public (WifiRadio Radio, IReadOnlyList<string> Saved) Read()
    {
        var radio = WifiRadio.None;
        var saved = new List<string>();
        foreach (var network in Interfaces())
        {
            radio = radio == WifiRadio.On || IsOn(network) ? WifiRadio.On : WifiRadio.Off;
            saved.AddRange(Profiles(network).Where(name => !saved.Contains(name, StringComparer.Ordinal)));
        }

        return (radio, saved);
    }

    /// <summary>[S-23222] Ask Windows to connect to the saved network <paramref name="name"/>; how it went comes as a notice. False where Windows would not begin.</summary>
    public bool Connect(string name)
    {
        foreach (var network in Interfaces())
        {
            if (!IsOn(network) || !Profiles(network).Contains(name, StringComparer.Ordinal))
            {
                continue;
            }

            fixed (char* profile = name)
            {
                var parameters = new WlanNative.ConnectionParameters { Profile = profile, BssType = 1 };
                var result = WlanNative.WlanConnect(_handle, network, &parameters, 0);
                if (result == WlanNative.Ok)
                {
                    return true;
                }

                Log.Warn(Scope, $"Windows would not connect to a saved network (error {result})");
            }
        }

        return false;
    }

    /// <summary>[S-23222] Leave the Wi-Fi network on the adapter <paramref name="network"/>.</summary>
    public bool Disconnect(Guid network)
    {
        var result = WlanNative.WlanDisconnect(_handle, network, 0);
        if (result != WlanNative.Ok)
        {
            Log.Warn(Scope, $"Windows would not leave the Wi-Fi network (error {result})");
        }

        return result == WlanNative.Ok;
    }

    public void Dispose() => _handle.Dispose();

    private List<Guid> Interfaces()
    {
        var found = new List<Guid>();
        var result = WlanNative.WlanEnumInterfaces(_handle, 0, out var list);
        if (result != WlanNative.Ok)
        {
            throw new InvalidOperationException($"the Wi-Fi adapters could not be listed (error {result})");
        }

        try
        {
            var first = (WlanNative.InterfaceInfo*)(list + 1);
            for (var i = 0; i < list->Count; i++)
            {
                found.Add(first[i].Id);
            }
        }
        finally
        {
            WlanNative.WlanFreeMemory(list);
        }

        return found;
    }

    private List<string> Profiles(Guid network)
    {
        var found = new List<string>();
        var result = WlanNative.WlanGetProfileList(_handle, network, 0, out var list);
        if (result != WlanNative.Ok)
        {
            Log.Warn(Scope, $"the saved Wi-Fi networks could not be listed (error {result})");
            return found;
        }

        try
        {
            var first = (WlanNative.ProfileInfo*)(list + 1);
            for (var i = 0; i < list->Count; i++)
            {
                if (Text(first[i].Name) is { Length: > 0 } name)
                {
                    found.Add(name);
                }
            }
        }
        finally
        {
            WlanNative.WlanFreeMemory(list);
        }

        return found;
    }

    /// <summary>Whether any radio of the adapter is on, by its switch and in Windows.</summary>
    private bool IsOn(Guid network)
    {
        var result = WlanNative.WlanQueryInterface(_handle, network, WlanNative.OpcodeRadioState, 0, out var size, out var data, 0);
        if (result != WlanNative.Ok)
        {
            Log.Debug(Scope, $"a Wi-Fi radio's state could not be read (error {result})");
            return false;
        }

        try
        {
            var radios = (WlanNative.PhyRadio*)((uint*)data + 1);
            var most = (size - sizeof(uint)) / (uint)sizeof(WlanNative.PhyRadio);
            for (var i = 0; i < Math.Min(*(uint*)data, most); i++)
            {
                if (radios[i].Software == WlanNative.RadioOn && radios[i].Hardware == WlanNative.RadioOn)
                {
                    return true;
                }
            }

            return false;
        }
        finally
        {
            WlanNative.WlanFreeMemory(data);
        }
    }

    /// <summary>A fixed name up to its zero, never past its room.</summary>
    private static string Text(char* name)
    {
        var text = new ReadOnlySpan<char>(name, WlanNative.NameLength);
        var end = text.IndexOf('\0');
        return new string(end < 0 ? text : text[..end]);
    }
}
