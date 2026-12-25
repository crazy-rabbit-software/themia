using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.Bluetooth;

/// <summary>[S-21670] What one device's card says: the meters' card draws it (<see cref="MeterLayout"/>).</summary>
/// <param name="Glyph">Its kind's glyph, before its name in the title bar.</param>
/// <param name="Titles">Its name, then what it is.</param>
/// <param name="Facts">Its battery, or why there is nothing to read.</param>
public sealed record DeviceCard(string Glyph, IReadOnlyList<string> Titles, MeterFacts Facts)
{
    /// <summary>
    /// [S-21670] The widget's device from a pass: the one its config names, else the first connected. None to show (paired no more, the radio off): its
    /// name as it was chosen, and why.
    /// </summary>
    public static DeviceCard From(BluetoothSnapshot snapshot, BluetoothDeviceConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (snapshot.Status != BluetoothStatus.Ok)
        {
            return None(config.DeviceName, [BluetoothRules.StatusMessage(snapshot.Status, locale), .. BluetoothRules.StatusShorter(snapshot.Status, locale)], locale);
        }

        var paired = BluetoothRules.Arrange(snapshot.Devices, connectedOnly: false, locale);
        return BluetoothItems.Pick(paired, config.Device) is { } device ? Of(device, locale)
            : config.Device.Length > 0 ? None(config.DeviceName, Away(locale), locale)
            : None(string.Empty, [BluetoothRules.StatusMessage(BluetoothStatus.Ok, locale), .. BluetoothRules.StatusShorter(BluetoothStatus.Ok, locale)], locale);
    }

    /// <summary>[S-21670] <paramref name="device"/>: one that is not connected has no battery, as Windows keeps the last one it saw.</summary>
    public static DeviceCard Of(BluetoothDeviceEntry device, Locale locale)
    {
        var name = device.Name.Length > 0 ? device.Name : BluetoothStr.WidgetsA_Bluetooth_UnknownDevice.Text(locale);
        var type = BluetoothRules.TypeLabel(device.Kind, locale);
        var glyph = DeviceItems.Glyph((DeviceKind)device.Kind);
        if (device is not { Connected: true, BatteryPercent: >= 0 and <= 100 and var percent })
        {
            return Bare(glyph, name, type, device.Connected ? [BluetoothRules.ConnectionLabel(true, locale)] : Away(locale));
        }

        var low = DeviceRules.IsLowBattery(percent);
        var figure = MeterWords.ShareFigure(locale, percent / 100.0);
        var said = low ? BluetoothStr.Bluetooth_Device_Low.Text(locale) : type;
        return new(glyph, Titled(name, type), new MeterFacts(name, figure)
        {
            Role = low ? ColourRole.Critical : ColourRole.TextPrimary,
            Share = percent / 100.0,
            Contexts = said.Length > 0 ? [said] : [],

            // One colour, no regions: the bar's end says how full it is, not where low begins.
            Fill = low ? ColourRole.Critical : ColourRole.Accent,
            Level = true,
            Tooltip = ReadingTexts.Values([name, type, BluetoothRules.ConnectionLabel(true, locale), Formatting.Percent(locale, percent / 100.0)]),
        });
    }

    private static DeviceCard None(string name, IReadOnlyList<string> why, Locale locale)
    {
        if (name.Length == 0)
        {
            return Bare(Glyphs.Bluetooth, BluetoothStr.Bluetooth_Device_Label.Text(locale), string.Empty, why);
        }

        var kind = DeviceKinds.FromName(name);
        return Bare(DeviceItems.Glyph(kind), name, BluetoothRules.TypeLabel((BluetoothDeviceKind)kind, locale), why);
    }

    private static DeviceCard Bare(string glyph, string name, string type, IReadOnlyList<string> why) => new(glyph, Titled(name, type), new MeterFacts(name, new MeterWord(string.Empty))
    {
        Bare = true,
        Role = ColourRole.TextSecondary,
        Contexts = [.. why.Select(w => new MeterWording(w, w))],
        Tooltip = ReadingTexts.Values([name, type, why[0]]),
    });

    private static IReadOnlyList<string> Titled(string name, string type) => type.Length > 0 && type.Length < name.Length ? [name, type] : [name];

    /// <summary>"Not connected", then in a word.</summary>
    private static IReadOnlyList<string> Away(Locale locale) => [Strings.Get(locale, Str.Details_Disk_NotConnected), Strings.Get(locale, Str.Toggle_Off)];
}
