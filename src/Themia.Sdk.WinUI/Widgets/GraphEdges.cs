using Microsoft.UI.Xaml;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;

namespace Themia.App.Widgets;

/// <summary>
/// [S-20056] An item with its graph on a transparent card: the graph in the card's box, edge to edge as on a card, and the item
/// over it wider by the padding at its sides, so its lead and its value stand on the card's edges (WR-127).
/// </summary>
public static class GraphEdges
{
    /// <summary>Lay <paramref name="face"/> in the card's <paramref name="area"/> as it stands on <paramref name="ground"/>.</summary>
    public static void Size(ItemGraphFace face, WidgetArea area, WidgetGround ground)
    {
        ArgumentNullException.ThrowIfNull(face);
        var side = ground == WidgetGround.Transparent ? FamilySpace.Inset : 0;
        face.Size(area);
        face.List.Margin = new Thickness(-side, 0, -side, 0);
        face.List.Size(area with { Width = area.Width + (2 * side) });
    }
}
