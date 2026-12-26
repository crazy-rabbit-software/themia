using System.Globalization;
using System.Text;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;

namespace Themia.Sdk.Kit;

/// <summary>
/// [S-24200] A stretch of a bar as drawn: the track itself, what of it is filled, or one section. Every stretch is cut out of its track's own shape, so none stands
/// outside a round corner however short it is, and all of them lie on the same line. A border with corners of its own cannot do that: narrower than its two
/// corners it draws smaller ones, and its start no longer follows the track's. Pure; <c>BarView</c> draws it, a rectangle (a column) too.
/// </summary>
/// <param name="Box">The stretch from its start to its end, over the track's whole thickness.</param>
public readonly record struct BarPiece(GraphBox Box, ColourRole Role, double Strength = 1)
{
    /// <summary>[S-24201] The least that is filled where anything is: a sliver that can still be seen.</summary>
    public const double Least = FamilyShape.Stroke;

    /// <summary>The bar it is a stretch of; null: it is the whole of one.</summary>
    public GraphBox? Track { get; init; }

    /// <summary>The track's corners; a rectangle has none.</summary>
    public double Radius { get; init; }

    /// <summary>It runs from its track's foot up, not from its left.</summary>
    public bool Upright { get; init; }

    /// <summary>
    /// Where along the track what is filled ends in the shape the track's own end has (its corners, moved here); null: it is cut straight. It may lie past this stretch: two stretches of
    /// one fill are cut from one shape.
    /// </summary>
    public double? Tip { get; init; }

    /// <summary>Where along the track what is filled begins so (a range); null: at the track's start, or cut straight.</summary>
    public double? Head { get; init; }

    /// <summary>[S-24201] How far <paramref name="share"/> of <paramref name="length"/> reaches: nothing at 0, else a sliver at least.</summary>
    public static double Reach(double length, double share)
        => double.IsFinite(share) && share > 0 && length > 0 ? Math.Clamp(share * length, Math.Min(Least, length), length) : 0;

    /// <summary>What is filled of <paramref name="track"/> between two places along it, round at its end, and at its start where that is not the track's.</summary>
    public static BarPiece Filled(GraphBox track, double radius, double from, double to, ColourRole role, double strength = 1, bool upright = false)
        => new(Part(track, from, to, upright), role, strength) { Track = track, Radius = radius, Upright = upright, Head = from > 0 ? from : null, Tip = to };

    /// <summary>The box of a track from one place along it to another.</summary>
    public static GraphBox Part(GraphBox track, double from, double to, bool upright = false)
        => upright ? track with { Y = track.Y + track.Height - to, Height = to - from } : track with { X = track.X + from, Width = to - from };

    /// <summary>Its outline as path data, every straight edge on a whole pixel of a display of <paramref name="scale"/>; empty: there is nothing of it.</summary>
    public string Outline(double scale)
    {
        var own = CardPixels.Edges(Box, scale);
        var track = Track is { } whole ? CardPixels.Edges(whole, scale) : own;
        var (length, thick) = Upright ? (track.Height, track.Width) : (track.Width, track.Height);
        if (!(length > 0) || !(thick > 0))
        {
            return string.Empty;
        }

        // Along the track: where the stretch is cut, and where the shapes of its ends stand, each from its own end.
        var (origin, foot) = Upright ? (track.Y + track.Height - own.Y - own.Height, own.Y - track.Y) : (own.X - track.X, track.X + track.Width - own.X - own.Width);
        var r = Math.Max(0, Math.Min(Radius, Math.Min(length, thick) / 2));
        double On(double along) => CardPixels.Edge(along, scale);
        var start = new Side(Math.Max(0, origin), Math.Max(0, Head is { } head ? On(head) : 0), r);
        var end = new Side(Math.Max(0, foot), Math.Max(0, Tip is { } tip ? length - On(tip) : 0), r);
        if (start.At(r) + end.At(r) >= length - 1e-6)
        {
            return string.Empty;
        }

        // A sliver ends where its two sides meet, short of the track's edge.
        var top = 0.0;
        if (start.At(0) + end.At(0) > length)
        {
            var (none, some) = (0.0, r);
            for (var i = 0; i < 40; i++)
            {
                top = (none + some) / 2;
                (none, some) = start.At(top) + end.At(top) > length ? (top, some) : (none, top);
            }
        }

        // Round it once: along the end's one corner and the other, back along the start's.
        var path = new Pen(track, Upright);
        double[] far = [.. end.Stops(top)], near = [.. start.Stops(top)];
        foreach (var across in far)
        {
            path.To(length - end.At(across), across);
        }

        foreach (var across in far.Reverse())
        {
            path.To(length - end.At(across), thick - across);
        }

        foreach (var across in near)
        {
            path.To(start.At(across), thick - across);
        }

        foreach (var across in near.Reverse())
        {
            path.To(start.At(across), across);
        }

        return path.Close();
    }

    /// <summary>
    /// One end of a stretch: cut straight <paramref name="Cut"/> from the track's end, and never outside the end's shape <paramref name="Round"/> from it. A corner is
    /// one row of short straight steps, the same for the track and for every stretch of it: drawn as arcs, one cut short was broken into other steps than the whole one, up to an eighth of a pixel
    /// off it.
    /// </summary>
    private readonly record struct Side(double Cut, double Round, double Radius)
    {
        private const int Steps = 24;

        /// <summary>How far from the track's end it is, <paramref name="across"/> in from the track's side.</summary>
        public double At(double across) => Math.Max(Cut, Round + Inset(across));

        /// <summary>The places in from the track's side its outline turns at, from <paramref name="top"/> on to where it is straight.</summary>
        public IEnumerable<double> Stops(double top)
        {
            yield return top;
            var bend = Cut <= Round ? Radius : Cut - Round >= Radius ? 0 : Inset(Cut - Round);
            for (var i = 1; i < Steps; i++)
            {
                if (Step(i) is var stop && stop > top && stop < bend)
                {
                    yield return stop;
                }
            }

            if (bend > top)
            {
                yield return bend;
            }
        }

        /// <summary>How far the corner is from its square's one side where it is <paramref name="across"/> from the other; the same both ways round.</summary>
        private double Inset(double across)
        {
            if (across >= Radius)
            {
                return 0;
            }

            var i = 0;
            while (Step(i + 1) < across)
            {
                i++;
            }

            var (from, to) = (Step(i), Step(i + 1));
            var (high, low) = (Step(Steps - i), Step(Steps - i - 1));
            return high + ((low - high) * (across - from) / (to - from));
        }

        /// <summary>How far in from the side the corner's step <paramref name="i"/> ends.</summary>
        private double Step(int i) => i >= Steps ? Radius : Radius * (1 - Math.Cos(Math.PI / 2 * i / Steps));
    }

    /// <summary>Writes an outline laid along the track, for a track that lies or stands.</summary>
    private sealed class Pen(GraphBox track, bool upright)
    {
        private readonly StringBuilder _data = new();

        public void To(double along, double across)
        {
            var (x, y) = upright ? (track.X + across, track.Y + track.Height - along) : (track.X + along, track.Y + across);
            _data.Append(CultureInfo.InvariantCulture, $"{(_data.Length == 0 ? 'M' : 'L')}{x:0.####},{y:0.####}");
        }

        public string Close() => _data.Append('z').ToString();
    }
}
