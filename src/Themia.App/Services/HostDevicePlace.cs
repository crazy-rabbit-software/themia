using Themia.Core.Model;
using Themia.Sdk.WinUI;

namespace Themia.App.Services;

/// <summary>[S-24100] The app's one <see cref="DeviceLocationService"/> as a widget may see it; without it (a debug render) nothing changes and nothing is asked.</summary>
internal sealed class HostDevicePlace : IDevicePlace
{
    public static HostDevicePlace Instance { get; } = new();

    private HostDevicePlace()
    {
    }

    public DeviceLocation Now => AppServices.DeviceLocationNow;

    public event Action? Changed
    {
        add
        {
            if (AppServices.DeviceLocation is { } device)
            {
                device.Changed += value;
            }
        }

        remove
        {
            if (AppServices.DeviceLocation is { } device)
            {
                device.Changed -= value;
            }
        }
    }

    public void LookAgain() => AppServices.DeviceLocation?.LookAgain();

    public void OpenSettings()
    {
        if (AppServices.DeviceLocation is not null)
        {
            DeviceLocationService.OpenSettings();
        }
    }
}
