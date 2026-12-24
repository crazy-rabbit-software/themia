using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.VideoStream;

/// <summary>[S-21345] What the plate over the picture is to say, as widths.</summary>
/// <param name="Strong">The camera's name at 14 strong; 0: something else says it, or the user hid it.</param>
/// <param name="Small">The name at 12 strong, where the larger does not fit.</param>
/// <param name="Mark">The state's mark.</param>
/// <param name="Least">The room every state's shortest words are held (<see cref="StreamWords.Least"/>): the name is there in all of them or in none.</param>
/// <param name="Held">The room this state's longest words are held (<see cref="StreamWords.Held"/>), so nothing moves as an age grows.</param>
/// <param name="Words">The state's words, the longest first; none: the title bar says them.</param>
/// <param name="Barred">A title bar stands over the room.</param>
/// <param name="Ends">The words may end in a button; false: the title bar has it.</param>
/// <param name="Asks">The state has something to do about it: Resume or Retry.</param>
public readonly record struct StreamSay(double Strong, double Small, double Mark, double Least, double Held, IReadOnlyList<double> Words, bool Barred = false, bool Ends = true, bool Asks = false);

/// <summary>[S-21345] Where everything stands in whole DIPs; an empty box is not drawn.</summary>
/// <param name="Picture">The stream's picture: all of the room, or none in a line.</param>
/// <param name="Plate">The plate at the picture's foot; in a line the words themselves, on no plate.</param>
/// <param name="Named">Whether the camera's name stands before the state.</param>
/// <param name="Large">Whether that name is 14 strong, not 12.</param>
/// <param name="Said">Which of the state's words stand on the plate; -1: none.</param>
/// <param name="Glyph">The state's glyph in the middle, where no words fit.</param>
/// <param name="Button">The state's button, in sight: the end of the plate or of a line.</param>
public readonly record struct StreamFace(GraphBox Picture, GraphBox Plate, bool Named, int Said, GraphBox Glyph, GraphBox Button = default, bool Large = false)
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

    /// <summary>What a button at the end of the words takes of their room: a small gap and itself, less the inset it stands on.</summary>
    private const double ButtonRoom = FamilySpace.S1 + FamilyShape.LineButton - FamilySpace.S2;

    /// <summary>The least short side of a picture whose glyph has a plate.</summary>
    private const double PlatedFrom = 40;

    /// <summary>[S-21345] The sizing of a stream: a new card's size alone; it takes any other.</summary>
    public static WidgetSizing Sizing(VideoStreamConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(WidgetSizing.Of(NaturalWidth, NaturalHeight - HeadLayout.NaturalBand), config.Head);
    }

    /// <summary>
    /// [S-21345] The parts of a room <paramref name="width"/> by <paramref name="height"/>. What stands comes from the width alone, in one order:
    /// the shortest words of any state, the button, the name at 12, the name at 14, the longer words. Each has its room in every state, so no
    /// state takes the name away and a larger room never says less: longer words wait for the name that would take them away again.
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

        // A glyph's room for every mark, so the name does not come and go with the state.
        var mark = FamilyShape.Icon + FamilySpace.S2;
        var least = Math.Min(say.Least, Math.Max(0, width - (4 * FamilySpace.S2) - mark));
        var ends = say.Ends && width - (4 * FamilySpace.S2) - mark - say.Least >= ButtonRoom;
        var room = width - (4 * FamilySpace.S2) - mark - (ends ? ButtonRoom : 0);
        var (strong, small) = (say.Strong + FamilySpace.ColumnGap, say.Small + FamilySpace.S2);
        var large = say.Strong > 0 && (ends || !say.Ends) && room - strong >= say.Least;
        var named = large || (say.Small > 0 && (ends || !say.Ends) && room - small >= say.Least);
        var free = large ? room - strong : say.Strong > 0 || (say.Ends && !ends) ? least : room;
        var said = Longest([Math.Max(say.Held, words[0]), .. words.Skip(1)], free);
        if (said < 0)
        {
            var shorter = Math.Min(width, height);
            var side = Math.Min(line || shorter < PlatedFrom ? FamilyShape.Icon : FamilyShape.LineButton, shorter);
            return new StreamFace(picture, default, false, -1, new GraphBox(Math.Floor((width - side) / 2), Math.Floor((height - side) / 2), side, side));
        }

        var asks = say.Asks && ends && height >= FamilyShape.LineButton;
        var high = Math.Min(FamilyShape.LineButton, height);
        var off = Math.Clamp(Math.Floor((height - high) / 2), 0, FamilySpace.S2);
        var length = Math.Ceiling((large ? strong : named ? small : 0) + say.Mark + FamilySpace.S2 + words[said]) + (2 * FamilySpace.S2);
        if (line)
        {
            var middle = Math.Floor((height - high) / 2);
            var end = asks ? new GraphBox(width - FamilySpace.S2 - FamilyShape.LineButton, middle, FamilyShape.LineButton, FamilyShape.LineButton) : default;
            return new StreamFace(picture, new GraphBox(Math.Min(FamilySpace.S1, width - length), middle, length, high), named, said, default, end, large);
        }

        var wide = length + (asks ? ButtonRoom : 0);
        var top = height - off - high;
        var button = asks ? new GraphBox(FamilySpace.S2 + wide - FamilyShape.LineButton, top, FamilyShape.LineButton, FamilyShape.LineButton) : default;
        return new StreamFace(picture, new GraphBox(FamilySpace.S2, top, wide, high), named, said, default, button, large);
    }

    /// <summary>
    /// [S-21345] Which of the state's <paramref name="buttons"/> stand over the picture under the pointer: never one that is in sight already
    /// (<paramref name="barred"/>, in the title bar; <paramref name="face"/>'s own), and none where they would stand on the plate's own button,
    /// which is not to move from under the pointer that goes to it. <paramref name="main"/>: the state's button.
    /// </summary>
    public static IReadOnlyList<StreamButton> Over(StreamFace face, IReadOnlyList<StreamButton> buttons, StreamButton main, bool barred)
    {
        ArgumentNullException.ThrowIfNull(buttons);
        var ends = face.Button.Width > 0;
        IReadOnlyList<StreamButton> over = barred || ends ? [.. buttons.Where(b => b != main)] : buttons;
        return ends && Meets(face, over.Count) ? [] : over;
    }

    /// <summary>[S-21345] Whether <paramref name="buttons"/> over the picture would stand on the plate at its foot.</summary>
    public static bool Meets(StreamFace face, int buttons)
        => face.Plate.Width > 0
            && face.Plate.X + face.Plate.Width + FamilySpace.S1 > face.Picture.Width - PicturePlates.Off(face.Picture.Width)
                - (PicturePlates.Holds(face.Picture.Width, face.Picture.Height, buttons) * FamilyShape.LineButton);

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
