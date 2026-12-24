using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;

namespace Themia.Sdk.WinUI.Cards;

/// <summary>
/// [S-21838] A list that is one part of a card, its lines the kind's own (a heading, an event, a span of days), each as high as it says: they stand
/// from the top, the last one in sight fades as a list's does while there is more below, and the rest is a scroll away. A widget whose whole face is
/// a list has the item list (<see cref="Themia.Sdk.WinUI.Items.ItemList"/>).
/// </summary>
public sealed partial class CardLinesView : Grid, IDisposable
{
    private readonly ScrollFade? _fade;

    /// <param name="lines">The lines and how high each is.</param>
    /// <param name="width">How wide every line is.</param>
    /// <param name="height">How high the part is: the lines scroll where they need more.</param>
    public CardLinesView(IReadOnlyList<(FrameworkElement Line, double Height)> lines, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var list = new StackPanel { Width = width, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var (line, tall) in lines)
        {
            line.Width = width;
            line.Height = tall;
            list.Children.Add(line);
        }

        var scroll = new ScrollViewer
        {
            Content = list,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollMode = ScrollMode.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollMode = ScrollMode.Disabled,
        };
        Children.Add(scroll);
        if (lines.Sum(l => l.Height) > height)
        {
            _fade = new ScrollFade(scroll, list);
            _fade.Refresh();
        }
    }

    /// <summary>Its owner lets it go when it draws its card again.</summary>
    public void Dispose() => _fade?.Dispose();
}
