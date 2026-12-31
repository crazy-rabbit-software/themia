using Microsoft.UI.Xaml.Media;
using Themia.Core.Widgets;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>An outline Core worked out (<see cref="CardOutline"/>, <see cref="EdgeMelt"/>) as what a <c>Path</c> draws.</summary>
internal static class OutlinePath
{
    /// <param name="filled">The shape is filled; else only its line is drawn.</param>
    public static PathGeometry Of(IEnumerable<OutlineFigure> figures, bool filled)
    {
        var geometry = new PathGeometry();
        foreach (var figure in figures)
        {
            var path = new PathFigure { StartPoint = new Point(figure.StartX, figure.StartY), IsClosed = figure.Closed, IsFilled = filled };
            foreach (var segment in figure.Segments)
            {
                var to = new Point(segment.X, segment.Y);
                path.Segments.Add(segment.ArcRadius > 0
                    ? new ArcSegment
                    {
                        Point = to,
                        Size = new Size(segment.ArcRadius, segment.ArcRadius),
                        SweepDirection = segment.Outward ? SweepDirection.Counterclockwise : SweepDirection.Clockwise,
                    }
                    : new LineSegment { Point = to });
            }

            geometry.Figures.Add(path);
        }

        return geometry;
    }
}
