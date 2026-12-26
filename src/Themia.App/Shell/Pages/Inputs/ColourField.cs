using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.System;
using static Themia.App.Shell.RowFrame;
using CP = Themia.Core.Settings.ColourPicker;
using I = Themia.Sdk.Kit.ShellMetrics.Inline;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>[S-1574] [S-20121] A colour: the swatch at its head's end and Karpo's picker in the card it opened in.</summary>
internal static class ColourField
{
    /// <summary>
    /// [S-2308] [S-3724] [S-1574]..[S-1577] A colour, as Karpo's picker (its §670, §682, §690): the swatches
    /// in their column — Default (and a fill's Transparent, slashed) with the recent colours on the first
    /// line, two lines of presets under it, the one that holds ringed — and beside them the mixer (a box
    /// spectrum of saturation and value 96 tall, the hue's slider, a fill's opacity slider), then the hex
    /// box's row under them with the eyedropper and a swatch of what the box says. The layout is
    /// <see cref="Themia.Core.Settings.ColourPicker.Lay"/>'s. A drag on the mixer moves it; letting go keeps the colour, as a
    /// hex typed and kept (Enter, or leaving the box) does; Escape in the box puts back what holds.
    /// </summary>
    public static FrameworkElement Open(PageRow row, double width)
    {
        var colour = row.Colour!;
        var options = colour.Options;

        Button Pick(Border swatch, string name, bool holds, Action choose)
        {
            // [S-1574] The one that holds ringed 2 in the primary text colour, 2 off it, as Karpo's and Windows' grid.
            var ring = new Border
            {
                Child = swatch,
                Padding = new Thickness(holds ? I.Ring : 0),
                BorderThickness = new Thickness(holds ? I.Ring : 0),
                BorderBrush = holds ? ThemeBrush.Of("TextFillColorPrimaryBrush", Colors.White) : null,
                CornerRadius = new CornerRadius(I.RingRadius),
            };
            var button = Plain(new Button
            {
                Content = ring,
                Width = CP.Swatch,
                Height = CP.Swatch,
                Padding = new Thickness(0),
                Tag = row.Key + "#" + name,
            });
            button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            button.VerticalContentAlignment = VerticalAlignment.Stretch;
            ToolTipService.SetToolTip(button, name);
            AutomationProperties.SetName(button, name);
            button.Click += (_, _) => Do(choose);
            return button;
        }

        // The first line: the "no colour" choices, then the recent colours.
        var first = new List<Button>();
        if (options.DefaultLabel is { } defaultLabel)
        {
            var paint = new Border();
            if (colour.IsFill)
            {
                ColorChoice.PaintFill(paint, FillChoice.Default(), colour.Dark, options);
            }
            else
            {
                ColorChoice.PaintSwatch(paint, string.Empty, options);
            }

            first.Add(Pick(Framed(paint), defaultLabel, colour.DefaultHolds, colour.ChooseDefault));
        }

        if (colour.AllowTransparent)
        {
            var clear = new Border();
            ColorChoice.PaintFill(clear, FillChoice.Transparent(), colour.Dark, options);
            first.Add(Pick(Slashed(Framed(clear)), Str.Shell_Fill_Transparent.Text(), colour.TransparentHolds, colour.ChooseTransparent));
        }

        var holding = !colour.Mixed && !colour.DefaultHolds && !colour.TransparentHolds ? colour.Chosen : string.Empty;
        foreach (var hex in ColorChoice.Recent)
        {
            var paint = new Border();
            ColorChoice.PaintSwatch(paint, hex, options);
            first.Add(Pick(Framed(paint), ColorPresets.Find(options.Presets, hex)?.Name ?? Str.Shell_Color_Recent.Text() + " " + hex, holding == hex, () => colour.Choose(hex)));
        }

        var presets = new List<Button>();
        foreach (var preset in CP.Presets(options.Presets))
        {
            var hex = HexColor.Normalise(preset.Hex);
            var paint = new Border();
            ColorChoice.PaintSwatch(paint, hex, options);
            presets.Add(Pick(Framed(paint), preset.Label.Text(), holding == hex, () => colour.Choose(hex)));
        }

        var sliders = options.AllowCustom ? (colour.IsFill ? 2 : 1) : 0;
        var plan = CP.Lay(width, first.Count, presets.Count, sliders);
        var body = new Canvas { Width = width, Height = options.AllowCustom ? plan.Height : plan.Swatches.Count == 0 ? 0 : plan.Swatches.Max(s => s.Y) + CP.Swatch };
        var buttons = first.Take(plan.FirstShown).Concat(presets).ToList();
        foreach (var spot in plan.Swatches)
        {
            Canvas.SetLeft(buttons[spot.Index], spot.X);
            Canvas.SetTop(buttons[spot.Index], spot.Y);
            body.Children.Add(buttons[spot.Index]);
        }

        var stack = new StackPanel { Spacing = CP.Pad, Children = { body } };
        if (options.AllowCustom)
        {
            var mixer = Mixer(row.Key, colour, plan.MixerWidth, out var hexRow);
            Canvas.SetLeft(mixer, plan.MixerX);
            Canvas.SetTop(mixer, plan.MixerY);
            body.Children.Add(mixer);
            stack.Children.Add(hexRow);
        }

        return stack;
    }

