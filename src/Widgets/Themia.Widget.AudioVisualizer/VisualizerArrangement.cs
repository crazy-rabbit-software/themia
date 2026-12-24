using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>A box on the card, in whole DIPs from its top left corner.</summary>
public readonly record struct VisualizerBox(double X, double Y, double Width, double Height)
{
    public static VisualizerBox None => default;

    public bool Shown => Width > 0 && Height > 0;

    public double Right => X + Width;

    public double Bottom => Y + Height;
}

/// <summary>What stands on the visualizer's card in one box.</summary>
/// <param name="Title">Where the track's name stands, one line; <see cref="VisualizerBox.None"/> for no words at all.</param>
/// <param name="TitleStep">The name's type step.</param>
/// <param name="Artist">Where the artist stands; none in a low box too narrow for both. In a low box it shares the name's line, at its right end.</param>
/// <param name="ArtistStep">The artist's type step.</param>
/// <param name="Album">Whether the album follows the artist, the two one text that may end in an ellipsis.</param>
/// <param name="Graph">The graph's box.</param>
/// <param name="Marks">How many bands, bars or spokes it draws.</param>
/// <param name="Gap">The room between two bars; 0 for the wave and the ring.</param>
public readonly record struct VisualizerFace(
    VisualizerBox Title,
    TypeStep TitleStep,
    VisualizerBox Artist,
    TypeStep ArtistStep,
    bool Album,
    VisualizerBox Graph,
    int Marks,
    double Gap)
{
    /// <summary>The name and the artist share one line.</summary>
    public bool OneLine => Artist.Shown && Artist.Y == Title.Y;
}

/// <summary>What a silent visualizer says in one box.</summary>
public enum VisualizerQuiet
{
    /// <summary>A short line in the middle: no room for a word.</summary>
    Line,

    /// <summary>"Quiet", in the middle.</summary>
    Word,

    /// <summary>"Nothing playing", where the track's name stood.</summary>
    Sentence,
}

/// <summary>
/// [S-21333]..[S-21335] Where the visualizer's words and its graph stand in a box, and at which step: the design's ladder as one pure
/// rule, for every style. No WinUI type and no measured text: the view draws what this says.
/// </summary>
public static class VisualizerArrangement
{
    /// <summary>The least box words stand in; under it the graph has the whole card.</summary>
    public const double WordsWidth = 100, WordsHeight = 60;

    /// <summary>From this height the artist stands under the name; in a lower box at the end of its line.</summary>
    public const double BlockHeight = 100;

    /// <summary>From this width the name is Strong; a narrower card keeps it in Caption, so more of it is read.</summary>
    public const double StrongWidth = 140;

    /// <summary>From this width a low box has the artist at its line's end: the name keeps what it had without it (<see cref="LineName"/>).</summary>
    public const double LineWidth = 300;

    /// <summary>The least the name keeps of a line it shares: its room in the widest card that shows it alone.</summary>
    private const double LineName = 176;

    /// <summary>From this width a ring stands beside its words.</summary>
    public const double PairWidth = 200;

    /// <summary>From this width the album follows the artist.</summary>
    public const double AlbumWidth = 300;

    /// <summary>From this box the name is on Title and the artist on Body.</summary>
    public const double LargeWidth = 400, LargeHeight = 200;

    /// <summary>Beside a ring the words have the whole height, so they are large in a lower card already.</summary>
    public const double LargeBesideHeight = 160;

    /// <summary>What a ring beside its words leaves them at the least.</summary>
    public const double BesideWords = 104, LargeBesideWords = 200;

    /// <summary>The least height a graph under words is worth; with less the words go.</summary>
    private const double LeastGraph = FamilySpace.S4;

    /// <summary>[S-21331] A new card's size: the wave and the bars a wide card, the ring a square one.</summary>
    public static WidgetSizing Sizing(AudioVisualizerConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.Style == AudioVisualizerStyle.Ring ? WidgetSizing.Of(200, 200) : WidgetSizing.Of(300, 130);
    }

