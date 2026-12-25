using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>[S-20791] [S-20794] The kit's list in a small card: the room its first row needs.</summary>
public sealed partial class KitList
{
    private HeadItem? _needed;

    internal IWidgetHost Host => _host;

    /// <summary>[S-20791] The room one row needs; a check is the same on every row, so it goes down to the start of its words.</summary>
    internal HeadItem Need
    {
        get
        {
            var density = _plan.Density ?? ItemDensity.Dense;
            var height = _plan.RowHeight > 0 ? _plan.RowHeight : ItemGrid.Default().Whole(ItemLayout.RowNatural(density));
            return HeadItem.Row(RowNarrow.Named(0), height, false);
        }
    }

    /// <summary>[S-20791] <see cref="Need"/> is another: the rows have another height or lost their lead.</summary>
    internal event Action? NeedChanged;

    private void TellNeed()
    {
        var need = Need;
        if (_needed != need)
        {
            _needed = need;
            NeedChanged?.Invoke();
        }
    }
}
