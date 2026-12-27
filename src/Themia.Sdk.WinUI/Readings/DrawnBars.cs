using System.Text;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Themia.Sdk.Items;
using Themia.Sdk.Readings;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>
/// [S-24670] The bars of one colour, drawn again with every reading: one outline round them all (<see cref="PathText.Bars"/>), whose objects are kept and only its points
/// handed over, as one list and only when it is another. As a figure a bar they were some hundred objects that XAML made, laid out and freed every second. (A
/// <c>Polygon</c> of the same points costs XAML's layout more than it saves.)
/// </summary>
internal sealed class DrawnBars
{
    /// <summary>Every graph's text is written in the one builder, on the one thread that draws.</summary>
    private static readonly StringBuilder Text = new();

    private readonly PolyLineSegment _line = new();
    private readonly PathFigure _figure = new() { IsClosed = true };
    private readonly PathGeometry _outline = new();
    private string _points = string.Empty;

    public DrawnBars()
    {
        _figure.Segments.Add(_line);
        _outline.Figures.Add(_figure);
    }

    public Path Shape { get; } = new();

    /// <summary>Draw <paramref name="bars"/>; none: nothing.</summary>
    public void Show(IReadOnlyList<GraphBox> bars)
    {
        PathText.Bars(Text.Clear(), bars);
        if (Text.Equals(_points))
        {
            return;
        }

        var points = _points = Text.ToString();
        if (points.Length == 0)
        {
            Shape.Data = null;
            return;
        }

        _figure.StartPoint = new(bars[0].X, bars[0].Y + bars[0].Height);
        _line.Points = (PointCollection)XamlBindingHelper.ConvertValue(typeof(PointCollection), points);
        Shape.Data = _outline;
    }
}
