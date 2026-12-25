using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Faces;

/// <summary>
/// [S-22980] A mark of a drawn face: what the picture is made of, each in the card's own DIPs, in a role at a strength. A face that is a picture (a
/// calendar page, a dial, wheels) is a list of these, planned by a pure rule and drawn by one panel.
/// </summary>
public abstract record ArtMark(ColourRole Role, double Strength);

/// <summary>A filled box, its upper and its lower corners rounded by their own radius.</summary>
public sealed record ArtBlock(GraphBox Box, double Top, double Foot, ColourRole Role, double Strength = 1) : ArtMark(Role, Strength)
{
    /// <summary>A dot round (<paramref name="x"/>, <paramref name="y"/>).</summary>
    public static ArtBlock Dot(double x, double y, double radius, ColourRole role, double strength = 1)
        => new(new(x - radius, y - radius, 2 * radius, 2 * radius), radius, radius, role, strength);
}

/// <summary>A line round a box, inside it.</summary>
public sealed record ArtFrame(GraphBox Box, double Radius, double Stroke, ColourRole Role, double Strength = 1) : ArtMark(Role, Strength);

/// <summary>A stroke round (<paramref name="X"/>, <paramref name="Y"/>), from and to in degrees clockwise from the top; 360 of them are the whole ring.</summary>
public sealed record ArtArc(double X, double Y, double Radius, double From, double To, double Stroke, ColourRole Role, bool Round = false, double Strength = 1) : ArtMark(Role, Strength);

/// <summary>A straight stroke.</summary>
public sealed record ArtLine(double X1, double Y1, double X2, double Y2, double Stroke, ColourRole Role, double Strength = 1) : ArtMark(Role, Strength);

/// <summary>A number as a line round each of its digits (<see cref="DrawnDigits"/>), its cap <paramref name="Height"/> high; it reads from the left in every language.</summary>
public sealed record ArtDigits(int Number, double X, double Y, double Height, double Stroke, ColourRole Role, double Strength = 1) : ArtMark(Role, Strength);

/// <summary>
/// A text, its digits' middle at <paramref name="Middle"/>, in <paramref name="Width"/> from <paramref name="X"/>, turned by <paramref name="Angle"/> about
/// the middle of that room and drawn <paramref name="Stretch"/> times as wide. <paramref name="Held"/>: the width of the widest it ever shows.
/// <paramref name="Led"/>: the part of it in the accent, strong.
/// </summary>
public sealed record ArtText(string Part, string Text, double X, double Middle, double Width, TypeStep Step, ColourRole Role, FacePlace Place, double Held,
    double Angle = 0, double Stretch = 1, double Strength = 1, string? Led = null) : ArtMark(Role, Strength)
{
    /// <summary>Its digits' height.</summary>
    public double Cap => LineInk.FaceCap * Step.FontSize;
}

/// <summary>A split-flap leaf that turns when its text changes.</summary>
public sealed record ArtLeaf(GraphBox Box, string Text, TypeStep Step, ColourRole Role) : ArtMark(Role, 1);

/// <summary>
/// [S-22980] A drawn face. <paramref name="Fixed"/>: it stands the same way round in every language (a dial, lit digits). <paramref name="Clips"/>: it runs over the card's
/// edge on purpose and is cut there.
/// </summary>
public sealed record ArtPlan(IReadOnlyList<ArtMark> Marks, bool Fixed = false, bool Clips = false);

/// <summary>[S-22980] What the drawn faces share: how large a text may stand, on whole sizes, and where a letter is on a circle.</summary>
public static class ArtRules
{
    /// <summary>No word of a picture is smaller than the family's smallest text.</summary>
    public static double Least => FamilyType.Caption.FontSize;

    /// <summary>The steps words take beside a picture.</summary>
    private static readonly double[] Steps = [68, 40, 28, 20, 14, 12];

    /// <summary>The largest of the family's sizes not over <paramref name="size"/>, <paramref name="least"/> at the least.</summary>
    public static double Snap(double size, double least = FamilyType.CaptionSize) => Math.Max(least, Steps.FirstOrDefault(s => s <= size, FamilyType.CaptionSize));

    /// <summary>The size under it.</summary>
    public static double Under(double size) => Steps.FirstOrDefault(s => s < size, FamilyType.CaptionSize);

    /// <summary>The size whose digits are <paramref name="cap"/> high.</summary>
    public static double OfCap(double cap) => Math.Floor(cap / LineInk.FaceCap);

    /// <summary>The digits' height on <paramref name="size"/>.</summary>
    public static double Cap(double size) => LineInk.FaceCap * size;

    /// <summary>The point <paramref name="reach"/> from the middle at <paramref name="degrees"/> clockwise from the top.</summary>
    public static (double X, double Y) At(double x, double y, double reach, double degrees)
    {
        var angle = degrees * Math.PI / 180;
        return (x + (reach * Math.Sin(angle)), y - (reach * Math.Cos(angle)));
    }

    /// <summary>Whether a word may be set letter by letter: not in a script whose letters join or change with their neighbours.</summary>
    public static bool Splits(string text) => !text.Any(c => !char.IsDigit(c) && c is (>= '\u0590' and <= '\u08FF') or (>= '\u0900' and <= '\u109F') or (>= '\uFB1D' and <= '\uFEFC'));

    /// <summary>Whether a line of it reaches over and under its capitals' height, as Arabic, Thai or Chinese does.</summary>
    public static bool Tall(string text) => text.Any(c => c >= '\u0590');

    /// <summary>Where <paramref name="number"/> stands as a number of its own in <paramref name="text"/>, never as a part of a longer one; -1: nowhere.</summary>
    public static int NumberAt(string text, string number)
    {
        for (var at = text.LastIndexOf(number, StringComparison.Ordinal); at >= 0; at = at == 0 ? -1 : text.LastIndexOf(number, at - 1, StringComparison.Ordinal))
        {
            var end = at + number.Length;
            if ((at == 0 || !char.IsDigit(text[at - 1])) && (end == text.Length || !char.IsDigit(text[end])))
            {
                return at;
            }
        }

        return -1;
    }

    /// <summary>Whether two marks say the same thing in the same place, so nothing has to be drawn again.</summary>
    public static bool Same(ArtPlan? one, ArtPlan? other)
        => ReferenceEquals(one, other) || (one is not null && other is not null && one.Fixed == other.Fixed && one.Clips == other.Clips && one.Marks.SequenceEqual(other.Marks));
}
