using Themia.Core.Model;
using Themia.Core.Widgets;
using static Themia.Widget.Character.CharacterFace;

namespace Themia.Widget.Character;

/// <summary>A point of the design's 100 by 100 box.</summary>
public readonly record struct ArtPoint(double X, double Y);

/// <summary>A box of the design's 100 by 100 box: its left, top, width and height.</summary>
public readonly record struct ArtBox(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;

    public double Bottom => Y + Height;
}

/// <summary>One shape of a design: path data in the 100 by 100 box, its fill and stroke (the character's own colours: art, as a picture's).</summary>
public sealed record ArtShape(string Path, RgbColor? Fill, RgbColor? Stroke = null, double StrokeWidth = 0, double Alpha = 1);

/// <summary>
/// [S-10206] A character as data: its drawing in a 100 by 100 box (feet on its foot), where its face goes and in which colours,
/// and how it moves. The face (eyes, mouth, cheeks), the motion and the emotes are the widget's one rig for every character
/// (<c>CharacterRig</c>), so a new character is a new design and nothing else (owner, 2026-12-06: "start with two characters but
/// there should be the possiblity to show way more in the future").
/// </summary>
public sealed record CharacterDesign
{
    public required CharacterStyle Style { get; init; }

    /// <summary>
    /// [S-10200] The box its ink stands in (its body and light, strokes included; its faint shadow may fall past the foot): what the card scales to fit, so
    /// the character reaches the card's top and foot (WR-1, WR-4) and stands centred across ([S-14301]).
    /// </summary>
    public required ArtBox Frame { get; init; }

    /// <summary>What stays on the ground (its shadow): never moves with it.</summary>
    public IReadOnlyList<ArtShape> Ground { get; init; } = [];

    /// <summary>Its body, back to front, under the face.</summary>
    public required IReadOnlyList<ArtShape> Body { get; init; }

    /// <summary>A part that glows and fades on its own (an antenna's light); none for most.</summary>
    public IReadOnlyList<ArtShape> Light { get; init; } = [];

    public required ArtPoint LeftEye { get; init; }

    public required ArtPoint RightEye { get; init; }

    public required double EyeWidth { get; init; }

    public required double EyeHeight { get; init; }

    /// <summary>How far the pupils travel toward the pointer, in the box's units.</summary>
    public required double Look { get; init; }

    public required RgbColor EyeInk { get; init; }

    /// <summary>The glint in an open eye; none for a screen's eyes.</summary>
    public RgbColor? Shine { get; init; }

    public required ArtPoint Mouth { get; init; }

    public required double MouthWidth { get; init; }

    public required RgbColor MouthInk { get; init; }

    public ArtPoint? LeftCheek { get; init; }

    public ArtPoint? RightCheek { get; init; }

    public RgbColor? Blush { get; init; }

    /// <summary>Whether it hovers (bobs up and down) rather than breathing (a squash on its feet).</summary>
    public bool Floats { get; init; }

    /// <summary>The colour of its hearts.</summary>
    public required RgbColor Emote { get; init; }

    /// <summary>The colour of its marks over its head (a sleeping Z, a start's "!"): seen on a light wallpaper and a dark one.</summary>
    public required RgbColor Mark { get; init; }
}

/// <summary>[S-10206] Every character's design, by its style: one entry a character.</summary>
public static class CharacterDesigns
{
    /// <summary>The designs' box, each way: a design is drawn in it and scaled to the card as one.</summary>
    public const double Box = 100;

    private static readonly RgbColor Shadow = new(0x10, 0x10, 0x14);

