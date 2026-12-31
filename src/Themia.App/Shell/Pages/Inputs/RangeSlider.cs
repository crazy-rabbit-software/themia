using Microsoft.UI.Xaml.Controls;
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
        if (row.Ends is not null || row.OnlySaid)
        {
            return Lay(row, Words(row, number), row.Caption);
        }

        var box = NumberField.EntryBox(row, ShellMetrics.Page.SlideWords);
        var track = SlideTrack.Of(row, new SlideRange(number.Min, number.Max, number.Step, number.Value), number.Format, text => box.Text = text, value => number.Commit(value), Tried(number));
        return Lay(row, SlideTrack.End(track, box), row.Caption);
    }

    /// <summary>[S-24824] What a drag passes is shown where the line shows it (the card's Scale), and what holds again once it ends.</summary>
    private static Action<double?> Tried(MenuSlider number) => value =>
    {
        if (value is { } shown)
        {
            number.Preview(shown);
        }
        else
        {
            number.Cancel();
        }
    };

    /// <summary>[S-24351] A track with no box: what its two ends are, in words, or its value said beside it.</summary>
    private static StackPanel Words(PageRow row, MenuSlider number)
    {
        var after = RowFrame.Said(row.Ends?.Most ?? row.Value ?? string.Empty, FamilyType.Caption, row.Disabled);
        after.MinWidth = ShellMetrics.Page.SlideEnd;
        after.TextAlignment = TextAlignment.Right;
        var track = SlideTrack.Of(row, new SlideRange(number.Min, number.Max, number.Step, number.Value), number.Format, text =>
        {
            if (row.Ends is null)
            {
                after.Text = text;
            }
        }, value => number.Commit(value), Tried(number));
        var end = SlideTrack.End(track, after);
        if (row.Ends is { } ends)
        {
            end.Children.Insert(0, RowFrame.Said(ends.Least, FamilyType.Caption, row.Disabled));
        }

        return end;
    }
}
