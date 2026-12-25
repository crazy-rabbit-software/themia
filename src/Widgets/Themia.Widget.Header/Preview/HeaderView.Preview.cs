using Themia.App.Shell;
using Themia.Core.Model;

namespace Themia.Widget.Header;

/// <summary>
/// Debug renders only ([S-1917]): <c>sample</c> the gallery's picture (<see cref="ShowSampleAsync"/>), <c>plain</c> a title and a glyph,
/// <c>placed</c> a title with its place and a caption, <c>captioned</c> a title and a caption longer than the card, <c>untitled</c> none typed yet.
/// The inline check alone asks for more, not listed: <c>centred</c> and <c>ended</c>, a title with its glyph in the middle and at the end, and every one with its
/// title being renamed ([S-23700]: <c>renaming</c> the sample, <c>renamingPlain</c>, ...).
/// </summary>
internal sealed partial class HeaderView
{
    protected override IReadOnlyList<string> OwnPreviewStates { get; } = ["sample", "plain", "placed", "captioned", "untitled"];

    protected override async Task ShowOwnPreviewStateAsync(string state)
    {
        const string Renaming = "renaming";
        if (state.StartsWith(Renaming, StringComparison.Ordinal))
        {
            await ShowOwnPreviewStateAsync(state == Renaming ? "sample" : state[Renaming.Length..].ToLowerInvariant());
            UpdateLayout();
            Rename();
            return;
        }

        HeaderConfig? shown = state switch
        {
            "plain" => new HeaderConfig { Text = "This PC", Glyph = Glyphs.Display },
            "placed" => new HeaderConfig { Text = "Weather", Caption = "Next three days", Latitude = 47.37, Longitude = 8.54, PlaceName = "Zürich, Zurich, Switzerland" },
            "captioned" => new HeaderConfig { Text = "The weather where the family lives, this week and next", Glyph = Glyphs.Weather, Caption = "Zürich, Bern and Lucerne, refreshed every fifteen minutes" },
            "untitled" => new HeaderConfig(),
            "centred" or "ended" => new HeaderConfig { Text = "This PC", Glyph = Glyphs.Display },
            _ => null,
        };

        if (shown is null)
        {
            await ShowSampleAsync();
            return;
        }

        ApplyConfig(shown);
        if (state is "centred" or "ended")
        {
            ApplyAlign(state == "centred" ? ContentAlign.Center : ContentAlign.Right);
        }
    }
}
