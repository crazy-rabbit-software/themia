using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.Core.Diagnostics;
using Themia.Sdk.Kit;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-6717] A meter's bar (and a range bar, and an inline meter in a row): a 4 track in the Track role,
/// round, with its fill in the accent (or Caution/Critical) from one fraction to another; or a column
/// (a core's load, a day's range standing up): the same track standing up, filled upwards from one
/// fraction of its height to another (from its foot when the first is 0). The fill is moved along the
/// track, never set off by a margin, so a range starting past the track's start stays on the family's
/// space scale ([S-6731]). [S-18696] Or cut in segments (<see cref="Segments"/>): each a round track of its own with its own
/// fill, a gap between two (<see cref="ChartRules.Segments"/>).
/// </summary>
public sealed partial class ChartBar : Grid
{
    private readonly Border _track;
    private ChartBarSegments? _segments;
    private readonly Border _fill;
    private readonly TranslateTransform _offset = new();
    private readonly bool _vertical;
    private double _from;
    private double _to;
    private ColourRole? _role;

    /// <summary>A bar along its length, or a <paramref name="vertical"/> column filling from its foot.</summary>
    public ChartBar(bool vertical = false)
    {
        _vertical = vertical;
        if (vertical)
        {
            Width = FamilyShape.Track;
            HorizontalAlignment = HorizontalAlignment.Center;
        }
        else
        {
            Height = FamilyShape.Track;
            VerticalAlignment = VerticalAlignment.Center;
        }

        var round = Family.Round(FamilyShape.Track, FamilyShape.Track);
        _track = new Border { Background = Family.Brush(ColourRole.Track), CornerRadius = round };
        Children.Add(_track);
        _fill = new Border
        {
            CornerRadius = round,
            HorizontalAlignment = vertical ? HorizontalAlignment.Stretch : HorizontalAlignment.Left,
            VerticalAlignment = vertical ? VerticalAlignment.Bottom : VerticalAlignment.Stretch,
            RenderTransform = _offset,
        };
        Children.Add(_fill);
        Role(ColourRole.Accent);
        SizeChanged += (_, _) => Draw();
    }

    /// <summary>[S-6330] Fill from <paramref name="from"/> to <paramref name="to"/> (fractions of the track), at once.</summary>
    public void Show(double to, double from = 0)
    {
        if (to.Equals(_to) && from.Equals(_from))
        {
            return;
        }

        _to = to;
        _from = from;
        Draw();
    }

