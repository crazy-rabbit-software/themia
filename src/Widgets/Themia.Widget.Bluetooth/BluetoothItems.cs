using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;

namespace Themia.Widget.Bluetooth;

/// <summary>[S-16660] What a Bluetooth item says besides its name: its battery, its connection word, its signal.</summary>
public readonly record struct BluetoothShows(bool Battery, bool Connection, bool Signal);

/// <summary>
/// [S-16660] What the list says of the paired Bluetooth devices, and which one the device widget shows. Read-only: nothing here connects,
/// disconnects or unpairs.
/// </summary>
public static class BluetoothItems
{
    /// <summary>[S-3252] [S-16672] Whether a battery is read: its percentage or its bar is shown.</summary>
    public static bool ReadsBattery(IReadOnlyCollection<ItemPart> hidden)
        => !(hidden ?? []).Contains(ItemPart.End) || !(hidden ?? []).Contains(ItemPart.Bar);

    /// <summary>[S-16660] The glyph of the list and the device widget: the Bluetooth mark.</summary>
    public static string Glyph => Glyphs.Bluetooth;

    /// <summary>
    /// [S-22130] What the list says of a device (<see cref="BatteryItems"/> draws it): its type where one is known, its battery where it is read
    /// and the device is connected (Windows keeps the last one it saw), "Low" before "Weak signal", "Not connected" always, "Connected" and a
    /// weak signal where the config shows them.
    /// </summary>
    public static BatteryFacts Facts(BluetoothDeviceEntry device, BluetoothShows shows, Locale locale)
    {
        var name = device.Name.Length > 0 ? device.Name : BluetoothStr.WidgetsA_Bluetooth_UnknownDevice.Text(locale);
        var type = BluetoothRules.TypeLabel(device.Kind, locale);
        var percent = shows.Battery && device is { Connected: true, BatteryPercent: >= 0 and <= 100 } ? device.BatteryPercent : null;
        var low = DeviceRules.IsLowBattery(percent);
        var bars = shows.Signal && device.Connected ? BluetoothRules.SignalBars(device.SignalDbm) : null;
        var weak = bars <= 1 ? BluetoothStr.Bluetooth_Device_Weak.Text(locale) : string.Empty;
        var connected = BluetoothRules.ConnectionLabel(true, locale);
        var away = device.Connected ? string.Empty : Strings.Get(locale, Str.Details_Disk_NotConnected);
        string[] all = [name, type, device.Connected ? connected : away, BluetoothRules.BatteryLabel(percent, locale) ?? string.Empty, weak];
        return new BatteryFacts(device.Id, name, (DeviceKind)device.Kind, type, percent, low)
        {
            State = low ? BluetoothStr.Bluetooth_Device_Low.Text(locale) : weak,
            Away = away,
            AwayShort = device.Connected ? string.Empty : BluetoothStr.Bluetooth_List_Offline.Text(locale),
            Connected = device.Connected && shows.Connection ? connected : string.Empty,
            Tooltip = string.Join(" · ", all.Where(t => t.Length > 0)),
        };
    }

    /// <summary>[S-24470] A table's columns, each as wide as the widest word it can have with what the config shows.</summary>
    public static IReadOnlyList<ItemField> Fields(BluetoothShows shows, Locale locale) => BatteryItems.Fields(
        BluetoothStr.Bluetooth_Device_Which.Text(locale),
        locale,
        [
            BluetoothStr.Bluetooth_Device_Low.Text(locale),
            Strings.Get(locale, Str.Details_Disk_NotConnected),
            .. shows.Signal ? [BluetoothStr.Bluetooth_Device_Weak.Text(locale)] : Array.Empty<string>(),
            .. shows.Connection ? [BluetoothRules.ConnectionLabel(true, locale)] : Array.Empty<string>(),
        ],
        [.. Enum.GetValues<BluetoothDeviceKind>().Select(k => BluetoothRules.TypeLabel(k, locale))]);

