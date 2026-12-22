using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>
/// [S-20055] The padding a card's content keeps inside its box, which a transparent widget has none of (owner, 2026-12-22,
/// WR-127: "the clock widget does not respect the no padding rule when showing with transparent background yet"): at its sides,
/// under the card's top edge and over its foot. The card takes exactly this back (Core's <c>CardContent.Margins</c>), so
/// the content reaches the widget's edges. Pure.
/// </summary>
/// <param name="Side">At its left and right.</param>
/// <param name="Top">Under the card's top edge.</param>
/// <param name="Foot">Over the card's foot.</param>
public readonly record struct ContentInset(double Side, double Top, double Foot)
{
    /// <summary>None: a picture, a plot, a button, whose own drawing already reaches every edge.</summary>
    public static ContentInset None => default;

    /// <summary>Rows: the inset at the sides alone, the first row on the card's top edge and the rows running to its foot.</summary>
    public static ContentInset Rows => new(FamilySpace.Inset, 0, 0);

    /// <summary>A face or a tile: the inset all round.</summary>
    public static ContentInset Face => new(FamilySpace.Inset, FamilySpace.Inset, FamilySpace.Inset);

    /// <summary>
    /// [S-20055] What a widget with <paramref name="config"/> keeps unless its view says otherwise: a single item's by its base
    /// (<see cref="Of(ItemBase?)"/>), everything else rows.
    /// </summary>
    public static ContentInset Of(WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config is IItemBase item ? Of(item.OnBase) : Rows;
    }

    /// <summary>What an item on <paramref name="itemBase"/> keeps: a row its sides', a tile all round; null, a gauge or a face of the kind's own, all round.</summary>
    public static ContentInset Of(ItemBase? itemBase) => itemBase is ItemBase.Row or ItemBase.Thin ? Rows : Face;
}