    /// <summary>Transparent's swatch: a hairline slash across it, as Karpo draws None.</summary>
    private static Border Slashed(Border swatch)
    {
        var slash = new Line
        {
            X1 = CP.Swatch - (2 * I.SwatchRadius),
            Y1 = 2 * I.SwatchRadius,
            X2 = 2 * I.SwatchRadius,
            Y2 = CP.Swatch - (2 * I.SwatchRadius),
            Stroke = ThemeBrush.Of("SystemFillColorCriticalBrush", Colors.IndianRed),
            StrokeThickness = FamilyShape.Stroke,
            IsHitTestVisible = false,
        };
        return new Border { Child = new Grid { Children = { swatch, slash } } };
    }

    /// <summary>
    /// [S-1574] [S-1577] The mixer (Karpo's §523 as §670 draws it): the spectrum of saturation across and
    /// value up at the hue that holds, the hue's slider over the rainbow, a fill's opacity slider, each a
    /// 12 track with a 20 thumb; and its hex row (built here, laid under the whole body by the caller):
    /// the eyedropper, a swatch of what the box says, the box.
    /// </summary>
    private static StackPanel Mixer(string key, MenuColour colour, double width, out FrameworkElement hexRow)
    {
        Windows.UI.Color start;
        if (HexColor.TryParse(colour.Chosen, out var r, out var g, out var b))
        {
            start = HexBrush.Colour(new RgbColor(r, g, b));
        }
        else
        {
            start = colour.Options.DefaultColor?.Invoke() ?? ShellColours.WindowsAccent;
        }

        var spectrum = new SpectrumBox(width, CP.Spectrum) { Tag = key + "#spectrum" };
        var (h0, s0, v0) = CP.ToHsv(start.R, start.G, start.B);
        spectrum.Show(h0, s0, v0);
        AutomationProperties.SetName(spectrum, Str.Shell_Color_Spectrum.Text());

        var hue = Track(width, 0, 359, h0, key + "#hue", Str.Shell_Color_Hue.Text());
        var rainbow = new LinearGradientBrush { StartPoint = new Windows.Foundation.Point(0, 0.5), EndPoint = new Windows.Foundation.Point(1, 0.5) };
        for (var stop = 0; stop <= 6; stop++)
        {
            var (hr, hg, hb) = CP.FromHsv(stop * 60, 1, 1);
            rainbow.GradientStops.Add(new GradientStop { Offset = stop / 6.0, Color = HexBrush.Colour(new RgbColor(hr, hg, hb)) });
        }

        hue.Background = rainbow;

        Slider? opacity = null;
        if (colour.IsFill)
        {
            opacity = Track(width, MenuColour.OpacityMin * 100, MenuColour.OpacityMax * 100, colour.Opacity * 100, key + "#opacity", Str.Shell_Fill_Opacity.Text());
        }

        var hex = new TextBox
        {
            Text = HexColor.From(start.R, start.G, start.B),
            Width = P.ControlWide,
            MinHeight = P.Control,
            VerticalContentAlignment = VerticalAlignment.Center,
            IsSpellCheckEnabled = false,
            MaxLength = 7,
            Tag = key + "#hex",
        };
        AutomationProperties.SetName(hex, Str.Shell_Color_Hex.Text());
        TypedBox.Watch(hex);
        void Says(string text)
        {
            hex.Text = text;
            TypedBox.Give(hex);
        }

        var said = Framed(new Border { Width = P.Control, Height = P.Control });
        var eyedropper = Plain(new Button
        {
            Content = new FontIcon { Glyph = Glyphs.Eyedropper, FontSize = Fluent.IconSize },
            Width = P.Control,
            Height = P.Control,
            Padding = new Thickness(0),
            Tag = key + "#screen",
        });
        ToolTipService.SetToolTip(eyedropper, Str.Shell_Color_PickFromScreen.Text());
        AutomationProperties.SetName(eyedropper, Str.Shell_Color_PickFromScreen.Text());
        eyedropper.Click += (_, _) => ColorChoice.PickFromScreen(picked =>
        {
            ColorChoice.Remember(picked);
            colour.Choose(picked);
        });

        string Shown()
        {
            var (cr, cg, cb) = spectrum.Colour;
            return HexColor.From(cr, cg, cb);
        }

        Windows.UI.Color Now()
        {
            var (cr, cg, cb) = spectrum.Colour;
            return HexBrush.Colour(new RgbColor(cr, cg, cb), opacity is null ? 1 : FillChoice.Alpha(opacity.Value / 100) / 255.0);
        }

        void Paint()
        {
            var c = Now();
            said.Background = new SolidColorBrush(c);
            if (opacity is not null)
            {
                var track = new LinearGradientBrush { StartPoint = new Windows.Foundation.Point(0, 0.5), EndPoint = new Windows.Foundation.Point(1, 0.5) };
                track.GradientStops.Add(new GradientStop { Offset = 0, Color = HexBrush.Colour(new RgbColor(c.R, c.G, c.B), 0) });
                track.GradientStops.Add(new GradientStop { Offset = 1, Color = HexBrush.Colour(new RgbColor(c.R, c.G, c.B)) });
                opacity.Background = track;
            }
        }

        void Keep()
        {
            var c = Now();
            var picked = HexColor.From(c.R, c.G, c.B);
            if (picked != colour.Chosen || (colour.IsFill && Math.Abs((c.A / 255.0) - colour.Opacity) > 0.01))
            {
                ColorChoice.Remember(picked);
                Do(() => colour.ChooseCustom(picked, colour.IsFill ? c.A / 255.0 : 1));
            }
        }

        void Mixed()
        {
            Says(Shown());
            Paint();
        }

        spectrum.Changed += Mixed;
        spectrum.Kept += Keep;
        hue.ValueChanged += (_, e) =>
        {
            spectrum.Show(e.NewValue, spectrum.Saturation, spectrum.Value);
            Mixed();
        };
        if (opacity is not null)
        {
            opacity.ValueChanged += (_, _) => Paint();
        }

        // Letting go of a slider keeps the colour (the pointer's release, or the keys leaving it).
        foreach (var part in new Control?[] { hue, opacity })
        {
            if (part is null)
            {
                continue;
            }

            part.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler((_, _) => Keep()), handledEventsToo: true);
            part.AddHandler(UIElement.PointerCaptureLostEvent, new PointerEventHandler((_, _) => Keep()), handledEventsToo: true);
            part.LostFocus += (_, _) => Keep();
        }

