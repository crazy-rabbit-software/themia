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
    public const int MinRows = 1, NewRows = 4;

    /// <summary>
    /// [S-20025] [S-19760] The mixer's sizing: its style's list of items with a slider (<see cref="ItemLayout.Sizing(ItemStyle, int, ItemShape, ItemCells?, bool, WidgetGround)"/>):
    /// one row at least, four a new one's natural height, the rows keeping their size ([S-14810]); never narrower
    /// than an app's lead, the start of its name, the slider's least travel and "100 %" ([S-19744]).
    /// </summary>
    public static WidgetSizing Sizing(MixerConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return ItemLayout.Sizing(config.Arrangement, NewRows, MixerItems.Shape);
    }

    /// <summary>
    /// [S-1228] The quiet apps shown under <paramref name="playing"/> playing ones in a card of <paramref name="rows"/> rows: the
    /// rows left, never more than there are, none while nothing plays.
    /// </summary>
    public static int Quiet(int rows, int playing, int quiet)
        => playing <= 0 ? 0 : Math.Max(0, Math.Min(Math.Max(MinRows, rows) - playing, quiet));
}
