using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Widget.Music;

/// <summary>[S-21081] What stands at a place of Now playing's card.</summary>
public enum MusicSlot
{
    Cover,
    /// <summary>The leading name: the title, or what stands in its place.</summary>
    Title,
    Byline,
    Album,
    Player,
    Elapsed,
    Left,

    /// <summary>The progress as a line that is only read.</summary>
    Line,

    /// <summary>The progress as the slider that seeks (a bar where the session cannot).</summary>
    Slider,
    Previous,
    PlayPause,
    Next,

    /// <summary>What an idle card says, and the hint under it.</summary>
    Say,
    Hint,

    /// <summary>The music note, alone in a box too small for a word.</summary>
    Note,
}

/// <summary>[S-21081] Where a text stands in its box.</summary>
public enum MusicAlign
{
    Start,
    Centre,
    End,
}

/// <summary>[S-21081] One part of the card: its box in the card's DIPs and, for a text, what it says and how.</summary>
public sealed record MusicSpot(MusicSlot Slot, double X, double Y, double Width, double Height)
{
    public string Text { get; init; } = string.Empty;

    public TypeStep? Step { get; init; }

    public ColourRole Role { get; init; } = ColourRole.TextPrimary;

    public MusicAlign Align { get; init; }

    public int Lines { get; init; } = 1;

    /// <summary>A button without its ground: the glyph alone, its box what is pressed.</summary>
    public bool Bare { get; init; }

    /// <summary>A cover that reaches the card's edges and takes its corners there.</summary>
    public bool Edge { get; init; }

    public double Right => X + Width;

    public double Bottom => Y + Height;
}

/// <summary>[S-21081] A card laid out: its parts, and the inset they keep, which a transparent card takes back.</summary>
public sealed record MusicLay(IReadOnlyList<MusicSpot> Spots, double Side, double Top, double Foot)
{
    public MusicSpot? Of(MusicSlot slot) => Spots.FirstOrDefault(s => s.Slot == slot);
}

/// <summary>[S-21081] The width of a text on a type step.</summary>
public delegate double MusicMeasure(string text, TypeStep step);

/// <summary>
/// [S-21080]..[S-21090] Now playing's one arrangement rule: for a style, the parts the user shows, what the track says and a box, which parts
/// stand, where and on which type step. The box chooses among a few forms, each a rung over the one before it; type, buttons and
/// glyphs keep their size at every rung and the cover takes the room. A part switched off closes up. Pure.
/// </summary>
public static class MusicLayout
{
    /// <summary>[S-21080] A new Side card.</summary>
    public const double SideWidth = 300, SideHeight = 60;

    /// <summary>[S-21080] A new Cover card: a square cover, whole, over its band.</summary>
    public const double CoverWidth = 300, CoverHeight = 380;

    /// <summary>[S-16507] A new card that shows the cover alone: a square.</summary>
    public const double AloneSide = 160;

    /// <summary>[S-21086] The Cover style is drawn as Side under this height and past this shape (width by height).</summary>
    public const double CoverFrom = 100, CoverWidest = 2.6;

    /// <summary>[S-21083] The three sizes of the play button's square; the glyph in it is 16 in each.</summary>
    public const double Button = FamilyShape.Button, OnPicture = FamilyShape.LineButton, InLine = FamilyShape.SmallButton;

    /// <summary>[S-21083] What a skip glyph's box hangs over the inset, so its ink stands on it.</summary>
    public const double Overhang = (Button - FamilyShape.Icon) / 2;

    /// <summary>[S-21082] The heights and widths a rung starts at.</summary>
    /// <remarks>The shared table's thresholds ([S-21000]): a larger text size moves them with it.</remarks>
    private static double Line => CardForms.Row;

    private static double Card => CardForms.Head;

    private static double Tile => CardForms.Narrow;

    private static double Wide => CardForms.Of(160);

    private static double Full => CardForms.Of(260);

    private static double Roomy => CardForms.Of(400);

    private static double Seeks => CardForms.Of(130);

    private static double Block => CardForms.Of(160);

    private static double CoverSeeks => CardForms.Of(200);

    /// <summary>The seeking Cover band has its buttons beside the names from here: narrower, the artist and album would lose their line to them.</summary>
    private static double CoverFull => CardForms.Of(290);

    private static double Long => CardForms.Of(180);

    /// <summary>[S-21092] A row's cover stands from here on, whatever the title: under it the names have the whole line.</summary>
    private static double Covers => CardForms.Of(200);

    /// <summary>[S-21092] Where the names come into the 20 and the 30 high line; narrower, the cover stands for them.</summary>
    private static double Titles => CardForms.Of(100);

    private static double RowTitles => CardForms.Of(160);

    /// <summary>[S-21092] Where a Cover band has its button beside the names; narrower, it stands on the picture.</summary>
    private static double BandKeys => CardForms.Of(170);

    /// <summary>[S-21082] A tile lower than this is the 60 high line: its names have no room under the cover.</summary>
    private static double TileHigh => CardForms.Of(CoverFrom);

    /// <summary>[S-21084] A deck narrower than this stands its times over its buttons.</summary>
    private static double DeckWide => CardForms.Of(220);

    /// <summary>[S-21085] What the text column beside a cover keeps, and what the card must be wider than high by for a cover of its whole height.</summary>
    private const double Column = 182, Across = 192;

    private const double Inset = FamilySpace.Inset, Gap = FamilySpace.S2, Small = 36, TileCover = 32, LineFoot = 8, Rail = RunningLine.Height, SliderBand = 20, NarrowCover = 72;