        void KeepTyped()
        {
            if (CP.Typed(hex.Text) is not { } typed)
            {
                // Not a colour: what holds is put back.
                Says(Shown());
                return;
            }

            if (typed != Shown() && HexColor.TryParse(typed, out var tr, out var tg, out var tb))
            {
                var (th, ts, tv) = CP.ToHsv(tr, tg, tb, spectrum.Hue);
                spectrum.Show(th, ts, tv);
                hue.Value = th;
                Says(typed);
                Paint();
                Keep();
            }
        }

        hex.KeyDown += (_, e) =>
        {
            if (e.Key == VirtualKey.Enter)
            {
                e.Handled = true;
                KeepTyped();
            }
            else if (e.Key == VirtualKey.Escape && hex.Text != Shown())
            {
                e.Handled = true;
                Says(Shown());
            }
        };
        hex.LostFocus += (_, _) => KeepTyped();
        Paint();

        var words = Fluent.Text(FamilyType.Body, "TextFillColorPrimaryBrush");
        words.Text = Str.Shell_Color_Hex.Text();
        words.VerticalAlignment = VerticalAlignment.Center;
        var end = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space2, HorizontalAlignment = HorizontalAlignment.Right, Children = { eyedropper, said, hex } };
        var line = new Grid { MinHeight = P.Control, Children = { words, end } };
        hexRow = line;

        var mixer = new StackPanel { Width = width, Spacing = 0, Children = { spectrum } };
        mixer.Children.Add(new Border { Height = CP.SpectrumGap });
        mixer.Children.Add(hue);
        if (opacity is not null)
        {
            mixer.Children.Add(opacity);
        }

        return mixer;
    }

    /// <summary>A mixer's slider: a 12 track round at its ends, a 20 thumb, in a 28 row; its track painted by the caller.</summary>
    private static Slider Track(double width, double min, double max, double value, string tag, string name)
    {
        var slider = new Slider
        {
            Minimum = min,
            Maximum = max,
            Value = Math.Clamp(value, min, max),
            Width = width,
            Height = CP.Slider,
            IsThumbToolTipEnabled = false,
            Foreground = Fluent.Clear(),
            Tag = tag,
        };

        // The template's own track (4 tall) is the mixer's 12, its thumb Karpo's 20.
        slider.Resources["SliderTrackThemeHeight"] = TrackHeight;
        slider.Resources["SliderHorizontalThumbWidth"] = ThumbSide;
        slider.Resources["SliderHorizontalThumbHeight"] = ThumbSide;
        slider.Resources["SliderTrackFillPointerOver"] = slider.Foreground;
        slider.Resources["SliderTrackFillPressed"] = slider.Foreground;
        slider.Resources["SliderTrackValueFill"] = slider.Foreground;
        slider.Resources["SliderTrackValueFillPointerOver"] = slider.Foreground;
        slider.Resources["SliderTrackValueFillPressed"] = slider.Foreground;
        AutomationProperties.SetName(slider, name);
        return slider;
    }

    private const double TrackHeight = 12;

    private const double ThumbSide = 20;

    /// <summary>A swatch's paint in its 36 square, radius 2.</summary>
    private static Border Framed(Border paint)
    {
        paint.CornerRadius = new CornerRadius(I.SwatchRadius);
        paint.HorizontalAlignment = HorizontalAlignment.Stretch;
        paint.VerticalAlignment = VerticalAlignment.Stretch;
        paint.BorderBrush = ThemeBrush.Of("ControlStrokeColorDefaultBrush", Colors.Gray);
        paint.BorderThickness = new Thickness(FamilyShape.Hairline);
        return paint;
    }

    /// <summary>A small swatch for a picker's head.</summary>
    public static Border Swatch(MenuColour colour, string? hex, bool held, FillChoice? fill)
    {
        var swatch = new Border { Width = Fluent.IconSize + Fluent.Space1, Height = Fluent.IconSize + Fluent.Space1, VerticalAlignment = VerticalAlignment.Center };
        if (colour.IsFill && fill is not null)
        {
            ColorChoice.PaintFill(swatch, fill, colour.Dark, colour.Options);
        }
        else if (hex is not null)
        {
            ColorChoice.PaintSwatch(swatch, hex, colour.Options);
        }

        _ = held;
        return Framed(swatch);
    }
}
