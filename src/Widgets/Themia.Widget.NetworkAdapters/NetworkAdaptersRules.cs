using Themia.Core.Widgets;
using Themia.Sdk.Items;

namespace Themia.Widget.NetworkAdapters;

/// <summary>[S-17472] [S-17473] Which adapters the list shows, in what order. Pure.</summary>
public static class NetworkAdaptersRules
{
    /// <summary>
    /// [S-2416] [S-17473] The adapters the list shows: every counted adapter with an address or traffic
    /// (<see cref="NetworkDetailRules.Listed"/>), not hidden, the user's order first, then [S-22172] the busiest, the idle ones last.
    /// </summary>
    /// <param name="first">What holds the first place in a list that ranks itself; null: every read ranks anew.</param>
    public static IReadOnlyList<InterfaceRate> Arrange(ThroughputSample sample, IReadOnlyDictionary<string, string> addresses, IItemChoice config, Func<IReadOnlyList<InterfaceRate>, IReadOnlyList<InterfaceRate>>? first = null)
    {
        ArgumentNullException.ThrowIfNull(sample);
        ArgumentNullException.ThrowIfNull(addresses);
        ArgumentNullException.ThrowIfNull(config);
        var shown = AdapterRows.BusiestFirst(ItemOrder.Arrange(sample.Interfaces.Where(i => NetworkDetailRules.Listed(i, addresses)), i => i.Id, config.Hidden, []));
        return ItemOrder.Ordered(first?.Invoke(shown) ?? shown, i => i.Id, config.Order);
    }

    /// <summary>[S-20412] How many of the adapters shown are connected: they have an address (one listed for its traffic alone has none now).</summary>
    public static int Connected(ThroughputSample sample, IReadOnlyDictionary<string, string> addresses, IItemChoice config)
        => Arrange(sample, addresses, config).Count(a => addresses.ContainsKey(a.Id));
}
