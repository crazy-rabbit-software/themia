using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-6046] [S-15812] [S-20776] The day as a bar: the Chart's track along the middle of its box, a stretch of it the accent (over a
/// wash of it the box's breadth, where it has one), now a dot on it, kept a half dot inside the bar's ends. It runs across its box
/// or, in a column, down it.
/// </summary>
internal sealed class SunBar
{
    private readonly Rectangle _wash = new() { Opacity = FamilyShape.Wash, Fill = Family.Brush(ColourRole.Accent) };
    private readonly Line _track = new() { Stroke = Family.Brush(ColourRole.Track) };
    private readonly Line _lit = new() { Stroke = Family.Brush(ColourRole.Accent) };
    private readonly Ellipse _dot = new();

    public SunBar()
    {
        Root = new Canvas { IsHitTestVisible = false, FlowDirection = FlowDirection.LeftToRight, Children = { _wash, _track, _lit, _dot } };
    }

    public Canvas Root { get; }

    /// <summary>
    /// Draw a bar in <paramref name="width"/> by <paramref name="height"/>: lit from <paramref name="from"/> to
    /// <paramref name="to"/> of it, the dot at <paramref name="now"/>, its marks <paramref name="marks"/> times their own size, the wash behind the lit stretch to <paramref name="washed"/> down (0: none).
    /// </summary>
    public void Draw(double width, double height, (double From, double To) stretch, double now, bool dotLit, double marks, bool down, double washed)
    {
        (Root.Width, Root.Height) = (width, height);
        var (length, breadth) = down ? (height, width) : (width, height);
        var middle = breadth / 2;
        var lit = stretch.To > stretch.From;
        Lay(_track, 0, length);
        Lay(_lit, stretch.From * length, stretch.To * length);
        _lit.Visibility = Show(lit);
        _wash.Visibility = Show(lit && washed > 0);

        var along = Math.Max(0, (stretch.To - stretch.From) * length);
        (_wash.Width, _wash.Height) = down ? (breadth, along) : (along, washed);
        Canvas.SetLeft(_wash, down ? 0 : stretch.From * length);
        Canvas.SetTop(_wash, down ? stretch.From * length : 0);

        var dot = Math.Min(SunLayout.Dot * marks, breadth);
        var at = SunLayout.DotAt(now, length, dot);
        (_dot.Width, _dot.Height) = (dot, dot);
        Canvas.SetLeft(_dot, (down ? middle : at) - (dot / 2));
        Canvas.SetTop(_dot, (down ? at : middle) - (dot / 2));
        _dot.Fill = Family.Brush(dotLit ? ColourRole.TextPrimary : ColourRole.TextTertiary);

        void Lay(Line line, double start, double end)
        {
            line.StrokeThickness = FamilyShape.Track * marks;
            (line.X1, line.X2, line.Y1, line.Y2) = down ? (middle, middle, start, end) : (start, end, middle, middle);
        }
    }

    private static Visibility Show(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;
}