    /// <summary>The inset at both sides: the family's, less in a small card.</summary>
    public static double Inset(double width, double height)
        => width < 30 ? FamilySpace.LeastInset
            : width < 50 || (width <= 100 && height < 30) ? FamilySpace.S1
            : width < 100 ? FamilySpace.S2
            : FamilySpace.Inset;

    /// <summary>The face of a card <paramref name="width"/> by <paramref name="height"/>; <paramref name="words"/> false for the graph alone.</summary>
    public static VisualizerFace For(AudioVisualizerStyle style, double width, double height, bool words)
    {
        width = Whole(width);
        height = Whole(height);
        if (words && style == AudioVisualizerStyle.Ring && height >= 30 && width >= Math.Max(PairWidth, 2 * height) && Beside(width, height) is { } beside)
        {
            return beside;
        }

        if (words && width >= WordsWidth && height >= WordsHeight && Under(style, width, height) is { } under)
        {
            return under;
        }

        return Graph(style, width, height, top: 0, default);
    }

    /// <summary>The words over the graph; null where the text is set so large that it leaves the graph no room.</summary>
    private static VisualizerFace? Under(AudioVisualizerStyle style, double width, double height)
    {
        var room = width - (2 * FamilySpace.Inset);
        var large = width >= LargeWidth && height >= LargeHeight;
        var title = large ? FamilyType.Title : width < StrongWidth ? FamilyType.Caption : FamilyType.BodyStrong;
        var artist = large ? FamilyType.Body : FamilyType.Caption;
        var line = Line(title);
        VisualizerFace face;
        double top;
        if (height < BlockHeight)
        {
            var by = Math.Floor(Math.Min(room / 2, room - LineName - FamilySpace.ColumnGap));
            var at = new VisualizerBox(FamilySpace.Inset, FamilySpace.S1, room, Math.Max(line, Line(FamilyType.Body)));
            face = new VisualizerFace(at, title, width >= LineWidth ? new VisualizerBox(at.Right - by, at.Y, by, at.Height) : VisualizerBox.None, artist, false, default, 0, 0);
            top = at.Bottom + FamilySpace.S2;
        }
        else
        {
            var y = width < StrongWidth ? FamilySpace.S2 : FamilySpace.Inset;
            var name = new VisualizerBox(FamilySpace.Inset, y, room, line);
            var by = new VisualizerBox(FamilySpace.Inset, name.Bottom, room, Line(artist));
            face = new VisualizerFace(name, title, by, artist, width >= AlbumWidth, default, 0, 0);
            top = by.Bottom + FamilySpace.S2;
        }

        var whole = Graph(style, width, height, top, face);
        return whole.Graph.Height >= LeastGraph ? whole : null;
    }

    /// <summary>[S-21335] The ring at the left, its words beside it in the card's middle; null where they would not stand.</summary>
    private static VisualizerFace? Beside(double width, double height)
    {
        var gap = height < BlockHeight || width < 260 ? FamilySpace.S3 : FamilySpace.S6;
        var large = width >= LargeWidth && height >= LargeBesideHeight;
        var margin = height < WordsHeight ? FamilySpace.S2 : height < BlockHeight ? FamilySpace.S4 : FamilySpace.S6;
        var side = Math.Min(height - margin, width - (2 * FamilySpace.Inset) - gap - (large ? LargeBesideWords : BesideWords));
        var title = large ? FamilyType.Title : FamilyType.BodyStrong;
        var artist = large ? FamilyType.Body : FamilyType.Caption;
        var both = height >= WordsHeight;
        var block = Line(title) + (both ? Line(artist) : 0);
        if (block > height)
        {
            return null;
        }

        var x = FamilySpace.Inset + side + gap;
        var y = Math.Floor((height - block) / 2);
        var room = width - FamilySpace.Inset - x;
        return new VisualizerFace(
            new VisualizerBox(x, y, room, Line(title)),
            title,
            both ? new VisualizerBox(x, y + Line(title), room, Line(artist)) : VisualizerBox.None,
            artist,
            Album: height >= BlockHeight && width >= AlbumWidth,
            new VisualizerBox(FamilySpace.Inset, Math.Floor((height - side) / 2), side, side),
            Spokes(side),
            0);
    }