    /// <summary>[S-22132] The list's answer in its title bar: how many are low; with none low how many are connected; nothing where none is.</summary>
    public static ItemFact? Phrase(IReadOnlyList<BatteryFacts> devices, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(devices);
        var low = devices.Count(d => d.Low);
        if (low > 0)
        {
            return ItemFact.Of(BluetoothStr.Bluetooth_Head_Low.Format(locale, ("count", LocaleFormat.Integer(locale, low))), ColourRole.Critical);
        }

        var connected = devices.Count(d => d.Away.Length == 0);
        return connected == 0 ? null
            : ItemFact.Of(connected == devices.Count ? BluetoothStr.Bluetooth_Head_Connected.Format(locale, ("count", LocaleFormat.Integer(locale, connected)))
            : BluetoothStr.Bluetooth_Head_ConnectedOf.Format(locale, ("count", LocaleFormat.Integer(locale, connected)), ("total", LocaleFormat.Integer(locale, devices.Count))));
    }

    /// <summary>[S-22124] What the list says in a small card: its first device's battery, else "4 connected" over that device, its name alone while none is.</summary>
    public static ListFace Face(IReadOnlyList<BatteryFacts> devices, ItemStyle style, IReadOnlyCollection<ItemPart> hidden, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(devices);
        var connected = devices.Count(d => d.Away.Length == 0);
        var answer = connected == 0 ? null : ListAnswer.Of(LocaleFormat.Integer(locale, connected), n => BluetoothStr.Bluetooth_Head_Connected.Format(locale, ("count", n)));
        return BatteryFaces.Of(devices, style, hidden, answer, Glyph, locale);
    }

    /// <summary>
    /// [S-16662] The device a Bluetooth device widget shows from a pass arranged by <see cref="BluetoothRules.Arrange"/>: the
    /// one named while it is paired; with none named, the first (a connected one where there is one); null where the named
    /// one is paired no more or there is none.
    /// </summary>
    public static BluetoothDeviceEntry? Pick(IReadOnlyList<BluetoothDeviceEntry> arranged, string? chosen)
    {
        ArgumentNullException.ThrowIfNull(arranged);
        return string.IsNullOrEmpty(chosen)
            ? arranged.Count > 0 ? arranged[0] : null
            : arranged.FirstOrDefault(d => string.Equals(d.Id, chosen, StringComparison.OrdinalIgnoreCase)) is { Id: not null } found ? found : null;
    }

    /// <summary>
    /// [S-16660] [S-16959] [S-244] WR-10: the list with no device to show is in a state: which empty
    /// list it is (a problem where the radio could not be read or access is refused). [S-22136] Said shorter where the card has no room for the
    /// sentence; a failed read has <paramref name="retry"/>.
    /// </summary>
    public static ItemListState State(BluetoothStatus status, Locale locale, Action retry)
    {
        var problem = status is BluetoothStatus.Failed or BluetoothStatus.PermissionDenied;
        return new ItemListState(
            problem ? StatusKind.Problem : StatusKind.Empty,
            BluetoothRules.StatusMessage(status, locale),
            status == BluetoothStatus.Failed ? new ItemStateAction(Strings.Get(locale, Str.Common_Retry), retry) { Glyph = Glyphs.Refresh } : null)
        {
            Shorter = status switch
            {
                BluetoothStatus.Loading => [Strings.Get(locale, Str.Shell_Fetch_Loading)],
                BluetoothStatus.NoRadio => [BluetoothStr.Bluetooth_List_NoBluetooth.Text(locale)],
                BluetoothStatus.RadioOff => [BluetoothStr.Bluetooth_List_Off.Text(locale), Strings.Get(locale, Str.Message_Off)],
                BluetoothStatus.PermissionDenied => [Strings.Get(locale, Str.Message_NotAllowed), Strings.Get(locale, Str.Message_Denied)],
                BluetoothStatus.Failed => [Strings.Get(locale, Str.Message_CouldNotLoad), Strings.Get(locale, Str.Message_Failed)],
                _ => [BluetoothStr.Bluetooth_List_NoDevices.Text(locale)],
            },
        };
    }

    /// <summary>[S-1259] A device's menu: [S-21767] Show as desktop icon (a device's; the empty list has none, so the card's menu opens). Refresh, the radios read again now, is the widget's, in the bar ([S-23693]).</summary>
    public static IReadOnlyList<Themia.App.Widgets.ItemMenuEntry> Menu(Themia.App.Widgets.ItemMenuEntry? show) => show is { } line ? [line] : [];
}
