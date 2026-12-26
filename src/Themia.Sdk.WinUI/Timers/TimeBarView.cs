using Microsoft.UI.Xaml;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Timers;

/// <summary>[S-21514] A timer's bar as <see cref="TimeBars"/> lays it.</summary>
internal sealed partial class TimeBarView : BarView
{
    /// <summary>[S-21521] Time runs left to right in every language; days run as their names do.</summary>
    public void Show(TimeBar bar, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(bar);
        if (bar.RunsWithText)
        {
            ClearValue(FlowDirectionProperty);
        }
        else
        {
            FlowDirection = FlowDirection.LeftToRight;
        }

        Show(TimeBars.Pieces(bar, width, height));
    }
}
