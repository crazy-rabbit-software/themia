using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Widgets;
using Windows.Foundation;

namespace Themia.App.Widgets;

/// <summary>
/// [S-20760] A wrapping text set for its room (<see cref="TextFill"/>), measured on a text block of its own (never drawn) in the
/// type it is drawn in, so the lines are the ones the text engine breaks in any script.
/// </summary>
public static class Wrapped
{
    private static readonly Size Whole = new(double.PositiveInfinity, double.PositiveInfinity);

    /// <summary>
    /// The set of <paramref name="text"/> in <paramref name="width"/> by <paramref name="height"/>. <paramref name="block"/>: what
    /// the block it stands in takes (its own width and its ink's height) with the text's lines so wide and so tall, set at a width. <paramref name="held"/>: its own card's set, kept while it is at least <paramref name="hold"/> of the largest.
    /// </summary>
    public static TextSet Fit(TextBlock probe, string text, double width, double height, Func<double, Size, (double Width, double Height)> block, double held = 0, double hold = TextFill.Hold)
    {
        ArgumentNullException.ThrowIfNull(probe);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(block);
        var whole = Measure(probe, text, double.PositiveInfinity).Width;
        var least = Longest(probe, text);
        return TextFill.Fit(width, height, least, Math.Max(least, whole), set => block(set, Measure(probe, text, set)), held, hold);
    }

    /// <summary>The widest word of <paramref name="text"/>: the narrowest its lines are set. A script written without spaces breaks between any two characters.</summary>
    public static double Longest(TextBlock probe, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var widest = 0.0;
        foreach (var word in TextFill.Words(text).OrderByDescending(Themia.Core.Widgets.HeroFit.Ems).Take(3))
        {
            widest = Math.Max(widest, Measure(probe, word, double.PositiveInfinity).Width);
        }

        return widest;
    }

    /// <summary>The size of <paramref name="text"/> with its lines at most <paramref name="set"/> wide.</summary>
    public static Size Measure(TextBlock probe, string text, double set)
    {
        ArgumentNullException.ThrowIfNull(probe);
        probe.TextWrapping = double.IsFinite(set) ? TextWrapping.Wrap : TextWrapping.NoWrap;
        probe.MaxWidth = double.IsFinite(set) ? Math.Max(1, set) : double.PositiveInfinity;
        probe.Text = text;
        probe.Measure(Whole);

        // One more than it asks: at a scale of no whole number a rounded line could break its last word.
        return new Size(Math.Ceiling(probe.DesiredSize.Width) + 1, probe.DesiredSize.Height);
    }
}
