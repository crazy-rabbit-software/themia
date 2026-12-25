using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.Core.Astronomy;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.App.Widgets;

/// <summary>
/// [S-169] [S-22954] The moon at a phase, drawn true (<see cref="MoonDisc"/>), the same at every size a card draws it. The lit side is
/// the light one in both themes: on a dark card it is bright over a faint disc, on a light card white over a shaded one, so a
/// full moon is never a black disc. A hairline rim keeps a thin crescent a moon. One disc is resized and updated as its card is laid again.
/// </summary>
public sealed class SkyMoonDisc
{
    /// <summary>How strong the lit side is on a dark card, where full white would outshine the card's words, and below the horizon.</summary>
    private const double LitOnDark = 0.85, LitBelow = 0.5;

    private readonly Ellipse _dark = Disc();

    /// <summary>Over the lit side too, or a full moon on a light card would be white on white.</summary>
    private readonly Ellipse _rim = Disc();

    private readonly Polygon _lit = new() { Fill = Family.Brush(ColourRole.Moon) };

    private double _size;
    private double _phase;
    private bool _southern;
    private bool _up = true;

    public SkyMoonDisc()
    {
        Root = new Grid { Children = { _dark, _lit, _rim } };
        _rim.StrokeThickness = FamilyShape.Hairline;
        _rim.Stroke = Family.Brush(ColourRole.TextTertiary);
        Root.ActualThemeChanged += (_, _) => Paint();
        Root.Loaded += (_, _) => Paint();
        Resize(FamilyShape.Icon);
        Paint();
    }

    public Grid Root { get; }

    /// <param name="size">Its box's side.</param>
    public void Resize(double size)
    {
        if (Math.Abs(size - _size) < 0.5)
        {
            return;
        }

        _size = size;
        Root.Width = Root.Height = size;
        _dark.Width = _dark.Height = _rim.Width = _rim.Height = Math.Max(0, size - FamilyShape.Hairline);
        Rebuild();
    }

    /// <param name="phase">0..1 from new to new; 0.5 is full.</param>
    /// <param name="southern">Seen from the southern half: the other way round ([S-169]).</param>
    /// <param name="up">Over the horizon; under it the lit side is fainter.</param>
    public void Update(double phase, bool southern, bool up)
    {
        if (up != _up)
        {
            _up = up;
            Paint();
        }

        if (Math.Abs(phase - _phase) < 0.0005 && southern == _southern)
        {
            return;
        }

        _phase = phase;
        _southern = southern;
        Rebuild();
    }

    private static Ellipse Disc() => new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

    private void Paint()
    {
        var light = Root.ActualTheme == ElementTheme.Light;
        _dark.Fill = Family.Brush(light ? ColourRole.TextTertiary : ColourRole.Track);
        _lit.Opacity = !_up ? LitBelow : light ? 1 : LitOnDark;
    }

    private void Rebuild()
    {
        var points = new PointCollection();
        foreach (var point in MoonDisc.LitLimb(_size / 2, _size / 2, Math.Max(1, (_size - FamilyShape.Hairline) / 2), _phase, _southern))
        {
            points.Add(new Point(point.X, point.Y));
        }

        _lit.Points = points;
    }
}
