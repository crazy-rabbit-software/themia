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
/// <param name="Artist">Where the artist stands; none in a low box too narrow for both. In a low box it shares the name's line and follows it.</param>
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

/// <summary>[S-21333] How wide the track's words are on the larger steps: a step is taken where it stands whole.</summary>
/// <param name="Strong">The name on Strong.</param>
/// <param name="Title">The name on Title.</param>
/// <param name="Artist">The artist, without the album, on Body.</param>
public readonly record struct VisualizerNames(double Strong, double Title, double Artist);

/// <summary>
/// [S-21333]..[S-21335] Where the visualizer's words and its graph stand in a box, and at which step: the design's ladder as one pure
/// rule, for every style. No WinUI type and no measured text: the view draws what this says.
/// </summary>
public static class VisualizerArrangement
{
    /// <summary>The least box words stand in over the graph.</summary>
    public const double WordsWidth = 100, WordsHeight = 60;

    /// <summary>[S-21335] The least height words stand in over a ring: with less the ring would be smaller than in a lower card.</summary>
    public const double RingWordsHeight = 150;

    /// <summary>The least box in which a card too low for words over its graph has the name beside it; one rule for every style.</summary>
    public const double PairWidth = 220, PairHeight = 20;

    /// <summary>From this height the artist stands under the name; in a lower box after it.</summary>
    public const double BlockHeight = 100;

    /// <summary>From this width the name is Strong where it stands whole on it; a narrower card keeps it in Caption, so more of it is read.</summary>
    public const double StrongWidth = 140;

    /// <summary>[S-21333] The title a step is held for, as Music's: a name up to this long never changes the step a card has.</summary>
    private const double HeldLetters = 32;

    /// <summary>From this width a low box has the artist after the name, in the room the name leaves (<see cref="Joins"/>).</summary>
    public const double LineWidth = 300;

    /// <summary>[S-21333] The letters of an artist worth a place after the name: fewer say nobody.</summary>
    public const int ArtistLetters = 8;

    /// <summary>From this width the album follows the artist.</summary>
    public const double AlbumWidth = 300;

    /// <summary>From this box the name is on Title and the artist on Body; over a ring from <see cref="LargeRingHeight"/>.</summary>
    public const double LargeWidth = 400, LargeHeight = 200, LargeRingHeight = 300;

    /// <summary>What a graph beside the name leaves it at the least.</summary>
    public const double BesideWords = 104;

    /// <summary>The largest ring in a card too low for words over it.</summary>
    public const double LowRing = 80;

    /// <summary>The least height a graph under words is worth; with less the words go.</summary>
    private const double LeastGraph = FamilySpace.S4, LeastRing = 32;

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
    public static VisualizerFace For(AudioVisualizerStyle style, double width, double height, bool words, VisualizerNames names = default)
    {
        width = Whole(width);
        height = Whole(height);
        if (words && style == AudioVisualizerStyle.Ring && Wide(width, height, names) is { } wide)
        {
            return wide;
        }

        var over = style == AudioVisualizerStyle.Ring ? RingWordsHeight : WordsHeight;
        if (words && width >= WordsWidth && height >= over && Under(style, width, height, names) is { } under)
        {
            return under;
        }

        if (words && width >= PairWidth && height >= PairHeight && Beside(style, width, height, names) is { } beside)
        {
            return beside;
        }

        return Graph(style, width, height, top: 0, default);
    }

