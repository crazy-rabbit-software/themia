using Themia.Core.Model;

namespace Themia.Widget.Text;

/// <summary>
/// Debug renders only ([S-1917]): <c>sample</c> a headline and two lines, <c>empty</c> before any words, <c>line</c> one line, <c>word</c> one word,
/// <c>long</c> a first line that wraps over several others, <c>alike</c> three lines with no headline.
/// </summary>
internal sealed partial class TextElementView
{
    private const string Three = "Back at 14:00\nLunch, then the dentist.\nAsk Sam for anything urgent.";

    protected override IReadOnlyList<string> OwnPreviewStates { get; } = ["sample", "empty", "line", "word", "long", "alike"];

    /// <summary>The state's words over the card's own settings, so a render may ask for a weight with them.</summary>
    protected override Task ShowOwnPreviewStateAsync(string state)
    {
        var shown = (TextElementConfig)_config.Clone();
        shown.Text = state switch
        {
            "empty" => string.Empty,
            "line" => "The keys are in the drawer",
            "word" => "Focus",
            "long" => "The keys are in the drawer under the printer\nWater the plants\nClose the window in the kitchen before you go\n\nPost\nBins on Tuesday\nCall the plumber",
            _ => Three,
        };
        shown.Headline = state != "alike" && shown.Headline;
        ApplyConfig(shown);
        return Task.CompletedTask;
    }
}
