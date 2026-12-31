using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-6716] The Controls block: one row of controls at the card's bottom inset, 8 apart — at most one
/// main action in the accent (<see cref="Main"/>, or <see cref="MainIcon"/> for a transport's Play),
/// standard buttons (<see cref="Button"/>), 28 icon buttons (<see cref="Icon"/>), a slider
/// (<see cref="Slider"/>, its rail the Track role, its value the accent) that takes the room left and
/// an on/off switch (<see cref="Switch"/>). On a narrow card the icon buttons give way from the last,
/// then the standard buttons, then the slider (<see cref="ControlsRules"/>); the main action and the
/// switch stay.
/// No control takes focus: the surface does not activate outside edit mode ([S-800]).
/// </summary>
public sealed partial class ControlsBlock : Grid
{
    private readonly List<(ControlKind Kind, FrameworkElement Element)> _parts = [];

    public ControlsBlock()
    {
        VerticalAlignment = VerticalAlignment.Bottom;
        ColumnSpacing = ControlsRules.Gap;
    }

    /// <summary>Fold to the width the layout offers, in the measure pass, so the first frame is already right.</summary>
    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size availableSize)
    {
        if (double.IsFinite(availableSize.Width))
        {
            Fold(availableSize.Width);
        }

        var size = base.MeasureOverride(availableSize);
        if (double.IsFinite(availableSize.Width) || _parts.Count == 0)
        {
            return size;
        }

        // [S-12814] Unbounded, it asks for the width it needs whole (a slider at its least): a block scaled up to fit
        // its room never scales it so far that its slider folds away (the volume and brightness cards
        // without a device drew nothing).
        var parts = _parts.Select(p => new ControlPart(p.Kind, PartWidth(p))).ToList();
        var whole = ControlsRules.Needs(parts, [.. Enumerable.Repeat(true, parts.Count)]);
        return new Windows.Foundation.Size(Math.Max(size.Width, whole), size.Height);
    }

    /// <summary>The one main action: a text button in the accent.</summary>
    public Button Main(string label, Action run) => Add(ControlKind.Main, TextButton(label, main: true, run));

    /// <summary>The one main action as a 28 × 28 icon button in the accent (a transport's Play), its tooltip its name.</summary>
    public Button MainIcon(string glyph, string tooltip, Action run) => Add(ControlKind.Main, IconButton(glyph, tooltip, run, main: true));

    /// <summary>
    /// An on/off switch (Windows' toggle switch, 40 wide, no words of its own: its name is its
    /// tooltip). <paramref name="changed"/> runs on the person's toggle only, never on <see cref="Set"/>.
    /// </summary>
    public ToggleSwitch Switch(bool on, string name, Action<bool> changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        var toggle = new ToggleSwitch
        {
            IsOn = on,
            OnContent = string.Empty,
            OffContent = string.Empty,
            MinWidth = 0,
            Width = ControlsRules.SwitchWidth,

            // [S-14283] At the template's own height: forced to the Controls row's 32 it cut its track's foot. Its ink is
            // its track (Ink), centred in that height.
            MinHeight = 0,
            VerticalAlignment = VerticalAlignment.Center,
            AllowFocusOnInteraction = false,
            IsTabStop = false,
        };

        ToolTipService.SetToolTip(toggle, name);
        AutomationProperties.SetName(toggle, name);
        toggle.Toggled += (_, _) =>
        {
            if (!_setting.Contains(toggle))
            {
                changed(toggle.IsOn);
            }
        };

        return Add(ControlKind.Switch, Taps.Each(toggle));
    }

    private readonly HashSet<ToggleSwitch> _setting = [];

    /// <summary>Show <paramref name="on"/> on a switch of this row without running its handler (a state read back, not a person's toggle).</summary>
    public void Set(ToggleSwitch toggle, bool on)
    {
        ArgumentNullException.ThrowIfNull(toggle);
        if (toggle.IsOn == on)
        {
            return;
        }

        _setting.Add(toggle);
        try
        {
            toggle.IsOn = on;
        }
        finally
        {
            _setting.Remove(toggle);
        }
    }

    /// <summary>A text button's new label (Start → Pause), its automation name with it.</summary>
    public static void Relabel(Button button, string label)
    {
        ArgumentNullException.ThrowIfNull(button);
        if (button.Content is TextBlock text && text.Text != label)
        {
            text.Text = label;
            AutomationProperties.SetName(button, label);
        }
    }

    /// <summary>An icon button's new glyph and name (Play → Pause).</summary>
    public static void Reglyph(Button button, string glyph, string tooltip)
    {
        ArgumentNullException.ThrowIfNull(button);
        if (button.Content is FontIcon icon && icon.Glyph != glyph)
        {
            icon.Glyph = glyph;
            ToolTipService.SetToolTip(button, tooltip);
            AutomationProperties.SetName(button, tooltip);
        }
    }

    /// <summary>A standard text button.</summary>
    public Button Button(string label, Action run) => Add(ControlKind.Button, TextButton(label, main: false, run));

    /// <summary>A 28 × 28 icon button with a 16 glyph, its tooltip its name.</summary>
    public Button Icon(string glyph, string tooltip, Action run) => Add(ControlKind.Icon, IconButton(glyph, tooltip, run));

    /// <summary>A slider from <paramref name="minimum"/> to <paramref name="maximum"/>, taking the room left.</summary>
    public Slider Slider(double minimum, double maximum, double value, Action<double> changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        var slider = RailSlider(minimum, maximum, value);
        slider.ValueChanged += (_, args) => changed(args.NewValue);
        return Add(ControlKind.Slider, slider);
    }

    /// <summary>
    /// [S-6716] The Controls slider alone, for a control that stands in a row's meter place (a
    /// mixer's app): its rail the Track role, its value the accent, no thumb tooltip, no focus. Its
    /// owner hooks <c>ValueChanged</c>. [S-13060] A press on its track sets the value on the release
    /// (<see cref="TrackSlider"/>).
    /// </summary>
    public static Slider RailSlider(double minimum, double maximum, double value)
    {
        var slider = new TrackSlider
        {
            Minimum = minimum,
            Maximum = maximum,
            Value = value,
            VerticalAlignment = VerticalAlignment.Center,
            IsThumbToolTipEnabled = false,
            AllowFocusOnInteraction = false,

            // The one radius: the template gives it to the 4 rail, which draws it round (half its short
            // side), where the template's own 2 is no radius of the family's.
            CornerRadius = Family.Radius,
        };

        // The rail and the value are roles, not the template's literals.
        foreach (var state in new[] { string.Empty, "PointerOver", "Pressed" })
        {
            slider.Resources["SliderTrackFill" + state] = Family.Brush(ColourRole.Track);
            slider.Resources["SliderTrackValueFill" + state] = Family.Brush(ColourRole.Accent);
        }

        return slider;
    }

    /// [S-17184] [S-19740] The Controls slider of an item's slider part (<see cref="Themia.Sdk.Bases.ItemSliders"/>): <see cref="RailSlider"/> as tall
    /// [S-17184] [S-17225] The Controls slider of a level's one row (<see cref="LevelRow"/>): <see cref="RailSlider"/> as tall
    /// as its thumb, the rail on the row's middle and the thumb whole. The template stands its 4 rail between 14 over and 14
    /// under (32 in all); held to the thumb's 22 by its height alone, the rail sat 5 under the row's middle and the thumb's foot
    /// was cut. The room over and under the rail is what the thumb leaves, alike.
    /// </summary>
    public static Slider RowSlider(double minimum, double maximum, double value)
    {
        var slider = RailSlider(minimum, maximum, value);
        var room = (ControlsRules.SliderThumb - ControlsRules.Rail) / 2;
        slider.Resources["SliderHorizontalHeight"] = ControlsRules.SliderThumb;
        slider.Resources["SliderPreContentMargin"] = room;
        slider.Resources["SliderPostContentMargin"] = room;

        // [S-20883] The thumb's ring stands 2 outside it: at either end of the track it was cut flat at the slider's own edge. The
        // edge stands that much further out, the rail where it was.
        slider.Padding = new Thickness(ControlsRules.SliderRing, 0, ControlsRules.SliderRing, 0);
        slider.Margin = new Thickness(-ControlsRules.SliderRing, 0, -ControlsRules.SliderRing, 0);
        return slider;
    }

    private T Add<T>(ControlKind kind, T element)
        where T : FrameworkElement
    {
        ControlsRules.Check([.. _parts.Select(p => new ControlPart(p.Kind, 0)), new ControlPart(kind, 0)]);
        ColumnDefinitions.Add(new ColumnDefinition { Width = kind == ControlKind.Slider ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });
        SetColumn(element, _parts.Count);
        _parts.Add((kind, element));
        Children.Add(element);
        return element;
    }

    private void Fold(double width)
    {
        var parts = _parts.Select(p => new ControlPart(p.Kind, PartWidth(p))).ToList();
        var shown = ControlsRules.Shown(width, parts);
        for (var i = 0; i < _parts.Count; i++)
        {
            var visibility = shown[i] ? Visibility.Visible : Visibility.Collapsed;
            if (_parts[i].Element.Visibility != visibility)
            {
                _parts[i].Element.Visibility = visibility;
                ColumnDefinitions[i].Width = !shown[i] ? new GridLength(0)
                    : _parts[i].Kind == ControlKind.Slider ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
            }
        }
    }

    private readonly Dictionary<FrameworkElement, double> _widths = [];

    private double PartWidth((ControlKind Kind, FrameworkElement Element) part)
    {
        if (part.Kind == ControlKind.Slider)
        {
            return ControlsRules.MinSlider;
        }

        if (part.Kind == ControlKind.Switch)
        {
            return ControlsRules.SwitchWidth;
        }

        if (part.Element.Visibility == Visibility.Visible)
        {
            part.Element.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            _widths[part.Element] = part.Element.DesiredSize.Width;
        }

        return _widths.TryGetValue(part.Element, out var width) ? width : 0;
    }

    /// <summary>
    /// [S-6716] A text button: 28 tall (a one-line row), 12 either side, Body text, the one radius; the main action in
    /// the accent. Takes no focus.
    /// </summary>
    public static Button TextButton(string label, bool main, Action run)
    {
        ArgumentNullException.ThrowIfNull(run);
        // A text of its own on the Body step, so its line is the token's, not the template's; in the design's
        // font, which its width is worked out in ([S-24821]) and no control passes on; it takes
        // the button's foreground (the accent style's on-accent text) since it names none.
        var text = new TextBlock { Text = label, TextWrapping = TextWrapping.NoWrap };
        Family.Step(text, FamilyType.Body);
        Family.Faced(text);
        var button = new Button
        {
            Content = text,
            Height = FamilyShape.Button,
            Padding = new Thickness(FamilyShape.ButtonPadding, 0, FamilyShape.ButtonPadding, 0),
            CornerRadius = Family.Radius,
            FontSize = FamilyType.Body.FontSize,
            VerticalAlignment = VerticalAlignment.Center,
            AllowFocusOnInteraction = false,
        };

        if (main)
        {
            Fluent.ApplyStyle(button, "AccentButtonStyle");
            button.Height = FamilyShape.Button;
            button.Padding = new Thickness(FamilyShape.ButtonPadding, 0, FamilyShape.ButtonPadding, 0);
            button.CornerRadius = Family.Radius;
        }

        AutomationProperties.SetName(button, label);
        button.Click += (_, _) => run();
        return button;
    }

    /// <summary>
    /// [S-6716] An icon button: 32 × 32, a 16 glyph, the one radius, its tooltip its name; the
    /// <paramref name="main"/> action's in the accent with the glyph on it. The glyph names no brush: it
    /// takes the button's foreground, the primary text (on the accent, its text), and the disabled role
    /// while the button does nothing (a stopwatch's Lap before it runs). Takes no focus.
    /// </summary>
    public static Button IconButton(string glyph, string tooltip, Action run, bool main = false)
    {
        ArgumentNullException.ThrowIfNull(run);
        var button = new Button
        {
            Content = UiLanguage.Mirrored(new FontIcon { Glyph = glyph, FontSize = FamilyShape.Icon, Width = FamilyShape.Icon, Height = FamilyShape.Icon, VerticalAlignment = VerticalAlignment.Center }),
            Width = FamilyShape.IconButton,
            Height = FamilyShape.IconButton,
            Padding = new Thickness(0),
            CornerRadius = Family.Radius,
            VerticalAlignment = VerticalAlignment.Center,
            AllowFocusOnInteraction = false,
        };

        if (main)
        {
            Fluent.ApplyStyle(button, "AccentButtonStyle");
            button.Width = FamilyShape.IconButton;
            button.Height = FamilyShape.IconButton;
            button.Padding = new Thickness(0);
            button.CornerRadius = Family.Radius;
        }

        ToolTipService.SetToolTip(button, tooltip);
        AutomationProperties.SetName(button, tooltip);
        button.Click += (_, _) => run();
        return button;
    }
}
