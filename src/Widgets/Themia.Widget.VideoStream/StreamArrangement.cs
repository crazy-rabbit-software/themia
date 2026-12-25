using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;

namespace Themia.Widget.VideoStream;

/// <summary>
/// [S-21345] [S-21346] The video stream's sizes and what its title bar has room for. The picture is all the rest: framed under the bar, the whole card
/// without one (<see cref="Themia.Sdk.Bases.Picture.PictureFrame"/>), and nothing stands on it. Pure.
/// </summary>
public static class StreamArrangement
{
    /// <summary>A new card, its title bar included.</summary>
    public const double NaturalWidth = 300, NaturalHeight = 200;

    /// <summary>The height from which the card has its title bar.</summary>
    public const double BarFrom = 100;

    /// <summary>The width under which a bar would hold two letters of the name over a sliver of a picture: the picture has the card.</summary>
    public const double BarWide = 100;

    /// <summary>[S-21345] The sizing of a stream: a new card's size alone; it takes any other.</summary>
    public static WidgetSizing Sizing(VideoStreamConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(WidgetSizing.Of(NaturalWidth, NaturalHeight - HeadLayout.NaturalBand), config.Head);
    }

    /// <summary>[S-21346] Whether a card <paramref name="width"/> wide has the button in its bar: only beside the whole name.</summary>
    public static bool BarHasButton(double width, double name)
        => name + HeadLayout.PartGap + FamilyShape.LineButton <= FamilySpace.Within(width);

    /// <summary>
    /// [S-21346] Whether the bar says the state: beside the whole name and the button it holds the mark and <paramref name="held"/>, the widest its
    /// words become. 0 for the mark alone, which a bar too narrow for the words shows.
    /// </summary>
    public static bool BarSays(double width, double name, double mark, double held)
        => name + HeadLayout.PartGap + mark + (held > 0 ? FamilySpace.S2 + held : 0) + FamilySpace.S2 + FamilyShape.LineButton <= FamilySpace.Within(width);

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
