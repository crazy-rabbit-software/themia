using Themia.Core.Model;

namespace Themia.Widget.Text;

/// <summary>
/// Debug renders only ([S-1917]): <c>sample</c> a header and a body of two lines, <c>empty</c> before any words, <c>line</c> a body of one line,
/// <c>word</c> one word, <c>long</c> a body of many lines, <c>header</c> a header alone, <c>typing</c> and <c>renaming</c> the body and the header typed over,
/// <c>typeOwn</c> and <c>renameOwn</c> the same over the words the card has ([S-24473]).
/// </summary>
internal sealed partial class TextElementView
{
    private const string Header = "Back at 14:00", Two = "Lunch, then the dentist.\nAsk Sam for anything urgent.";

    protected override IReadOnlyList<string> OwnPreviewStates { get; } = ["sample", "empty", "line", "word", "long", "header", "typing", "renaming", "typeOwn", "renameOwn"];

    /// <summary>The state's words over the card's own settings, so a render may ask for a weight with them.</summary>
    protected override Task ShowOwnPreviewStateAsync(string state)
    {
        if (state is "typeOwn" or "renameOwn")
        {
            (state == "typeOwn" ? (Action)(() => TypeBody()) : RenameHeader)();
            return Task.CompletedTask;
        }

        var shown = (TextElementConfig)_config.Clone();
        (shown.Title, shown.Text) = state switch
        {
            "empty" => (string.Empty, string.Empty),
            "line" => (string.Empty, "The keys are in the drawer"),
            "word" => (string.Empty, "Focus"),
            "long" => ("The keys are in the drawer under the printer", "Water the plants\nClose the window in the kitchen before you go\n\nPost\nBins on Tuesday\nCall the plumber"),
            "header" => (Header, string.Empty),
            _ => (Header, Two),
        };
        ApplyConfig(shown);
        if (state == "typing")
        {
            TypeBody();
        }
        else if (state == "renaming")
        {
            RenameHeader();
        }

        return Task.CompletedTask;
    }
}
