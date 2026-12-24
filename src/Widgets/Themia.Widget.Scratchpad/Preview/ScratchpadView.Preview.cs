using Themia.App.Shell.Gallery;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Widget.Scratchpad;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only: <c>drawing</c> shows a small sample drawing, <c>empty</c> a pad with none, <c>inks</c> and <c>nibs</c> the drawing with the chosen ink's or nib's choices open, where a press on it opens them ([S-21712]); <c>confirm</c> draws a sample stroke and opens the clear confirmation beside the widget
/// ([S-1500]), drawn inside the render's window (<see cref="ConfirmFlyout.RenderInWindow"/>).
/// </summary>
internal sealed partial class ScratchpadView : IWidgetPreviewState
{
    IReadOnlyList<string> IWidgetPreviewState.PreviewStates { get; } = ["drawing", "empty", "inks", "nibs", "confirm"];

    Task IWidgetPreviewState.ShowPreviewStateAsync(string state)
    {
        if (state is "drawing" or "inks" or "nibs")
        {
            // A house under a sun, every ink of it a preset's, drawn on a new card's pad.
            (_config.Across, _config.Shape) = (300, 300.0 / 164);
            Add(InkPalette.Inks[0].Hex, 4, [0.25, 0.85, 0.25, 0.5, 0.42, 0.28, 0.59, 0.5, 0.59, 0.85, 0.25, 0.85]);
            Add(InkPalette.Inks[0].Hex, 2, [0.38, 0.85, 0.38, 0.65, 0.47, 0.65, 0.47, 0.85]);
            Add(InkPalette.Inks[2].Hex, 8, [0.78, 0.25]);
            Add(InkPalette.Inks[2].Hex, 3, [0.7, 0.25, 0.66, 0.25]);
            Add(InkPalette.Inks[2].Hex, 3, [0.86, 0.25, 0.9, 0.25]);
            Add(InkPalette.Inks[2].Hex, 3, [0.78, 0.37, 0.78, 0.43]);
            Add(InkPalette.Inks[3].Hex, 3, [0.05, 0.88, 0.2, 0.86, 0.4, 0.9, 0.6, 0.87, 0.8, 0.9, 0.95, 0.87]);
            Stand();
            return state == "drawing" ? Task.CompletedTask : OpenChoicesAsync(state == "inks" ? PadTool.Ink : PadTool.Nib);

            void Add(string color, double width, List<double> points) => _config.Strokes.Add(new InkStroke { Color = color, Width = width, Points = points });
        }

        if (state != "confirm")
        {
            return Task.CompletedTask;
        }

        _config.Strokes.Add(new InkStroke
        {
            Color = ScratchpadConfig.DefaultPenColor,
            Points = [0.2, 0.6, 0.35, 0.35, 0.5, 0.55, 0.65, 0.3, 0.8, 0.5],
        });
        Stand();

        // [S-1501] Clear is the card menu's command: its question opens beside the widget.
        _ = AskToClearAsync(this);

        // The flyout opens with an animation; the render draws it once it has settled.
        return Task.Delay(900);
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
