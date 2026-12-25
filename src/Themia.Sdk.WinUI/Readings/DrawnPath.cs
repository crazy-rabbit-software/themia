using System.Globalization;
using System.Text;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>
/// [S-22623] A shape drawn again with every reading: its outline is written as path data and handed over as one object, and only when it is another.
/// Built of a geometry a bar, eight cards made hundreds of objects a second, which the garbage collector stopped the UI thread for.
/// </summary>
public sealed class DrawnPath
{
    private string _data = string.Empty;

    public Path Shape { get; } = new();

    /// <summary>Draw <paramref name="data"/> (<see cref="Rectangle"/>, <see cref="Line"/>); empty: nothing.</summary>
    public void Show(string data)
    {
        if (data != _data)
        {
            _data = data;
            Shape.Data = data.Length == 0 ? null : (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), data);
        }
    }

    /// <summary>A rectangle more in <paramref name="into"/>.</summary>
    public static void Rectangle(StringBuilder into, double x, double y, double width, double height)
        => into.Append(CultureInfo.InvariantCulture, $"M{x:0.###},{y:0.###}h{width:0.###}v{height:0.###}h{-width:0.###}z");

    /// <summary>A line more through <paramref name="points"/> in <paramref name="into"/>, or <paramref name="closed"/> the outline of an area.</summary>
    public static void Line(StringBuilder into, IReadOnlyList<Themia.Sdk.Kit.ChartPoint> points, bool closed = false)
    {
        for (var i = 0; i < points.Count; i++)
        {
            into.Append(CultureInfo.InvariantCulture, $"{(i == 0 ? 'M' : 'L')}{points[i].X:0.###},{points[i].Y:0.###}");
        }

        if (closed)
        {
            into.Append('z');
        }
    }

    /// <summary>A line through <paramref name="points"/>.</summary>
    public static string Line(IReadOnlyList<Themia.Sdk.Kit.ChartPoint> points)
    {
        var data = new StringBuilder();
        Line(data, points);
        return data.ToString();
    }
}
