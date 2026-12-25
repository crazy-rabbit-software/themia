using Microsoft.UI.Xaml;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using static Themia.App.Shell.RowFrame;

namespace Themia.App.Shell;

/// <summary>
/// [S-20123] A number with a natural range (a size, an opacity, a radius): a slider, its value in a box at the row's end that
/// takes it typed. A drag says the value under the thumb and stores it once, on the release (<see cref="SlideTrack"/>). A
/// number without one (a port, shares owned) is a <see cref="NumberField"/>.
/// </summary>
internal static class RangeSlider
{
    /// <summary>The row: its name, the slider, the value's box.</summary>
    public static FrameworkElement Row(PageRow row)
    {
        var number = row.Number!;
        var box = NumberField.EntryBox(row, ShellMetrics.Page.SlideWords);
        var track = SlideTrack.Of(row, new SlideRange(number.Min, number.Max, number.Step, number.Value), number.Format, text => box.Text = text, value => number.Commit(value));
        return Lay(row, SlideTrack.End(track, box), row.Caption);
    }
}
