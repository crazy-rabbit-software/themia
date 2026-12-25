using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Cards;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>
/// [S-22641] The system widgets' thick bar as one that can be dragged: it is drawn as the bar style's (<see cref="MeterArchView"/>), and a
/// <see cref="LevelSlider"/> nobody sees over all of it takes the hand and the keys. Pressed anywhere it goes there, and nothing of it changes size.
/// </summary>
public sealed partial class SeekBar : Grid
{
    private readonly MeterArchView _bar = new();
    private readonly LevelSlider _slider;
    private double _share;
    private ColourRole _role = ColourRole.Accent;

    /// <param name="step">The least it moves by, on 0..100.</param>
    public SeekBar(double step)
    {
        FlowDirection = FlowDirection.LeftToRight;
        _slider = new LevelSlider { Step = step, Opacity = 0, Height = double.NaN, VerticalAlignment = VerticalAlignment.Stretch };
        _slider.Moved += percent =>
        {
            _share = percent / 100;
            Draw();
            Moved?.Invoke(percent);
        };
        _slider.HeldChanged += held => HeldChanged?.Invoke(held);
        Children.Add(_bar);
        Children.Add(_slider);
        SizeChanged += (_, _) => Draw();
    }

    /// <summary>The hand moved it: 0..100.</summary>
    public event Action<double>? Moved;

    /// <summary>It was taken (true) or let go.</summary>
    public event Action<bool>? HeldChanged;

    /// <summary>The least it moves by, on 0..100 (<see cref="LevelSlider.Step"/>).</summary>
    public double Step
    {
        set => _slider.Step = value;
    }

    /// <summary>Whether the hand is on it.</summary>
    public bool Held => _slider.Held;

    /// <summary>Filled to <paramref name="share"/> (0..1), unless the hand is on it: a reading never moves a held bar.</summary>
    /// <param name="seeks">Whether it can be dragged; else it is only read.</param>
    /// <param name="name">What it is, for a screen reader.</param>
    /// <param name="role">What its filled part is drawn in: the accent, or a quiet text's for a level that is silenced.</param>
    public void Show(double share, bool seeks, string name, ColourRole role = ColourRole.Accent)
    {
        _role = role;
        if (!Held)
        {
            _share = double.IsFinite(share) ? Math.Clamp(share, 0, 1) : 0;
        }

        _slider.Visibility = seeks ? Visibility.Visible : Visibility.Collapsed;
        _slider.Show(_share * 100, name: name);
        Draw();
    }

    private void Draw()
    {
        var (width, height) = (Math.Floor(ActualWidth), Math.Floor(ActualHeight));
        if (width >= 1 && height >= 1)
        {
            _bar.Show(new MeterArch(new(0, 0, width, height), _share, _role, height, Math.Min(height / 2, FamilySpace.S3), []) { Straight = true });
        }
    }
}