    /// <summary>[S-10207] Mochi: a soft round rice cake with a sprout, dark bead eyes, pink cheeks; it breathes on its feet.</summary>
    public static CharacterDesign Mochi { get; } = new()
    {
        Style = CharacterStyle.Mochi,
        Frame = new(13.5, 13.5, 73, 85.5),
        Ground = [new(Round(50, 95, 30, 3.6), Shadow, Alpha: 0.22)],
        Body =
        [
            new(Round(37, 94, 7.5, 3.2), new(0xE6, 0xDC, 0xCF), new(0xC9, 0xBC, 0xAC), 1.2),
            new(Round(63, 94, 7.5, 3.2), new(0xE6, 0xDC, 0xCF), new(0xC9, 0xBC, 0xAC), 1.2),
            new("M 15,87 C 11,58 27,30 50,30 C 73,30 89,58 85,87 C 84,93 78,95 70,95 L 30,95 C 22,95 16,93 15,87 Z",
                new(0xF7, 0xF2, 0xEA), new(0xCF, 0xC3, 0xB4), 1.6),
            new(Round(35, 45, 7, 3.6), new(0xFF, 0xFF, 0xFF), Alpha: 0.75),
            new("M 50,31 C 50,27 51,24 53.5,21.5", null, new(0x4F, 0x7F, 0x45), 2.2),
            new("M 53.5,21.5 C 58,13.5 67.5,13 71,16.5 C 66.5,22.5 58.5,24 53.5,21.5 Z", new(0x7D, 0xB8, 0x6A), new(0x4F, 0x7F, 0x45), 1.2),
        ],
        LeftEye = new(40, 60),
        RightEye = new(60, 60),
        EyeWidth = 8.4,
        EyeHeight = 11,
        Look = 3,
        EyeInk = new(0x2B, 0x25, 0x22),
        Shine = new(0xFF, 0xFF, 0xFF),
        Mouth = new(50, 70),
        MouthWidth = 9,
        MouthInk = new(0x2B, 0x25, 0x22),
        LeftCheek = new(30.5, 68),
        RightCheek = new(69.5, 68),
        Blush = new(0xFF, 0x96, 0xA6),
        Emote = new(0xFF, 0x5C, 0x7A),
        Mark = new(0x7F, 0x9C, 0xC4),
    };

    /// <summary>[S-10208] Bolt: a small blue robot with a screen for a face, glowing eyes and an antenna light; it hovers.</summary>
    public static CharacterDesign Bolt { get; } = new()
    {
        Style = CharacterStyle.Bolt,
        Frame = new(12.5, 4.9, 75, 86.6),
        Ground = [new(Round(50, 95, 24, 3.2), Shadow, Alpha: 0.2)],
        Body =
        [
            new("M 50,23 L 50,13", null, new(0x56, 0x67, 0x79), 2.6),
            new(RoundedBox(13, 44, 8, 18, 3), new(0x56, 0x67, 0x79)),
            new(RoundedBox(79, 44, 8, 18, 3), new(0x56, 0x67, 0x79)),
            new(RoundedBox(33, 82, 12, 9, 3), new(0x56, 0x67, 0x79)),
            new(RoundedBox(55, 82, 12, 9, 3), new(0x56, 0x67, 0x79)),
            new(RoundedBox(20, 22, 60, 64, 15), new(0x93, 0xB7, 0xD6), new(0x56, 0x67, 0x79), 2),
            new(RoundedBox(27, 33, 46, 40, 10), new(0x1B, 0x26, 0x33), new(0x3D, 0x4E, 0x60), 1.4),
            new(Round(31, 79, 2.2, 2.2), new(0xFF, 0x8A, 0x65)),
            new(Round(38, 79, 2.2, 2.2), new(0xFF, 0xD1, 0x66)),
        ],
        Light = [new(Round(50, 10, 4.6, 4.6), new(0xFF, 0xCB, 0x4D), new(0xE0, 0x9A, 0x1E), 1)],
        LeftEye = new(41, 51),
        RightEye = new(59, 51),
        EyeWidth = 8,
        EyeHeight = 11,
        Look = 3.2,
        EyeInk = new(0x6F, 0xF2, 0xE2),
        Mouth = new(50, 62),
        MouthWidth = 10,
        MouthInk = new(0x6F, 0xF2, 0xE2),
        LeftCheek = new(33.5, 61),
        RightCheek = new(66.5, 61),
        Blush = new(0xFF, 0x7F, 0xB0),
        Floats = true,
        Emote = new(0xFF, 0x6F, 0x9F),
        Mark = new(0x4F, 0xD8, 0xC8),
    };

    /// <summary>Every design, in the styles' order.</summary>
    public static IReadOnlyList<CharacterDesign> All { get; } = [Mochi, Bolt];

    /// <summary>The design of <paramref name="style"/>; the first for a style without one.</summary>
    public static CharacterDesign Of(CharacterStyle style) => All.FirstOrDefault(d => d.Style == style) ?? All[0];
}
