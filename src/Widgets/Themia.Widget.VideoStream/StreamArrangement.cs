using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.VideoStream;

/// <summary>[S-21345] What the stream's own part of the card is: all of it, what a title bar leaves, or a picture with no words beside it.</summary>
public enum StreamRoom
{
    /// <summary>The whole card, too low for a title bar: the camera's name and state stand beside the picture where they fit.</summary>
    Card,

    /// <summary>What the title bar leaves: it says the name and the state.</summary>
    UnderBar,

    /// <summary>The user hid the title bar, or the card is too narrow for one.</summary>
    Bare,
}

/// <summary>[S-21345] Where everything stands in whole DIPs; an empty box is not drawn.</summary>
/// <param name="Picture">The stream's picture.</param>
/// <param name="Name">The camera's name; on one line with the state, both share this box (<see cref="StreamArrangement.Split"/>).</param>
/// <param name="State">The mark and the state's words on a line of their own.</param>
/// <param name="Said">The state alone, in the middle: a card too small for the name.</param>
/// <param name="Button">The one button of a row.</param>
/// <param name="Facts">The rows of facts beside or under a picture that stands whole.</param>
/// <param name="Sentence">Why there is no picture, in its place.</param>
/// <param name="Glyph">The state's glyph over the picture, where nothing else says the state.</param>
public readonly record struct StreamFace(
    GraphBox Picture,
    GraphBox Name = default,
    GraphBox State = default,
    GraphBox Said = default,
    GraphBox Button = default,
    GraphBox Facts = default,
    GraphBox Sentence = default,
    GraphBox Glyph = default)
{
    /// <summary>Whether the glyph has a plate behind it: on a picture too small for one it stands alone, the picture almost gone.</summary>
    public bool Plated => Glyph.Width >= FamilyShape.LineButton;
}

/// <summary>[S-21345] One line shared by the name and the state: which of the state's words stand (-1: none, the mark alone).</summary>
public readonly record struct StreamLine(GraphBox Name, GraphBox Mark, GraphBox Words, int Said);

/// <summary>[S-21345] The video stream's arrangement: the picture first, the words where the card leaves them room. Pure.</summary>
public static class StreamArrangement
{
    /// <summary>A new card, its title bar included: the picture under it is 16:9.</summary>
    public const double NaturalWidth = 300, NaturalHeight = 200;

    /// <summary>The height from which the card has its title bar.</summary>
    public const double BarFrom = 100;

    /// <summary>The width under which a bar would hold two letters of the name over a sliver of a picture: the picture has the card.</summary>
    public const double BarWide = 100;

    /// <summary>The bar's widths from which it says the state in words, and has its button.</summary>
    public const double WordsFrom = 150, ButtonFrom = 200;

    /// <summary>The shape of a picture not seen yet.</summary>
    public const double Usual = 16.0 / 9;

    /// <summary>The least room beside a picture for the name, and in a strip for the state alone.</summary>
    private const double NameRoom = 80, SaidRoom = 40;

    /// <summary>The least width of a card from 60 high with the name beside its picture.</summary>
    private const double RowFrom = 170;

    /// <summary>The least width of a card from 60 high with the button after the name.</summary>
    private const double RowButtonFrom = 240;

    /// <summary>The widest and the narrowest room of the facts beside a picture.</summary>
    private const double FactsMost = 300, FactsLeast = 160;

    /// <summary>[S-21345] The sizing of a stream: a new card's size alone; it takes any other.</summary>
    public static WidgetSizing Sizing(VideoStreamConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(WidgetSizing.Of(NaturalWidth, NaturalHeight - HeadLayout.NaturalBand), config.Head);
    }

    /// <summary>[S-21345] The parts of a room <paramref name="width"/> by <paramref name="height"/> for a picture <paramref name="aspect"/> wide over high; with none (<paramref name="picture"/>) a row's words have its room.</summary>
    public static StreamFace For(double width, double height, StreamRoom room, double aspect, StreamFit fit, bool picture = true)
    {
        (width, height) = (Math.Max(0, Math.Floor(width)), Math.Max(0, Math.Floor(height)));
        aspect = double.IsFinite(aspect) && aspect > 0 ? Math.Clamp(aspect, 0.4, 2.5) : Usual;
        return room switch
        {
            StreamRoom.UnderBar => Under(width, height, aspect, fit),
            StreamRoom.Card when height < BarFrom && Row(width, height, picture ? aspect : 0) is { } row => row,
            _ => Bare(width, height),
        };
    }

    private static StreamFace Bare(double width, double height)
    {
        var side = Math.Min(width, height) < SaidRoom ? FamilyShape.Icon : FamilyShape.LineButton;
        side = Math.Min(side, Math.Min(width, height));
        return new StreamFace(new GraphBox(0, 0, width, height))
        {
            Glyph = Middle(width, height, side, side),
            Sentence = width >= 200 && height >= 130 ? Inside(width, height) : default,
        };
    }

