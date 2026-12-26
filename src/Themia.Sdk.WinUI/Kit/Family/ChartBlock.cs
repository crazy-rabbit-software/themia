using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-6717] A meter's bar (and a range bar, and an inline meter in a row): a 4 track in the Track role,
/// round, with its fill in the accent (or Caution/Critical) from one fraction to another; or a column
/// (a core's load, a day's range standing up): the same track standing up, filled upwards from one
/// fraction of its height to another (from its foot when the first is 0). What is filled is cut out of the
/// track's own shape (<see cref="BarPiece"/>, [S-24200]). [S-18696] Or cut in segments (<see cref="Segments"/>):
/// each a round track of its own with its own fill, a gap between two (<see cref="ChartRules.Segments"/>).
/// </summary>
public sealed partial class ChartBar : Grid
{
    /// <summary>[S-21595] The accent's strength in a list item's bar: every item has one, so none shouts.</summary>
    private const double QuietAccent = 0.45;

    private readonly BarView _drawn = new();
    private readonly bool _vertical;
    private BarSegment[] _segments = [];
    private double _from;
    private double _to;
    private ColourRole _role = ColourRole.Accent;
    private bool _quiet;
    private bool _thick;
    private double _strength = 1;
    private (ColourRole Role, double Strength) _track = (ColourRole.Track, 1);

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

        Children.Add(_drawn);
        SizeChanged += (_, _) => Draw();
    }

    /// <summary>[S-6330] Fill from <paramref name="from"/> to <paramref name="to"/> (fractions of the track), at once.</summary>
    public void Show(double to, double from = 0)
    {
        if (!to.Equals(_to) || !from.Equals(_from))
        {
            (_to, _from) = (to, from);
            Draw();
        }
    }

    /// <summary>
    /// [S-18696] Draw the bar cut in <paramref name="segments"/> (two or more, along its length), or as its one track and fill
    /// again (null or fewer).
    /// </summary>
    public void Segments(IReadOnlyList<BarSegment>? segments)
    {
        BarSegment[] cut = !_vertical && segments is { Count: > 1 } ? [.. segments] : [];
        if (!cut.AsSpan().SequenceEqual(_segments))
        {
            _segments = cut;
            Draw();
        }
    }

    /// <summary>[S-21595] A list item's bar: its accent at 45 % on the track, a warning as it is.</summary>
    public bool Quiet
    {
        get => _quiet;
        set
        {
            if (value != _quiet)
            {
                _quiet = value;
                Draw();
            }
        }
    }

    /// <summary>The fill's role, set again only when it changes.</summary>
    public void Role(ColourRole role)
    {
        if (role != _role)
        {
            _role = role;
            Draw();
        }
    }

    /// <summary>[S-21771] [S-21772] What the track is drawn in and how strong: 0 where the bar stands on a ground of its own.</summary>
    public void Ground(ColourRole role, double strength)
    {
        if ((role, strength) != _track)
        {
            _track = (role, strength);
            Draw();
        }
    }

    /// <summary>[S-21774] How strong the fill is drawn: a list's bar has its accent quieter than a warning.</summary>
    public void Strength(double opacity)
    {
        if (opacity != _strength)
        {
            _strength = opacity;
            Draw();
        }
    }

    /// <summary>[S-22704] A bar as thick as the box it is given, round where it is thin and with the family's corners where it is broad.</summary>
    public void Thick()
    {
        _thick = true;
        (Width, Height) = (double.NaN, double.NaN);
        (HorizontalAlignment, VerticalAlignment) = (HorizontalAlignment.Stretch, VerticalAlignment.Stretch);
        Draw();
    }

    private void Draw()
    {
        var box = new GraphBox(0, 0, ActualWidth, ActualHeight);
        if (!(box.Width > 0) || !(box.Height > 0))
        {
            return;
        }

        var thick = _vertical ? box.Width : box.Height;
        var radius = _thick && thick > FamilySpace.S3 ? Math.Min(FamilyShape.Radius, thick / 2) : thick / 2;
        var strength = _quiet && _role == ColourRole.Accent ? QuietAccent : _strength;
        _drawn.Show(_segments.Length > 0
            ? ChartRules.Drawn(box, _segments)
            : ChartRules.Drawn(box, radius, _to, _from, _role, strength, _vertical, _track));
    }
}
