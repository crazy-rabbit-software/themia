using Microsoft.UI.Xaml;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Timers;

/// <summary>[S-21514] A timer's bar as <see cref="TimeBars"/> lays it.</summary>
internal sealed partial class TimeBarView : BarView
{
    public TimeBarView() => FlowDirection = FlowDirection.LeftToRight;

    public void Show(TimeBar bar, double width, double height) => Show(TimeBars.Pieces(bar, width, height));
}
