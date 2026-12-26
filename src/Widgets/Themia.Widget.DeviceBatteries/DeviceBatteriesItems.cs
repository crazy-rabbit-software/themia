using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Shell;
using Themia.Sdk.Items;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;

namespace Themia.Widget.DeviceBatteries;

/// <summary>
/// [S-10001] [S-22140] What the list says of the peripherals' batteries (<see cref="BatteryItems"/> draws it): the device, what it is, its
/// battery, and whether that is low (at or below the user's threshold) or charging.
/// </summary>
public static class DeviceBatteriesItems
{
    /// <summary>[S-10005] Windows' Bluetooth &amp; devices page, where a device's battery is Windows' own.</summary>
    public static readonly Uri SettingsPage = new("ms-settings:bluetooth");

    /// <summary>[S-10001] What the device is, in a word; empty where nobody knows ("Device" says nothing).</summary>
    public static string KindLabel(DeviceKind kind, Locale locale) => kind == DeviceKind.Unknown ? string.Empty : (kind switch
    {
        DeviceKind.Audio => DeviceBatteriesStr.DeviceBatteries_Kind_Audio,
        DeviceKind.Mouse => DeviceBatteriesStr.DeviceBatteries_Kind_Mouse,
        DeviceKind.Keyboard => DeviceBatteriesStr.DeviceBatteries_Kind_Keyboard,
        DeviceKind.Phone => DeviceBatteriesStr.DeviceBatteries_Kind_Phone,
        DeviceKind.Gamepad => DeviceBatteriesStr.DeviceBatteries_Kind_Gamepad,
        DeviceKind.Pen => DeviceBatteriesStr.DeviceBatteries_Kind_Pen,
        _ => DeviceBatteriesStr.DeviceBatteries_Kind_Watch,
    }).Text(locale);

    /// <summary>
    /// [S-22140] A device in words: its name, type and battery; "Low" at or below <paramref name="threshold"/>, said "Low, under 20%" where a
    /// line has the room and that is so (at the threshold itself it is not under it), the percentage written as the battery's own; else "Charging" where its source says so.
    /// </summary>
    public static BatteryFacts Facts(DeviceBatteryRow row, int threshold, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(row);

        var low = DeviceBatteriesRules.IsLow(row.Percent, threshold);
        var type = KindLabel(row.Kind, locale);
        var name = row.Name.Length > 0 ? row.Name : DeviceBatteriesStr.DeviceBatteries_Unknown.Text(locale);
        var charging = row.Charging == true ? DeviceBatteriesStr.DeviceBatteries_Charging.Text(locale) : string.Empty;
        var shortly = low ? DeviceBatteriesStr.DeviceBatteries_Low.Text(locale) : charging;
        string[] all = [name, LocaleFormat.Percent(locale, row.Percent), type, low ? shortly : string.Empty, charging];
        return new BatteryFacts(row.Id, name, row.Kind, type, row.Percent, low)
        {
            State = shortly,
            StateLong = row.Percent < threshold ? DeviceBatteriesStr.DeviceBatteries_LowUnder.Format(locale, ("percent", ItemRows.EndFact(ItemEnd.Percent(locale, threshold / 100.0))!.Text)) : shortly,
            Tooltip = string.Join(" · ", all.Where(t => t.Length > 0)),
        };
    }

    /// <summary>[S-24470] A table's columns, each as wide as the widest word it can have.</summary>
    public static IReadOnlyList<ItemField> Fields(Locale locale) => BatteryItems.Fields(
        DeviceBatteriesStr.DeviceBatteries_Col_Device.Text(locale),
        locale,
        [DeviceBatteriesStr.DeviceBatteries_Low.Text(locale), DeviceBatteriesStr.DeviceBatteries_Charging.Text(locale)],
        [.. Enum.GetValues<DeviceKind>().Select(k => KindLabel(k, locale))]);

    /// <summary>[S-22141] The list's answer in its title bar: how many are low; nothing while none is.</summary>
    public static ItemFact? Phrase(IReadOnlyList<BatteryFacts> devices, Locale locale)
        => devices.Count(d => d.Low) is > 0 and var low ? ItemFact.Of(DeviceBatteriesStr.DeviceBatteries_Head_Low.Format(locale, ("count", LocaleFormat.Integer(locale, low))), ColourRole.Critical) : null;

    /// <summary>[S-22124] What the list says in a small card: its first device's battery; with the percentage left out "1 low" over that device, its name alone while none is.</summary>
    public static ListFace Face(IReadOnlyList<BatteryFacts> devices, ItemStyle style, IReadOnlyCollection<ItemPart> hidden, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(devices);
        var low = devices.Count(d => d.Low);
        var answer = low == 0 ? null : ListAnswer.Of(LocaleFormat.Integer(locale, low), n => DeviceBatteriesStr.DeviceBatteries_Head_Low.Format(locale, ("count", n)), ColourRole.Critical);
        return BatteryFaces.Of(devices, style, hidden, answer, Glyphs.Battery, locale);
    }

    /// <summary>
    /// [S-10000] [S-16665] [S-16959] WR-10: no battery to show keeps the face: the list is in a state, the devices glyph and
    /// why ("No connected device reports its battery", "Couldn't read the batteries" a problem, loading). [S-22144] Said shorter where the
    /// card has no room for the sentence; a failed read has <paramref name="retry"/>.
    /// </summary>
    public static ItemListState State(DeviceBatteryStatus status, Locale locale, Action retry)
    {
        var why = status switch
        {
            DeviceBatteryStatus.Failed => DeviceBatteriesStr.DeviceBatteries_Failed.Text(locale),
            DeviceBatteryStatus.Loading => Strings.Get(locale, Str.Shell_Fetch_Loading),
            _ => DeviceBatteriesStr.DeviceBatteries_Empty.Text(locale),
        };
        var failed = status == DeviceBatteryStatus.Failed;
        return new ItemListState(
            failed ? StatusKind.Problem : StatusKind.Empty,
            why,
            failed ? new ItemStateAction(Strings.Get(locale, Str.Common_Retry), retry) { Glyph = Glyphs.Refresh } : null)
        {
            Shorter = status switch
            {
                DeviceBatteryStatus.Failed => [Strings.Get(locale, Str.Message_CouldNotLoad), Strings.Get(locale, Str.Message_Failed)],
                DeviceBatteryStatus.Loading => [],
                _ => [DeviceBatteriesStr.DeviceBatteries_None.Text(locale)],
            },
        };
    }

    /// <summary>[S-10005] A device's menu: Windows' Bluetooth &amp; devices page and [S-21767] Show as desktop icon (a device's). Refresh is the widget's, in the bar ([S-23693]).</summary>
    public static IReadOnlyList<ItemMenuEntry> Menu(Action open, ItemMenuEntry? show) =>
    [
        new ItemMenuEntry(Glyphs.Open, DeviceBatteriesStr.DeviceBatteries_OpenSettings.Text(), open, Section: MenuSection.Open),
        .. show is { } line ? [line] : Array.Empty<ItemMenuEntry>(),
    ];
}
