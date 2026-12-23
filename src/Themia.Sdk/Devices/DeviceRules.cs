using Themia.Core.Widgets;

namespace Themia.Sdk.Devices;

/// <summary>
/// The rules every view of a peripheral shares (the Bluetooth list and device, Device batteries, a device's desktop icon,
/// [S-21761]): what it is called, when its battery is low and which entries of a Bluetooth pass are one device. Pure: the
/// reading needs a radio, these do not.
/// </summary>
public static class DeviceRules
{
    /// <summary>[S-10002] The longest name kept.</summary>
    public const int MaxName = 64;

    /// <summary>[S-3254] At or below this percentage a battery is low, as the tray has it.</summary>
    public const int LowBattery = 20;

    /// <summary>[S-3254] Whether a reported battery is low. No reading is never low.</summary>
    public static bool IsLowBattery(int? percent) => percent is >= 0 and <= LowBattery;

    /// <summary>
    /// [S-10002] A name off a device's radio or driver as one line of at most <see cref="MaxName"/> characters: it is not
    /// Themia's to trust, and a row is one line tall whatever arrives in it. Blank is empty: the caller words that.
    /// </summary>
    public static string DisplayName(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var collapsed = string.Join(' ', raw.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        return collapsed.Length <= MaxName ? collapsed : collapsed[..MaxName];
    }

    /// <summary>
    /// Merge, filter and order what the two enumerations returned.
    /// <para>
    /// The merge is the part that matters: a headset that supports both Classic and LE is enumerated
    /// twice, under one name, and showing it twice makes the list look like it is double-counting.
    /// The LE entry is the one that carries a GATT battery reading, so where the two disagree the
    /// richer answer wins rather than whichever happened to be enumerated first.
    /// </para>
    /// <para>
    /// Connected devices first, then by name, so the order is stable between polls — a list that
    /// reshuffles every thirty seconds cannot be read.
    /// </para>
    /// </summary>
    /// <param name="unnamed">What a nameless device is called ("Unknown device").</param>
    public static List<BluetoothDeviceEntry> Arrange(
        IEnumerable<BluetoothDeviceEntry> devices,
        bool connectedOnly,
        string unnamed)
    {
        ArgumentNullException.ThrowIfNull(devices);

        var merged = new List<BluetoothDeviceEntry>();

        foreach (var device in devices)
        {
            var name = DisplayName(device.Name) is { Length: > 0 } known ? known : unnamed;
            var normalised = device with { Name = name, Kind = device.Kind == BluetoothDeviceKind.Unknown ? (BluetoothDeviceKind)DeviceKinds.FromName(name) : device.Kind };

            // Nameless devices are not merged with each other: they all normalise to the same
            // string, and folding four unnamed peripherals into one row would hide three devices.
            var index = string.IsNullOrWhiteSpace(device.Name)
                ? -1
                : merged.FindIndex(existing => existing.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

            if (index < 0)
            {
                merged.Add(normalised);
                continue;
            }

            var current = merged[index];

            merged[index] = current with
            {
                Connected = current.Connected || normalised.Connected,
                BatteryPercent = normalised.BatteryPercent ?? current.BatteryPercent,
                SignalDbm = normalised.SignalDbm ?? current.SignalDbm,
            };
        }

        if (connectedOnly)
        {
            merged.RemoveAll(device => !device.Connected);
        }

        merged.Sort(static (left, right) =>
        {
            if (left.Connected != right.Connected)
            {
                return left.Connected ? -1 : 1;
            }

            return string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase);
        });

        return merged;
    }
}
