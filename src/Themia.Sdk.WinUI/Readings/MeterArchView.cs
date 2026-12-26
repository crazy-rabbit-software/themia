using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>
/// [S-22606] The gauge's band as <see cref="MeterArches"/> lays it: its track in its regions, and over it what is filled; or the bar style's, straight
/// (<see cref="MeterArches.Pieces"/>). [S-22623] Its stretches are kept and written again, only where one changed: a reading a second moves one or two of them.
/// </summary>
internal sealed partial class MeterArchView : Grid
{
    private readonly BarView _straight = new();
    private readonly Canvas _band = new();
    private readonly List<Bend> _bends = [];
    private MeterArch? _shown;
    private Border? _point;
    private double _scale;

    public MeterArchView()
    {
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        Children.Add(_straight);
        Children.Add(_band);
    }

    public void Show(MeterArch arch)
    {
        if (_shown is { } last && last with { Regions = arch.Regions } == arch && last.Regions.SequenceEqual(arch.Regions))
        {
            return;
        }

        _shown = arch;
        _straight.Show(arch.Straight ? MeterArches.Pieces(arch, FamilyShape.Stroke) : []);
        Bent();
    }

    /// <summary>[S-24202] A display of another scale: the band stands on its pixels.</summary>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Raster != _scale)
        {
            Bent();
        }

        return base.ArrangeOverride(finalSize);
    }

    private double Raster => XamlRoot?.RasterizationScale ?? 1;

    /// <summary>The gauge's band and its point; of a straight bar nothing.</summary>
    private void Bent()
    {
        _scale = Raster;
        var at = 0;
        if (_shown is { Straight: false } shown)
        {
            var arch = MeterArches.OnPixels(shown, _scale);
            foreach (var stretch in MeterArches.Track(arch, FamilyShape.Stroke))
            {
                Next(at++).Show(new(arch, stretch, stretch.Role ?? ColourRole.Track, stretch.Role is null || stretch.Lit ? 1 : GaugeLayout.SegmentTone, _scale));
            }

            foreach (var stretch in MeterArches.Drawn(arch, FamilyShape.Stroke))
            {
                Next(at++).Show(new(arch, stretch, stretch.Role ?? ColourRole.Accent, 1, _scale));
            }

            Mark(MeterArches.Point(arch));
        }
        else
        {
            Mark(null);
        }

        while (_bends.Count > at)
        {
            _band.Children.Remove(_bends[^1].Element);
            _bends.RemoveAt(_bends.Count - 1);
        }
    }

    /// <summary>[S-23390] The point of a scale, over all of it; it is moved, never made again.</summary>
    private void Mark(GraphBox? at)
    {
        if (at is not { } box)
        {
            _point?.Visibility = Visibility.Collapsed;
            return;
        }

        if (_point is null)
        {
            _point = new Border
            {
                Background = Family.Brush(ColourRole.TextPrimary),
                BorderBrush = Family.Brush(ColourRole.TextOnAccent),
                BorderThickness = new Thickness(MeterArches.Ring),
                BackgroundSizing = BackgroundSizing.InnerBorderEdge,
            };
            _band.Children.Add(_point);
        }

        _point.Visibility = Visibility.Visible;
        (_point.Width, _point.Height, _point.CornerRadius) = (box.Width, box.Height, Family.Round(box.Width, box.Height));
        Canvas.SetLeft(_point, box.X);
        Canvas.SetTop(_point, box.Y);
    }

    private Bend Next(int at)
    {
        if (at == _bends.Count)
        {
            var made = new Bend();
            _bends.Add(made);

            // Under the point, which stays the last.
            _band.Children.Insert(_bends.Count - 1, made.Element);
        }

        return _bends[at];
    }

    /// <summary>All that a stretch is drawn from.</summary>
    private readonly record struct Look(double Width, double Height, double Stroke, double Radius, MeterStretch Of, ColourRole Role, double Strength, double Scale)
    {
        public Look(MeterArch arch, MeterStretch of, ColourRole role, double strength, double scale)
            : this(arch.Box.Width, arch.Box.Height, arch.Stroke, arch.Radius, of, role, strength, scale) => Arch = arch;

        public MeterArch? Arch { get; }

        public bool Same(Look other) => (Width, Height, Stroke, Radius, Of, Role, Strength, Scale) == (other.Width, other.Height, other.Stroke, other.Radius, other.Of, other.Role, other.Strength, other.Scale);
    }

    /// <summary>A stretch of the band round the card.</summary>
    private sealed class Bend
    {
        private readonly DrawnPath _path = new();
        private Look? _look;

        public FrameworkElement Element => _path.Shape;

        public void Show(Look look)
        {
            if (_look is { } last && last.Same(look))
            {
                return;
            }

            _path.Show(MeterArches.Outline(look.Arch!, look.Of, look.Scale));
            var shape = _path.Shape;
            shape.Opacity = look.Strength;
            if (_look?.Role != look.Role)
            {
                shape.Fill = Family.Brush(look.Role);
            }

            _look = look;
        }
    }
}
