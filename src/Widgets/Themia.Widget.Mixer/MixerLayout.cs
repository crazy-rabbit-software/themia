using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Widget.Mixer;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-449] [S-19760] The mixer's measures: its rows are its items' base's ([S-19740]: a row item 60 tall, a thin row 30), as
/// many as the card reaches, the playing apps first and the quiet ones under them while rows are left.
/// </summary>
public static class MixerLayout
{
    /// <summary>[S-20025] The fewest rows a card stands and a new mixer's.</summary>
    public const int MinRows = 1, NewRows = 5;

    /// <summary>
    /// [S-20025] [S-19760] The mixer's sizing: its density's list of items with a slider (<see cref="ItemLayout.Sizing(ItemStyle, int, ItemShape, ItemCells?, bool, WidgetGround)"/>):
    /// one row at least, five a new one's natural height, the rows keeping their size ([S-14810]); never narrower
    /// than an app's lead, the start of its name, the slider's least travel and "100 %" ([S-19744]).
    /// </summary>
    public static WidgetSizing Sizing(MixerConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return ItemLayout.Sizing(config.Arrangement, NewRows, MixerItems.Shape);
    }

    /// <summary>[S-21021] The height a Compact line stands in the list.</summary>
    public static double Line { get; } = ItemSize.Optimal(ItemLayout.RowNatural(ItemDensity.Compact), ItemGrid.Default());

    /// <summary>[S-21021] How many Compact lines stand whole in <paramref name="height"/>, one at least.</summary>
    public static int Whole(double height) => Math.Max(MinRows, (int)Math.Floor((height + LayoutMath.Tolerance) / Line));

    /// <summary>
    /// [S-21023] The order of the rows: the apps that can be heard, then what plays at 0 %, then the muted, then the silent, each by name, the
    /// system sounds last. While a hand is on the
    /// list its rows stand as they did (<paramref name="held"/>, their keys in order; empty: none is), what is new after them: an app muted or dragged
    /// free never leaves from under the pointer.
    /// </summary>
    public static IReadOnlyList<MixerRow> Ordered(IEnumerable<MixerRow> rows, IReadOnlyList<string> held)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(held);
        var place = held.Select((key, at) => (key, at)).ToDictionary(k => k.key, k => k.at, StringComparer.Ordinal);
        return
        [
            .. rows.OrderBy(r => place.GetValueOrDefault(r.Key, int.MaxValue))
                .ThenBy(Rank)
                .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(r => r.Key, StringComparer.Ordinal),
        ];
    }

    private static int Rank(MixerRow row) => row.IsSystem ? 4 : !row.Active ? 3 : row.Muted ? 2 : MixerRules.DisplayPercent(row) <= 0 ? 1 : 0;

    /// <summary>
    /// [S-1228] The quiet apps shown under <paramref name="playing"/> playing ones in a card of <paramref name="rows"/> rows: the
    /// rows left, never more than there are, none while nothing plays.
    /// </summary>
    public static int Quiet(int rows, int playing, int quiet)
        => playing <= 0 ? 0 : Math.Max(0, Math.Min(Math.Max(MinRows, rows) - playing, quiet));
}