    /// <summary>
    /// The picture at the start, whole where that leaves the words their room and cropped to it where not, so a higher card never loses
    /// the name; null where there is no room for both.
    /// </summary>
    private static StreamFace? Row(double width, double height, double aspect)
    {
        var across = Math.Round(height * aspect);
        var rest = width - across;
        var picture = new GraphBox(0, 0, across, height);
        var body = Math.Ceiling(FamilyType.BodyStrong.LineHeight);
        var small = Math.Ceiling(FamilyType.Caption.LineHeight);
        if (height < 2 * CardsRow && width < ButtonFrom)
        {
            return rest >= SaidRoom ? new StreamFace(picture) { Said = new GraphBox(across, 0, rest, height) } : null;
        }

        if (width < RowFrom)
        {
            return null;
        }

        var least = width >= RowButtonFrom ? NameRoom + (2 * FamilySpace.Inset) + FamilyShape.LineButton : NameRoom;
        if (rest < least)
        {
            across = width - least;
            picture = picture with { Width = across };
        }

        var left = across + FamilySpace.Inset;
        var line = width - left - FamilySpace.Inset;
        if (height < 2 * CardsRow || height < body + small)
        {
            return new StreamFace(picture) { Name = Centred(left, line, height, Math.Min(body, height)) };
        }

        var button = width >= RowButtonFrom
            ? new GraphBox(width - FamilySpace.Inset + HeadLayout.ButtonOverhang - FamilyShape.LineButton, Math.Floor((height - FamilyShape.LineButton) / 2), FamilyShape.LineButton, FamilyShape.LineButton)
            : default;
        var words = button.Width > 0 ? button.X - left - FamilySpace.S2 : line;
        var top = Math.Floor((height - body - small) / 2);
        return new StreamFace(picture)
        {
            Name = new GraphBox(left, top, words, body),
            State = new GraphBox(left, top + body, words, small),
            Button = button,
        };
    }

    /// <summary>A list's row, the least height with a line of body text.</summary>
    private const double CardsRow = 30;

    /// <summary>
    /// Under the bar the picture fills the room while at least half of it is seen; else, and where the user wants it whole, it stands whole
    /// at the start with the facts beside or under it.
    /// </summary>
    private static StreamFace Under(double width, double height, double aspect, StreamFit fit)
    {
        var sentence = width >= 200 && height >= 100 ? Inside(width, height) : default;
        var shape = height > 0 ? width / height : aspect;
        var seen = Math.Min(shape / aspect, aspect / shape);
        if (fit == StreamFit.Stretch || (fit == StreamFit.Cover && seen >= 0.5) || width <= 0 || height <= 0)
        {
            return new StreamFace(new GraphBox(0, 0, width, height)) { Sentence = sentence };
        }

        if (shape >= aspect)
        {
            var across = Math.Min(width, Math.Round(height * aspect));
            var beside = width - across;
            return beside >= FactsLeast && height >= CardsRow
                ? new StreamFace(new GraphBox(0, 0, across, height)) { Facts = new GraphBox(across, 0, Math.Min(FactsMost, beside), height), Sentence = sentence }
                : new StreamFace(new GraphBox(Math.Floor(beside / 2), 0, across, height)) { Sentence = sentence };
        }

        var down = Math.Min(height, Math.Round(width / aspect));
        var under = height - down - FamilySpace.S1;
        return under >= CardsRow && width >= FactsLeast
            ? new StreamFace(new GraphBox(0, 0, width, down)) { Facts = new GraphBox(0, down + FamilySpace.S1, Math.Min(FactsMost, width), under), Sentence = sentence }
            : new StreamFace(new GraphBox(0, 0, width, down)) { Sentence = sentence };
    }

    /// <summary>
    /// [S-21345] The name (<paramref name="name"/> wide) at the start of <paramref name="line"/>, the mark and the first of
    /// <paramref name="words"/> (their widths, the longest first) that leaves it whole at the end; none does: the mark alone.
    /// </summary>
    public static StreamLine Split(GraphBox line, double name, double mark, IReadOnlyList<double> words)
    {
        ArgumentNullException.ThrowIfNull(words);
        var said = Longest(words, line.Width - (name > 0 ? name + FamilySpace.ColumnGap : 0) - (mark > 0 ? mark + FamilySpace.S2 : 0));
        var wide = said < 0 ? 0 : words[said];
        var end = line.X + line.Width;
        var texts = new GraphBox(end - wide, line.Y, wide, line.Height);
        var marks = mark > 0 ? new GraphBox(texts.X - (wide > 0 ? FamilySpace.S2 : 0) - mark, line.Y, mark, line.Height) : default;
        var taken = wide + mark + (wide > 0 && mark > 0 ? FamilySpace.S2 : 0);
        return new StreamLine(line with { Width = Math.Max(0, line.Width - (taken > 0 ? taken + FamilySpace.ColumnGap : 0)) }, marks, texts, said);
    }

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

    private static GraphBox Inside(double width, double height)
        => new(FamilySpace.Inset, FamilySpace.Inset, width - (2 * FamilySpace.Inset), height - (2 * FamilySpace.Inset));

    private static GraphBox Middle(double width, double height, double across, double down)
        => new(Math.Floor((width - across) / 2), Math.Floor((height - down) / 2), across, down);

    private static GraphBox Centred(double left, double width, double height, double line)
        => new(left, Math.Floor((height - line) / 2), width, line);
}
