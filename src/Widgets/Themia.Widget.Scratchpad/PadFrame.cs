using Themia.Widget.Scratchpad;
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

/// <summary>
/// [S-21713] How large a drawing's ink is as made, and with the air it had round it (the inset at most, never past its paper): what a card needs to
/// show it. The default: nothing is drawn.
/// </summary>
public readonly record struct PadInk(double Width, double Height, SizeDip Aired)
{
    public bool IsUsable => Width > 0 && Height > 0;

    /// <summary>
    /// The largest scale it is whole at in <paramref name="plan"/>'s pad, never over 1. Where the pad is drawn on it stands as made while its air
    /// does, else inside the card's inset; as a picture it fills its box.
    /// </summary>
    public double In(PadPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var (width, height) = plan.Draws ? (plan.Within.Width, plan.Within.Height) : (plan.Pad.Width, plan.Pad.Height);
        return !IsUsable || !(width > 0) || !(height > 0) || (plan.Draws && AsMade(plan)) ? 1
            : Math.Min(1, Math.Min(width / Width, height / Height));
    }

    /// <summary>Whether it stands in <paramref name="plan"/>'s pad with the air it was made with.</summary>
    public bool AsMade(PadPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return plan.Scale >= 1 && Aired.Width <= plan.Pad.Width && Aired.Height <= plan.Pad.Height;
    }
}

/// <summary>[S-21713] Where a drawing's unit square stands on the pad, and the scale it is shown at (1: as made).</summary>
public readonly record struct PadView(PadBox Frame, double Scale);

/// <summary>
/// [S-21713] Where a drawing stands on the card: its paper in the middle of the pad at the size it was drawn, never larger, shrunk as one where its
/// ink does not fit; as an icon its ink alone, whole. Pure.
/// </summary>
public static class PadFrame
{
    /// <summary>The thinnest a line of a drawing shown for itself is.</summary>
    public const double ThinnestShown = 1.25;

    /// <summary>The widest pad a file may say a drawing was made on.</summary>
    private const double Widest = 10000;

