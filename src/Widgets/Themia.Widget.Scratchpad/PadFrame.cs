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
}

/// <summary>
/// [S-20855] Where a drawing stands on a pad of another shape: whole, in its own proportions, in the middle of the free room. A stroke
/// may go anywhere on the pad; the drawing then takes the pad's shape, each point staying where it is seen. Pure.
/// </summary>
public static class PadFrame
{
    /// <summary>A drawing whose sides are this near the pad's fills it: a card on whole device pixels is a hair off its shape.</summary>
    private const double Near = 0.02;

    /// <summary>The width over the height of a new pad: what a drawing kept without a shape was drawn on.</summary>
    public static double NaturalShape(int inks, int nibs)
        => (ScratchpadLayout.BarWidth(inks, nibs) + (2 * FamilySpace.Inset)) / (ScratchpadLayout.NaturalPad - ScratchpadLayout.Tool - FamilySpace.Inset);

    /// <summary>What a stroke is drawn in: the pad, less a small inset where it is the whole card (<paramref name="alone"/>), so nothing runs into its corners.</summary>
    public static PadBox Room(double width, double height, bool alone)
    {
        if (!(width > 0) || !(height > 0))
        {
            return default;
        }

        var inset = alone ? FamilySpace.CentredInsetAt(Math.Min(width, height)) : 0;
        return new PadBox(inset, inset, Math.Max(0, width - (2 * inset)), Math.Max(0, height - (2 * inset)));
    }

    /// <summary>A drawing of <paramref name="shape"/> in <paramref name="room"/>.</summary>
    public static PadBox Fit(PadBox room, double shape)
    {
        if (!room.IsUsable || !double.IsFinite(shape) || shape <= 0)
        {
            return room;
        }

        var width = Math.Min(room.Width, room.Height * shape);
        var height = Math.Min(room.Height, room.Width / shape);
        return width >= room.Width * (1 - Near) && height >= room.Height * (1 - Near) ? room
            : new PadBox(room.X + ((room.Width - width) / 2), room.Y + ((room.Height - height) / 2), width, height);
    }

    /// <summary><paramref name="points"/> of <paramref name="from"/>'s unit square in <paramref name="to"/>'s, each where it stood on the pad.</summary>
    public static List<double> Moved(IReadOnlyList<double> points, PadBox from, PadBox to)
        => InkGeometry.Pack([.. InkGeometry.Unpack(points).Select(p => to.Unit(from.At(p)))]);
}
