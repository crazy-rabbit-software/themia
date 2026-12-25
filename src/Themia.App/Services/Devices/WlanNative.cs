using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Themia.App.Services.Devices;

/// <summary>
/// [S-23220] Windows' Wi-Fi service (wlanapi) as far as Themia uses it. Never the calls Windows answers only with access to the
/// location (the networks in range, the current connection's details, a scan, the MSM notifications): the first of those shows the
/// user a prompt.
/// </summary>
internal static unsafe partial class WlanNative
{
    public const uint Ok = 0;

    /// <summary>ERROR_SERVICE_NOT_ACTIVE: a PC with no Wi-Fi, or its service off.</summary>
    public const uint ServiceNotActive = 1062;

    public const uint ClientVersion = 2;
    public const uint SourceNone = 0;

    /// <summary>WLAN_NOTIFICATION_SOURCE_ACM: connections begun, made, failed and ended, and the saved profiles.</summary>
    public const uint SourceAcm = 0x8;

    public const uint AcmConnectionStart = 9;
    public const uint AcmConnectionComplete = 10;
    public const uint AcmConnectionAttemptFail = 11;
    public const uint AcmInterfaceArrival = 13;
    public const uint AcmInterfaceRemoval = 14;
    public const uint AcmProfileChange = 15;
    public const uint AcmProfileNameChange = 16;
    public const uint AcmDisconnected = 21;

    public const int OpcodeRadioState = 4;
    public const uint RadioOn = 1;

    /// <summary>The room of a name: an interface's, a profile's (WLAN_MAX_NAME_LENGTH, its zero with it).</summary>
    public const int NameLength = 256;

    [StructLayout(LayoutKind.Sequential)]
    public struct InterfaceInfo
    {
        public Guid Id;
        public fixed char Description[NameLength];
        public uint State;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ProfileInfo
    {
        public fixed char Name[NameLength];
        public uint Flags;
    }

    /// <summary>The head both lists share: how many, and an index of the caller's.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ListHead
    {
        public uint Count;
        public uint Index;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PhyRadio
    {
        public uint Phy;
        public uint Software;
        public uint Hardware;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ConnectionParameters
    {
        /// <summary>wlan_connection_mode_profile is 0: by a saved profile.</summary>
        public uint Mode;
        public char* Profile;
        public nint Ssid;
        public nint Bssids;

        /// <summary>dot11_BSS_type_infrastructure is 1.</summary>
        public uint BssType;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct NotificationData
    {
        public uint Source;
        public uint Code;
        public Guid Interface;
        public uint Size;
        public void* Data;
    }

    /// <summary>The start of WLAN_CONNECTION_NOTIFICATION_DATA, as far as it is read.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ConnectionData
    {
        public uint Mode;
        public fixed char Profile[NameLength];
        public uint SsidLength;
        public fixed byte Ssid[32];
        public uint BssType;
        public int Secured;

        /// <summary>WLAN_REASON_CODE_SUCCESS is 0; a completed attempt with another one failed.</summary>
        public uint Reason;
    }

    [LibraryImport("wlanapi.dll")]
    public static partial uint WlanOpenHandle(uint version, nint reserved, out uint negotiated, out WlanHandle handle);

    [LibraryImport("wlanapi.dll")]
    public static partial uint WlanCloseHandle(nint handle, nint reserved);

    [LibraryImport("wlanapi.dll")]
    public static partial void WlanFreeMemory(void* memory);

    [LibraryImport("wlanapi.dll")]
    public static partial uint WlanEnumInterfaces(WlanHandle handle, nint reserved, out ListHead* list);

    [LibraryImport("wlanapi.dll")]
    public static partial uint WlanGetProfileList(WlanHandle handle, in Guid network, nint reserved, out ListHead* list);

    [LibraryImport("wlanapi.dll")]
    public static partial uint WlanQueryInterface(WlanHandle handle, in Guid network, int opcode, nint reserved, out uint size, out void* data, nint type);

    [LibraryImport("wlanapi.dll")]
    public static partial uint WlanConnect(WlanHandle handle, in Guid network, ConnectionParameters* parameters, nint reserved);

    [LibraryImport("wlanapi.dll")]
    public static partial uint WlanDisconnect(WlanHandle handle, in Guid network, nint reserved);

    [LibraryImport("wlanapi.dll")]
    public static partial uint WlanRegisterNotification(
        WlanHandle handle, uint source, [MarshalAs(UnmanagedType.Bool)] bool ignoreDuplicate,
        delegate* unmanaged<NotificationData*, void*, void> callback, nint context, nint reserved, nint previous);
}

/// <summary>A session with Windows' Wi-Fi service. Closing it ends its notifications.</summary>
internal sealed class WlanHandle() : SafeHandleZeroOrMinusOneIsInvalid(ownsHandle: true)
{
    protected override bool ReleaseHandle() => WlanNative.WlanCloseHandle(handle, 0) == WlanNative.Ok;
}
