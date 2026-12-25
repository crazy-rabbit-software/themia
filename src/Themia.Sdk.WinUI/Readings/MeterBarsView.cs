using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>[S-22604] The bars <see cref="MeterBars"/> lays, drawn in their field of the card: one shape a tone.</summary>
internal sealed partial class MeterBarsView : Panel
{
    private readonly Dictionary<MeterTone, Path> _shapes = [];
    private MeterFacts? _facts;
    private bool _bare;
    private MeterField _field;
    private Size _drawn;

    public MeterBarsView()
    {
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        foreach (var tone in Enum.GetValues<MeterTone>())
        {
            var shape = new Path
            {
                Fill = Family.Brush(tone switch { MeterTone.Second => ColourRole.AccentSecond, MeterTone.Missed or MeterTone.Critical => ColourRole.Critical, MeterTone.Caution => ColourRole.Caution, _ => ColourRole.Accent }),
            };
            _shapes[tone] = shape;
            Children.Add(shape);
        }
    }

    /// <param name="bare">Whether no card is under it (Transparent).</param>
    /// <param name="field">Where the bars stand on the card.</param>
    public void Show(MeterFacts? facts, bool bare, MeterField field)
    {
        if (!ReferenceEquals(facts, _facts) || bare != _bare || field != _field)
        {
            (_facts, _bare, _field, _drawn) = (facts, bare, field, default);
            InvalidateArrange();
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var part in Children)
        {
            part.Measure(availableSize);
        }

        return new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : 0, double.IsFinite(availableSize.Height) ? availableSize.Height : 0);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (finalSize != _drawn)
        {
            _drawn = finalSize;
            Draw(finalSize.Width, finalSize.Height);
        }

        foreach (var part in Children)
        {
            part.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));
        }

        return finalSize;
    }

    private void Draw(double width, double height)
    {
        var bars = _facts is not { } facts ? [] : MeterBars.Of(facts, Math.Max(0, width - (2 * _field.Side)), Math.Max(0, height - _field.Top - _field.Bottom));
        foreach (var (tone, shape) in _shapes)
        {
            var geometry = new GeometryGroup { FillRule = FillRule.Nonzero };
            foreach (var bar in bars.Where(b => b.Tone == tone).Select(b => b with { X = b.X + _field.Side, Top = b.Top + _field.Top, Bottom = b.Bottom + _field.Top }))
            {
                geometry.Children.Add(new RectangleGeometry { Rect = new Rect(bar.X, bar.Top, bar.Width, bar.Bottom - bar.Top) });
            }

            shape.Opacity = MeterBars.Strength(tone, _bare);
            shape.Data = geometry;
        }
    }
}
