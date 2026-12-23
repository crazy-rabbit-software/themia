using Themia.App.Shell;

namespace Themia.Widget.Header;

/// <summary>
/// Debug renders only ([S-1917]): <c>sample</c> the gallery's picture (<see cref="ShowSampleAsync"/>), <c>plain</c> a title and a glyph,
/// <c>placed</c> a title with its place and a caption, <c>captioned</c> a title and a caption longer than the card, <c>untitled</c> none typed yet.
/// </summary>
internal sealed partial class HeaderView
{
    protected override IReadOnlyList<string> OwnPreviewStates { get; } = ["sample", "plain", "placed", "captioned", "untitled"];

    protected override Task ShowOwnPreviewStateAsync(string state)
    {
        HeaderConfig? shown = state switch
        {
            "plain" => new HeaderConfig { Text = "This PC", Glyph = Glyphs.Display },
            "placed" => new HeaderConfig { Text = "Weather", Caption = "Next three days", Latitude = 47.37, Longitude = 8.54, PlaceName = "Zürich, Zurich, Switzerland" },
            "captioned" => new HeaderConfig { Text = "The weather where the family lives, this week and next", Glyph = Glyphs.Weather, Caption = "Zürich, Bern and Lucerne, refreshed every fifteen minutes" },
            "untitled" => new HeaderConfig(),
            _ => null,
        };

        if (shown is null)
        {
            return ShowSampleAsync();
        }

        ApplyConfig(shown);
        return Task.CompletedTask;
    }
}