    /// <summary>The words over the graph; null where the text is set so large that it leaves the graph no room.</summary>
    private static VisualizerFace? Under(AudioVisualizerStyle style, double width, double height, VisualizerNames names)
    {
        var room = width - (2 * FamilySpace.Inset);
        var large = width >= LargeWidth && height >= (style == AudioVisualizerStyle.Ring ? LargeRingHeight : LargeHeight)
            && Math.Max(names.Title, FamilyType.EstimateWidth(FamilyType.Title, HeldLetters)) <= room && names.Artist <= room;
        var strong = width >= StrongWidth && StrongIn(room, names);
        var title = large ? FamilyType.Title : strong ? FamilyType.BodyStrong : FamilyType.Caption;
        var artist = large ? FamilyType.Body : FamilyType.Caption;
        var line = Line(title);
        VisualizerFace face;
        double top;
        if (height < BlockHeight)
        {
            var at = new VisualizerBox(FamilySpace.Inset, FamilySpace.S1, room, Math.Max(line, Line(FamilyType.Body)));
            face = new VisualizerFace(at, title, width >= LineWidth ? at : VisualizerBox.None, artist, false, default, 0, 0);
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
        return whole.Graph.Height >= (style == AudioVisualizerStyle.Ring ? LeastRing : LeastGraph) ? whole : null;
    }

    /// <summary>
    /// [S-21333] [S-21335] A card too low for words over its graph: the graph at the start, the name beside it in the card's middle. The words' room
    /// comes from the width alone, so a higher card, whose ring is larger, never cuts a name a lower one showed whole. Null where no line stands.
    /// </summary>
    private static VisualizerFace? Beside(AudioVisualizerStyle style, double width, double height, VisualizerNames names)
    {
        // Half the card each beside a graph, the name never under its least; beside a ring what the largest low one leaves.
        var gap = Math.Clamp(width - 248, FamilySpace.S3, FamilySpace.S6);
        var room = style == AudioVisualizerStyle.Ring ? width - (2 * FamilySpace.Inset) - LowRing - gap : Math.Max(BesideWords, Math.Floor(width / 2) - FamilySpace.S6);
        var (title, artist) = (StrongIn(room, names) ? FamilyType.BodyStrong : FamilyType.Caption, FamilyType.Caption);
        var both = height >= WordsHeight;
        var block = Line(title) + (both ? Line(artist) : 0);
        if (block > height)
        {
            return null;
        }

        double x;
        VisualizerFace face;
        if (style == AudioVisualizerStyle.Ring)
        {
            var side = Alone(height, capped: true);
            x = FamilySpace.Inset + side + (height < BlockHeight ? FamilySpace.S3 : gap);
            face = new VisualizerFace { Graph = new VisualizerBox(FamilySpace.Inset, Math.Floor((height - side) / 2), side, side), Marks = Spokes(side) };
        }
        else
        {
            x = width - FamilySpace.Inset - room;
            face = Plot(style, width, height, top: 0, x - FamilySpace.S3, default);
        }

        var y = Math.Floor((height - block) / 2);
        return face with
        {
            Title = new VisualizerBox(x, y, room, Line(title)),
            TitleStep = title,
            Artist = both ? new VisualizerBox(x, y + Line(title), room, Line(artist)) : VisualizerBox.None,
            ArtistStep = artist,
            Album = height >= BlockHeight && width >= AlbumWidth,
        };
    }

    /// <summary>
    /// [S-21335] A ring in a card more than twice as wide as high: at the start, as large as the height leaves, its words beside it, so the width is
    /// not bare on both sides of it. Never larger than the ring of the height where the words go over it, and the words' room comes from the
    /// width alone. Null where a name of the held length, or this one, does not stand whole beside it, or would stand smaller than over it.
    /// </summary>
    private static VisualizerFace? Wide(double width, double height, VisualizerNames names)
    {
        if (width <= 2 * height || height < WordsHeight)
        {
            return null;
        }

        // Where the large words do not stand beside it, the words go over it from the height they are large on: its last ring is that one's.
        var largest = RingUnder(width, Math.Ceiling(width / 2));
        double Room() => width - (2 * FamilySpace.Inset) - largest - FamilySpace.S6;
        bool Holds(TypeStep step, double name) => Math.Max(name, FamilyType.EstimateWidth(step, HeldLetters)) <= Room();
        var large = width >= 2 * LargeRingHeight && Holds(FamilyType.Title, names.Title) && names.Artist <= Room();
        largest = large ? largest : Math.Min(largest, RingUnder(width, LargeRingHeight - 1));
        large &= height >= LargeHeight;
        var (side, room) = (Math.Min(height - (2 * FamilySpace.Inset), largest), Room());
        if (side < Alone(height, capped: true) || !(large || Holds(FamilyType.BodyStrong, names.Strong)) || (height >= LargeRingHeight && !large))
        {
            return null;
        }

        var (title, artist) = large ? (FamilyType.Title, FamilyType.Body) : (FamilyType.BodyStrong, FamilyType.Caption);
        var x = FamilySpace.Inset + side + FamilySpace.S6;
        var y = Math.Floor((height - Line(title) - Line(artist)) / 2);
        return new VisualizerFace(
            new VisualizerBox(x, y, room, Line(title)),
            title,
            new VisualizerBox(x, y + Line(title), room, Line(artist)),
            artist,
            Album: height >= BlockHeight && width >= AlbumWidth,
            new VisualizerBox(FamilySpace.Inset, Math.Floor((height - side) / 2), side, side),
            Spokes(side),
            0);
    }

    /// <summary>[S-21333] Whether the artist joins the name on its line, in the <paramref name="left"/> it leaves: whole, or at least its first letters and the ellipsis.</summary>
    public static bool Joins(double left, double whole, double letters) => whole > 0 && left >= Math.Min(whole, letters);

    /// <summary>[S-21334] The graph from <paramref name="top"/> (0: no words over it) to the foot its style keeps.</summary>
    private static VisualizerFace Graph(AudioVisualizerStyle style, double width, double height, double top, VisualizerFace words)
        => style == AudioVisualizerStyle.Ring
            ? Ring(width, height, top, words)
            : Plot(style, width, height, top, style == AudioVisualizerStyle.Bars ? width - Inset(width, height) : width, words);

    /// <summary>[S-21334] A wave or bars in a card, from its start to <paramref name="end"/>. How many marks comes from the card's width alone.</summary>
    private static VisualizerFace Plot(AudioVisualizerStyle style, double width, double height, double top, double end, VisualizerFace words)
    {
        if (style == AudioVisualizerStyle.Bars)
        {
            var inset = Inset(width, height);
            var foot = height < 30 ? FamilySpace.LeastInset : height < 60 ? FamilySpace.S1 : height < 100 ? FamilySpace.S2 : FamilySpace.Inset;
            var from = top > 0 ? top : foot;
            var run = Math.Max(0, end - inset);
            var bars = Bars(width);
            return words with
            {
                Graph = new VisualizerBox(inset, from, run, Math.Max(0, height - from - foot)),
                Marks = bars,
                Gap = run / bars < 10 ? FamilySpace.LeastInset : FamilySpace.S1,
            };
        }

        var under = top > 0 ? top : height >= 60 ? FamilySpace.S2 : FamilySpace.LeastInset;
        return words with
        {
            Graph = new VisualizerBox(0, under, end, Math.Max(0, height - under)),
            Marks = Math.Clamp((int)Math.Round(width / 8), 5, Spectrum.Bands),
            Gap = 0,
        };
    }

    /// <summary>[S-21334] One bar every 12, never fewer than the six a card 36 wide has at half that.</summary>
    private static int Bars(double width)
        => Math.Clamp(Math.Max(Math.Min(6, (int)Math.Floor(width / 6)), (int)Math.Floor((width - 20) / 12)), 3, Spectrum.Bands);

    private static VisualizerFace Ring(double width, double height, double top, VisualizerFace words)
    {
        double side;
        double y;
        if (top > 0)
        {
            // [S-21335] One gap under its words, the bare room at the foot.
            side = RingUnder(width, height);
            y = top;
        }
        else
        {
            side = Alone(Math.Min(width, height), capped: width < PairWidth && height < RingWordsHeight);
            y = Math.Floor((height - side) / 2);
        }

        return words with { Graph = new VisualizerBox(Math.Floor((width - side) / 2), y, side, side), Marks = Spokes(side), Gap = 0 };
    }

    /// <summary>
    /// [S-21335] The ring under its words. A height on which the wider card's words are large gives it the same in every card, so it never
    /// shrinks where they grow.
    /// </summary>
    private static double RingUnder(double width, double height)
    {
        var over = FamilySpace.Inset + FamilySpace.S2 + FamilySpace.Inset;
        var strong = over + Line(FamilyType.BodyStrong) + Line(FamilyType.Caption);
        var large = over + Line(FamilyType.Title) + Line(FamilyType.Body);
        var room = height >= LargeRingHeight ? height - large : Math.Min(height - strong, LargeRingHeight - large);
        return Math.Max(0, Math.Min(width - (2 * FamilySpace.Inset), room));
    }

    /// <summary>
    /// [S-21335] The ring in a card whose shorter side is <paramref name="least"/>, with no words over it: as large as its inset leaves,
    /// each step of the inset waited out, so a larger card never has a smaller one.
    /// </summary>
    private static double Alone(double least, bool capped)
        => least < 30 ? Math.Max(0, Math.Min(least - FamilySpace.S1, 22))
            : least < 44 ? Math.Min(least - FamilySpace.S2, 32)
            : least < 100 ? Math.Min(least - FamilySpace.S3, 76)
            : capped ? Math.Min(least - FamilySpace.S6, LowRing) : least - FamilySpace.S6;

    /// <summary>[S-21335] The spokes round a ring <paramref name="side"/> across, an even number: fewer in a small one, so each still reads.</summary>
    public static int Spokes(double side) => side < 30 ? 12 : side < 120 ? 24 : 48;

    /// <summary>[S-21333] Whether the name takes Strong in <paramref name="room"/>: it stands whole there, or the length a step is held for would.</summary>
    private static bool StrongIn(double room, VisualizerNames names)
        => names.Strong <= room || FamilyType.EstimateWidth(FamilyType.BodyStrong, HeldLetters) <= room;

    private static double Line(TypeStep step) => Math.Ceiling(step.LineHeight);

    private static double Whole(double length) => double.IsFinite(length) ? Math.Max(0, Math.Floor(length)) : 0;
}