    /// <summary>[S-21334] The graph from <paramref name="top"/> (0: no words over it) to the foot its style keeps.</summary>
    private static VisualizerFace Graph(AudioVisualizerStyle style, double width, double height, double top, VisualizerFace words)
    {
        switch (style)
        {
            case AudioVisualizerStyle.Ring:
                return Ring(width, height, top, words);

            case AudioVisualizerStyle.Bars:
            {
                var inset = Inset(width, height);
                var foot = height < 30 ? FamilySpace.LeastInset : height < 60 ? FamilySpace.S1 : height < 100 ? FamilySpace.S2 : FamilySpace.Inset;
                var from = top > 0 ? top : foot;
                var run = Math.Max(0, width - (2 * inset));
                var (gap, step) = width < 50 ? (FamilySpace.LeastInset, 6.0) : (FamilySpace.S1, 12.0);
                var bars = Math.Clamp((int)Math.Floor((run + FamilySpace.S1) / step), 3, Spectrum.Bands);
                return words with { Graph = new VisualizerBox(inset, from, run, Math.Max(0, height - from - foot)), Marks = bars, Gap = gap };
            }

            default:
            {
                var from = top > 0 ? top : height >= 60 ? FamilySpace.S2 : FamilySpace.LeastInset;
                return words with
                {
                    Graph = new VisualizerBox(0, from, width, Math.Max(0, height - from)),
                    Marks = Math.Clamp((int)Math.Round(width / 8), 5, Spectrum.Bands),
                    Gap = 0,
                };
            }
        }
    }

    private static VisualizerFace Ring(double width, double height, double top, VisualizerFace words)
    {
        double side;
        double y;
        if (top > 0)
        {
            var room = height - top - FamilySpace.Inset;
            side = Math.Max(0, Math.Min(width - (2 * FamilySpace.Inset), room));
            y = top + Math.Floor((room - side) / 2);
        }
        else
        {
            var least = Math.Min(width, height);
            var margin = least >= 100 ? FamilySpace.Inset : least >= 40 ? FamilySpace.S1 + FamilySpace.LeastInset : FamilySpace.LeastInset;
            side = Math.Max(0, least - (2 * margin));
            y = Math.Floor((height - side) / 2);
        }

        return words with { Graph = new VisualizerBox(Math.Floor((width - side) / 2), y, side, side), Marks = Spokes(side), Gap = 0 };
    }

    /// <summary>[S-21335] The spokes round a ring <paramref name="side"/> across, an even number: fewer in a small one, so each still reads.</summary>
    public static int Spokes(double side) => side < 30 ? 12 : side < 80 ? 24 : 48;

    /// <summary>[S-21338] What silence says in a card <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static VisualizerQuiet Quiet(double width, double height)
        => width < 40 || (width < WordsWidth && height >= BlockHeight) ? VisualizerQuiet.Line
            : width < WordsWidth ? VisualizerQuiet.Word
            : VisualizerQuiet.Sentence;

    /// <summary>[S-21338] The top of "Nothing playing": the name's place, the middle in a card under 60 high.</summary>
    public static double QuietTop(double height)
        => height < WordsHeight ? Math.Floor((height - Line(FamilyType.Caption)) / 2) : height < BlockHeight ? FamilySpace.S2 : FamilySpace.Inset;

    private static double Line(TypeStep step) => Math.Ceiling(step.LineHeight);

    private static double Whole(double length) => double.IsFinite(length) ? Math.Max(0, Math.Floor(length)) : 0;
}
