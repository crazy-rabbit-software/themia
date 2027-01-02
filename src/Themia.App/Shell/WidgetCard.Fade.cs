using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Animation;
using Themia.App.Shell.Motion;
using Themia.App.Widgets;

namespace Themia.App.Shell;

/// <summary>[S-25019] The card as it fades while nobody uses it, as its surface says (<see cref="DesktopWindow"/>).</summary>
internal sealed partial class WidgetCard
{
    /// <summary>How long a card takes to fade; it comes back at once.</summary>
    private static readonly TimeSpan FadeTime = TimeSpan.FromMilliseconds(600);

    /// <summary>[S-25021] Something in the widget asks for attention.</summary>
    internal bool AsksAttention { get; private set; }

    void IWidgetSurface.AskAttention(bool asks)
    {
        if (AsksAttention != asks)
        {
            AsksAttention = asks;
            _host.AttentionChanged(this);
        }
    }

    private double _seen = 1;

    /// <summary>
    /// Draw the card at <paramref name="seen"/> of itself, 1 whole. Less than now it glides there, where anything moves; more it is at once. What stands on
    /// its plates goes with it.
    /// </summary>
    internal void SetSeen(double seen)
    {
        if (_seen.Equals(seen))
        {
            return;
        }

        _gliding?.Stop();
        _gliding = null;
        var (from, fades) = (Opacity, seen < _seen && SystemMotion.AnimationsEnabled);
        _seen = seen;
        ShowMoveOpacity();
        if (fades)
        {
            // The value is there already: the glide is drawn over it, and the end of it, or a stop, shows the value.
            _gliding = new Storyboard();
            foreach (var part in new UIElement[] { this, OverhangPlate })
            {
                var glide = new DoubleAnimation { From = from, To = Opacity, Duration = FadeTime, FillBehavior = FillBehavior.Stop };
                Storyboard.SetTarget(glide, part);
                Storyboard.SetTargetProperty(glide, "Opacity");
                _gliding.Children.Add(glide);
            }

            _gliding.Begin();
        }
    }

    /// <summary>The glide of the last fade. No <see cref="UIElement.OpacityTransition"/>: XAML refuses it on a card an intro holds the visual of.</summary>
    private Storyboard? _gliding;

#if DEBUG
    /// <summary>[S-25024] For the fade check: whether the card fades or faded gliding.</summary>
    internal bool GlidedForCheck => _gliding is not null;
#endif
}
