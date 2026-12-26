using Themia.App.Shell.Gallery;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Widget.Scratchpad;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only: <c>drawing</c> shows a small sample drawing, <c>empty</c> a pad with none, <c>inks</c> and <c>nibs</c> the drawing with the chosen ink's or nib's choices open, where a press on it opens them ([S-21712]); <c>picker</c> (<c>pickerMany</c> over thirty) the title bar's menu, <c>gone</c> and <c>unreadable</c> a drawing that was deleted or whose file is damaged, <c>notsaved</c> a write that failed ([S-24567]). There is no pool behind them.
/// </summary>
internal sealed partial class ScratchpadView : IWidgetPreviewState
{
    IReadOnlyList<string> IWidgetPreviewState.PreviewStates { get; } = ["drawing", "empty", "inks", "nibs", "picker", "pickerMany", "gone", "unreadable", "notsaved"];

    Task IWidgetPreviewState.ShowPreviewStateAsync(string state)
    {
        if (state is "gone" or "unreadable")
        {
            _page.State = state == "gone" ? PadState.Deleted : PadState.Unreadable;
            Stand();
            return Task.CompletedTask;
        }

        if (state is "drawing" or "inks" or "nibs" or "picker" or "pickerMany" or "notsaved")
        {
            // A house under a sun, every ink of it a preset's, drawn on a new card's pad.
            (Drawing.Across, Drawing.Shape) = (300, 300.0 / 164);
            Add(InkPalette.Inks[0].Hex, 4, [0.25, 0.85, 0.25, 0.5, 0.42, 0.28, 0.59, 0.5, 0.59, 0.85, 0.25, 0.85]);
            Add(InkPalette.Inks[0].Hex, 2, [0.38, 0.85, 0.38, 0.65, 0.47, 0.65, 0.47, 0.85]);
            Add(InkPalette.Inks[2].Hex, 8, [0.78, 0.25]);
            Add(InkPalette.Inks[2].Hex, 3, [0.7, 0.25, 0.66, 0.25]);
            Add(InkPalette.Inks[2].Hex, 3, [0.86, 0.25, 0.9, 0.25]);
            Add(InkPalette.Inks[2].Hex, 3, [0.78, 0.37, 0.78, 0.43]);
            Add(InkPalette.Inks[3].Hex, 3, [0.05, 0.88, 0.2, 0.86, 0.4, 0.9, 0.6, 0.87, 0.8, 0.9, 0.95, 0.87]);
            Stand();
            if (state == "notsaved")
            {
                ShowUnsaved(true);
            }

            return state is "drawing" or "notsaved" ? Task.CompletedTask : state is "picker" or "pickerMany" ? OpenPickerAsync(state == "pickerMany") : OpenChoicesAsync(state == "inks" ? PadTool.Ink : PadTool.Nib);

            void Add(string color, double width, List<double> points) => Drawing.Strokes.Add(new InkStroke { Color = color, Width = width, Points = points });
        }

        return Task.CompletedTask;
    }

    /// <summary>[S-24568] The title bar's menu over sample drawings.</summary>
    private async Task OpenPickerAsync(bool many)
    {
        for (var i = 0; i < 20 && (XamlRoot is null || ActualWidth <= 0); i++)
        {
            await Task.Delay(50).ConfigureAwait(true);
        }

        var names = many ? [.. Enumerable.Range(1, 30).Select(i => "Drawing " + i)] : (string[])["Floor plan", "Garden", "Scratchpad"];
        var drawings = names.Select((name, i) => new Themia.Core.Notes.NoteMeta(i.ToString("x32", System.Globalization.CultureInfo.InvariantCulture), name, 0)).ToList();
        _picker.Show(PickerLines(drawings, drawings[^1].Id), many ? "2" : string.Empty);
        await Task.Delay(900).ConfigureAwait(true);
    }

    /// <summary>The choices a press on the chosen <paramref name="tool"/> opens, on a card whose row has it alone.</summary>
    private async Task OpenChoicesAsync(PadTool tool)
    {
        // The card is laid out before anything opens against it.
        for (var i = 0; i < 20 && (XamlRoot is null || ActualWidth <= 0); i++)
        {
            await Task.Delay(50).ConfigureAwait(true);
        }

        if (_row.TryGetValue((tool, PadToolBox.Chosen), out var button) && button is { IsLoaded: true, ActualWidth: > 0 })
        {
            OpenChoices(button, tool, tool == PadTool.Ink ? InkPalette.Inks.Count : InkPalette.Widths.Count);
        }

        await Task.Delay(900).ConfigureAwait(true);
    }
}
