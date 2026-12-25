using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>[S-22604] The bars <see cref="MeterBars"/> lays, drawn in their field of the card: one shape a tone; [S-22966] or the area or the line in their place.</summary>
internal sealed partial class MeterBarsView : Panel
{
    private readonly Dictionary<MeterTone, DrawnPath> _shapes = [];
    private readonly MeterTraceView _trace = new();
    private ChartType _chart;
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
            var shape = new DrawnPath();
            shape.Shape.Fill = Family.Brush(MeterBars.RoleOf(tone));
            _shapes[tone] = shape;
            Children.Add(shape.Shape);
        }

        Children.Add(_trace);
    }

    /// <param name="chart">How a history is drawn.</param>
    /// <param name="bare">Whether no card is under it (Transparent).</param>
    /// <param name="field">Where the bars stand on the card.</param>
    public void Show(MeterFacts? facts, ChartType chart, bool bare, MeterField field)
    {
        if (!ReferenceEquals(facts, _facts) || chart != _chart || bare != _bare || field != _field)
        {
            (_facts, _chart, _bare, _field, _drawn) = (facts, chart, bare, field, default);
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
            part.Arrange(ReferenceEquals(part, _trace) ? new Rect(_field.Side, _field.Top, finalSize.Width, finalSize.Height) : new Rect(0, 0, finalSize.Width, finalSize.Height));
        }

        return finalSize;
    }

    private void Draw(double width, double height)
    {
        var (wide, high) = (Math.Max(0, width - (2 * _field.Side)), Math.Max(0, height - _field.Top - _field.Bottom));
        var traced = _chart != ChartType.Bars && _facts is { } read && MeterTraces.Draws(read);
        _trace.Show(traced ? MeterTraces.Of(_facts!, _chart, wide, high) : MeterTrace.None, _bare);
        var bars = traced || _facts is not { } facts ? [] : MeterBars.Of(facts, wide, high);
        foreach (var (tone, shape) in _shapes)
        {
            var outline = new StringBuilder();
            foreach (var bar in bars)
            {
                if (bar.Tone == tone)
                {
                    DrawnPath.Rectangle(outline, bar.X + _field.Side, bar.Top + _field.Top, bar.Width, bar.Bottom - bar.Top);
                }
            }

            shape.Shape.Opacity = MeterBars.Strength(tone, _bare);
            shape.Show(outline.ToString());
        }
    }
}