    private static TypeStep Caption => FamilyType.Caption;

    private static TypeStep CaptionStrong => FamilyType.Caption with { SemiBold = true };

    private static TypeStep Body => FamilyType.Body;

    private static TypeStep Strong => FamilyType.BodyStrong;

    /// <summary>[S-21080] [S-16507] A new card's size: the style's, whatever parts it shows; a cover alone a square.</summary>
    public static (double Width, double Height) Natural(MusicStyle style, IReadOnlyCollection<MusicPart> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        return shown.Count > 0 && shown.All(p => p == MusicPart.Cover) ? (AloneSide, AloneSide)
            : style == MusicStyle.Cover && shown.Contains(MusicPart.Cover) ? (CoverWidth, CoverHeight) : (SideWidth, SideHeight);
    }

    /// <summary>[S-21081] The card of <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static MusicLay Fit(MusicStyle style, IReadOnlyCollection<MusicPart> shown, MusicSays says, double width, double height, MusicMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(says);
        ArgumentNullException.ThrowIfNull(measure);
        var plan = new Plan(shown, says, Math.Floor(width), Math.Floor(height), measure);
        plan.Lay(style);
        return new MusicLay(plan.Spots, plan.Side, plan.Top, plan.Foot);
    }

    /// <summary>
    /// [S-21090] The card on a transparent ground: the inset its form keeps is taken back, so the parts reach the card's edges.
    /// A box so near a rung that the wider one would be another form keeps its own.
    /// </summary>
    public static MusicLay FitBare(MusicStyle style, IReadOnlyCollection<MusicPart> shown, MusicSays says, double width, double height, MusicMeasure measure)
    {
        var own = Fit(style, shown, says, width, height, measure);
        var wide = Fit(style, shown, says, width + (2 * own.Side), height + own.Top + own.Foot, measure);
        return (wide.Side, wide.Top, wide.Foot) != (own.Side, own.Top, own.Foot) ? own
            : wide with { Spots = [.. wide.Spots.Select(s => s with { X = s.X - own.Side, Y = s.Y - own.Top })] };
    }

    private sealed class Plan(IReadOnlyCollection<MusicPart> shown, MusicSays says, double w, double h, MusicMeasure measure)
    {
        public List<MusicSpot> Spots { get; } = [];

        public double Side { get; private set; }

        public double Top { get; private set; }

        public double Foot { get; private set; }

        private bool Has(MusicPart part) => shown.Contains(part);

        private bool Pictured => Has(MusicPart.Cover);

        private bool Progress => Has(MusicPart.Bar) && says.Timed;

        private bool At => Has(MusicPart.Elapsed) && says.Timed;

        private bool Left => Has(MusicPart.Length) && says.Timed;

        private string Title => Has(MusicPart.Title) ? says.Title : string.Empty;

        private string Artist => Has(MusicPart.Artist) ? says.Artist : string.Empty;

        private string Album => Has(MusicPart.Album) ? says.Album : string.Empty;

        /// <summary>The names, the most telling first: a hidden title leaves its place to the artist, and that to the album.</summary>
        private List<string> Names => [.. new[] { Title, Artist, Album }.Where(n => n.Length > 0)];

        private bool Named => Names.Count > 0;

        private double LeftWidth => Math.Ceiling(measure(says.LeftWidest, Caption));

        private double AtWidth => Math.Ceiling(measure(says.ElapsedWidest, Caption));

        private List<MusicSlot> Keys => [.. new[] { (MusicPart.Previous, MusicSlot.Previous), (MusicPart.PlayPause, MusicSlot.PlayPause), (MusicPart.Next, MusicSlot.Next) }
            .Where(k => Has(k.Item1)).Select(k => k.Item2)];

        private List<MusicSlot> Play => Has(MusicPart.PlayPause) ? [MusicSlot.PlayPause] : [];

        public void Lay(MusicStyle style)
        {
            if (!says.Track)
            {
                Quiet();
            }
            else if (shown.All(p => p == MusicPart.Cover))
            {
                Spots.Add(new MusicSpot(MusicSlot.Cover, 0, 0, w, h) { Edge = true });
            }
            else if (!Named && !Pictured)
            {
                Controls();
            }
            else if (h < Line)
            {
                Strip();
            }
            else if (w < Card || (h >= Card && w < Tile))
            {
                Stamp();
            }
            else if (h < Card)
            {
                Row();
            }
            else if (style == MusicStyle.Cover && Pictured && says.Covered && h >= CardForms.Of(CoverFrom) && w <= CoverWidest * h)
            {
                Banded();
            }
            else if (w < Wide && (h >= TileHigh || !Named))
            {
                Tiled();
            }
            else if (h < Tile)
            {
                Sixty();
            }
            else
            {
                Panel();
            }
        }

        // ---- nothing playing

        /// <summary>[S-21089] One quiet line, the shorter words where the longer do not fit, the note where no word does.</summary>
        private void Quiet()
        {
            var side = w < Tile ? FamilySpace.S1 + FamilyShape.Stroke : Inset;
            var room = w - (2 * side);
            if (h >= Card && w >= Wide)
            {
                (Side, Top) = (Inset, 0);
                var hint = says.Hint.Length > 0 && Fits(says.Hint, Caption, room);
                var y = Middle(Card, Tall(Body) + (hint ? Tall(Caption) : 0));
                Spots.Add(Text(MusicSlot.Say, says.Nothing, Body, ColourRole.TextPrimary, Inset, y, room));
                if (hint)
                {
                    Spots.Add(Text(MusicSlot.Hint, says.Hint, Caption, ColourRole.TextSecondary, Inset, y + Tall(Body), room));
                }

                return;
            }

            if (h >= Card && w >= Tile)
            {
                var said = Whole(says.Nothing, Body, room) ? says.Nothing : says.Nobody;
                var lines = Whole(said, Body, room) ? Math.Min(Wraps(said, Body, room, 3), (int)((h - (2 * Inset)) / Tall(Body))) : 1;
                (Side, Top, Foot) = (Inset, Inset, Inset);
                Spots.Add(Text(MusicSlot.Say, said, Body, ColourRole.TextSecondary, Inset, Inset, room, lines));
                return;
            }

            if (h >= Card)
            {
                var lines = Wraps(says.Nobody, Caption, room, 3);
                if (w >= Card && Whole(says.Nobody, Caption, room))
                {
                    var tall = lines * Tall(Caption);
                    Spots.Add(Text(MusicSlot.Say, says.Nobody, Caption, ColourRole.TextSecondary, side, Middle(h, tall), room, lines) with { Align = MusicAlign.Centre });
                    return;
                }
            }
            else
            {
                (string Words, TypeStep Step)[] said = h < Line ? [(says.Nothing, Caption), (says.Nobody, Caption)] : [(says.Nothing, Body), (says.Nobody, Body), (says.Nobody, Caption)];
                foreach (var (words, step) in said)
                {
                    if (w >= Card && h >= Tall(step) && Fits(words, step, room))
                    {
                        Side = side;
                        Spots.Add(Text(MusicSlot.Say, words, step, ColourRole.TextSecondary, side, Middle(h, Tall(step)), room) with { Align = w < Tile ? MusicAlign.Centre : MusicAlign.Start });
                        return;
                    }
                }
            }

            Spots.Add(new MusicSpot(MusicSlot.Note, 0, 0, w, h));
        }

        // ---- the least boxes

        /// <summary>[S-21082] Under a line of 30: the cover, then the play glyph beside it, then one line of Caption.</summary>
        private void Strip()
        {
            var side = FamilySpace.S1 + FamilyShape.Stroke;
            if (w < Card || h < Tall(Caption))
            {
                if (w < 2 * h || Play.Count == 0)
                {
                    Least(0, w);
                    return;
                }

                if (Pictured)
                {
                    Spots.Add(new MusicSpot(MusicSlot.Cover, 0, 0, h, h) { Edge = true });
                }

                var from = Pictured ? h : 0;
                Spots.Add(new MusicSpot(MusicSlot.PlayPause, from, 0, w - from, h) { Bare = true });
                return;
            }

            var x = side;
            var lead = Named ? Names[0] : string.Empty;
            var both = w >= Long && lead.Length > 0;
            var led = lead.Length > 0 && (w >= Titles || !Pictured);
            if (Pictured && (!led || w >= Covers))
            {
                Spots.Add(new MusicSpot(MusicSlot.Cover, 0, 0, h, h) { Edge = true });
                x = h + side;
            }

            var room = w - side - x;
            var y = Middle(h, Tall(Caption));
            if (Left && (both || (!led && LeftWidth <= room)))
            {
                Spots.Add(Text(MusicSlot.Left, says.Left, Caption, both ? ColourRole.TextSecondary : ColourRole.TextPrimary, both ? w - side - LeftWidth : x, y, both ? LeftWidth : room)
                    with { Align = both ? MusicAlign.End : MusicAlign.Start });
                if (!both)
                {
                    return;
                }

                room -= LeftWidth + side;
            }

            if (led)
            {
                Spots.Add(Text(MusicSlot.Title, lead, CaptionStrong, ColourRole.TextPrimary, x, y, room));
            }
            else if (Play.Count > 0)
            {
                Spots.Add(new MusicSpot(MusicSlot.PlayPause, x - side, 0, w - x + side, h) { Bare = true });
            }
        }

        /// <summary>The one thing a box too small for two shows: the cover, else the play glyph, else the note.</summary>
        private void Least(double y, double tall)
        {
            var box = new MusicSpot(MusicSlot.Note, 0, y, w, y > 0 ? tall : h);
            Spots.Add(Pictured ? box with { Slot = MusicSlot.Cover, Edge = true } : Play.Count > 0 ? box with { Slot = MusicSlot.PlayPause, Bare = true } : box);
        }

        /// <summary>
        /// [S-21082] A small box as high as wide: the cover fills it and the play button stands on its corner; a taller one has the
        /// names under a square cover. Without a picture the button stands alone in the middle, and under the names where they fit.
        /// </summary>
        private void Stamp()
        {
            var side = FamilySpace.S1 + FamilyShape.Stroke;
            var covered = Pictured && says.Covered;
            if (w < 2 * 20)
            {
                if (Pictured && Play.Count > 0 && h >= w + 20)
                {
                    Spots.Add(new MusicSpot(MusicSlot.Cover, 0, 0, w, w) { Edge = true });
                    Spots.Add(new MusicSpot(MusicSlot.PlayPause, 0, w, w, 20) { Bare = true });
                    return;
                }

                Least(0, h);
                return;
            }

            if (covered)
            {
                // The names from 80 high on, the cover giving up its square for them: a wider card never loses them again.
                var lines = w < Card || h < CardForms.Of(80) ? 0 : Math.Min(Names.Count, h < Tile ? 1 : 2);
                var worded = lines > 0;
                var tall = worded ? Math.Min(w, h - (lines * Tall(Caption)) - FamilySpace.S1) : h;
                Spots.Add(new MusicSpot(MusicSlot.Cover, 0, 0, w, tall) { Edge = true });
                if (Play.Count > 0)
                {
                    var over = Math.Min(side, Middle(tall, OnPicture));
                    Spots.Add(new MusicSpot(MusicSlot.PlayPause, w - side - OnPicture, tall - over - OnPicture, OnPicture, OnPicture));
                }

                if (worded)
                {
                    Words(side, tall + FamilyShape.Stroke, w - (2 * side), h - tall - FamilyShape.Stroke, Caption, Caption);
                }

                return;
            }

            var button = Play.Count == 0 ? 0 : Math.Min(w, h) >= Button + Gap ? Button : OnPicture;
            var under = button > 0 ? button + FamilySpace.S1 : 0;
            if (Named && w >= Card && h >= (2 * side) + under + (2 * Tall(Caption)))
            {
                var end = Words(side, side, w - (2 * side), h - (2 * side) - under, Caption, Caption);
                if (button > 0)
                {
                    Spots.Add(new MusicSpot(MusicSlot.PlayPause, side, end + FamilySpace.S1, button, button));
                }

                return;
            }

            if (button > 0)
            {
                Spots.Add(new MusicSpot(MusicSlot.PlayPause, Middle(w, button), Middle(h, button), button, button));
            }
            else if (Named && w >= Card)
            {
                Words(side, side, w - (2 * side), h - (2 * side), Caption, Caption);
            }
            else
            {
                Least(0, h);
            }
        }

        /// <summary>[S-21082] One Body line: the cover, the title, the artist from 260, the play button at the end.</summary>
        private void Row()
        {
            var side = w < Tile ? FamilySpace.S1 + FamilyShape.Stroke : Inset;
            Side = side;
            var end = w - side;
            if (Play.Count > 0)
            {
                end -= InLine;
                Spots.Add(new MusicSpot(MusicSlot.PlayPause, end, Middle(h, InLine), InLine, InLine));
                end -= Gap;
            }

            var x = side;
            var lead = Named ? Names[0] : string.Empty;
            var led = lead.Length > 0 && (w >= RowTitles || !Pictured);
            var cover = Pictured && (!led || w >= Covers);
            if (cover)
            {
                Spots.Add(new MusicSpot(MusicSlot.Cover, x, Middle(h, 20), 20, 20));
                x += 20 + Gap;
            }

            if (!led)
            {
                if (Left && LeftWidth <= end - x)
                {
                    Spots.Add(Text(MusicSlot.Left, says.Left, Caption, ColourRole.TextSecondary, x, Middle(h, Tall(Caption)), end - x));
                }

                return;
            }

            var room = end - x;
            var second = Names.Count > 1 && w >= Full ? Names[1] : string.Empty;

            // The artist has its place whatever the title: at least a third of the line.
            var wide = second.Length == 0 ? room : Math.Min(Math.Floor(room * 2 / 3), Math.Ceiling(measure(lead, Strong)));
            Spots.Add(Text(MusicSlot.Title, lead, Strong, ColourRole.TextPrimary, x, Middle(h, Tall(Strong)), wide));
            if (second.Length > 0)
            {
                // One lower than its own middle: the smaller line's letters stand on the title's line.
                Spots.Add(Text(MusicSlot.Byline, second, Caption, ColourRole.TextSecondary, x + wide + Gap, Middle(h, Tall(Caption)) + 1, room - wide - Gap));
            }
        }

        // ---- the 60 high line and the tile

        /// <summary>[S-21082] The 60 high line, kept at the top of a card up to 100; the running line at the card's foot.</summary>
        private void Sixty()
        {
            Side = Inset;
            var middle = Math.Floor(Card / 2) - FamilyShape.Stroke;
            var x = Inset;
            var full = w >= Full;
            var end = EndKeys(full ? Keys : Play, middle - (Button / 2));
            if (w >= Roomy && Left)
            {
                var right = end < w - Inset ? end - FamilySpace.S1 : end;
                Spots.Add(Text(MusicSlot.Left, says.Left, Caption, ColourRole.TextSecondary, right - LeftWidth, middle - Math.Floor(Tall(Caption) / 2), LeftWidth) with { Align = MusicAlign.End });
                end = right - LeftWidth - Gap;
            }

            if (RowCover)
            {
                Spots.Add(new MusicSpot(MusicSlot.Cover, Inset, middle - (Small / 2), Small, Small));
                x += Small + Gap;
            }
            else if (end < w - Inset)
            {
                // Without the cover the names take half the air before the button.
                end += FamilySpace.S1;
            }

            Pair(x, middle, end - x, full);
            Runs();
        }

        /// <summary>[S-21082] A tile: the cover and the play button on its first line, the names under them; higher, the cover as wide as the insets.</summary>
        private void Tiled()
        {
            (Side, Top, Foot) = (Inset, Inset, LineFoot - Rail);
            var foot = h - LineFoot;
            var room = w - (2 * Inset);
            var wide = h >= Block && Pictured;
            if (!wide)
            {
                if (Pictured)
                {
                    Spots.Add(new MusicSpot(MusicSlot.Cover, Inset, Inset, TileCover, TileCover));
                }

                if (Play.Count > 0)
                {
                    Spots.Add(new MusicSpot(MusicSlot.PlayPause, Pictured ? w - Inset - Button : Inset, Inset + ((TileCover - Button) / 2), Button, Button));
                }

                var y = Pictured || Play.Count > 0 ? Inset + TileCover + Gap : Inset;
                Words(Inset, y, room, foot - y, Caption, Caption);
                Runs();
                return;
            }

            var under = Play.Count > 0 ? Gap + Button : 0;
            var names = Math.Min(Names.Count, 2) * Tall(Caption);
            var tall = Math.Min(room, foot - FamilySpace.S1 - under - names - (names > 0 ? Gap : 0) - Inset);
            Spots.Add(new MusicSpot(MusicSlot.Cover, Inset, Inset, room, tall));
            var at = Inset + tall + Gap;
            var last = Named ? Words(Inset, at, room, foot - FamilySpace.S1 - under - at, Caption, Caption) : at - Gap;
            if (Play.Count > 0)
            {
                Spots.Add(new MusicSpot(MusicSlot.PlayPause, Inset, last + Gap, Button, Button));
            }

            Runs();
        }

        // ---- the larger cards

        /// <summary>[S-21082] [S-21084] [S-21085] From 160 x 100: the 60 high line's head with the buttons under it, then the deck, then the cover as large as the box lets it.</summary>
        private void Panel()
        {
            (Side, Top, Foot) = (Inset, Inset, Inset);
            var full = w >= Full;
            var room = w - (2 * Inset);
            var deck = DeckHeight(room);
            if (h < (full ? Seeks : Math.Max(Seeks, (2 * Inset) + HeadTall + Gap + deck)))
            {
                Buttons();
                return;
            }

            if (full && h < Block)
            {
                Head(Inset);
                Deck(Inset, room, h - Inset);
                return;
            }

            // A card much wider than high: the cover takes the whole height, the rest stands in the column at its right.
            if (Pictured && w - h >= Across)
            {
                var side = h - (2 * Inset);
                var x = side + (2 * Inset);
                Spots.Add(new MusicSpot(MusicSlot.Cover, Inset, Inset, side, side));
                var column = w - x - Inset;
                Words(x, Inset, column, h - (2 * Inset) - DeckHeight(column), FamilyType.Title, Body, most: 3, played: true);
                Deck(x, column, h - Inset);
                return;
            }

            var foot = h - Inset - deck;
            var (first, second) = full ? (FamilyType.Title, Body) : (Strong, Caption);
            if (!Pictured)
            {
                Words(Inset, Inset, room, foot - Inset, first, second, most: 3, played: true);
                Deck(Inset, room, Seat(Spots.Max(p => p.Bottom), 0, deck));
                return;
            }

            // Beside the cover, or under it where that lets the cover be the larger one.
            var beside = !RowCover ? Small : full ? Math.Min(foot - (2 * Inset), w - Column) : Math.Clamp(Math.Min(foot - (2 * Inset), w - (Column - 46)), Small, NarrowCover);
            var most = Names.Count == 0 ? 0 : Tall(first) + ((Names.Count - 1) * Tall(second));
            var player = says.Player.Length > 0 && Named ? FamilySpace.S1 + Tall(Caption) : 0;
            var over = Math.Min(room, foot - (2 * Inset) - most - player - Inset);
            var played = full || over > NarrowCover;
            if (over < beside && !full)
            {
                over = Math.Min(Math.Min(room, NarrowCover + FamilySpace.S1), foot - (2 * Inset) - most - Inset);
            }

            if (over > beside)
            {
                Spots.Add(new MusicSpot(MusicSlot.Cover, Inset, Inset, over, over));
                var y = over + (2 * Inset);
                Words(Inset, y, room, foot - y, first, second, most: 3, played: played);
            }
            else if (!RowCover)
            {
                Words(Inset, Inset, room, foot - Inset, first, second, most: 2, played: full);
                beside = 0;
            }
            else
            {
                Spots.Add(new MusicSpot(MusicSlot.Cover, Inset, Inset, beside, beside));
                var x = Inset + beside + (beside > Small ? Inset : Gap);

                // The player waits for the room it has in the column beside a cover of the whole height too, so a wider card never loses it.
                Words(x, Inset, w - Inset - x, (full ? Math.Min(foot, h - Inset - DeckHeight(0)) : foot) - Inset, first, second, most: 3, played: full);
            }

            Deck(Inset, room, Seat(Spots.Max(p => p.Bottom), Math.Max(over, beside), deck));
        }

        /// <summary>
        /// [S-21093] The deck's foot: the card's, while the room that leaves over the deck is no more than half the <paramref name="cover"/>'s
        /// height (a small or no cover: 72); in a box much higher than its content the deck follows what stands over it, 16 under it, and the
        /// empty room is at the card's foot, as under a short list.
        /// </summary>
        private double Seat(double content, double cover, double deck)
            => h - Inset - deck - content <= Math.Max(cover / 2, NarrowCover) ? h - Inset : content + (2 * Gap) + deck;

        /// <summary>The head with every button under it and the time left at their end: the card is not yet high enough to seek in.</summary>
        private void Buttons()
        {
            (Top, Foot) = (Inset - FamilyShape.Stroke, LineFoot - Rail);
            Head(Inset - FamilyShape.Stroke);
            var y = h - (LineFoot + Rail + Gap) - Button;
            var end = StartKeys(Keys, Inset, y);
            if (Left && w - Inset - LeftWidth >= end + FamilySpace.S1)
            {
                Spots.Add(Text(MusicSlot.Left, says.Left, Caption, ColourRole.TextSecondary, w - Inset - LeftWidth, y + Middle(Button, Tall(Caption)), LeftWidth) with { Align = MusicAlign.End });
            }

            Runs();
        }

        /// <summary>
        /// [S-21092] Which parts a row shows is the box's alone, never the song's: the cover from 200 wide, always, and a title too long for
        /// its room is cut. A card that says no name has nothing the cover could give way to.
        /// </summary>
        private bool RowCover => Pictured && (w >= Covers || !Named);

        /// <summary>The head: the cover, or its two lines where larger text makes them the higher.</summary>
        private static double HeadTall => Math.Max(Small, Tall(Strong) + Tall(Caption));

        private void Head(double y)
        {
            var x = Inset;
            if (RowCover)
            {
                Spots.Add(new MusicSpot(MusicSlot.Cover, Inset, y + Middle(HeadTall, Small), Small, Small));
                x += Small + Gap;
            }

            Pair(x, y + Math.Floor(HeadTall / 2), w - Inset - x, album: w >= Covers);
        }

        // ---- the Cover style

        /// <summary>[S-21086] The picture from edge to edge down to a band on the card's own ground; nothing lies over it but the least card's button.</summary>
        private void Banded()
        {
            var seeks = h >= CoverSeeks;
            var full = w >= (seeks ? CoverFull : Full);
            var small = w < Wide;
            var (first, second) = small ? (Caption, Caption) : (Strong, Caption);
            const double pad = 10;
            var names = !Named ? 0 : Tall(first) + (Names.Count > 1 ? Tall(second) : 0);
            var room = w - (2 * Inset);
            if (!seeks)
            {
                small = w < BandKeys;
                (first, second) = small ? (Caption, Caption) : (Strong, Caption);
                var pressed = small ? [] : full ? Keys : Play;
                var band = !Named && pressed.Count == 0 ? 0 : CardForms.Of(small ? 44 : 56);
                var foot = h - band;
                Spots.Add(new MusicSpot(MusicSlot.Cover, 0, 0, w, foot) { Edge = true });
                if (Progress)
                {
                    Spots.Add(new MusicSpot(MusicSlot.Line, 0, Math.Min(foot, h - Rail), w, Rail));
                }

                if (small && Play.Count > 0)
                {
                    var over = FamilySpace.S1 + FamilyShape.Stroke;
                    Spots.Add(new MusicSpot(MusicSlot.PlayPause, w - over - OnPicture, foot - over - OnPicture, OnPicture, OnPicture));
                }

                var middle = foot + Rail + Math.Floor((band - Rail) / 2);
                var end = EndKeys(pressed, middle - (Button / 2));
                Pair(Inset, middle, end - Inset, album: full, first);
                return;
            }

            var row = full ? Math.Max(names, Keys.Count > 0 ? Button : 0) : names;
            if (full)
            {
                var times = Progress ? SliderBand : At || Left ? Tall(Caption) : 0;
                var between = row > 0 && times > 0 ? Gap : 0;
                var top = Picture(row + between + times, pad);
                var middle = top + Math.Floor(row / 2);
                Pair(Inset, middle, EndKeys(Keys, middle - (Button / 2)) - Inset, album: true);
                Times(top + row + between, times, Inset, room);
                return;
            }

            // All three buttons where they fit beside the time left: it was there first.
            var across = (Keys.Count * (Button + FamilySpace.S1)) - FamilySpace.S1 - (2 * Overhang);
            var fits = across + (Left ? LeftWidth + Overhang + FamilySpace.S1 : 0) <= room ? Keys : Play;
            var keyed = fits.Count > 0 || Left;
            var slider = Progress ? SliderBand : 0;
            var spaced = keyed && slider + names > 0 ? FamilySpace.S1 : 0;
            var y = Picture(names + slider + spaced + (keyed ? Button : 0), pad);
            Pair(Inset, y + Math.Floor(names / 2), room, album: true, first);
            if (Progress)
            {
                Spots.Add(new MusicSpot(MusicSlot.Slider, Inset, y + names, room, SliderBand));
            }

            if (keyed)
            {
                y += names + slider + spaced;
                var end = StartKeys(fits, Inset, y);
                if (Left && w - Inset - LeftWidth >= end + FamilySpace.S1)
                {
                    Spots.Add(Text(MusicSlot.Left, says.Left, Caption, ColourRole.TextSecondary, w - Inset - LeftWidth, y + Middle(Button, Tall(Caption)), LeftWidth) with { Align = MusicAlign.End });
                }
            }
        }

        /// <summary>The picture over a band that holds <paramref name="content"/>; where the band's content starts.</summary>
        private double Picture(double content, double pad)
        {
            var band = content > 0 ? content + (2 * pad) : 0;
            Spots.Add(new MusicSpot(MusicSlot.Cover, 0, 0, w, h - band) { Edge = true });
            return h - band + pad;
        }

        // ---- the controls and the progress without a name or a cover

        private void Controls()
        {
            var side = w < Tile ? FamilySpace.S1 + FamilyShape.Stroke : Inset;
            var keys = Keys;
            if (keys.Count > 0)
            {
                var room = w - (2 * Inset);
                if (w >= Wide && h >= DeckHeight(room) + (2 * Inset) && (Progress || At || Left))
                {
                    (Side, Top, Foot) = (Inset, Inset, Inset);
                    Deck(Inset, room, h - Middle(h, DeckHeight(room)));
                    return;
                }

                double Across(double button) => (keys.Count * button) + ((keys.Count - 1) * FamilySpace.S1);
                var bare = h < Line || w < Line;
                var size = bare ? 20 : Math.Min(w, h) >= Small ? Button : InLine;
                if (Across(size) > w && Play.Count > 0)
                {
                    keys = Play;
                }

                keys = [.. keys.Take(Math.Max(1, (int)((w + FamilySpace.S1) / (size + FamilySpace.S1))))];
                var x = Middle(w, Across(size));
                foreach (var key in keys)
                {
                    Spots.Add(keys.Count == 1 && bare ? new MusicSpot(key, 0, 0, w, h) { Bare = true } : new MusicSpot(key, x, Middle(h, size), size, size) { Bare = bare });
                    x += size + FamilySpace.S1;
                }

                if (h >= Card && w >= Card)
                {
                    Runs();
                }

                return;
            }

            var inner = w - (2 * side);
            if (Progress && inner >= 40)
            {
                Side = side;
                Times(Middle(h, SliderBand), SliderBand, side, inner);
            }
            else if (Left && LeftWidth <= inner && h >= Tall(Caption))
            {
                Spots.Add(Text(MusicSlot.Left, says.Left, Caption, ColourRole.TextPrimary, side, Middle(h, Tall(Caption)), inner) with { Align = MusicAlign.Centre });
            }
            else if (At && AtWidth <= inner && h >= Tall(Caption))
            {
                Spots.Add(Text(MusicSlot.Elapsed, says.Elapsed, Caption, ColourRole.TextPrimary, side, Middle(h, Tall(Caption)), inner) with { Align = MusicAlign.Centre });
            }
            else
            {
                Spots.Add(new MusicSpot(MusicSlot.Note, 0, 0, w, h));
            }
        }

        /// <summary>The elapsed time, the slider and the time left on one line; the elapsed time goes before the time left does, and both before the slider.</summary>
        private void Times(double y, double tall, double x, double room)
        {
            if (tall <= 0)
            {
                return;
            }

            var least = Progress ? 40 : 0;
            var text = y + Math.Floor((tall - Tall(Caption)) / 2);
            var end = x + room;
            if (Left && text >= 0 && room >= LeftWidth + Inset + least)
            {
                Spots.Add(Text(MusicSlot.Left, says.Left, Caption, ColourRole.TextSecondary, end - LeftWidth, text, LeftWidth) with { Align = MusicAlign.End });
                end -= LeftWidth + Inset;
            }

            if (At && text >= 0 && end - x >= AtWidth + Inset + least)
            {
                Spots.Add(Text(MusicSlot.Elapsed, says.Elapsed, Caption, ColourRole.TextSecondary, x, text, AtWidth));
                x += AtWidth + Inset;
            }

            if (Progress)
            {
                // Too low for the slider's thumb: the line, read only.
                Spots.Add(h < Line ? new MusicSpot(MusicSlot.Line, x, Middle(h, Rail), end - x, Rail) : new MusicSpot(MusicSlot.Slider, x, y, end - x, SliderBand));
            }
        }

        // ---- the parts the forms share

        private double DeckHeight(double wide)
        {
            var slider = Progress ? SliderBand : 0;
            var times = At || Left ? Tall(Caption) : 0;
            var keys = Keys.Count > 0 ? Button : 0;
            if (wide < DeckWide)
            {
                return slider + times + (keys > 0 && slider + times > 0 ? FamilySpace.S1 : 0) + keys;
            }

            var row = Math.Max(times, keys);
            return slider + (slider > 0 && row > 0 ? FamilySpace.S1 : 0) + row;
        }

        /// <summary>[S-21084] The seek slider over its times and buttons, standing on <paramref name="foot"/>.</summary>
        private void Deck(double x, double wide, double foot)
        {
            var y = foot - DeckHeight(wide);
            if (Progress)
            {
                Spots.Add(new MusicSpot(MusicSlot.Slider, x, y, wide, SliderBand));
                y += SliderBand;
            }

            var narrow = wide < DeckWide;
            var keys = Keys;
            var row = narrow || keys.Count == 0 ? Tall(Caption) : Button;
            if (!narrow && Progress && (At || Left || keys.Count > 0))
            {
                y += FamilySpace.S1;
            }

            var text = y + Middle(row, Tall(Caption));
            if (At)
            {
                Spots.Add(Text(MusicSlot.Elapsed, says.Elapsed, Caption, ColourRole.TextSecondary, x, text, AtWidth));
            }

            if (Left)
            {
                Spots.Add(Text(MusicSlot.Left, says.Left, Caption, ColourRole.TextSecondary, x + wide - LeftWidth, text, LeftWidth) with { Align = MusicAlign.End });
            }

            if (keys.Count > 0)
            {
                Place(keys, x + Middle(wide, KeysWidth(keys)), foot - Button);
            }
        }

        private void Runs()
        {
            if (Progress)
            {
                var box = RunningLine.Box(w, h);
                Spots.Add(new MusicSpot(MusicSlot.Line, box.X, box.Y, box.Width, box.Height));
            }
        }

        private static double KeysWidth(List<MusicSlot> keys) => (keys.Count * Button) + (Math.Max(0, keys.Count - 1) * FamilySpace.S1);

        private void Place(List<MusicSlot> keys, double x, double y)
        {
            foreach (var key in keys)
            {
                Spots.Add(new MusicSpot(key, x, y, Button, Button));
                x += Button + FamilySpace.S1;
            }
        }

        /// <summary>[S-21083] The buttons on the right inset, a skip glyph's ink on it; where what stands before them ends.</summary>
        private double EndKeys(List<MusicSlot> keys, double y)
        {
            var end = w - Inset;
            if (keys.Count == 0)
            {
                return end;
            }

            var x = end + (keys[^1] == MusicSlot.PlayPause ? 0 : Overhang) - KeysWidth(keys);
            Place(keys, x, y);
            return x - (keys[0] == MusicSlot.PlayPause ? Gap : Inset);
        }

        /// <summary>[S-21083] The buttons from the left inset; where they end.</summary>
        private double StartKeys(List<MusicSlot> keys, double x, double y)
        {
            if (keys.Count == 0)
            {
                return x;
            }

            x -= keys[0] == MusicSlot.PlayPause ? 0 : Overhang;
            Place(keys, x, y);
            return x + KeysWidth(keys);
        }

        /// <summary>
        /// [S-21087] The title over one line of the rest, centred on <paramref name="middle"/>: the artist, with the album after it where the
        /// line holds both whole.
        /// </summary>
        private void Pair(double x, double middle, double room, bool album, TypeStep? lead = null)
        {
            if (!Named || room <= 0)
            {
                return;
            }

            var first = lead ?? Strong;
            var under = Names.Skip(1).ToList();
            var second = under.Count > 0 ? under[0] : string.Empty;
            var both = album && under.Count > 1 ? $"{second} · {under[1]}" : string.Empty;
            var fit = both.Length > 0 && Fits(both, Caption, room) ? both : second;
            var y = middle - Math.Floor((Tall(first) + (fit.Length > 0 ? Tall(Caption) : 0)) / 2);
            Spots.Add(Text(MusicSlot.Title, Names[0], first, ColourRole.TextPrimary, x, y, room));
            if (fit.Length > 0)
            {
                Spots.Add(Text(MusicSlot.Byline, fit, Caption, ColourRole.TextSecondary, x, y + Tall(first), room));
            }
        }

        /// <summary>
        /// [S-21087] The names under each other in <paramref name="tall"/>: the title, the artist, the album, then the title's second line
        /// where it needs one, then the player. Where the album has no line of its own it follows the artist if the two fit. Returns its foot.
        /// A small card says two names (<paramref name="most"/>) and not the player (<paramref name="played"/>).
        /// </summary>
        private double Words(double x, double y, double room, double tall, TypeStep first, TypeStep second, int most = 2, bool played = false)
        {
            var names = Names.Take(most).ToList();
            if (names.Count == 0 || tall < Tall(first))
            {
                return y;
            }

            var left = tall - Tall(first);
            var lines = Math.Min(names.Count - 1, (int)(left / Tall(second)));
            left -= lines * Tall(second);
            // A word is never broken: a title with one wider than the room is cut on its one line.
            var wraps = Wraps(names[0], first, room, 2) > 1 && Whole(names[0], first, room);
            var two = wraps && left >= Tall(first) && lines == names.Count - 1;
            left -= two ? Tall(first) : 0;
            Spots.Add(Text(MusicSlot.Title, names[0], first, ColourRole.TextPrimary, x, y, room, two ? 2 : 1));
            y += Tall(first) * (two ? 2 : 1);
            for (var i = 1; i <= lines; i++)
            {
                var said = names[i];
                if (i == lines && i + 1 < names.Count && Fits($"{said} · {names[i + 1]}", second, room))
                {
                    said = $"{said} · {names[i + 1]}";
                }

                Spots.Add(Text(i == 1 ? MusicSlot.Byline : MusicSlot.Album, said, second, ColourRole.TextSecondary, x, y, room));
                y += Tall(second);
            }

            var extra = FamilySpace.S1 + Tall(Caption);
            if (says.Player.Length > 0 && played && lines == names.Count - 1 && two == wraps && left >= extra)
            {
                Spots.Add(Text(MusicSlot.Player, says.Player, Caption, ColourRole.TextTertiary, x, y + FamilySpace.S1, room));
                y += extra;
            }

            return y;
        }

        private bool Fits(string text, TypeStep step, double room) => Math.Ceiling(measure(text, step)) <= room;

        /// <summary>How many lines <paramref name="text"/> takes in <paramref name="room"/>, broken between words, <paramref name="most"/> at most.</summary>
        private int Wraps(string text, TypeStep step, double room, int most)
        {
            var (lines, line) = (1, string.Empty);
            foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var next = line.Length == 0 ? word : $"{line} {word}";
                if (line.Length > 0 && !Fits(next, step, room))
                {
                    (lines, next) = (lines + 1, word);
                }

                line = next;
            }

            // One word (or a script without spaces) wider than the room breaks inside itself.
            return Math.Min(most, lines == 1 && !Fits(text, step, room) ? 2 : lines);
        }

        /// <summary>Whether no word of <paramref name="text"/> is wider than <paramref name="room"/> (a script written without spaces breaks between its letters).</summary>
        private bool Whole(string text, TypeStep step, double room) => text.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(word => word.Any(c => c >= '\u2E80') || Fits(word, step, room));

        /// <summary>A step's line, whole at every text size.</summary>
        private static double Tall(TypeStep step) => Math.Ceiling(step.LineHeight);

        private static double Middle(double box, double part) => Math.Floor((box - part) / 2);

        private static MusicSpot Text(MusicSlot slot, string text, TypeStep step, ColourRole role, double x, double y, double room, int lines = 1)
            => new(slot, x, y, room, Tall(step) * lines) { Text = text, Step = step, Role = role, Lines = lines };
    }
}
