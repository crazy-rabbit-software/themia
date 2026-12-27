using System.Text;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>
/// [S-24670] What a graph draws, as XAML's path data with as few figures and segments as it can have: XAML makes an object of every one, frees them all with the next
/// reading and hands each to the graphics card. Pure.
/// </summary>
public static class PathText
{
    /// <summary>
    /// The bars of one colour in <paramref name="into"/>, as the points of one outline, along their feet from each to the next. Bars on one foot are left through it, a way of no width; where they stand at different
    /// heights the outline goes back the way it came, so what is between two bars is passed twice and what is filled is the bars alone.
    /// </summary>
    public static void Bars(StringBuilder into, IReadOnlyList<GraphBox> bars)
    {
        ArgumentNullException.ThrowIfNull(into);
        ArgumentNullException.ThrowIfNull(bars);
        var level = true;
        foreach (var bar in bars)
        {
            var foot = bar.Y + bar.Height;
            level &= Math.Abs(foot - bars[0].Y - bars[0].Height) < 0.0005;
            Next(bar.X, foot);
            Next(bar.X, bar.Y);
            Next(bar.X + bar.Width, bar.Y);
            Next(bar.X + bar.Width, foot);
        }

        for (var i = level ? -1 : bars.Count - 1; i >= 0; i--)
        {
            var foot = bars[i].Y + bars[i].Height;
            Next(bars[i].X + bars[i].Width, foot);
            Next(bars[i].X, foot);
        }

        void Next(double x, double y)
        {
            if (into.Length > 0)
            {
                into.Append(' ');
            }

            Point(into, x, y);
        }
    }

    /// <summary>A line more through <paramref name="points"/> in <paramref name="into"/>, or <paramref name="closed"/> the outline of an area.</summary>
    public static void Line(StringBuilder into, IReadOnlyList<ChartPoint> points, bool closed = false)
    {
        ArgumentNullException.ThrowIfNull(into);
        ArgumentNullException.ThrowIfNull(points);
        for (var i = 0; i < points.Count; i++)
        {
            into.Append(i switch { 0 => 'M', 1 => 'L', _ => ' ' });
            Point(into, points[i].X, points[i].Y);
        }

        if (closed)
        {
            into.Append('z');
        }
    }

    private static void Point(StringBuilder into, double x, double y)
    {
        Number(into, x);
        into.Append(',');
        Number(into, y);
    }

    /// <summary>A number to a thousandth, without the zeros at its end: written by hand, some hundred of them a graph and reading.</summary>
    internal static void Number(StringBuilder into, double value)
    {
        var thousandths = (long)Math.Round(value * 1000, MidpointRounding.AwayFromZero);
        if (thousandths < 0)
        {
            into.Append('-');
            thousandths = -thousandths;
        }

        into.Append(thousandths / 1000);
        var rest = (int)(thousandths % 1000);
        if (rest == 0)
        {
            return;
        }

        into.Append('.').Append((char)('0' + (rest / 100)));
        if (rest % 100 != 0)
        {
            into.Append((char)('0' + (rest / 10 % 10)));
            if (rest % 10 != 0)
            {
                into.Append((char)('0' + (rest % 10)));
            }
        }
    }
}
