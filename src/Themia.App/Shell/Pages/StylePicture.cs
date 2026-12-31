using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>
/// [S-24352] A style pictured in its tile: the Download widget as a small card on the display's wallpaper, light up to a leaning line
/// and dark after it. Drawn from the style's own values by the rules the cards are drawn by (<see cref="DesignLook"/>,
/// <see cref="LiquidGlass"/>), since the app's brushes are in one mode at a time; so it never changes with the look in force.
/// </summary>
internal sealed partial class StylePicture : Grid
{
    /// <summary>The graph's readings, 0 to 1: nothing, then a download.</summary>
    private static readonly double[] Readings = [0, 0, 0, 0, 0, 0, 0.62, 0.78, 0.95, 0.88, 0.98, 0.96, 0.92, 0.72, 0.85, 0.97, 0.9];

    private readonly Backdrop? _desk;
    private readonly List<Border> _grounds = [];

    public StylePicture(DesignPresetId style, Backdrop? desk)
    {
        _desk = desk;
        Height = P.TilePicture;
        IsHitTestVisible = false;
        AutomationProperties.SetAccessibilityView(this, AccessibilityView.Raw);

        var design = new DesignState();
        DesignPresets.Apply(design, style);

        // A clip is a rectangle only: the dark half stands in a leaning box that cuts it, leaned back in it.
        var dark = Half(design, dark: true);
        var back = new SkewTransform { AngleX = P.TileLean };
        dark.RenderTransform = back;
        var lean = new SkewTransform { AngleX = -P.TileLean };
        var line = new Rectangle { Width = FamilyShape.Hairline, HorizontalAlignment = HorizontalAlignment.Left, Fill = new SolidColorBrush(HexBrush.Colour(LiquidGlass.Highlight)) };
        var cut = new Grid { Children = { dark, line }, RenderTransform = lean };
        Children.Add(Half(design, dark: false));
        Children.Add(cut);
        SizeChanged += (_, e) =>
        {
            var (width, height) = (e.NewSize.Width, e.NewSize.Height);
            (lean.CenterY, back.CenterY) = (height / 2, height / 2);
            var middle = Math.Round(width / 2);
            line.Margin = new Thickness(middle, 0, 0, 0);

            // Wide enough past the end that the leaning side there is never seen.
            cut.Clip = new RectangleGeometry { Rect = new Rect(Math.Round(width / 2), 0, width, height) };
            Clip = new RectangleGeometry { Rect = new Rect(0, 0, width, height) };
        };
        Loaded += (_, _) => Watch(true);
        Unloaded += (_, _) => Watch(false);
    }

    private bool _watching;

    /// <summary>The wallpaper heard while the tile stands (off the tree and on it again as the page is hung anew).</summary>
    private void Watch(bool on)
    {
        if (_desk is null || _watching == on || (!on && IsLoaded))
        {
            return;
        }

        _watching = on;
        if (on)
        {
            _desk.Changed += Ground;
            Ground();
        }
        else
        {
            _desk.Changed -= Ground;
        }
    }

    private void Ground()
    {
        foreach (var ground in _grounds)
        {
            ground.Background = _desk?.Picture is { } picture ? new ImageBrush { ImageSource = picture, Stretch = Stretch.UniformToFill } : ShellBrush.Of(ShellRole.CardSecondary);
        }
    }

    /// <summary>The whole picture in one mode.</summary>
    private Grid Half(DesignState design, bool dark)
    {
        var ground = new Border { Background = ShellBrush.Of(ShellRole.CardSecondary) };
        _grounds.Add(ground);

        // The same wallpaper is brighter before the line and darker after it, so the two sides part where a style paints no card.
        var light = new Rectangle { Fill = new SolidColorBrush(HexBrush.Colour(dark ? LiquidGlass.Shade : LiquidGlass.Highlight, dark ? 0.4 : 0.35)) };
        return new Grid { Children = { ground, light, Card(design, dark) } };
    }

