using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Themia.Sdk.Kit;
using static Themia.App.Shell.RowFrame;

namespace Themia.App.Shell;

/// <summary>
/// [S-20122] An amount picked from an ordered row of them (every 15 minutes, 30 minutes, an hour): a slider whose stops are the
/// values, a tick each, the chosen one's words at the row's end. A drag says the stop under the thumb and stores it once, on
/// the release; an arrow, Home, End or the wheel stores the stop it steps to (<see cref="SlideTrack"/>).
/// </summary>
internal static class StepSlider
{
    /// <summary>The row: its name, the slider, the stop's words.</summary>
    public static FrameworkElement Row(PageRow row)
    {
        var steps = row.Steps!;
        var last = steps.Texts.Count - 1;
        var words = Said(row.Value ?? string.Empty, FamilyType.Body, row.Disabled);
        words.MaxWidth = double.PositiveInfinity;
        words.TextAlignment = TextAlignment.Right;

        // As wide as its widest stop's words, so the track stands still while the words change.
        words.Width = SlideTrack.WordsWidth([.. steps.Texts, row.Value ?? string.Empty]);

        var track = SlideTrack.Of(
            row,
            new SlideRange(0, Math.Max(last, 1), 1, steps.At < 0 ? null : steps.At),
            at => steps.Texts[Math.Clamp((int)at, 0, last)],
            text => words.Text = text,
            at => steps.Pick(Math.Clamp((int)at, 0, last)));
        track.TickFrequency = 1;
        track.TickPlacement = TickPlacement.Outside;
        track.IsEnabled = !row.Disabled && last > 0;
        return Lay(row, SlideTrack.End(track, words), row.Caption);
    }
}