    /// <summary>
    /// [S-18696] Draw the bar cut in <paramref name="segments"/> (two or more, along its length), or as its one track and fill
    /// again (null or fewer).
    /// </summary>
    public void Segments(IReadOnlyList<BarSegment>? segments)
    {
        var cut = !_vertical && segments is { Count: > 1 };
        if (cut)
        {
            if (_segments is null)
            {
                _segments = new ChartBarSegments();
                Children.Add(_segments);
            }

            _segments.Show(segments!);
        }

        if (_segments is not null)
        {
            _segments.Visibility = cut ? Visibility.Visible : Visibility.Collapsed;
        }

        _track.Visibility = cut ? Visibility.Collapsed : Visibility.Visible;
        _fill.Visibility = cut ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>[S-21595] The accent's strength in a list item's bar: every item has one, so none shouts.</summary>
    private const double QuietAccent = 0.45;

    /// <summary>[S-21595] A list item's bar: its accent at 45 % on the track, a warning as it is.</summary>
    public bool Quiet
    {
        get => _quiet;
        set
        {
            _quiet = value;
            if (_role is { } role)
            {
                Role(role);
            }
        }
    }

    private bool _quiet;

    /// <summary>The fill's role, set again only when it changes.</summary>
    public void Role(ColourRole role)
    {
        if (role != _role)
        {
            _role = role;
            _fill.Background = Family.Brush(role);
        }

        _fill.Opacity = Quiet && role == ColourRole.Accent ? QuietAccent : 1;
    }

    /// <summary>[S-21772] Draw the fill alone: the bar stands on a ground of its own.</summary>
    public void Bare(bool bare) => _track.Opacity = bare ? 0 : 1;

    /// <summary>[S-21774] How strong the fill is drawn: a list's bar has its accent quieter than a warning.</summary>
    public void Strength(double opacity) => _fill.Opacity = opacity;

    /// <summary>[S-22704] A bar as thick as the box it is given, round where it is thin and with the family's corners where it is broad.</summary>
    public void Thick()
    {
        _thick = true;
        (Width, Height) = (double.NaN, double.NaN);
        (HorizontalAlignment, VerticalAlignment) = (HorizontalAlignment.Stretch, VerticalAlignment.Stretch);
        Draw();
    }

    private bool _thick;

    private static CornerRadius Corners(double thick, double length)
        => thick > FamilySpace.S3 ? new(Math.Min(FamilyShape.Radius, FamilyShape.Round(length, thick))) : Family.Round(length, thick);

    private void Draw()
    {
        if (_thick)
        {
            var thick = _vertical ? ActualWidth : ActualHeight;
            var (from, length) = ChartRules.Bar(_vertical ? ActualHeight : ActualWidth, _to, _from);
            if (_vertical)
            {
                (_fill.Height, _offset.Y) = (length, -from);
            }
            else
            {
                (_fill.Width, _offset.X) = (length, from);
            }

            _track.CornerRadius = Corners(thick, double.MaxValue);
            _fill.CornerRadius = Corners(thick, length);
            return;
        }

        if (_vertical)
        {
            // A column fills upwards: its share of the height, raised by what lies under it; round at any length.
            var (foot, height) = ChartRules.Bar(ActualHeight, _to, _from);
            _fill.Height = height;
            _offset.Y = -foot;
            _fill.CornerRadius = Family.Round(FamilyShape.Track, height);
            return;
        }

        var (left, width) = ChartRules.Bar(ActualWidth, _to, _from);
        _offset.X = left;
        _fill.Width = width;
        _fill.CornerRadius = Family.Round(width, FamilyShape.Track);
    }
}

/// <summary>
/// [S-18696] A bar's segments drawn: a round track per segment with its fill from its start in its role, laid by
/// <see cref="ChartRules.Segments"/> along the length it is given, as thick as its box.
/// </summary>
internal sealed partial class ChartBarSegments : Panel
{
    private readonly List<(Border Track, Border Fill)> _parts = [];
    private BarSegment[] _shown = [];

    public ChartBarSegments()
    {
        IsHitTestVisible = false;
    }

    /// <summary>[S-6330] The segments as they are now; the same again draws nothing.</summary>
    public void Show(IReadOnlyList<BarSegment> segments)
    {
        if (segments.SequenceEqual(_shown))
        {
            return;
        }

        _shown = [.. segments];
        while (_parts.Count < _shown.Length)
        {
            var round = Family.Round(FamilyShape.Track, FamilyShape.Track);
            var part = (new Border { Background = Family.Brush(ColourRole.Track), CornerRadius = round }, new Border { CornerRadius = round });
            _parts.Add(part);
            Children.Add(part.Item1);
            Children.Add(part.Item2);
        }

        while (_parts.Count > _shown.Length)
        {
            var (track, fill) = _parts[^1];
            _parts.RemoveAt(_parts.Count - 1);
            Children.Remove(track);
            Children.Remove(fill);
        }

        for (var i = 0; i < _shown.Length; i++)
        {
            var brush = Family.Brush(_shown[i].Role);
            if (!ReferenceEquals(_parts[i].Fill.Background, brush))
            {
                _parts[i].Fill.Background = brush;
            }
        }

        InvalidateArrange();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children)
        {
            child.Measure(new Size(0, FamilyShape.Track));
        }

        return new Size(0, 0);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var rects = ChartRules.Segments(finalSize.Width, _shown);
        var thick = finalSize.Height;
        for (var i = 0; i < _parts.Count; i++)
        {
            var (track, fill) = _parts[i];
            if (i >= rects.Count || !(thick > 0))
            {
                track.Arrange(default);
                fill.Arrange(default);
                continue;
            }

            var r = rects[i];
            track.Arrange(new Rect(r.Left, 0, r.Width, thick));
            track.CornerRadius = Family.Round(Math.Min(r.Width, thick), thick);
            fill.Arrange(new Rect(r.Left, 0, r.Filled, thick));
            fill.CornerRadius = Family.Round(Math.Min(r.Filled, thick), thick);
        }

        return finalSize;
    }
}
