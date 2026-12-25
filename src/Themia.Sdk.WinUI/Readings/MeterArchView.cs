using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>
/// [S-22606] The gauge's band as <see cref="MeterArches"/> lays it: its track in its regions, and over it what is filled. [S-22623] Its stretches are kept
/// and written again, only where one changed: a reading a second moves one or two of them.
/// </summary>
internal sealed partial class MeterArchView : Canvas
{
    private readonly List<Stretch> _stretches = [];
    private MeterArch? _shown;
    private Border? _point;

    public MeterArchView()
    {
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
    }

    public void Show(MeterArch arch)
    {
        if (_shown is { } last && last with { Regions = arch.Regions } == arch && last.Regions.SequenceEqual(arch.Regions))
        {
            return;
        }

        if (_shown?.Straight != arch.Straight || _shown?.Upright != arch.Upright)
        {
            Children.Clear();
            _stretches.Clear();
            _point = null;
        }

        _shown = arch;
        var at = 0;
        foreach (var stretch in MeterArches.Track(arch, FamilyShape.Stroke))
        {
            Next(at++, arch).Show(new(arch, stretch, stretch.Role ?? ColourRole.Track, stretch.Role is null || stretch.Lit ? 1 : GaugeLayout.SegmentTone));
        }

        foreach (var stretch in MeterArches.Value(arch, FamilyShape.Stroke))
        {
            Next(at++, arch).Show(new(arch, stretch, stretch.Role ?? ColourRole.Accent, 1));
        }

        while (_stretches.Count > at)
        {
            Children.RemoveAt(_stretches.Count - 1);
            _stretches.RemoveAt(_stretches.Count - 1);
        }

        Mark(MeterArches.Point(arch), arch.Straight ? 0 : MeterArches.Ring);
    }

    /// <summary>[S-23390] The point of a scale, over all of it; it is moved, never made again.</summary>
    private void Mark(GraphBox? at, double ring)
    {
        if (at is not { } box)
        {
            _point?.Visibility = Visibility.Collapsed;
            return;
        }

        if (_point is null)
        {
            _point = new Border { Background = Family.Brush(ColourRole.TextPrimary), BorderBrush = Family.Brush(ColourRole.TextOnAccent), BackgroundSizing = BackgroundSizing.InnerBorderEdge };
            Children.Add(_point);
        }

        _point.Visibility = Visibility.Visible;
        var round = Math.Min(box.Width, box.Height) / 2;
        (_point.Width, _point.Height, _point.CornerRadius) = (box.Width, box.Height, new CornerRadius(round));
        _point.BorderThickness = new Thickness(ring);
        SetLeft(_point, box.X);
        SetTop(_point, box.Y);
    }

    private Stretch Next(int at, MeterArch arch)
    {
        if (at == _stretches.Count)
        {
            Stretch made = arch.Straight ? new Piece() : new Bend();
            _stretches.Add(made);

            // Under the point, which stays the last.
            Children.Insert(_stretches.Count - 1, made.Element);
        }

        return _stretches[at];
    }

    /// <summary>All that a stretch is drawn from.</summary>
    private readonly record struct Look(double Width, double Height, double Stroke, double Radius, MeterStretch Of, ColourRole Role, double Strength)
    {
        public Look(MeterArch arch, MeterStretch of, ColourRole role, double strength)
            : this(arch.Box.Width, arch.Box.Height, arch.Stroke, arch.Radius, of, role, strength) => Arch = arch;

        public MeterArch? Arch { get; }

        public bool Same(Look other) => (Width, Height, Stroke, Radius, Of, Role, Strength) == (other.Width, other.Height, other.Stroke, other.Radius, other.Of, other.Role, other.Strength);
    }

    private abstract class Stretch
    {
        private Look? _look;

        public abstract FrameworkElement Element { get; }

        public void Show(Look look)
        {
            if (_look is { } last && last.Same(look))
            {
                return;
            }

            if (_look?.Strength != look.Strength)
            {
                Element.Opacity = look.Strength;
            }

            Draw(look, _look?.Role != look.Role ? Family.Brush(look.Role) : null);
            _look = look;
        }

        /// <param name="brush">Its colour where it is another.</param>
        protected abstract void Draw(Look look, Brush? brush);
    }

    /// <summary>A stretch of the straight bar.</summary>
    private sealed class Piece : Stretch
    {
        private readonly Border _border = new();

        public override FrameworkElement Element => _border;

        protected override void Draw(Look look, Brush? brush)
        {
            var upright = look.Arch!.Upright;
            var length = upright ? look.Height : look.Width;
            var (from, to) = (Math.Round(look.Of.From * length), Math.Round(look.Of.To * length));
            var (start, end) = (look.Of.RoundStart ? look.Radius : 0, look.Of.RoundEnd ? look.Radius : 0);
            if (upright)
            {
                (_border.Width, _border.Height, _border.CornerRadius) = (look.Width, Math.Max(1, to - from), new CornerRadius(end, end, start, start));
                SetTop(_border, length - Math.Max(to, from + 1));
            }
            else
            {
                (_border.Width, _border.Height, _border.CornerRadius) = (Math.Max(1, to - from), look.Height, new CornerRadius(start, end, end, start));
                SetLeft(_border, from);
            }

            if (brush is not null)
            {
                _border.Background = brush;
            }
        }
    }

    /// <summary>A stretch of the band round the card.</summary>
    private sealed class Bend : Stretch
    {
        private readonly DrawnPath _path = new();

        public Bend() => _path.Shape.StrokeLineJoin = PenLineJoin.Round;

        public override FrameworkElement Element => _path.Shape;

        protected override void Draw(Look look, Brush? brush)
        {
            _path.Show(DrawnPath.Line(MeterArches.Line(look.Arch!, look.Of.From, look.Of.To)));
            var shape = _path.Shape;
            shape.StrokeThickness = look.Stroke;
            shape.StrokeStartLineCap = look.Of.RoundStart ? PenLineCap.Round : PenLineCap.Flat;
            shape.StrokeEndLineCap = look.Of.RoundEnd ? PenLineCap.Round : PenLineCap.Flat;
            if (brush is not null)
            {
                shape.Stroke = brush;
            }
        }
    }
}
