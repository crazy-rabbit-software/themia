using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Cards;

/// <summary>
/// [S-21006] The mark that is dragged: the family's slider (<see cref="ControlsBlock.RowSlider"/>), 22 high with its rail on the middle and as wide
/// as its box. A thumb means it can be set; a level that is only read is a <see cref="ChartBar"/>, which has none. A reading never moves a held
/// thumb and never raises <see cref="Moved"/>. Its colour can change while it is held (a muted level set free by the hand), so its value and thumb
/// have a brush of their own that follows the role's.
/// </summary>
public sealed partial class LevelSlider : Grid, ICopiesInk
{
    /// <summary>Its height: the thumb's with its ring.</summary>
    public const double Band = ControlsRules.SliderThumb;

    private readonly Slider _slider;
    private readonly SolidColorBrush _fill = new();
    private ColourRole _role = ColourRole.Accent;
    private SolidColorBrush? _followed;
    private long _following;
    private bool _echoing;

    public LevelSlider()
    {
        Height = Band;
        _slider = ControlsBlock.RowSlider(0, 100, 0);
        Step = 1;
        _slider.IsTabStop = false;
        foreach (var state in new[] { string.Empty, "PointerOver", "Pressed" })
        {
            _slider.Resources["SliderTrackValueFill" + state] = _fill;
            _slider.Resources["SliderThumbBackground" + state] = _fill;
        }

        _slider.ValueChanged += (_, args) =>
        {
            if (!_echoing)
            {
                Moved?.Invoke(args.NewValue);
            }
        };

        // Handled events too: the slider marks its own pointer events handled; the pointer can leave without a release.
        var grab = new PointerEventHandler((_, _) => Hold(true));
        var release = new PointerEventHandler((_, _) => Hold(false));
        _slider.AddHandler(PointerPressedEvent, grab, true);
        _slider.AddHandler(PointerReleasedEvent, release, true);
        _slider.AddHandler(PointerCaptureLostEvent, release, true);
        _slider.AddHandler(PointerCanceledEvent, release, true);
        Children.Add(_slider);
        Loaded += (_, _) => Follow();
        ActualThemeChanged += (_, _) => Copy();
        Unloaded += (_, _) => Unfollow();
        Copy();
    }

    /// <summary>The hand moved it: 0..100.</summary>
    public event Action<double>? Moved;

    /// <summary>The thumb was taken (true) or let go.</summary>
    public event Action<bool>? HeldChanged;

    /// <summary>
    /// The least it moves by, on 0..100: a drag, a click on the rail and an arrow key; 1 for a level, less where a percent is a long way (a
    /// track's 0.1: 3.6 seconds of an hour). What is shown (<see cref="Show"/>) is never rounded to it.
    /// </summary>
    public double Step
    {
        get => _slider.StepFrequency;
        set
        {
            var step = double.IsFinite(value) && value > 0 ? value : 1;
            (_slider.StepFrequency, _slider.SmallChange) = (step, step);
        }
    }

    /// <summary>Whether the hand is on it.</summary>
    public bool Held { get; private set; }

    /// <summary>Stand at <paramref name="percent"/> (0..100) in <paramref name="role"/>, unless the hand is on it: then only its colour follows.</summary>
    public void Show(double percent, ColourRole role = ColourRole.Accent, string name = "")
    {
        AutomationProperties.SetName(_slider, name);
        if (role != _role)
        {
            _role = role;
            if (IsLoaded)
            {
                Follow();
            }
            else
            {
                Copy();
            }
        }

        if (Held)
        {
            return;
        }

        _echoing = true;
        try
        {
            _slider.Value = double.IsFinite(percent) ? Math.Clamp(percent, 0, 100) : 0;
        }
        finally
        {
            _echoing = false;
        }
    }

    private void Hold(bool held)
    {
        if (held != Held)
        {
            Held = held;
            HeldChanged?.Invoke(held);
        }
    }

    /// <summary>
    /// Take the role's colour now and on every change of the theme or the accent (the role's brush is recoloured in place). [S-23732] Only while it
    /// is on screen: the brush is the app's and lives as long, so one that follows it holds this slider and the whole card it is a part of. A
    /// slider that was built and never shown (a part its card has no room for) has no Unloaded to let go on.
    /// </summary>
    private void Follow()
    {
        Unfollow();
        if (Family.Brush(_role) is not SolidColorBrush role)
        {
            return;
        }

        Copy();
        _followed = role;
        _following = role.RegisterPropertyChangedCallback(SolidColorBrush.ColorProperty, (_, _) => Copy());
    }

    private void Unfollow()
    {
        if (_followed is { } role)
        {
            role.UnregisterPropertyChangedCallback(SolidColorBrush.ColorProperty, _following);
            _followed = null;
        }
    }

    void ICopiesInk.CopyInk() => Copy();

    private void Copy()
    {
        // [S-24885] A copy: as it is on the card it stands on.
        if (ThemeBrush.On(this, ColourRoles.WidgetKey(_role), default) is SolidColorBrush role)
        {
            (_fill.Color, _fill.Opacity) = (role.Color, role.Opacity);
        }
    }
}
