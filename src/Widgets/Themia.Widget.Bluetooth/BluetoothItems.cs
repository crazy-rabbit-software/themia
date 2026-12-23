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
/// [S-16660] The paired Bluetooth devices on the device family's item ([S-16630]): the kind's glyph (primary connected,
/// secondary paired, [S-3961]), the name, the battery the reading with its bar (Critical at or below 20 %, [S-3254]), and
/// the kind, connection and signal as its line ([S-1255]). Read-only: nothing here connects, disconnects or unpairs.
/// </summary>
public static class BluetoothItems
{
    /// <summary>[S-3252] [S-16672] Whether a battery is read: its percentage or its bar is shown.</summary>
    public static bool ReadsBattery(IReadOnlyCollection<ItemPart> hidden)
        => !(hidden ?? []).Contains(ItemPart.End) || !(hidden ?? []).Contains(ItemPart.Bar);

    /// <summary>[S-16660] The glyph of the list and the device widget: the Bluetooth mark.</summary>
    public static string Glyph => Glyphs.Bluetooth;

    /// <summary>
    /// [S-16660] A device as a device item: its endpoint id the id, its name, its battery as the reading where the config
    /// shows it ("--" for a device that reports none, WR-10; none drawn with the battery off), the detail line its line,
    /// everything it knows in words as the tooltip (for a reader who cannot see the icon's colour).
    /// </summary>
    public static Item Item(BluetoothDeviceEntry device, BluetoothShows config, Locale locale)
    {
        var percent = device.BatteryPercent is >= 0 and <= 100 ? device.BatteryPercent : null;
        var line = BluetoothRules.DetailLine(device, config.Connection, showBattery: false, config.Signal, locale);
        return new Item(
            device.Id,
            device.Name.Length > 0 ? device.Name : BluetoothStr.WidgetsA_Bluetooth_UnknownDevice.Text(locale),
            new ItemLead(DeviceItems.Glyph((DeviceKind)device.Kind), device.Connected ? ColourRole.TextPrimary : ColourRole.TextSecondary),
            line,
            config.Battery && percent is { } p ? ItemEnd.Percent(locale, p / 100.0) : null,
            config.Battery && percent is { } fill ? new ItemBar(fill / 100.0, 0, DeviceRules.IsLowBattery(percent) ? ColourRole.Critical : ColourRole.Accent) : null,
            Tooltip: $"{device.Name} · {BluetoothRules.DetailLine(device, true, true, true, locale)}");
    }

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
            Connected = device.Connected && shows.Connection ? connected : string.Empty,
            Tooltip = string.Join(" · ", all.Where(t => t.Length > 0)),
        };
    }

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
    /// [S-16660] [S-244] WR-10: a list with no device keeps the face, one item: the Bluetooth glyph, "--", the empty bar and
    /// which empty list it is (no radio, the radio off, no access, a failed read, nothing paired, reading).
    /// </summary>
    public static Item Empty(BluetoothStatus status, Locale locale)
    {
        var why = BluetoothRules.StatusMessage(status, locale);
        var problem = status is BluetoothStatus.Failed or BluetoothStatus.PermissionDenied;
        return new Item(string.Empty, string.Empty, new ItemLead(Glyphs.Bluetooth, problem ? ColourRole.Caution : ColourRole.TextSecondary), why, Tooltip: why);
    }

    /// <summary>
    /// [S-16660] [S-16959] [S-244] WR-10: the list with no device to show is in a state: the Bluetooth glyph and which empty
    /// list it is (a problem where the radio could not be read or access is refused), inside the first of the list's placeholders ([S-16959]).
    /// </summary>
    public static ItemListState State(BluetoothStatus status, Locale locale)
    {
        var problem = status is BluetoothStatus.Failed or BluetoothStatus.PermissionDenied;
        return new ItemListState(problem ? StatusKind.Problem : StatusKind.Empty, Glyphs.Bluetooth, BluetoothRules.StatusMessage(status, locale));
    }

    /// <summary>
    /// [S-16663] The Bluetooth device widget with no device to show (WR-10, WR-11: "the item keeps its icon, its name and its
    /// details saying why"): the empty item of <paramref name="status"/>, titled with the chosen device's name as it was
    /// chosen (<paramref name="deviceName"/>; the widget's own name with none), <paramref name="why"/> its line; no battery is
    /// drawn, as for a device that reports none.
    /// </summary>
    public static Item Unread(BluetoothStatus status, string deviceName, string why, Locale locale)
    {
        var title = string.IsNullOrEmpty(deviceName) ? BluetoothStr.Bluetooth_Device_Label.Text(locale) : deviceName;
        return Empty(status, locale) with { Title = title, Subtitle = why, Tooltip = $"{title} · {why}" };
    }

    /// <summary>[S-1259] A device's menu: [S-21767] Show as desktop icon (a device's, never the empty list's), then Refresh, the radios read again now (read-only: nothing connects or unpairs).</summary>
    public static IReadOnlyList<Themia.App.Widgets.ItemMenuEntry> Menu(Themia.App.Widgets.ItemMenuEntry? show, Action refresh)
        => [.. show is { } line ? [line, Themia.App.Widgets.ItemMenuEntry.Separator] : Array.Empty<Themia.App.Widgets.ItemMenuEntry>(), new Themia.App.Widgets.ItemMenuEntry(Glyphs.Refresh, Str.Common_Refresh.Text(), refresh)];
}
