using Themia.App.Shell;

namespace Themia.Widget.Icon;

/// <summary>
/// Debug renders only ([S-1917], [S-15006]): <c>sample</c> the default star; <c>picked</c> another icon (the sun); <c>named</c> an icon
/// with a name; <c>longname</c> one whose name is wider than most cards.
/// </summary>
internal sealed partial class IconWidgetView
{
    protected override IReadOnlyList<string> OwnPreviewStates { get; } = ["sample", "picked", "named", "longname"];

    protected override Task ShowOwnPreviewStateAsync(string state)
    {
        IconWidgetConfig? shown = state switch
        {
            "picked" => new IconWidgetConfig { Glyph = Glyphs.Sun },
            "named" => new IconWidgetConfig { Glyph = Glyphs.Folder, Name = "Invoices" },
            "longname" => new IconWidgetConfig { Glyph = Glyphs.Folder, Name = "Invoices still to be paid" },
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
