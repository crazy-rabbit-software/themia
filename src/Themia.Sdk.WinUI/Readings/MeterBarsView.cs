using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>[S-22604] The bars <see cref="MeterBars"/> lays, drawn in their field of the card: one shape a tone; [S-22966] or the area or the line in their place. [S-23522] With Smooth graphs on a history glides on by an update instead of stepping.</summary>
public sealed partial class MeterBarsView : Panel
{
    private readonly Dictionary<MeterTone, DrawnPath> _shapes = [];
    private readonly MeterTraceView _trace = new();

    /// <summary>What glides: the bars and the line, in the card's box, cut at their field while they do.</summary>
    private readonly Canvas _moving = new();
    private readonly GlideLayer _glide;
    private ChartType _chart;
    private MeterFacts? _facts;
    private bool _bare;
    private MeterField _field;
    private Size _drawn;
    private double _scale;

    public MeterBarsView()
    {
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        foreach (var tone in Enum.GetValues<MeterTone>())
        {
            var shape = new DrawnPath();
            shape.Shape.Fill = Family.Brush(MeterBars.RoleOf(tone));
            _shapes[tone] = shape;
            _moving.Children.Add(shape.Shape);
        }

        _moving.Children.Add(_trace);
        Children.Add(_moving);
        _glide = new GlideLayer(_moving);
        GlideLayer.Follow(this, () =>
        {
            _drawn = default;
            InvalidateArrange();
        });
    }

    /// <summary>[S-23522] Whether its last draw glides (what a check reads; the motion is the compositor's).</summary>
    public bool Gliding => _glide.Gliding;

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
        if (finalSize != _drawn || _scale != (XamlRoot?.RasterizationScale ?? 1))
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
        var scale = _scale = XamlRoot?.RasterizationScale ?? 1;
        var (wide, high) = (Math.Max(0, width - (2 * _field.Side)), Math.Max(0, height - _field.Top - _field.Bottom));
        var traced = _chart != ChartType.Bars && _facts is { } read && MeterTraces.Draws(read);
        var step = _glide.Step(_facts is { } history ? MeterBars.Live(history, traced, wide) : null, wide);
        var on = CardPixels.Edges(new(_field.Side, _field.Top, wide, high), scale);
        Clip = traced || step.Moved > 0 ? new RectangleGeometry { Rect = new Rect(on.X, 0, on.Width, traced ? on.Y + on.Height : height) } : null;
        Canvas.SetLeft(_trace, _field.Side);
        Canvas.SetTop(_trace, _field.Top);

        // A curve's first bend needs the value before it: one more than the glide passes over.
        _trace.Show(traced ? MeterTraces.Of(_facts!, _chart, wide, high, FamilyMotion.SmoothGraphs, step.Moved > 0 ? step.Moved + 1 : 0) : MeterTrace.None, _bare, new(_field.Side, _field.Top, wide, high), cut: false);
        var bars = traced || _facts is not { } facts ? [] : MeterBars.Of(facts, wide, high, step.Moved);
        foreach (var (tone, shape) in _shapes)
        {
            var outline = new StringBuilder();
            foreach (var bar in bars)
            {
                if (bar.Tone == tone)
                {
                    // While they glide each stands exactly a slot from the next, between two pixels as they pass.
                    var box = new GraphBox(bar.X + _field.Side, bar.Top + _field.Top, bar.Width, bar.Bottom - bar.Top);
                    var whole = CardPixels.Edges(box, scale);
                    DrawnPath.Rectangle(outline, step.Moved > 0 ? box.X : whole.X, whole.Y, step.Moved > 0 ? box.Width : whole.Width, whole.Height);
                }
            }

            shape.Shape.Opacity = MeterBars.Strength(tone, _bare);
            shape.Show(outline.ToString());
        }

        _glide.Run(step);
    }
}
