using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.VideoStream;

/// <summary>[S-21345] What the plate over the picture is to say, as widths.</summary>
/// <param name="Name">The camera's name; 0: something else says it, or the user hid it.</param>
/// <param name="Mark">The state's mark.</param>
/// <param name="Held">The room the state's longest words are held (<see cref="StreamWords.Held"/>), so the name does not come and go with an age.</param>
/// <param name="Words">The state's words, the longest first; none: the title bar says them.</param>
/// <param name="Line">The name on a card low enough to be a line (Strong; <paramref name="Name"/> is the plate's Caption).</param>
/// <param name="Barred">A title bar stands over the room.</param>
public readonly record struct StreamSay(double Name, double Mark, double Held, IReadOnlyList<double> Words, double Line = 0, bool Barred = false);

/// <summary>[S-21345] Where everything stands in whole DIPs; an empty box is not drawn.</summary>
/// <param name="Picture">The stream's picture: all of the room, or none in a line.</param>
/// <param name="Plate">The plate at the picture's foot; in a line the words themselves, on no plate.</param>
/// <param name="Named">Whether the camera's name stands on the plate before the state.</param>
/// <param name="Said">Which of the state's words stand on the plate; -1: none.</param>
/// <param name="Glyph">The state's glyph in the middle, where no words fit.</param>
/// <param name="Button">The end of a line, where the state's button leaves its words whole.</param>
public readonly record struct StreamFace(GraphBox Picture, GraphBox Plate, bool Named, int Said, GraphBox Glyph, GraphBox Button = default)
{
    /// <summary>Whether the glyph has a plate behind it: on a picture too small for one it stands alone, the picture almost gone.</summary>
    public bool Plated => Glyph.Width >= FamilyShape.LineButton;
}

/// <summary>[S-21345] The video stream's arrangement: the picture fills what the title bar leaves, and what the bar does not say stands on a plate at its foot. Pure.</summary>
public static class StreamArrangement
{
    /// <summary>A new card, its title bar included: the picture under it is 16:9.</summary>
    public const double NaturalWidth = 300, NaturalHeight = 200;

    /// <summary>The height from which the card has its title bar.</summary>
    public const double BarFrom = 100;

    /// <summary>The width under which a bar would hold two letters of the name over a sliver of a picture: the picture has the card.</summary>
    public const double BarWide = 100;

    /// <summary>The least width of a card whose bar has its button.</summary>
    public const double ButtonFrom = 200;

    /// <summary>[S-21345] Under this height a card without a bar is a line of words: a slit of a picture shows nothing.</summary>
    public const double PictureFrom = 60;

    /// <summary>The least short side of a picture whose glyph has a plate.</summary>
    private const double PlatedFrom = 40;

    /// <summary>[S-21345] The sizing of a stream: a new card's size alone; it takes any other.</summary>
    public static WidgetSizing Sizing(VideoStreamConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(WidgetSizing.Of(NaturalWidth, NaturalHeight - HeadLayout.NaturalBand), config.Head);
    }

    /// <summary>
    /// [S-21345] The parts of a room <paramref name="width"/> by <paramref name="height"/>. Which words stand comes from the width alone, and
    /// the name only beside the longest, so a larger room never says less.
    /// </summary>
    public static StreamFace For(double width, double height, StreamSay say)
    {
        (width, height) = (Math.Max(0, Math.Floor(width)), Math.Max(0, Math.Floor(height)));
        var line = !say.Barred && height < PictureFrom;
        var picture = line ? default : new GraphBox(0, 0, width, height);
        if (say.Words is not { Count: > 0 } words || width <= 0 || height <= 0)
        {
            return new StreamFace(picture, default, false, -1, default);
        }

        var mark = say.Mark > 0 ? say.Mark + FamilySpace.S2 : 0;
        var room = width - (4 * FamilySpace.S2);
        var said = Longest(words, room - mark);
        if (said < 0)
        {
            var least = Math.Min(width, height);
            var side = Math.Min(line || least < PlatedFrom ? FamilyShape.Icon : FamilyShape.LineButton, least);
            return new StreamFace(picture, default, false, -1, new GraphBox(Math.Floor((width - side) / 2), Math.Floor((height - side) / 2), side, side));
        }

        // The line's words keep to the plate's room, so the picture that comes with the height costs none of them.
        var name = line ? say.Line : say.Name;
        var before = name > 0 ? name + FamilySpace.ColumnGap : 0;
        var held = before + mark + Math.Max(say.Held, words[0]);
        var named = said == 0 && name > 0 && held <= room;
        var high = Math.Min(FamilyShape.LineButton, height);
        var off = Math.Clamp(Math.Floor((height - high) / 2), 0, FamilySpace.S2);
        var wide = Math.Min(width - (2 * FamilySpace.S2), Math.Ceiling(mark + words[said] + (named ? before : 0)) + (2 * FamilySpace.S2));
        if (line)
        {
            var button = said == 0 && height >= FamilyShape.LineButton && held + FamilySpace.S2 + FamilyShape.LineButton <= room
                ? new GraphBox(width - FamilySpace.S2 - FamilyShape.LineButton, Math.Floor((height - FamilyShape.LineButton) / 2), FamilyShape.LineButton, FamilyShape.LineButton)
                : default;
            return new StreamFace(picture, new GraphBox(Math.Min(FamilySpace.S1, width - wide), Math.Floor((height - high) / 2), wide, high), named, said, default, button);
        }

        return new StreamFace(picture, new GraphBox(FamilySpace.S2, height - off - high, wide, high), named, said, default);
    }

    /// <summary>[S-21346] Whether a card <paramref name="width"/> wide has the button in its bar: only beside the whole name.</summary>
    public static bool BarHasButton(double width, double name)
        => width >= ButtonFrom && name + HeadLayout.PartGap + FamilyShape.LineButton <= FamilySpace.Within(width);

    /// <summary>
    /// [S-21346] Whether the bar says the state: beside the whole name and the button it holds the mark and the longest words
    /// (<paramref name="held"/>); any other bar leaves them to the plate, which has more room, so nothing in the bar changes the name's type.
    /// </summary>
    public static bool BarSays(double width, double name, double mark, double held)
        => BarHasButton(width, name)
            && name + HeadLayout.PartGap + mark + FamilySpace.S2 + held + FamilySpace.S2 + HeadLayout.PartGap + FamilyShape.LineButton <= FamilySpace.Within(width);

    /// <summary>[S-21346] The first of <paramref name="words"/> (their widths, the longest first) that stands whole in <paramref name="room"/>; -1: none.</summary>
    public static int Longest(IReadOnlyList<double> words, double room)
    {
        ArgumentNullException.ThrowIfNull(words);
        for (var i = 0; i < words.Count; i++)
        {
            if (words[i] <= room)
            {
                return i;
            }
        }

        return -1;
    }
}