    /// <summary>The size of the pad <paramref name="drawing"/> was made on; one kept without its width is a new card's across.</summary>
    public static SizeDip Made(PadDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        var shape = double.IsFinite(drawing.Shape) && drawing.Shape > 0 ? drawing.Shape : ScratchpadLayout.Natural.Width / ScratchpadLayout.Natural.Height;
        var across = double.IsFinite(drawing.Across) && drawing.Across > 0 ? Math.Min(drawing.Across, Widest) : ScratchpadLayout.Natural.Width;
        return new SizeDip(across, across / shape);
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

    /// <summary>What <paramref name="strokes"/> on a pad of <paramref name="made"/> need of a card.</summary>
    public static PadInk Needs(IEnumerable<InkStroke> strokes, SizeDip made)
    {
        var ink = Ink(strokes, made);
        var aired = Aired(ink, made);
        return ink.IsUsable ? new PadInk(ink.Width, ink.Height, new SizeDip(aired.Width, aired.Height)) : default;
    }

    /// <summary>The ink with the air it had, as far as its paper reaches.</summary>
    private static PadBox Aired(PadBox ink, SizeDip made)
    {
        var (x, y) = (Math.Max(0, ink.X - FamilySpace.Inset), Math.Max(0, ink.Y - FamilySpace.Inset));
        return new PadBox(
            x, y, Math.Max(0, Math.Min(made.Width, ink.X + ink.Width + FamilySpace.Inset) - x), Math.Max(0, Math.Min(made.Height, ink.Y + ink.Height + FamilySpace.Inset) - y));
    }

    /// <summary>
    /// The drawing on the pad of <paramref name="plan"/> that is drawn on: its paper in the middle, so it stands where it was made, moved only as far as
    /// its ink needs to be whole, with its air as made or inside the card's inset.
    /// </summary>
    public static PadView Drawn(IReadOnlyList<InkStroke> strokes, SizeDip made, PadPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var (ink, scale) = (Ink(strokes, made), plan.Scale);
        var pad = new PadBox(0, 0, plan.Pad.Width, plan.Pad.Height);
        var (seen, clear) = Needs(strokes, made).AsMade(plan) ? (Aired(ink, made), pad) : (ink, plan.Within);
        double At(double room, double paper, double from, double size, double start, double length)
        {
            var middle = (room - (paper * scale)) / 2;
            var (least, most) = (start - (from * scale), start + length - ((from + size) * scale));
            return !ink.IsUsable ? middle : least < most ? Math.Clamp(middle, least, most) : (least + most) / 2;
        }

        return new PadView(
            new PadBox(
                At(pad.Width, made.Width, seen.X, seen.Width, clear.X, clear.Width), At(pad.Height, made.Height, seen.Y, seen.Height, clear.Y, clear.Height),
                made.Width * scale, made.Height * scale),
            scale);
    }

    /// <summary><paramref name="view"/> as it is on its paper unscaled, and a drawing standing <paramref name="at"/> on paper shown at <paramref name="scale"/>.</summary>
    public static PadBox Unscaled(PadView view) => Zoomed(view.Frame, 1 / view.Scale).Frame;

    public static PadView Zoomed(PadBox at, double scale) => new(new PadBox(at.X * scale, at.Y * scale, at.Width * scale, at.Height * scale), scale);

    /// <summary>The ink alone in the middle of a pad <paramref name="width"/> by <paramref name="height"/>, at <paramref name="scale"/>.</summary>
    public static PadView Cropped(IReadOnlyList<InkStroke> strokes, SizeDip made, double width, double height, double scale)
    {
        var ink = Ink(strokes, made);
        return new PadView(
            new PadBox(((width - (ink.Width * scale)) / 2) - (ink.X * scale), ((height - (ink.Height * scale)) / 2) - (ink.Y * scale), made.Width * scale, made.Height * scale),
            scale);
    }

    /// <summary>
    /// [S-1499] The paper full screen shows and where the drawing stands on it: what the card shows now (<paramref name="pad"/>, the drawing in it
    /// as <paramref name="shown"/>), or for a card that is not drawn on (null) a new pad's, larger where the ink needs it.
    /// </summary>
    public static (SizeDip Paper, PadBox At) Paper(SizeDip? pad, PadView shown, IReadOnlyList<InkStroke> strokes, SizeDip made)
    {
        if (pad is { Width: > 0, Height: > 0 } card && shown.Scale > 0)
        {
            return (new SizeDip(card.Width / shown.Scale, card.Height / shown.Scale), Unscaled(shown));
        }

        var needs = Needs(strokes, made).Aired;
        var paper = new SizeDip(Math.Max(ScratchpadLayout.Natural.Width, needs.Width), Math.Max(ScratchpadLayout.Natural.Height, needs.Height));
        return (paper, Drawn(strokes, made, new PadPlan { Draws = true, Pad = new(0, 0, paper.Width, paper.Height) }).Frame);
    }

    /// <summary>
    /// [S-21714] The drawing's paper once a stroke is drawn on a pad <paramref name="room"/> while it stands at <paramref name="frame"/>: the pad, and what
    /// of <paramref name="kept"/> stands past it. So nothing of it moves as the pen is lifted: only where the drawing is shown smaller than made does a
    /// stroke into the card's inset make it smaller again.
    /// </summary>
    public static PadBox Repapered(PadBox frame, PadBox room, IEnumerable<InkStroke> kept)
    {
        var (left, top, right, bottom) = (room.X, room.Y, room.X + room.Width, room.Y + room.Height);
        foreach (var at in kept.SelectMany(stroke => InkGeometry.Unpack(stroke.Points)).Select(frame.At))
        {
            (left, top, right, bottom) = (Math.Min(left, at.X), Math.Min(top, at.Y), Math.Max(right, at.X), Math.Max(bottom, at.Y));
        }

        return new PadBox(left, top, right - left, bottom - top);
    }

    /// <summary><paramref name="points"/> of <paramref name="from"/>'s unit square in <paramref name="to"/>'s, each where it stood on the pad.</summary>
    public static List<double> Moved(IReadOnlyList<double> points, PadBox from, PadBox to)
        => InkGeometry.Pack([.. InkGeometry.Unpack(points).Select(p => to.Unit(from.At(p)))]);
}
