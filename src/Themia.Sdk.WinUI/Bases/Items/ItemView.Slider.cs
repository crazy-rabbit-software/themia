using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-19740]..[S-19742] The item's slider part, where its base puts it (<see cref="ItemSliders.Shows"/>): the family's slider
/// (<see cref="ControlsBlock.RowSlider"/>, the <see cref="TrackSlider"/> whose track acts on the release) in the subtitle's place,
/// under the title, on the row item; between the name and the value on the thin row's one line, the name and the slider sharing
/// the room by <see cref="ItemSliders.Split"/>. Made the first time an item has one and rewritten in place after: a reading never
/// makes the slider again, and never moves a held thumb. [S-19745] A lead with a press is a control of its own.
/// </summary>
public sealed partial class ItemView
{
    private Slider? _slider;
    private ItemSlider? _sliding;
    private bool _echoing;
    private ColourRole _sliderRole;
    private bool _thumbHeld;

    /// <summary>[S-19740] The slider it draws, or null where its items have none.</summary>
    public Slider? SliderPart => _slider;

    private void ShowSlider(Item item)
    {
        var shows = item.Slider is not null && ItemSliders.Shows(_style) && _texts is not null;
        _sliding = shows ? item.Slider : null;
        if (!shows)
        {
            if (_slider is not null)
            {
                _slider.Visibility = Visibility.Collapsed;
            }

            SubtitleOnLine(false);
            return;
        }

        if (_slider is null)
        {
            AttachSlider();
        }

        var slider = _slider!;
        var part = item.Slider!;

        // [S-19740] The slider stands in the subtitle's place: the item's subtitle is not drawn beside it. [S-19782] Unless it
        // keeps its subtitle: on the row item that stands after the title on its line, the slider under them; on the thin row it
        // stays on the name's line, in the name's share.
        SubtitleOnLine(part.KeepsSubtitle && _style == ItemStyle.List);
        if (!part.KeepsSubtitle)
        {
            _subtitle.Visibility = Visibility.Collapsed;
        }

        if (slider.Parent is ItemSliderLine line && line.NameWhole != part.NameWhole)
        {
            line.NameWhole = part.NameWhole;
            line.InvalidateMeasure();
        }

        Slide(slider, part);
        slider.Visibility = Visibility.Visible;
    }

    /// <summary>[S-21594] A list item's slider: made with the item's parts, standing where <see cref="ItemRows"/> puts it.</summary>
    private void ShowListedSlider(Item item)
    {
        _sliding = _icon is null && _style != ItemStyle.Table ? item.Slider : null;
        if (_sliding is null)
        {
            return;
        }

        // [S-21618] A slider takes its colour as it is made: one of another role is made again, never under a held thumb.
        if (_slider is not null && _sliderRole != _sliding.Role && !_thumbHeld)
        {
            _listed!.Children.Remove(_slider);
            _slider = null;
        }

        if (_slider is null)
        {
            _slider = MakeSlider(_sliderRole = _sliding.Role);
            _slider.VerticalAlignment = VerticalAlignment.Top;
            _listed!.Children.Add(_slider);
            Relay();
        }

        Slide(_slider, _sliding);
    }

    /// <summary>The slider at the part's level, never under a held thumb.</summary>
    private void Slide(Slider slider, ItemSlider part)
    {
        slider.StepFrequency = double.IsFinite(part.Step) && part.Step > 0 ? part.Step : 1;
        slider.IsEnabled = part.Enabled;
        AutomationProperties.SetName(slider, part.Name);
        if (!_thumbHeld)
        {
            _echoing = true;
            slider.Value = double.IsFinite(part.Percent) ? Math.Clamp(part.Percent, 0, 100) : 0;
            _echoing = false;
        }
    }

    /// <summary>Make the slider and stand it with the texts in one line of their own (<see cref="ItemSliderLine"/>), once.</summary>
    private void AttachSlider()
    {
        var slider = _slider = MakeSlider();
        var texts = _texts!;
        var row = GetRow(texts);
        var column = GetColumn(texts);
        var at = Children.IndexOf(texts);
        Children.RemoveAt(at);
        var line = new ItemSliderLine(oneLine: _style == ItemStyle.ColumnList) { VerticalAlignment = VerticalAlignment.Center, Children = { texts, slider } };
        SetRow(line, row);
        SetColumn(line, column);
        Children.Insert(at, line);
    }

