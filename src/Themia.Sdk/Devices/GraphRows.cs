using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;

namespace Themia.Sdk.Devices;

/// <summary>[S-22168] A new card of a short device list with its graph under the items ([S-21605]): the drives' and the network adapters'. Pure.</summary>
public static class GraphRows
{
    /// <summary>
    /// <paramref name="items"/> with the least room the graph is drawn in (<see cref="ItemLayout.GraphLeast"/>) under them; where the items stand
    /// apart, one more gap between the last and the graph.
    /// </summary>
    public static WidgetSizing Under(WidgetSizing items, WidgetGround ground)
    {
        ArgumentNullException.ThrowIfNull(items);
        return WidgetSizing.Of(items.Natural.Width, items.Natural.Height + ItemLayout.GapOf(ItemStyle.List, ground, ItemGrid.Default()) + ItemLayout.GraphLeast);
    }
}
