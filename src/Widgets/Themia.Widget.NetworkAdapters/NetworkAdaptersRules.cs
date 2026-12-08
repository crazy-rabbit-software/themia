using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;

namespace Themia.Widget.NetworkAdapters;

/// <summary>[S-17472] [S-17473] Which adapters the list shows, in what order, as items. Pure.</summary>
public static class NetworkAdaptersRules
{
    /// <summary>
    /// [S-2416] [S-17473] The adapters the list shows: every counted adapter with an address or traffic
    /// (<see cref="NetworkDetailRules.Listed"/>) in the sample's order (busiest first), not hidden, the user's order first.
    /// </summary>
    public static IReadOnlyList<InterfaceRate> Arrange(ThroughputSample sample, IReadOnlyDictionary<string, string> addresses, IItemChoice config)
    {
        ArgumentNullException.ThrowIfNull(sample);
        ArgumentNullException.ThrowIfNull(addresses);
        ArgumentNullException.ThrowIfNull(config);
        return ItemOrder.Arrange(sample.Interfaces.Where(i => NetworkDetailRules.Listed(i, addresses)), i => i.Id, config.Hidden, config.Order);
    }

    /// <summary>
    /// [S-17472] The list's items: each adapter shown as the device item (<see cref="DeviceItems.Adapter"/>); none (no adapter,
    /// every one hidden) keeps the face, one item: the network glyph and "No connection" (WR-10).
    /// </summary>
    public static IReadOnlyList<Item> Items(Locale locale, ThroughputSample sample, IReadOnlyDictionary<string, string> addresses, IItemChoice config)
    {
        var shown = Arrange(sample, addresses, config);
        return shown.Count > 0 ? [.. shown.Select(a => DeviceItems.Adapter(locale, a, addresses.GetValueOrDefault(a.Id)))] : [Nothing(locale)];
    }

    /// <summary>[S-17472] The face with no adapter to show: the network glyph and why, no reading.</summary>
    public static Item Nothing(Locale locale)
    {
        var why = Strings.Get(locale, Str.Details_Network_NoConnection);
        return new Item(string.Empty, string.Empty, new ItemLead(DeviceItems.Glyph(AdapterMedium.Other)), why, Tooltip: why);
    }
}
