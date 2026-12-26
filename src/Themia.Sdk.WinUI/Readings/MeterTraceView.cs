using System.Text;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>[S-22966] The area or the line <see cref="MeterTraces"/> lays, in its own box: one wash and one line a colour, kept and written again.</summary>
internal sealed partial class MeterTraceView : Canvas
{
    private readonly Dictionary<ColourRole, DrawnPath> _washes = [], _lines = [];
    private readonly DrawnPath _missed = new();
    private (MeterTrace Trace, bool Bare, GraphBox Box, bool Cut)? _shown;
    private TraceField _field = new(0, 0, 1, 1);
    private double _scale;

    public MeterTraceView()
    {
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        _missed.Shape.Fill = Family.Brush(MeterBars.RoleOf(MeterTone.Missed));
        Children.Add(_missed.Shape);
    }

    /// <param name="bare">Whether no card is under it (Transparent).</param>
    /// <param name="box">The box it was laid for, where it stands in its panel: both its ends and its foot stand on whole pixels ([S-24202]).</param>
    /// <param name="cut">Whether it is cut at that box; else its panel cuts it, where it glides.</param>
    public void Show(MeterTrace trace, bool bare, GraphBox box, bool cut = true)
    {
        _shown = (trace, bare, box, cut);
        Draw();
    }

    /// <summary>A display of another scale: drawn on its pixels.</summary>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if ((XamlRoot?.RasterizationScale ?? 1) != _scale)
        {
            Draw();
        }

        return base.ArrangeOverride(finalSize);
    }

    private void Draw()
    {
        _scale = XamlRoot?.RasterizationScale ?? 1;
        if (_shown is not var (trace, bare, box, cut))
        {
            return;
        }

        var on = CardPixels.Edges(box, _scale);
        _field = new(box.Width, box.Height, box.Width > 0 ? on.Width / box.Width : 1, box.Height > 0 ? on.Height / box.Height : 1);
        Clip = cut ? new RectangleGeometry { Rect = new Rect(0, 0, on.Width, on.Height) } : null;
        Write(_washes, trace.Washes, closed: true);
        Write(_lines, trace.Lines, closed: false);
        foreach (var wash in _washes.Values)
        {
            wash.Shape.Opacity = MeterPlots.WashOf(bare);
        }

        var stubs = new StringBuilder();
        foreach (var bar in trace.Missed)
        {
            var stub = CardPixels.Edges(new(bar.X, bar.Top, bar.Width, bar.Bottom - bar.Top), _scale);
            DrawnPath.Rectangle(stubs, stub.X, on.Height - stub.Height, stub.Width, stub.Height);
        }

        _missed.Show(stubs.ToString());
    }

    private void Write(Dictionary<ColourRole, DrawnPath> paths, IReadOnlyList<MeterShape> shapes, bool closed)
    {
        foreach (var role in shapes.Select(s => s.Role).Distinct())
        {
            if (!paths.ContainsKey(role))
            {
                var made = new DrawnPath();
                if (closed)
                {
                    made.Shape.Fill = Family.Brush(role);
                }
                else
                {
                    (made.Shape.Stroke, made.Shape.StrokeThickness, made.Shape.StrokeLineJoin) = (Family.Brush(role), FamilyShape.Stroke, PenLineJoin.Round);
                }

                paths[role] = made;

                // What is filled lies under every line.
                Children.Insert(closed ? 0 : Children.Count, made.Shape);
            }
        }

        foreach (var (role, path) in paths)
        {
            var outline = new StringBuilder();
            foreach (var shape in shapes.Where(s => s.Role == role))
            {
                DrawnPath.Line(outline, closed ? [.. shape.Points.Select(_field.At)] : _field.Reaching(shape.Points), closed);
            }

            path.Show(outline.ToString());
        }
    }
}
