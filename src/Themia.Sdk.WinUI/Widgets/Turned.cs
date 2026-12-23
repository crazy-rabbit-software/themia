using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Themia.App.Widgets;

/// <summary>
/// [S-20762] A panel that lays its one child upright, or turned a quarter clockwise in its whole box (read from the top down),
/// measured with its sides exchanged so its lines run along the card's height.
/// </summary>
public sealed partial class Turned : Panel
{
    private readonly CompositeTransform _turn = new();
    private bool _on;

    public Turned(FrameworkElement child)
    {
        ArgumentNullException.ThrowIfNull(child);
        child.RenderTransform = _turn;
        Children.Add(child);
    }

    /// <summary>Whether the child is turned.</summary>
    public bool On
    {
        get => _on;
        set
        {
            if (value != _on)
            {
                _on = value;
                InvalidateMeasure();
                InvalidateArrange();
            }
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var child = Children[0];
        child.Measure(_on ? new Size(availableSize.Height, availableSize.Width) : availableSize);
        return _on ? new Size(child.DesiredSize.Height, child.DesiredSize.Width) : child.DesiredSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Children[0].Arrange(new Rect(0, 0, _on ? finalSize.Height : finalSize.Width, _on ? finalSize.Width : finalSize.Height));
        _turn.Rotation = _on ? 90 : 0;
        _turn.TranslateX = _on ? finalSize.Width : 0;
        return finalSize;
    }
}
