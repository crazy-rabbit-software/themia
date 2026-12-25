using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Devices;

/// <summary>
/// [S-16630] [S-16632] The device family's mappings of shared data onto the item base's item (<see cref="Item"/>; owner,
/// 2026-11-23: "i want you to create a base design that all of those widgets can use. it should look very similar to how
/// todays drive widget looks like"): its lead the device's picture or glyph, its title the name, its subtitle the details
/// ("419 GB free of 931 GB", "Headphones · Connected"), its end the primary reading (a drive's used share, a device's
/// battery) and its bar that reading. A part the device has none of is no part: no reading is no percentage and no bar,
/// the line saying why. And the glyphs of the kinds of device.
/// </summary>
public static class DeviceItems
{
    /// <summary>The parts a device item has: every part but the note.</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End, ItemPart.Bar];

    /// <summary>
    /// [S-17180] What a device list draws with <paramref name="hidden"/> left out: its reading at the end, a single device's bar under it.
    /// </summary>
    public static ItemShape Shape(IReadOnlyCollection<ItemPart> hidden) => ItemShape.Of(Parts, hidden, reading: true, barAt: ItemBarAt.Value) with { Thick = true };

    /// <summary>[S-16634] [S-17180] A device list's sizing in its arrangement, its items drawn as <see cref="Shape"/> says, a Grid's and a Horizontal list's in <paramref name="cells"/> ([S-19900]; null: the base's).</summary>
    public static WidgetSizing Sizing(IItemList config, ItemCells? cells = null, WidgetGround ground = WidgetGround.Card)
    {
        ArgumentNullException.ThrowIfNull(config);
        return ItemLayout.Sizing(config.Arrangement, config.Rows, Shape(config.HiddenParts), cells, config.ColumnTitles, ground);
    }

    /// <summary>
    /// [S-16632] [S-4653] A drive as an item: its root the id, its name as This PC names it ("System (C:)"), its own picture,
    /// the used share the reading with its bar in the load's role (Caution from 70 %, Critical from 90 %), the space line
    /// under its name ("419 GB free of 931 GB"). A drive without figures has no percentage and no bar, its line saying why
    /// (a share Windows cannot reach "Disconnected network drive", "Connecting…", "No media", "Not connected").
    /// </summary>
    public static Item Drive(Locale locale, DriveEntry drive)
    {
        ArgumentNullException.ThrowIfNull(drive);
        var name = DriveRules.Title(locale, drive);
        var space = DriveRules.SpaceLine(locale, drive);
        var used = drive.UsedFraction;
        var line = used is null && drive.State == DriveState.Disconnected ? DriveRules.Description(locale, drive) : space;
        return new Item(
            drive.Root,
            name,
            new ItemLead(DriveRules.Glyph(drive), ColourRole.TextSecondary, drive),
            line,
            used is { } share ? ItemEnd.Percent(locale, share) : null,
            // [S-16631] A drive without usage (a network drive not connected or connecting too) has no bar (WR-50, owner,
            // 2026-12-10: "No bar").
            used is { } fill ? new ItemBar(fill, 0, DriveRules.Role(drive)) : null,
            Tooltip: $"{name} · {DriveRules.Description(locale, drive)} · {space}");
    }

    /// <summary>
    /// [S-22167] <paramref name="item"/> without the facts under its name where the user left the subtitle out: the lines a kind states itself know
    /// nothing of the parts hidden. Its name, end and bar stay.
    /// </summary>
    public static Item Without(Item item, IReadOnlyCollection<ItemPart>? hidden)
    {
        ArgumentNullException.ThrowIfNull(item);
        return hidden?.Contains(ItemPart.Subtitle) != true ? item
            : item with { Facts = [], Lines = item.Lines is { } lines ? lines with { Also = null, Second = null, Third = null, Slim = null } : null };
    }

