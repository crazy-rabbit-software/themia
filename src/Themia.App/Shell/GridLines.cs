using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.Core.Geometry;

namespace Themia.App.Shell;

/// <summary>
/// [S-24302] One weight of a grid's lines, crisp on whole pixels and nowhere drawn twice, from two pictures a single pixel high
/// (<see cref="LineStrip"/>) instead of one the size of the screen. Its colour follows the theme while it is on screen.
/// </summary>
internal sealed partial class GridLines : Canvas
{
    /// <summary>
    /// Tertiary text, not a control stroke: the stroke brushes are low-alpha overlays meant for an
    /// opaque window, and over a transparent surface they disappear entirely.
    /// </summary>
    private readonly SolidColorBrush _ink = (SolidColorBrush)DesignApplier.Brush("TextFillColorTertiaryBrush", Colors.Gray);

    private readonly double _peak;
    private double _strength = 1;
    private bool[] _covered = [];
    private WriteableBitmap? _upright;
    private WriteableBitmap? _level;
    private (long Colour, long Opacity)? _follows;

    /// <param name="peak">How strongly a line is drawn at most.</param>
    public GridLines(double peak)
    {
        _peak = peak;
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
        Loaded += (_, _) => Follow(true);
        Unloaded += (_, _) => Follow(false);
    }

    /// <summary>
    /// How much of its peak a line is drawn at, 0 to 1. Each strip carries it, not this canvas: a canvas that is see-through as a
    /// whole is drawn to a picture of its own size first.
    /// </summary>
    public double Strength
    {
        set
        {
            if (_strength.Equals(value))
            {
                return;
            }

            _strength = value;
            foreach (var strip in Children)
            {
                strip.Opacity = _peak * value;
            }
        }
    }

    /// <summary>
    /// Lines of <paramref name="widthPx"/> physical pixels at each of <paramref name="columns"/> and <paramref name="rows"/>
    /// (DIPs), across an area of <paramref name="width"/> by <paramref name="height"/> DIPs at <paramref name="scale"/>.
    /// </summary>
    public void Draw(IReadOnlyList<double> columns, IReadOnlyList<double> rows, int widthPx, double width, double height, double scale)
    {
        var s = scale > 0 && double.IsFinite(scale) ? scale : 1;
        var length = (int)Math.Ceiling((width * s) - 0.001);
        if (length <= 0 || !(height > 0))
        {
            Clear();
            return;
        }

        var covered = LineStrip.Covered(length, columns.Select(at => LineStrip.FirstPixel(at, s, widthPx)), widthPx);
        if (_upright is null || !covered.AsSpan().SequenceEqual(_covered))
        {
            _covered = covered;
            _upright = new WriteableBitmap(length, 1);
            _level = new WriteableBitmap(length, 1);
            Paint();
        }

        while (Children.Count > rows.Count + 1)
        {
            Children.RemoveAt(Children.Count - 1);
        }

        Strip(0, _upright, 0, length / s, height);
        for (var i = 0; i < rows.Count; i++)
        {
            Strip(i + 1, _level!, LineStrip.FirstPixel(rows[i], s, widthPx) / s, length / s, widthPx / s);
        }
    }

    public void Clear()
    {
        Children.Clear();
        _covered = [];
        _upright = _level = null;
    }

    private void Strip(int at, WriteableBitmap lines, double top, double width, double height)
    {
        if (at == Children.Count)
        {
            // An image, not a shape with an image brush: the images share their picture, each shape would have one of its own.
            Children.Add(new Image { Stretch = Stretch.Fill, Opacity = _peak * _strength, IsHitTestVisible = false });
        }

        var strip = (Image)Children[at];
        strip.Source = lines;
        strip.Width = width;
        strip.Height = height;
        SetTop(strip, top);
    }

    private void Paint()
    {
        if (_upright is not { } upright || _level is not { } level)
        {
            return;
        }

        var colour = _ink.Color;
        var alpha = (byte)Math.Round(colour.A * _ink.Opacity);
        LineStrip.Pixels(_covered, true, alpha, colour.R, colour.G, colour.B).CopyTo(upright.PixelBuffer);
        LineStrip.Pixels(_covered, false, alpha, colour.R, colour.G, colour.B).CopyTo(level.PixelBuffer);
        upright.Invalidate();
        level.Invalidate();
    }

    private void Follow(bool on)
    {
        if (on && _follows is null)
        {
            _follows = (_ink.RegisterPropertyChangedCallback(SolidColorBrush.ColorProperty, (_, _) => Paint()),
                _ink.RegisterPropertyChangedCallback(Brush.OpacityProperty, (_, _) => Paint()));
            Paint();
        }
        else if (!on && _follows is { } tokens)
        {
            _ink.UnregisterPropertyChangedCallback(SolidColorBrush.ColorProperty, tokens.Colour);
            _ink.UnregisterPropertyChangedCallback(Brush.OpacityProperty, tokens.Opacity);
            _follows = null;
        }
    }
}
