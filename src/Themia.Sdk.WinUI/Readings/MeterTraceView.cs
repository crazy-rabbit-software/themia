using System.Text;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>[S-22966] The area or the line <see cref="MeterTraces"/> lays, in its own box: one wash and one line a colour, kept and written again.</summary>
internal sealed partial class MeterTraceView : Canvas
{
    private readonly Dictionary<ColourRole, DrawnPath> _washes = [], _lines = [];
    private readonly DrawnPath _missed = new();

    public MeterTraceView()
    {
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        _missed.Shape.Fill = Family.Brush(MeterBars.RoleOf(MeterTone.Missed));
        Children.Add(_missed.Shape);
    }

    /// <param name="bare">Whether no card is under it (Transparent).</param>
    public void Show(MeterTrace trace, bool bare)
    {
        Write(_washes, trace.Washes, closed: true);
        Write(_lines, trace.Lines, closed: false);
        foreach (var wash in _washes.Values)
        {
            wash.Shape.Opacity = MeterPlots.WashOf(bare);
        }

        var stubs = new StringBuilder();
        foreach (var bar in trace.Missed)
        {
            DrawnPath.Rectangle(stubs, bar.X, bar.Top, bar.Width, bar.Bottom - bar.Top);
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
                DrawnPath.Line(outline, shape.Points, closed);
            }

            path.Show(outline.ToString());
        }
    }
}
