using Themia.Core.Model;

namespace Themia.Sdk.WinUI;

/// <summary>[S-24100] The device's location as Windows gives it to Themia, while anything on a view uses it ([S-2851]). UI thread.</summary>
public interface IDevicePlace
{
    /// <summary>What it is now: a position rounded to about a kilometre, or why there is none.</summary>
    DeviceLocation Now { get; }

    /// <summary><see cref="Now"/> is another.</summary>
    event Action? Changed;

    /// <summary>Ask Windows again where it gave no position.</summary>
    void LookAgain();

    /// <summary>Windows' own page, where location is turned on.</summary>
    void OpenSettings();
}
