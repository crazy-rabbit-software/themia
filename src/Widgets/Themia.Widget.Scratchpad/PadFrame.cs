using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>A box on the pad, in its DIPs.</summary>
public readonly record struct PadBox(double X, double Y, double Width, double Height)
{
    /// <summary>Whether there is anything to draw in.</summary>
    public bool IsUsable => Width > 0 && Height > 0;

    /// <summary>A point of the unit square, in this box.</summary>
    public InkPoint At(InkPoint point) => new(X + (point.X * Width), Y + (point.Y * Height));

    /// <summary>A point of the pad in this box's unit square, kept inside it.</summary>
    public InkPoint Unit(InkPoint at) => IsUsable ? InkGeometry.Clamp(new InkPoint((at.X - X) / Width, (at.Y - Y) / Height)) : new InkPoint(0, 0);

    /// <summary>Whether <paramref name="at"/> is in the box, its edges too.</summary>
    public bool Holds(InkPoint at) => at.X >= X && at.Y >= Y && at.X <= X + Width && at.Y <= Y + Height;
}

/// <summary>[S-21713] Where a drawing's unit square stands on the pad, and the scale it is shown at (1: as made).</summary>
public readonly record struct PadView(PadBox Frame, double Scale);

/// <summary>
/// [S-21713] Where a drawing stands on the card: from the pad's top left at the size it was drawn, never larger, shrunk as one where its ink
/// does not fit; as an icon its ink alone, whole. Pure.
/// </summary>
public static class PadFrame
{
    /// <summary>The thinnest a line of a drawing shown for itself is.</summary>
    public const double ThinnestShown = 1.25;

    /// <summary>The widest pad a file may say a drawing was made on.</summary>
    private const double Widest = 10000;

    /// <summary>The size of the pad <paramref name="config"/>'s drawing was made on; one kept without its width is a new card's across.</summary>
    public static SizeDip Made(ScratchpadConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var shape = double.IsFinite(config.Shape) && config.Shape > 0 ? config.Shape : ScratchpadLayout.Natural.Width / ScratchpadLayout.Natural.Height;
        var across = double.IsFinite(config.Across) && config.Across > 0 ? Math.Min(config.Across, Widest) : ScratchpadLayout.Natural.Width;
        return new SizeDip(across, across / shape);
    }

    /// <summary>How far the ink reaches on a pad of <paramref name="made"/> from its top left, the pens' width aside; empty: nothing is drawn.</summary>
    public static SizeDip Reach(IEnumerable<InkStroke> strokes, SizeDip made)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        var (x, y) = (0.0, 0.0);
        foreach (var point in strokes.SelectMany(s => InkGeometry.Unpack(s.Points)))
        {
            x = Math.Max(x, point.X * made.Width);
            y = Math.Max(y, point.Y * made.Height);
        }

        return new SizeDip(x, y);
    }

    /// <summary>The ink's own box on a pad of <paramref name="made"/>, the pens' width in it; unusable: nothing is drawn.</summary>
    public static PadBox Ink(IEnumerable<InkStroke> strokes, SizeDip made)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        var (left, top, right, bottom) = (double.MaxValue, double.MaxValue, double.MinValue, double.MinValue);
        foreach (var stroke in strokes)
        {
            var half = InkGeometry.ClampWidth(stroke.Width) / 2;
            foreach (var point in InkGeometry.Unpack(stroke.Points))
            {
                left = Math.Min(left, (point.X * made.Width) - half);
                top = Math.Min(top, (point.Y * made.Height) - half);
                right = Math.Max(right, (point.X * made.Width) + half);
                bottom = Math.Max(bottom, (point.Y * made.Height) + half);
            }
        }

        return right > left ? new PadBox(left, top, right - left, bottom - top) : default;
    }

    /// <summary>The drawing on paper <paramref name="width"/> by <paramref name="height"/> that is drawn on: as made, from the top left; shrunk where its ink reaches past the paper, with what air it had on its far sides, the inset at most.</summary>
    public static PadView Drawn(IReadOnlyList<InkStroke> strokes, SizeDip made, double width, double height)
    {
        var reach = Reach(strokes, made);
        var scale = Math.Min(1, Math.Min(Share(width, Aired(reach.Width, made.Width)), Share(height, Aired(reach.Height, made.Height))));
        return Zoomed(made, scale);
    }

    private static double Aired(double reach, double made) => Math.Max(reach, Math.Min(made, reach + FamilySpace.Inset));

    /// <summary>The drawing at <paramref name="scale"/> from the pad's top left.</summary>
    public static PadView Zoomed(SizeDip made, double scale) => new(new PadBox(0, 0, made.Width * scale, made.Height * scale), scale);

    /// <summary>The ink alone in the middle of a pad <paramref name="width"/> by <paramref name="height"/>, as large as it fits and never larger than made.</summary>
    public static PadView Cropped(IReadOnlyList<InkStroke> strokes, SizeDip made, double width, double height)
    {
        var ink = Ink(strokes, made);
        var scale = ink.IsUsable ? Math.Min(1, Math.Min(Share(width, ink.Width), Share(height, ink.Height))) : 1;
        return new PadView(
            new PadBox(((width - (ink.Width * scale)) / 2) - (ink.X * scale), ((height - (ink.Height * scale)) / 2) - (ink.Y * scale), made.Width * scale, made.Height * scale),
            scale);
    }

    /// <summary>The paper full screen shows: what the card shows now (<paramref name="paper"/> at <paramref name="scale"/>), or for a card that is not drawn on a new pad's, as far as the ink reaches.</summary>
    public static SizeDip Paper(SizeDip? paper, double scale, SizeDip reach)
        => paper is { Width: > 0, Height: > 0 } shown && scale > 0
            ? new SizeDip(shown.Width / scale, shown.Height / scale)
            : new SizeDip(Math.Max(ScratchpadLayout.Natural.Width, reach.Width), Math.Max(ScratchpadLayout.Natural.Height, reach.Height));

    /// <summary>[S-21714] The drawing's box once it holds the paper too: <paramref name="blank"/>, with nothing drawn yet, it is the paper.</summary>
    public static PadBox Grown(PadBox frame, PadBox paper, bool blank)
        => blank ? paper : new PadBox(0, 0, Math.Max(frame.Width, paper.Width), Math.Max(frame.Height, paper.Height));

    /// <summary><paramref name="points"/> of <paramref name="from"/>'s unit square in <paramref name="to"/>'s, each where it stood on the pad.</summary>
    public static List<double> Moved(IReadOnlyList<double> points, PadBox from, PadBox to)
        => InkGeometry.Pack([.. InkGeometry.Unpack(points).Select(p => to.Unit(from.At(p)))]);

    private static double Share(double room, double need) => need > 0 && room > 0 ? room / need : 1;
}