    /// <summary>The family's row slider, its value and its thumb told to the part that is drawn.</summary>
    private Slider MakeSlider(ColourRole role = ColourRole.Accent)
    {
        var slider = ControlsBlock.RowSlider(0, 100, 0);
        if (role != ColourRole.Accent)
        {
            foreach (var state in new[] { string.Empty, "PointerOver", "Pressed" })
            {
                slider.Resources["SliderTrackValueFill" + state] = Family.Brush(role);
                slider.Resources["SliderThumbBackground" + state] = Family.Brush(role);
            }
        }

        slider.StepFrequency = 1;
        slider.IsTabStop = false;
        slider.ValueChanged += (_, args) =>
        {
            if (!_echoing && _sliding is { Enabled: true } part)
            {
                part.Set(args.NewValue);
            }
        };

        // Handled events too: the slider marks its own pointer events handled; the pointer can leave without a release.
        var grab = new PointerEventHandler((_, _) => Hold(true));
        var release = new PointerEventHandler((_, _) => Hold(false));
        slider.AddHandler(PointerPressedEvent, grab, true);
        slider.AddHandler(PointerReleasedEvent, release, true);
        slider.AddHandler(PointerCaptureLostEvent, release, true);
        slider.AddHandler(PointerCanceledEvent, release, true);
        return slider;
    }

    /// <summary>[S-19782] The row's title and subtitle on one line (the thin row's line panel, the subtitle in Body); null: stacked.</summary>
    private ItemLinePanel? _oneLine;

    /// <summary>
    /// [S-19782] Stand the row item's title and subtitle on one line (<paramref name="on"/>), the subtitle in the Body after the
    /// title as the thin row's, or back over each other as the row item draws them (the subtitle in its Caption).
    /// </summary>
    private void SubtitleOnLine(bool on)
    {
        if (_texts is not StackPanel stack || on == (_oneLine is not null))
        {
            return;
        }

        stack.Children.Clear();
        if (on)
        {
            _oneLine = new ItemLinePanel { Children = { _title, _subtitle } };
            stack.Children.Add(_oneLine);
            Family.Step(_subtitle, FamilyType.Body);
            return;
        }

        _oneLine!.Children.Clear();
        _oneLine = null;
        stack.Children.Add(_title);
        stack.Children.Add(_subtitle);
        Family.Step(_subtitle, FamilyType.Caption);
    }

    private void Hold(bool held)
    {
        if (held == _thumbHeld)
        {
            return;
        }

        _thumbHeld = held;
        _sliding?.Held?.Invoke(held);
    }

    // ---- [S-19745] a lead that is a control ------------------------------------------------------

    private Action? _leadPress;
    private bool _leadHooked;

    private void ShowLeadPress(Item item)
    {
        var press = item.Lead?.Press;
        _leadPress = press;
        if (press is null)
        {
            if (_leadHooked)
            {
                _lead.Background = null;
                ToolTipService.SetToolTip(_lead, null);
                AutomationProperties.SetName(_lead, null);
            }

            return;
        }

        if (!_leadHooked)
        {
            _leadHooked = true;
            _lead.CornerRadius = Family.Radius;
            _lead.Tapped += OnLeadTapped;
            _lead.PointerEntered += (_, _) => LeadFill(ColourRole.Subtle);
            _lead.PointerExited += (_, _) => LeadFill(ColourRole.Clear);
            _lead.PointerCaptureLost += (_, _) => LeadFill(ColourRole.Clear);
            _lead.AddHandler(PointerPressedEvent, new PointerEventHandler((_, _) => LeadFill(ColourRole.SubtlePressed)), true);
            _lead.AddHandler(PointerReleasedEvent, new PointerEventHandler((_, _) => LeadFill(ColourRole.Subtle)), true);
        }

        LeadFill(ColourRole.Clear);
        ToolTipService.SetToolTip(_lead, item.Lead!.PressName.Length > 0 ? item.Lead.PressName : null);
        AutomationProperties.SetName(_lead, item.Lead.PressName);
    }