    /// <summary>
    /// [S-17472] [S-22173] The parts a network adapter's item has: the device item's but the lead (one glyph over and over is filler) and
    /// the bar (an adapter has no share of a whole to show, owner, 2026-12-08: "network adaptors should have the same design as the usb sticks for example.").
    /// </summary>
    public static IReadOnlyList<ItemPart> AdapterParts { get; } = [ItemPart.Title, ItemPart.Subtitle, ItemPart.End];

    /// <summary>[S-17472] What an adapter list draws with <paramref name="hidden"/> left out: the device item's shape on the adapter's parts.</summary>
    public static ItemShape AdapterShape(IReadOnlyCollection<ItemPart> hidden) => ItemShape.Of(AdapterParts, hidden, reading: true, barAt: ItemBarAt.Value);

    /// <summary>[S-17472] An adapter list's sizing in its arrangement, its items drawn as <see cref="AdapterShape"/> says, in <paramref name="cells"/> as <see cref="Sizing"/>.</summary>
    public static WidgetSizing AdapterSizing(IItemList config, ItemCells? cells = null, WidgetGround ground = WidgetGround.Card)
    {
        ArgumentNullException.ThrowIfNull(config);
        return ItemLayout.Sizing(config.Arrangement, config.Rows, AdapterShape(config.HiddenParts), cells, config.ColumnTitles, ground);
    }

    /// <summary>
    /// [S-17472] [S-2416] A network adapter as an item: its id (Windows' GUID) the id, its kind's glyph the lead, its name the
    /// title, its address and link speed the line under it (whichever it has, none: no line), its download now the reading at
    /// the end ("3.4" "MB/s"; an idle adapter "0" "B/s"), no bar. The tooltip says both rates.
    /// </summary>
    /// <param name="address">Its local address as <see cref="NetworkDetailRules.LocalAddress"/> chose it; null for none.</param>
    public static Item Adapter(Locale locale, InterfaceRate adapter, string? address)
    {
        var line = NetworkDetailRules.AdapterLine(locale, address, adapter.LinkBitsPerSecond) ?? string.Empty;
        var rate = ReadoutRules.Split(Formatting.Rate(locale, adapter.Down));
        var rates = $"{NetworkDetailRules.DownRate(locale, adapter.Down)} · {NetworkDetailRules.UpRate(locale, adapter.Up)}";
        return new Item(
            adapter.Id,
            adapter.Name,
            new ItemLead(Glyph(adapter.Medium)),
            line,
            ItemEnd.Reading(rate.Value, rate.Unit),
            Tooltip: line.Length > 0 ? $"{adapter.Name} · {rates} · {line}" : $"{adapter.Name} · {rates}");
    }

    /// <summary>[S-17472] [S-2416] An adapter's glyph by its kind: Wi-Fi, a cable, a cellular modem, any other network.</summary>
    public static string Glyph(AdapterMedium medium) => medium switch
    {
        AdapterMedium.Wireless => Glyphs.Wifi,
        AdapterMedium.Ethernet => Glyphs.Ethernet,
        AdapterMedium.Cellular => Glyphs.Signal,
        _ => Glyphs.Network,
    };

    /// <summary>[S-16632] [S-240] A peripheral's glyph by its kind: headphones, mouse, keyboard, phone, controller, pen, watch, any other device.</summary>
    public static string Glyph(DeviceKind kind) => kind switch
    {
        DeviceKind.Audio => Glyphs.Headphone,
        DeviceKind.Mouse => Glyphs.Mouse,
        DeviceKind.Keyboard => Glyphs.Keyboard,
        DeviceKind.Phone => Glyphs.Phone,
        DeviceKind.Gamepad => Glyphs.Game,
        DeviceKind.Pen => Glyphs.Pen,
        DeviceKind.Watch => Glyphs.Watch,
        _ => Glyphs.Devices,
    };

    /// <summary>
    /// [S-16632] A battery's bar: the accent, Critical at or below <paramref name="low"/> % (the battery's own low, as the
    /// tray turns a low battery red); a battery is good full, so it never takes Caution for being high.
    /// </summary>
    public static ColourRole BatteryRole(int percent, int low) => percent <= low ? ColourRole.Critical : ColourRole.Accent;
}
