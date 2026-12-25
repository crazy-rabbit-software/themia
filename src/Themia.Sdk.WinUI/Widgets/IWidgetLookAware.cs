using Microsoft.UI.Xaml.Media;

namespace Themia.App.Widgets;

/// <summary>
/// [S-23545] A view with a part that takes colours and type as values, not as the family's brushes and texts, which follow the design where
/// they stand (a rich text control's text). The card tells it each time the design was applied; asked for what is in force already, it does nothing.
/// </summary>
public interface IWidgetLookAware
{
    /// <param name="font">The design's font, as the card gives it to everything in it; null for Windows' own.</param>
    void ApplyLook(FontFamily? font);
}