    /// <summary>The lead's fill: clear at rest (its own box hit-tests), the button's on hover and press; none where it is no control.</summary>
    private void LeadFill(ColourRole role) => _lead.Background = _leadPress is null ? null : Family.Brush(role);

    /// <summary>A press on a control lead is its own (the item's and the card's never see it, [S-2004]); it acts on the release.</summary>
    private void OnLeadTapped(object sender, TappedRoutedEventArgs args)
    {
        if (_leadPress is { } press)
        {
            press();
            args.Handled = true;
        }
    }
}

/// <summary>
/// [S-19741] [S-19742] The texts and the slider of an item that carries one: on the row item the texts over the slider's band,
/// both the line's whole width; on the thin row the name in its share and the slider in the rest, on the one line
/// (<see cref="ItemSliders.Split"/>). A slider not drawn leaves the texts the whole line, as without it.
/// </summary>
internal sealed partial class ItemSliderLine(bool oneLine) : Panel
{
    /// <summary>[S-20604] The texts and the slider on one line (the thin row), or the slider under them; a lone row's stacked form changes it.</summary>
    public bool OneLine
    {
        get => _oneLine;
        set
        {
            if (value != _oneLine)
            {
                _oneLine = value;
                InvalidateMeasure();
            }
        }
    }

    private bool _oneLine = oneLine;

    private bool Sliding => Children.Count > 1 && Children[1].Visibility == Visibility.Visible;

    /// <summary>[S-19784] Whether the line's texts draw a name (the last measure's).</summary>
    private bool _named = true;

    /// <summary>[S-19791] The name goes first, the slider the rest (<see cref="ItemSliders.NameFirst"/>).</summary>
    public bool NameWhole { get; set; }

    /// <summary>[S-19791] The name's own width (the last measure's).</summary>
    private double _name;

    private (double Name, double Slider) Split(double width)
        => NameWhole && _named ? ItemSliders.NameFirst(width, _name) : ItemSliders.Split(width, _named);

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : ItemLayout.NaturalWidth;
        var texts = Children[0];
        if (!Sliding)
        {
            texts.Measure(new Size(width, availableSize.Height));
            if (Children.Count > 1)
            {
                Children[1].Measure(default);
            }

            return new Size(Math.Min(width, texts.DesiredSize.Width), texts.DesiredSize.Height);
        }

        var slider = Children[1];
        if (_oneLine)
        {
            // [S-19784] A row with no name to draw gives its slider the whole line.
            texts.Measure(new Size(double.PositiveInfinity, availableSize.Height));
            _named = texts.DesiredSize.Width > 0;
            _name = texts.DesiredSize.Width;
            var (name, track) = Split(width);
            if (!(NameWhole && name >= _name))
            {
                // [S-19791] A whole name keeps its own measure: measured again at its own width a rounding could cut it.
                texts.Measure(new Size(name, availableSize.Height));
            }
            slider.Measure(new Size(track, ItemSliders.Band));
            return new Size(width, Math.Max(texts.DesiredSize.Height, ItemSliders.Band));
        }

        texts.Measure(new Size(width, double.PositiveInfinity));
        slider.Measure(new Size(width, ItemSliders.Band));
        return new Size(width, texts.DesiredSize.Height + ItemSliders.Band);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var texts = Children[0];
        if (!Sliding)
        {
            texts.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));
            if (Children.Count > 1)
            {
                Children[1].Arrange(default);
            }

            return finalSize;
        }

        var slider = Children[1];
        if (_oneLine)
        {
            // The name from the line's start, the slider on the line's end before the value block: every row's at one place.
            var (name, track) = Split(finalSize.Width);
            texts.Arrange(new Rect(0, 0, name, finalSize.Height));
            slider.Arrange(new Rect(finalSize.Width - track, (finalSize.Height - ItemSliders.Band) / 2, track, ItemSliders.Band));
            return finalSize;
        }

        var over = texts.DesiredSize.Height;
        texts.Arrange(new Rect(0, 0, finalSize.Width, over));
        slider.Arrange(new Rect(0, over, finalSize.Width, ItemSliders.Band));
        return finalSize;
    }
}