    private static Border Card(DesignState design, bool dark)
    {
        var fill = DesignLook.Card(design.Background, dark, design.BlurBehind);
        var glass = design.Material == CardMaterial.LiquidGlass && LiquidGlass.Wears(fill) ? LiquidGlass.For(dark, design.Tokens ?? new LookTokens()) : null;
        var border = DesignLook.Border(fill, design.BorderStyle, design.BorderWidthPx, design.BorderOpacity);
        var ink = DesignLook.Ink(border, design.BorderColours, dark);
        Brush? rim = glass is not null ? new SolidColorBrush(HexBrush.Colour(LiquidGlass.Highlight, glass.Rim[0].Alpha))
            : border.Visible && ink.Colour is { } line ? new SolidColorBrush(HexBrush.Colour(line, border.Opacity * ink.Alpha))
            : null;
        var ground = glass is not null ? new SolidColorBrush(HexBrush.Colour(glass.Tint, LiquidGlass.TintOpacity(dark, null) * 0.7))
            : fill.Painted && fill.Colour is { } colour ? new SolidColorBrush(HexBrush.Colour(colour, fill.Opacity))
            : null;
        var accent = new SolidColorBrush(HexBrush.Colour(DesignLook.AccentFill(DesignLook.Accent(design, dark) ?? ColourOf(ShellColours.WindowsAccent), dark)));
        var text = new SolidColorBrush(HexBrush.Colour(LiquidGlass.Text(fill.Dark)));
        var font = DesignLook.FontFamilyName(design.FontFamily) is { } family ? new FontFamily(family) : null;

        var name = Words(Str.Details_Network_Download.Text(), text, font);
        var value = Words(Formatting.Rate(3.4 * 1024 * 1024), text, font);
        value.HorizontalAlignment = HorizontalAlignment.Right;
        var graph = new Path { Fill = accent, Height = P.TileGraph, VerticalAlignment = VerticalAlignment.Bottom };
        graph.SizeChanged += (_, e) => Bars(graph, e.NewSize.Width);
        var body = new Grid { Children = { name, value, graph } };
        body.SizeChanged += (_, e) => Bars(graph, e.NewSize.Width);
        return new Border
        {
            Margin = new Thickness(P.TileCardIn),
            Padding = new Thickness(P.TileCardPad, FamilyShape.Stroke, P.TileCardPad, Fluent.Space1),
            CornerRadius = new CornerRadius(DesignLook.CornerRadius(design.CornerRadiusPx) * P.TileScale),
            Background = ground,
            BorderBrush = rim,
            BorderThickness = new Thickness(rim is null ? 0 : FamilyShape.Hairline),
            Child = body,
        };
    }

    private static RgbColor ColourOf(Windows.UI.Color colour) => new(colour.R, colour.G, colour.B);

    private static TextBlock Words(string text, Brush ink, FontFamily? font)
    {
        var words = Fluent.Text(FamilyType.Caption);
        words.ClearValue(TextBlock.LineHeightProperty);
        words.Text = text;
        words.FontSize = P.TileWords;
        words.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
        words.Foreground = ink;
        words.VerticalAlignment = VerticalAlignment.Top;
        words.TextTrimming = TextTrimming.CharacterEllipsis;
        if (font is not null)
        {
            words.FontFamily = font;
        }

        return words;
    }

    /// <summary>The graph's bars, one path, across <paramref name="width"/>.</summary>
    private static void Bars(Path graph, double width)
    {
        if (width <= 0)
        {
            return;
        }

        var step = width / Readings.Length;
        var bars = new GeometryGroup();
        for (var i = 0; i < Readings.Length; i++)
        {
            var height = Math.Max(FamilyShape.Hairline, Readings[i] * P.TileGraph);
            bars.Children.Add(new RectangleGeometry { Rect = new Rect(i * step, P.TileGraph - height, step * 0.7, height) });
        }

        graph.Data = bars;
    }
}
