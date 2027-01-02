using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>[S-25128] The words beside the pointer while what it holds can't be let go there: one line in the shell's own frame, over every layer of the surface.</summary>
/// <param name="layer">The surface's layer over every other.</param>
internal sealed class DragHintView(Canvas layer)
{
    /// <summary>The widest it is before its words wrap.</summary>
    private const double Widest = 320;

    private Border? _box;
    private TextBlock? _text;

    /// <summary>The words it shows now; null while it shows none.</summary>
    public string? Words => _box is { Visibility: Visibility.Visible } ? _text?.Text : null;

    /// <summary>Show <paramref name="words"/> under the pointer at <paramref name="pointer"/>, inside <paramref name="room"/> (both the root's DIPs); null hides it.</summary>
    public void Show(string? words, Point pointer, Size room)
    {
        if (words is null)
        {
            _box?.Visibility = Visibility.Collapsed;
            return;
        }

        var box = _box ??= Make();
        if (!string.Equals(_text!.Text, words, StringComparison.Ordinal))
        {
            _text.Text = words;
            AutomationProperties.SetName(box, words);
        }

        box.Visibility = Visibility.Visible;
        box.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var (width, height) = (box.DesiredSize.Width, box.DesiredSize.Height);

        // Below and beside the pointer, where Windows puts a drag's words; at the foot of the display above it.
        var below = pointer.Y + Fluent.Space6;
        Canvas.SetLeft(box, Math.Clamp(pointer.X + Fluent.Space4, 0, Math.Max(0, room.Width - width)));
        Canvas.SetTop(box, below + height <= room.Height ? below : Math.Max(0, pointer.Y - Fluent.Space4 - height));
    }

    private Border Make()
    {
        _text = Fluent.Text(FamilyType.Body);
        _text.TextWrapping = TextWrapping.Wrap;
        _text.MaxWidth = Widest;
        var box = new Border
        {
            Child = _text,
            Padding = new Thickness(Fluent.Space3, Fluent.Space2, Fluent.Space3, Fluent.Space2),
            IsHitTestVisible = false,
        };
        ChromeFrame.Apply(box);
        layer.Children.Add(box);
        return box;
    }
}
