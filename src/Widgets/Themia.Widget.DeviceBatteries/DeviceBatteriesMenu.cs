using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Core.Settings;

namespace Themia.Widget.DeviceBatteries;

/// <summary>
/// [S-10006] The widget's options, on its page ([S-3719]): where a battery counts as low, whether a charging device is
/// listed, which devices show in what order ([S-17623]) and the gap between them; on the Layout tab the kind of list and
/// every list's lines under it ([S-19927]). How often Windows is asked is no setting.
/// </summary>
internal static class DeviceBatteriesMenu
{
    /// <param name="batteries">What the host read last (<c>DeviceBatteryList.Now</c>): the devices the checklist offers.</param>
    /// <param name="watch">
    /// The host's reads (<c>DeviceBatteryList.Watch</c>): [S-17624] a page built before the first read is built again when a read
    /// offers other devices.
    /// </param>
    public static void Lines(WidgetMenuLines menu, DeviceBatteriesConfig config, Func<DeviceBatterySnapshot> batteries, Func<Action, IDisposable> watch)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(batteries);
        ArgumentNullException.ThrowIfNull(watch);

        menu.Lines.Add(menu.Choice(
            Glyphs.Battery,
            DeviceBatteriesStr.DeviceBatteries_Settings_Low.Text(),
            [.. DeviceBatteriesConfig.Thresholds.Select(t => (t, LocaleFormat.Percent(Strings.Current, t)))],
            config.EffectiveThreshold,
            value => config.LowThreshold = value));

        menu.Lines.Add(menu.Toggle(Glyphs.ChargingBolt, DeviceBatteriesStr.DeviceBatteries_Settings_Charging.Text(), config.ShowCharging, on => config.ShowCharging = on));

        // [S-17623] The devices there now as one checklist in the list's order (hidden ones too).
        var shown = Choices(batteries(), config.ShowCharging);
        MenuFollow.Follow(menu, watch, shown, () => Choices(batteries(), config.ShowCharging));
        menu.Lines.Add(ItemMenuLines.Checklist(menu, config, shown));

        // [S-16673] The gap between the devices; a table has none.
        if (ItemLayout.TakesGap(config.Style))
        {
            menu.Lines.Add(SettingsLine.Separator);
            menu.Lines.Add(ItemMenuLines.Gap(menu, config.Gap, value => config.Gap = value));
        }

        // [S-19927] The Layout tab: every list's.
        ListLayoutLines.Add(menu, config, DeviceItems.Parts, ItemMenuLines.DevicePartName);
    }

    /// <summary>[S-17623] Every device the list can show now, hidden ones too, in its own order (lowest battery first): id, name, glyph.</summary>
    internal static IReadOnlyList<ItemChoice> Choices(DeviceBatterySnapshot batteries, bool showCharging)
    {
        var rows = batteries.Status == DeviceBatteryStatus.Ok
            ? DeviceBatteriesRules.Arrange(batteries.Readings, showCharging)
            : [];
        return [.. rows.Select(row => new ItemChoice(
            row.Id,
            row.Name.Length > 0 ? row.Name : DeviceBatteriesStr.DeviceBatteries_Unknown.Text(),
            DeviceItems.Glyph(row.Kind)))];
    }
}
