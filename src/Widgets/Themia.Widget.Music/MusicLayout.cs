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

    /// <summary>[S-21092] A low line has the artist after the title from here: both whole for usual names.</summary>
    private static double Artists => CardForms.Of(280);

    private static double Seeks => CardForms.Of(130);

    private static double Block => CardForms.Of(160);

    private static double CoverSeeks => CardForms.Of(200);

    /// <summary>The seeking Cover band has its buttons beside the names from here: narrower, the artist and album would lose their line to them. The lower band and the flat card say the album from here for the same reason.</summary>
    private static double CoverFull => CardForms.Of(290);

    /// <summary>[S-21092] Where the title comes into a card: narrower there is no room for eight letters, and the cover and the button stand for the track.</summary>
    private static double Titles => CardForms.Of(90);

    /// <summary>[S-21092] Where the title comes into a line under 60 high in a track without a picture, which has nothing to stand in its place.</summary>
    private static double RowTitlesBare => CardForms.Of(80);

    /// <summary>[S-21092] The play button of a line that says a name: from here 12 letters of a title at 14 (88 wide) stand beside it.</summary>
    private static double RowKeys => CardForms.Of(130);

    /// <summary>[S-21092] The title outranks the cover: one joins it on a line under 60 high, and on two lines, only from where a usual title stays whole beside it.</summary>
    private static double RowCovers => CardForms.Of(190);

    private static double PairCovers => CardForms.Of(140);

    /// <summary>[S-21092] Narrower, a title that one line of a card this wide holds may take two: none is whole in a card and cut in the next wider.</summary>
    private static double Brief => CardForms.Of(114);

    /// <summary>[S-21092] The large cover of a row stands from here, its skip buttons from <see cref="Skips"/>: at both the title keeps the room a usual one needs.</summary>
    private static double Covers => CardForms.Of(210);

    private static double Skips => CardForms.Of(270);

    /// <summary>[S-21092] The time left stands on every card from here on, however low.</summary>
    private static double Roomy => CardForms.Of(400);

    /// <summary>[S-21092] The time left of a line under 100 high: from here a title of 32 letters still stands whole beside it, in a single line from <see cref="RoomyRow"/>.</summary>
    private static double RoomyLine => CardForms.Of(490);

    private static double RoomyRow => CardForms.Of(560);

    /// <summary>[S-21092] From here a line 40 high has the 60 high one's cover, names and three buttons, without its running line.</summary>
    private static double LowWide => CardForms.Of(300);

    private static double LowTall => CardForms.Of(40);

    /// <summary>[S-21087] The album joins the artist's line of the 60 high line from here.</summary>
    private static double Albums => CardForms.Of(330);

    /// <summary>[S-21091] The player's name: the least height of a card from <see cref="Skips"/> wide, and of a narrower one.</summary>
    private static double Played => CardForms.Of(200);

    private static double PlayedNarrow => CardForms.Of(330);

    /// <summary>[S-21082] The title's second line has its room on every Side card from this height, and from <see cref="Skips"/> wide from <see cref="Block"/>: a card that holds another never has the fewer lines.</summary>
    private static double Twice => CardForms.Of(224);

    /// <summary>[S-21085] The larger forms' column and player start here; narrower, the cover keeps the room they would take.</summary>
    private static double Large => CardForms.Of(300);

    /// <summary>[S-21082] Two lines at 20 hold a title of 32 letters whole in a column this wide ("Somewhere Between Here and There": 190, on one line 335).</summary>
    private static double TitledColumn => CardForms.Of(192);

    /// <summary>
    /// [S-21082] The title takes 20 from here, and from <see cref="Twice"/> high, where its two lines, the artist, the album, the player and the
    /// deck stand under each other: its column beside the cover holds a title of 32 letters whole on two lines, the whole card on one.
    /// </summary>
    private static double Titled => CardForms.Of(360);

    /// <summary>[S-21085] A card this wide has its cover beside a column with the deck in it.</summary>
    private static double Acrosses => CardForms.Of(352);

    /// <summary>[S-21084] A narrow card's slider stands in its running line's place from here.</summary>
    private static double SeeksInPlace => CardForms.Of(260);

    /// <summary>[S-21087] The album has a line of its own under a narrow card's cover from this height, on the artist's line from this width.</summary>
    private static double AlbumOwn => CardForms.Of(240);

    private static double AlbumJoins => CardForms.Of(190);

    /// <summary>[S-21085] A card narrower than <see cref="Skips"/> seeks from here: lower, the slider and the times would take the cover's room.</summary>
    private static double SeeksNarrow => CardForms.Of(294);

    /// <summary>[S-21087] The album beside the artist in a head with its cover.</summary>
    private static double HeadAlbums => CardForms.Of(240);

    /// <summary>[S-21086] A Cover band this wide says what the flat card beside its shape says: the player too.</summary>
    private static double BandWide => CardForms.Of(520);




    /// <summary>[S-21092] Where a Cover band has its button beside the names; narrower, it stands on the picture.</summary>
    private static double BandKeys => CardForms.Of(170);

    /// <summary>[S-21084] A deck narrower than this stands its times over its buttons.</summary>
    private static double DeckWide => CardForms.Of(240);

    /// <summary>[S-21085] What the text column beside a cover keeps, with the insets round it.</summary>
    private const double Column = 182, NarrowColumn = 136;


    /// <summary>[S-21093] What the slider and the buttons keep to what stands over them.</summary>
    private const double Follow = 2 * FamilySpace.S2;

    private const double Inset = FamilySpace.Inset, Tight = FamilySpace.S1 + FamilyShape.Stroke, Gap = FamilySpace.S2, Small = 36, TileCover = 32, LineFoot = 8, Rail = RunningLine.Height, SliderBand = 20, NarrowCover = 72;

    /// <summary>[S-21085] The largest cover of a card that is lower or narrower than the large forms: what a card 300 wide has beside its names, so none wider has less.</summary>
    private const double CoverHeld = 300 - Column;

    /// <summary>[S-21083] The room a button is pressed in, where the card and the next button leave it.</summary>
    private const double Pressed = 32;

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
        return Laid(new Plan(shown, says, Math.Floor(width), Math.Floor(height), Math.Floor(width), Math.Floor(height), measure), style);
    }

    /// <summary>
    /// [S-21090] The card on a transparent ground: the inset its form keeps is taken back at every size, so the parts reach the card's
    /// edges. The form and its parts are the card's own; only their room is wider.
    /// </summary>
    public static MusicLay FitBare(MusicStyle style, IReadOnlyCollection<MusicPart> shown, MusicSays says, double width, double height, MusicMeasure measure)
    {
        var own = Fit(style, shown, says, width, height, measure);
        var (w, h) = (Math.Floor(width), Math.Floor(height));
        var wide = Laid(new Plan(shown, says, w, h, w + (2 * own.Side), h + own.Top + own.Foot, measure), style);
        return wide with { Spots = [.. wide.Spots.Select(s => s with { X = s.X - own.Side, Y = s.Y - own.Top })] };
    }

    /// <summary>
    /// [S-21083] How far the room <paramref name="button"/> is pressed in reaches past its ground, on each side: to 32, never out of the card nor
    /// into the next button's.
    /// </summary>
    public static (double Left, double Top, double Right, double Bottom) Reach(MusicLay lay, MusicSpot button, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(lay);
        ArgumentNullException.ThrowIfNull(button);
        if (button.Bare)
        {
            return default;
        }

        var most = Math.Max(0, (Pressed - button.Width) / 2);
        double Up(double room) => Math.Clamp(room, 0, most);
        var others = lay.Spots.Where(s => s != button && s.Slot is MusicSlot.Previous or MusicSlot.PlayPause or MusicSlot.Next).ToList();
        var before = others.Where(s => s != button && s.Right <= button.X).Select(s => (button.X - s.Right) / 2).DefaultIfEmpty(most).Min();
        var after = others.Where(s => s != button && s.X >= button.Right).Select(s => (s.X - button.Right) / 2).DefaultIfEmpty(most).Min();
        return (Up(Math.Min(before, button.X)), Up(button.Y), Up(Math.Min(after, width - button.Right)), Up(height - button.Bottom));
    }

    private static MusicLay Laid(Plan plan, MusicStyle style)
    {
        plan.Lay(style);
        return new MusicLay(plan.Spots, plan.Side, plan.Top, plan.Foot);
    }

    /// <param name="fw">The card's own width: with <paramref name="fh"/> it alone chooses the form and its parts.</param>
    /// <param name="fh">The card's own height.</param>
    /// <param name="w">The width the parts are laid out in: the card's, and the insets a transparent one takes back.</param>
    /// <param name="h">The same for the height.</param>
    private sealed class Plan(IReadOnlyCollection<MusicPart> shown, MusicSays says, double fw, double fh, double w, double h, MusicMeasure measure)
    {
        /// <summary>How much of a deck's room is the inset a transparent card took back: its form is judged without it.</summary>
        private double _taken = w - fw;

        /// <summary>What a transparent card's names have more room than the card's own.</summary>
        private double _wider = w - fw;

        /// <summary>[S-21086] A Cover card says its title on one line at every size: its band is the picture's foot, not a column.</summary>
        private bool _single;

        /// <summary>The names stand under the cover with one line for the title, a second where it is left: the whole card's width holds one of 32 letters.</summary>
        private bool _snug;

        /// <summary>[S-21082] Whether the title's second line has its room in this box, whatever the title.</summary>
        private bool Second => !_single && (fh >= Twice || (fw >= Skips && fh >= Block));

        /// <summary>[S-21082] The track's picture: in the least boxes it stands in the title's place. The note for a missing one never does.</summary>
        private bool Drawn => Pictured && says.Covered;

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

        /// <summary>[S-21088] The room of a time is the widest one the clock can write, never this track's: no part follows its length.</summary>
        private double LeftWidth => Math.Ceiling(measure(says.LeftWidest, Caption));

        private double AtWidth => Math.Ceiling(measure(says.ElapsedWidest, Caption));

        private List<MusicSlot> Keys => [.. new[] { (MusicPart.Previous, MusicSlot.Previous), (MusicPart.PlayPause, MusicSlot.PlayPause), (MusicPart.Next, MusicSlot.Next) }
            .Where(k => Has(k.Item1)).Select(k => k.Item2)];

        private List<MusicSlot> Play => Has(MusicPart.PlayPause) ? [MusicSlot.PlayPause] : [];

        public void Lay(MusicStyle style)
        {
            _single = style == MusicStyle.Cover && Pictured && says.Covered;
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
            else if (Named && fh >= LowTall && fh < Card && fw >= LowWide)
            {
                Sixty();
            }
            else if (fh < Card)
            {
                if (fh >= Tall(Caption) && (fw >= (!Named || Drawn ? Titles : RowTitlesBare) || (Named && !Pictured && Play.Count == 0 && fw >= Card)))
                {
                    Row();
                }
                else
                {
                    Low();
                }
            }
            else if (fw < Titles || (fw < Tile && fh >= Tile))
            {
                Stamp();
            }
            else if (style == MusicStyle.Cover && Pictured && says.Covered && fh >= CardForms.Of(CoverFrom))
            {
                if (fw <= CoverWidest * fh)
                {
                    Banded();
                }
                else if (fh < CoverSeeks)
                {
                    Flat();
                }
                else
                {
                    Panel();
                }
            }
            else if (Named && fh < Tile && fw < (Drawn ? Covers : Wide))
            {
                TwoLines();
            }
            else if (fw < Wide)
            {
                Tiled();
            }
            else if (fh < Tile)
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
            var side = fw < Tile ? Tight : Inset;
            var room = fw - (2 * side);
            var align = fw < Tile ? MusicAlign.Centre : MusicAlign.Start;
            if (fh >= Card && fw >= Wide && Fits(says.Nothing, Body, room))
            {
                Side = Inset;
                var hint = says.Hint.Length > 0 && Fits(says.Hint, Caption, room);
                var y = Middle(Card, Tall(Body) + (hint ? Tall(Caption) : 0));
                Spots.Add(Text(MusicSlot.Say, says.Nothing, Body, ColourRole.TextPrimary, Inset, y, w - (2 * Inset)));
                if (hint)
                {
                    Spots.Add(Text(MusicSlot.Hint, says.Hint, Caption, ColourRole.TextSecondary, Inset, y + Tall(Body), w - (2 * Inset)));
                }

                return;
            }

            // The words that fit whole, the larger step first; a box from 60 high may break them between words.
            var most = fh < Card ? 1 : 3;
            (string Words, TypeStep Step)[] said = [(says.Nothing, Body), (says.Nothing, Caption), (says.Nobody, Body), (says.Nobody, Caption)];
            foreach (var (words, step) in said)
            {
                var lines = Wraps(words, step, room, most + 1);
                var air = fh < Card ? 0 : 2 * side;
                if (fw < Card || lines > most || !Whole(words, step, room) || lines * Tall(step) > fh - air || (fh < Line && step == Body) || (fw < Tile && (step == Body || words == says.Nothing)))
                {
                    continue;
                }

                var top = fh >= Card && fw >= Tile;
                (Side, Top, Foot) = top ? (Inset, Inset, Inset) : (side, 0, 0);
                Spots.Add(Text(MusicSlot.Say, words, step, ColourRole.TextPrimary, side, top ? Inset : Middle(h, lines * Tall(step)), w - (2 * side), lines) with { Align = align });
                return;
            }

            Spots.Add(new MusicSpot(MusicSlot.Note, 0, 0, w, h));
        }

        // ---- the least boxes

        /// <summary>[S-21092] A line too short for a title: the cover with the play glyph beside it, or on it where the box is nearer a square.</summary>
        private void Low()
        {
            if (fw < 2 * fh)
            {
                Stamp();
                return;
            }

            if (Play.Count == 0)
            {
                Least(0, w);
                return;
            }

            var from = Drawn ? h : 0;
            if (Drawn)
            {
                Spots.Add(new MusicSpot(MusicSlot.Cover, 0, 0, h, h) { Edge = true });
            }

            Spots.Add(new MusicSpot(MusicSlot.PlayPause, from, 0, w - from, h) { Bare = true });
        }

        /// <summary>The one thing a box too small for two shows: the picture, else the play glyph, else the note.</summary>
        private void Least(double y, double tall)
        {
            var box = new MusicSpot(MusicSlot.Note, 0, y, w, y > 0 ? tall : h);
            Spots.Add(Drawn ? box with { Slot = MusicSlot.Cover, Edge = true } : Play.Count > 0 ? box with { Slot = MusicSlot.PlayPause, Bare = true } : box);
        }

        /// <summary>
        /// [S-21082] A small box as high as wide: the cover fills it and the play button stands on its corner; from 90 wide
        /// a taller one has the names under its cover. Without a picture the names stand over the button from 60 wide; narrower it stands alone in the middle.
        /// </summary>
        private void Stamp()
        {
            const double side = Tight;
            var covered = Drawn;
            if (fw < 2 * 20)
            {
                if (covered && Play.Count > 0 && fh >= 2 * 20)
                {
                    var square = Math.Min(w, h - 20);
                    Spots.Add(new MusicSpot(MusicSlot.Cover, 0, 0, w, square) { Edge = true });
                    Spots.Add(new MusicSpot(MusicSlot.PlayPause, 0, square, w, 20) { Bare = true });
                    return;
                }

                Least(0, h);
                return;
            }

            if (covered)
            {
                // The names from the width that holds more than a stub of one, the cover giving up its square for them and a short title's second line.
                var lines = fw < Titles || fh < Tile ? 0 : Math.Min(Names.Count, 2);
                var worded = lines > 0;
                var tall = worded ? Math.Min(w, h - ((lines + 1) * Tall(Caption)) - FamilySpace.S1) : h;
                Spots.Add(new MusicSpot(MusicSlot.Cover, 0, 0, w, tall) { Edge = true });
                if (Play.Count > 0)
                {
                    var over = Math.Min(side, Middle(tall, OnPicture));
                    Spots.Add(new MusicSpot(MusicSlot.PlayPause, w - side - OnPicture, tall - over - OnPicture, OnPicture, OnPicture));
                }

                if (worded)
                {
                    Words(side, tall + FamilyShape.Stroke, w - (2 * side), h - tall - FamilyShape.Stroke, Caption, Caption, most: lines);
                }

                return;
            }

            var button = Play.Count == 0 ? 0 : Math.Min(fw, fh) >= Button + Gap ? Button : OnPicture;
            var under = button > 0 ? button + FamilySpace.S1 : 0;
            if (Named && fw >= Card && fh >= Card && fh >= (2 * side) + under + Tall(Caption))
            {
                (Side, Top, Foot) = (side, side, side);
                // The box's own room says how many names stand, a transparent card's has no more of them.
                var most = fh >= (2 * side) + under + (2 * Tall(Caption)) ? 2 : 1;
                var end = Words(side, side, w - (2 * side), h - (2 * side) - under, Caption, Caption, most);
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
            else if (Named && fw >= Card)
            {
                (Side, Top, Foot) = (side, side, side);
                Words(side, side, w - (2 * side), h - (2 * side), Caption, Caption);
            }
            else
            {
                Least(0, h);
            }
        }

        /// <summary>
        /// [S-21082] [S-21092] The low line, one ladder by its width at 20 and at 30 high: the title, from 130 the play button, the cover from 190,
        /// the artist from 280, the time left from 560. Under 30 high it is a line of Caption and the cover fills its end.
        /// </summary>
        private void Row()
        {
            var strip = fh < Line;
            var narrow = strip || fw < Wide;
            var side = narrow ? Tight : Inset;
            Side = side;
            var end = w - side;
            if (Play.Count > 0 && (!Named || fw >= RowKeys))
            {
                var size = strip ? 20 : InLine;
                end -= size;
                Spots.Add(strip ? new MusicSpot(MusicSlot.PlayPause, end, 0, size, h) { Bare = true } : new MusicSpot(MusicSlot.PlayPause, end, Middle(h, size), size, size));
                end -= strip ? FamilyShape.Stroke : narrow ? FamilySpace.S1 : Gap;
            }

            var x = side;
            if ((Drawn && fw >= RowCovers) || RowCover)
            {
                var cover = strip ? h : 20;
                x = strip && w <= fw ? 0 : side;
                Spots.Add(new MusicSpot(MusicSlot.Cover, x, Middle(h, cover), cover, cover) { Edge = strip });
                x += cover + (strip ? side : Gap);
            }

            var text = Middle(h, Tall(Caption)) + (strip ? 0 : 1);
            if (Left && LeftWidth <= end - x && (fw >= RoomyRow || (!Named && Play.Count == 0)))
            {
                Spots.Add(Text(MusicSlot.Left, says.Left, Caption, ColourRole.TextSecondary, end - LeftWidth, text, LeftWidth) with { Align = MusicAlign.End });
                end -= LeftWidth + Gap;
            }

            if (!Named)
            {
                return;
            }

            var step = narrow ? CaptionStrong : Strong;
            var room = end - x;
            var second = Names.Count > 1 && fw >= Artists ? Names[1] : string.Empty;

            // The artist has its place whatever the title: at least a third of the line.
            var wide = second.Length == 0 ? room : Math.Min(Math.Floor(room * 2 / 3), Math.Ceiling(measure(Names[0], step)));
            Spots.Add(Text(MusicSlot.Title, Names[0], step, ColourRole.TextPrimary, x, Middle(h, Tall(step)), wide));
            if (second.Length > 0)
            {
                // One lower than its own middle in a Body line: the smaller line's letters stand on the title's line.
                Spots.Add(Text(MusicSlot.Byline, second, Caption, ColourRole.TextSecondary, x + wide + Gap, text, room - wide - Gap));
            }
        }

        // ---- the 60 high line and the tile

        /// <summary>
        /// [S-21082] A 60 high card too narrow for the title beside its button: the title has the whole line, from 140 wide with the cover as high as it
        /// before it, and the button stands at the end of the artist's. Under 114 wide a short title may take two lines, and the running line
        /// comes where the card is high enough for them.
        /// </summary>
        private void TwoLines()
        {
            var side = Side = fw < Tile ? Tight : Inset;
            var room = w - (2 * side);
            var second = Names.Count > 1 ? Names[1] : string.Empty;
            const double cover = 20;
            var first = fw < Wide ? CaptionStrong : Strong;
            var covered = Drawn && fw >= PairCovers;
            var brief = fw >= Tile && fw < Brief;
            var two = brief && Halved(first, room);
            var lead = covered ? Math.Max(cover, Tall(first)) : Tall(first) * (two ? 2 : 1);
            var gap = two ? 0 : FamilyShape.Stroke;
            var row = Math.Max(Play.Count > 0 ? InLine : 0, second.Length > 0 ? Tall(Caption) : 0);
            // On two title lines the button keeps under it what it is pressed in.
            var y = two ? Math.Max(0, Card - lead - row - ((Pressed - InLine) / 2)) : Middle(Card - LineFoot, lead + (row > 0 ? gap + row : 0));
            var before = 0d;
            if (covered)
            {
                Spots.Add(new MusicSpot(MusicSlot.Cover, side, y + Middle(lead, cover), cover, cover));
                before = cover + Tight;
            }

            Spots.Add(Text(MusicSlot.Title, Names[0], first, ColourRole.TextPrimary, side + before, y + Middle(lead, Tall(first) * (two ? 2 : 1)), room - before, two ? 2 : 1));
            y += lead + gap;
            if (Play.Count > 0)
            {
                Spots.Add(new MusicSpot(MusicSlot.PlayPause, w - side - InLine, y + Middle(row, InLine), InLine, InLine));
                room -= InLine + FamilySpace.S1;
            }

            if (second.Length > 0)
            {
                Spots.Add(Text(MusicSlot.Byline, second, Caption, ColourRole.TextSecondary, side, y + Middle(row, Tall(Caption)), room));
            }

            if (fw >= Tile && (!brief || fh >= CardForms.Of(70)))
            {
                Runs(two ? y + row - FamilyShape.Stroke : Card - LineFoot - Gap);
            }
        }

        /// <summary>[S-21082] The 60 high line with its running line, kept at the top of a card up to 100; in a lower one its parts alone, in the middle.</summary>
        private void Sixty()
        {
            Side = Inset;
            var low = fh < Card;
            var middle = low ? Math.Floor(h / 2) : Math.Floor(Card / 2) - FamilyShape.Stroke;
            var x = Inset;
            var end = LeftBefore(EndKeys(fw >= Skips ? Keys : Play, middle - (Button / 2)), middle);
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

            Pair(x, middle, end - x, album: fw >= Albums);
            if (!low)
            {
                Runs(Card - LineFoot - Gap);
            }
        }

        /// <summary>[S-21092] From 400 wide, on a line under 100 high from 490, the time left stands before the buttons; where what stands before it ends.</summary>
        private double LeftBefore(double end, double middle)
        {
            if (fw < (fh < Tile ? RoomyLine : Roomy) || !Left)
            {
                return end;
            }

            var right = end < w - Inset ? end - FamilySpace.S1 : end;
            Spots.Add(Text(MusicSlot.Left, says.Left, Caption, ColourRole.TextSecondary, right - LeftWidth, middle - Math.Floor(Tall(Caption) / 2), LeftWidth) with { Align = MusicAlign.End });
            return right - LeftWidth - Gap;
        }

        /// <summary>
        /// [S-21082] A tile: the cover and the play button on its first line, the names under them; from 160 high the cover over the names, as
        /// large as the tile lets it, and the time left at the end of the button's line. The running line follows the last of them. A tall one says the
        /// album too, and the time left under the line where the button leaves it no room; from 160 wide and 260 high the slider is in the line's place.
        /// </summary>
        private void Tiled()
        {
            const double inset = Inset;
            (Side, Top, Foot) = (inset, inset, LineFoot - Rail);
            var foot = h - LineFoot - Gap;
            var room = w - (2 * inset);
            if (fh < Block || !Pictured)
            {
                // The least tile holds a short title's two lines by standing closer.
                var close = fw < Brief && fh < CardForms.Of(116);
                var (top, line, gap) = close ? (Gap, Button, FamilySpace.S1) : (inset, TileCover, Gap);
                foot += close ? FamilySpace.S1 : 0;
                Top = top;
                if (Pictured)
                {
                    Spots.Add(new MusicSpot(MusicSlot.Cover, inset, top, line, line));
                }

                if (Play.Count > 0)
                {
                    Spots.Add(new MusicSpot(MusicSlot.PlayPause, Pictured ? w - inset - Button : inset, top + ((line - Button) / 2), Button, Button));
                }

                var first = Pictured || Play.Count > 0 ? top + line : top - gap;
                if (!Pictured && fh >= Block)
                {
                    LeftAtEnd(top, line, Play.Count > 0 ? Button + FamilySpace.S1 : 0);
                }

                Runs(Named ? Words(inset, first + gap, room, foot - first - gap, Caption, Caption) : first);
                return;
            }

            var keys = fw < Wide ? Play : Fitting;
            var timed = Left && fw - (2 * inset) - LeftWidth >= (Play.Count > 0 ? Button + FamilySpace.S1 : 0);
            var row = keys.Count > 0 ? Button : timed ? Tall(Caption) : 0;
            var under = row > 0 ? Gap + row : 0;

            // As large at every width, so none wider has less: the names' room is the 14 title's, with its second line's from where that has its
            // place, and the cover waits for it rather than give it up again.
            var free = fh - LineFoot - Gap - under - Inset - (Named ? Gap + (fw < Brief ? 2 * Tall(Caption) : Tall(Strong)) + (Names.Count > 1 ? Tall(Caption) : 0) : 0);
            var tall = Named ? Math.Min(Held(HighDeck), Math.Max(free - Tall(Strong) - Tall(Caption), Math.Min(free, free - fh + Twice - Tall(Strong)))) : free;
            tall = Math.Min(fw - (2 * inset), tall) + Math.Min(w - fw, h - fh);
            Spots.Add(new MusicSpot(MusicSlot.Cover, inset, inset, tall, tall));
            var last = inset + tall;
            if (Named)
            {
                last = Words(inset, last + Gap, room, foot - under - last - Gap, fw < Wide ? Caption : Strong, Caption, most: fw >= Covers || fh >= AlbumOwn ? 3 : 2, joins: fw >= Covers);
            }

            if (row > 0)
            {
                LeftAtEnd(last + Gap, row, StartKeys(keys, inset, last + Gap) + (keys.Count > 0 ? FamilySpace.S1 : 0) - inset);
                last += under;
            }

            if (Progress && Named && fw >= Wide && fh >= SeeksInPlace)
            {
                Spots.Add(new MusicSpot(MusicSlot.Slider, inset, last + FamilySpace.S1, room, SliderBand));
                return;
            }

            Runs(last);
            if (Left && !timed && fh >= SeeksInPlace && LeftWidth <= fw - (2 * inset))
            {
                Spots.Add(Text(MusicSlot.Left, says.Left, Caption, ColourRole.TextSecondary, inset, last + (Progress ? Gap + Rail + FamilySpace.S1 : Gap), LeftWidth));
            }
        }

        /// <summary>[S-21085] The cover a card narrower than the large forms holds over its names with their second line and the album's, over a deck this high.</summary>
        private double Held(double deck)
            => Math.Min(CoverHeld, Math.Max(SeeksNarrow, fh) - (3 * Inset) - Follow - deck - (2 * Tall(Strong)) - (2 * Tall(Caption)));

        /// <summary>A deck with its times over its buttons.</summary>
        private static double HighDeck => SliderBand + Tall(Caption) + FamilySpace.S1 + Button;

        /// <summary>The time left on the right inset of a line of buttons that take <paramref name="before"/> of it, where the card holds both.</summary>
        private void LeftAtEnd(double y, double row, double before)
        {
            if (Left && fw - (2 * Inset) - LeftWidth >= before)
            {
                Spots.Add(Text(MusicSlot.Left, says.Left, Caption, ColourRole.TextSecondary, w - Inset - LeftWidth, y + Middle(row, Tall(Caption)), LeftWidth) with { Align = MusicAlign.End });
            }
        }

        // ---- the larger cards

        /// <summary>
        /// [S-21082] [S-21084] [S-21085] From 160 x 100: the 60 high line's head with the buttons under it, then the deck, then the cover as
        /// large as the box lets it. [S-21093] The deck follows what stands over it; the bare room is at the card's foot.
        /// </summary>
        private void Panel()
        {
            (Side, Top, Foot) = (Inset, Inset, Inset);
            var full = fw >= Skips;
            var room = w - (2 * Inset);
            var deck = DeckHeight(room);

            // [S-21085] A narrow card is the tile's form until it holds as large a cover over a slider.
            var narrow = !full && Named && Pictured;
            if (narrow && fh >= Block && fh < SeeksNarrow)
            {
                Tiled();
                return;
            }

            if ((narrow && fh < Block) || fh < Math.Max(Seeks, (2 * Inset) + HeadTall + Follow + deck))
            {
                Buttons();
                return;
            }

            if (full && fh < Block)
            {
                Head(Inset);
                Deck(Inset, room, Inset + HeadTall + Follow);
                return;
            }

            var large = fw >= Large;
            var played = says.Player.Length > 0 && Named && fh >= (large ? Played : PlayedNarrow);

            // The column holds a title of 32 letters whole, and a third of the card.
            var least = Math.Max(Math.Floor(fw / 3), Math.Max(Column - (3 * Inset), Math.Min(TitledColumn, fw - CoverHeld - (3 * Inset))));

            const int most = 3;

            // Beside the cover, or under it where that lets the cover be the larger one; a card too narrow for a column has it over them only.
            // The names' room under a cover is the largest card's at every width, so the cover of a wider one is never the smaller.
            var names = !Named ? 0 : Inset + ((Second ? 2 : 1) * Tall(FamilyType.Title)) + (Math.Min(Names.Count - 1, 2) * Tall(Body)) + (says.Player.Length > 0 ? FamilySpace.S1 + Tall(Caption) : 0);
            double Under(double tall) => tall - Inset - deck - Follow;
            double Beside(double wide, double tall) => !Named ? Math.Clamp(Math.Min(Under(tall) - Inset, wide - NarrowColumn), Small, full ? double.PositiveInfinity : NarrowCover)
                : large ? Math.Min(Under(tall) - Inset, wide - least - (3 * Inset))
                : Math.Min(Under(tall) - Inset, CoverHeld + wide - fw);
            var over = Math.Min(fw - (2 * Inset), Math.Max(Under(fh) - Inset - names, Named && !large && fh >= SeeksNarrow ? Held(deck) : 0));
            var above = over >= Small && (narrow || over > Beside(fw, fh) || (Named && !large && fh >= SeeksNarrow));

            // The title takes 20 where a title of 32 letters stands whole at it on two lines, and all the names with it: under the cover, from where it is
            // larger than the least one beside a title at 20. Without the cover the same, so the cover never sets it smaller.
            var (first, second) = large && (_single || (fh >= Twice && (fw >= Titled || (above && over > Titled - TitledColumn - (3 * Inset))))) ? (FamilyType.Title, Body) : (Strong, Caption);

            // The names go under the cover it has beside them as soon as one line of each stands there: a card much higher than its cover would
            // be bare under them.
            var held = Beside(fw, fh);
            if (!above && !_single && full && Named && (3 * Inset) + held + Tall(first) + (Names.Count > 1 ? Tall(second) : 0) + (played ? FamilySpace.S1 + Tall(Caption) : 0) <= Under(fh) + Inset)
            {
                (above, over, _snug) = (true, held, true);
            }

            // A card much wider than high: the cover takes the whole height, the rest stands in the column at its right, until the deck under
            // both leaves the cover as large.
            var tallest = Math.Min(fh - (2 * Inset), fw - least - (3 * Inset));
            var beside = fw - tallest - (3 * Inset);
            if (Pictured && !above && fw >= Acrosses && tallest > Beside(fw, fh) && fh >= (2 * Inset) + ((Second ? 2 : 1) * Tall(first)) + Tall(second) + Follow + DeckHeight(beside + _taken) && Both(beside + _taken))
            {
                // The cover takes what a transparent card gains; the column is as wide as before.
                var side = tallest + Math.Min(w - fw, h - fh);
                (_taken, _wider) = (0, 0);
                var x = side + (2 * Inset);
                var column = w - x - Inset;
                Spots.Add(new MusicSpot(MusicSlot.Cover, Inset, Inset, side, side));
                var end = Words(x, Inset, column, fh - (2 * Inset) - DeckHeight(column) - Follow, first, second, most, played, joins: fw >= AlbumJoins);
                Deck(x, column, Named ? end + Follow : Inset);
                return;
            }

            var foot = Under(h);
            var content = 0d;
            if (Pictured && above)
            {
                var side = over + Math.Min(w - fw, h - fh);
                Spots.Add(new MusicSpot(MusicSlot.Cover, Inset, Inset, side, side));
                content = Named ? Words(Inset, side + (2 * Inset), room, foot - side - (2 * Inset), first, second, most, played, joins: fw >= AlbumJoins) : Inset + side;
            }
            else
            {
                var side = RowCover ? Beside(w, h) : 0;
                var x = Inset;
                if (side > 0)
                {
                    Spots.Add(new MusicSpot(MusicSlot.Cover, Inset, Inset, side, side));
                    x += side + (side > Small ? Inset : Gap);
                    _wider -= side - held;
                }

                content = Math.Max(Inset + side, Words(x, Inset, w - Inset - x, Under(fh) - Inset, first, second, most, played, joins: fw >= AlbumJoins));
            }

            Deck(Inset, room, content + Follow);
        }

        /// <summary>[S-21092] All three buttons where they fit beside the time left, else play alone: the time was there first.</summary>
        private List<MusicSlot> Fitting => KeysWidth(Keys) - (2 * Overhang) + (Left ? LeftWidth + Overhang + FamilySpace.S1 : 0) <= fw - (2 * Inset) ? Keys : Play;

        /// <summary>The head with the buttons under it and the time left at their end: the card is not yet high enough to seek in.</summary>
        private void Buttons()
        {
            (Top, Foot) = (Inset - FamilyShape.Stroke, LineFoot - Rail);
            Head(Inset - FamilyShape.Stroke);
            var y = Math.Min(h - LineFoot - Gap - Button, Inset - FamilyShape.Stroke + HeadTall + Follow);
            LeftAtEnd(y, Button, StartKeys(Fitting, Inset, y) + FamilySpace.S1 - Inset);
            Runs(y + Button);
        }

        /// <summary>
        /// [S-21092] Which parts a row shows is the box's alone, never the song's, and a title too long for its room is cut. The note of a missing
        /// picture stands from 210 wide, and from 100 high as in the tile. A card that says no name has nothing it could give way to.
        /// </summary>
        private bool RowCover => Pictured && (fw >= Covers || !Named || fh >= Tile);

        /// <summary>The head: the cover, or its two lines where larger text makes them the higher.</summary>
        private static double HeadTall => Math.Max(Small, Tall(Strong) + Tall(Caption));

        private void Head(double y)
        {
            var x = Inset;
            if (RowCover && Named && fw < Covers)
            {
                // Beside the larger cover the title would be cut: one as high as its line, the artist under both.
                const double cover = 20;
                Spots.Add(new MusicSpot(MusicSlot.Cover, x, y + Middle(Tall(Strong), cover), cover, cover));
                Spots.Add(Text(MusicSlot.Title, Names[0], Strong, ColourRole.TextPrimary, x + cover + Tight, y, w - (2 * Inset) - cover - Tight));
                if (Names.Count > 1)
                {
                    Spots.Add(Text(MusicSlot.Byline, Names[1], Caption, ColourRole.TextSecondary, x, y + Tall(Strong), w - (2 * Inset)));
                }

                return;
            }

            if (RowCover)
            {
                Spots.Add(new MusicSpot(MusicSlot.Cover, Inset, y + Middle(HeadTall, Small), Small, Small));
                x += Small + Gap;
            }

            Pair(x, y + Math.Floor(HeadTall / 2), w - Inset - x, album: fw >= HeadAlbums);
        }

        // ---- the Cover style

        /// <summary>[S-21086] The picture from edge to edge down to a band on the card's own ground; nothing lies over it but the least card's button.</summary>
        private void Banded()
        {
            var seeks = fh >= CoverSeeks;
            var large = seeks && fw >= BandWide;
            var first = fw < Wide ? Caption : large ? FamilyType.Title : Strong;
            var brief = fw < Brief;
            var names = !Named ? 0 : ((brief ? 2 : 1) * Tall(first)) + (Names.Count > 1 || large ? Tall(Caption) : 0);
            var room = w - (2 * Inset);
            if (!seeks)
            {
                var small = fw < BandKeys;
                var pressed = small ? [] : fw >= Skips ? Keys : Play;
                var band = !Named && pressed.Count == 0 ? 0 : CardForms.Of(small ? 44 : 56) + (brief && Named ? Tall(first) : 0);
                var foot = h - band;
                Spots.Add(new MusicSpot(MusicSlot.Cover, 0, 0, w, foot) { Edge = true });
                if (Progress)
                {
                    Spots.Add(new MusicSpot(MusicSlot.Line, 0, Math.Min(foot, h - Rail), w, Rail));
                }

                if (small && Play.Count > 0)
                {
                    Spots.Add(new MusicSpot(MusicSlot.PlayPause, w - Tight - OnPicture, foot - Tight - OnPicture, OnPicture, OnPicture));
                }

                if (band > 0)
                {
                    var middle = foot + Rail + Math.Floor((band - Rail) / 2);
                    Pair(Inset, middle, LeftBefore(EndKeys(pressed, middle - (Button / 2)), middle) - Inset, album: fw >= CoverFull, first, wraps: brief);
                }

                return;
            }

            const double pad = 10;
            if (fw >= CoverFull)
            {
                var row = Math.Max(names, Keys.Count > 0 ? Button : 0);
                var times = Progress ? SliderBand : At || Left ? Tall(Caption) : 0;
                var between = row > 0 && times > 0 ? Gap : 0;
                var top = Picture(row + between + times, pad);
                var middle = top + Math.Floor(row / 2);
                Pair(Inset, middle, EndKeys(Keys, middle - (Button / 2)) - Inset, album: true, first, played: large);
                Times(top + row + between, times, Inset, room);
                return;
            }

            var fits = Fitting;
            var keyed = fits.Count > 0 || Left;
            var slider = Progress ? SliderBand + (names > 0 ? FamilySpace.S1 : 0) : 0;
            var spaced = keyed && slider + names > 0 ? FamilySpace.S1 : 0;
            var y = Picture(names + slider + spaced + (keyed ? Button : 0), pad);
            Pair(Inset, y + Math.Floor(names / 2), room, album: fw >= AlbumJoins, first, wraps: brief);
            if (Progress)
            {
                Spots.Add(new MusicSpot(MusicSlot.Slider, Inset, y + names + slider - SliderBand, room, SliderBand));
            }

            if (keyed)
            {
                y += names + slider + spaced;
                LeftAtEnd(y, Button, StartKeys(fits, Inset, y) + FamilySpace.S1 - Inset);
            }
        }

        /// <summary>
        /// [S-21086] A Cover card too flat for its band and too low to seek in: the picture square at its left, as high as the running line lets
        /// it, the names and the buttons beside it. It says no more than the band a higher card has.
        /// </summary>
        private void Flat()
        {
            (Side, Top, Foot) = (Inset, Inset, LineFoot - Rail);
            var side = h - Inset - Gap - LineFoot;
            _wider -= h - fh;
            var x = side + (2 * Inset);
            Spots.Add(new MusicSpot(MusicSlot.Cover, Inset, Inset, side, side));
            var full = fw >= Skips;
            Pair(x, Inset + Math.Floor(HeadTall / 2), w - Inset - x, album: fw >= CoverFull);
            var y = Math.Min(Inset + side - Button, Named ? Inset + HeadTall + Follow : Inset);
            var end = StartKeys(full ? Keys : Play, x, y);
            if (fw >= Roomy)
            {
                LeftAtEnd(y, Button, end + FamilySpace.S1 - Inset);
            }

            Runs(h);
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
            var side = fw < Tile ? Tight : Inset;
            var keys = Keys;
            if (keys.Count > 0)
            {
                var room = w - (2 * Inset);
                if (fw >= Wide && fh >= DeckHeight(room) + (2 * Inset) && (Progress || At || Left))
                {
                    (Side, Top, Foot) = (Inset, Inset, Inset);
                    Deck(Inset, room, Middle(h, DeckHeight(room)));
                    return;
                }

                double Across(double button) => (keys.Count * button) + ((keys.Count - 1) * FamilySpace.S1);
                var bare = fh < Line || fw < Line;
                var size = bare ? 20 : Math.Min(fw, fh) >= Small ? Button : InLine;
                if (Across(size) > w && Play.Count > 0)
                {
                    keys = Play;
                }

                keys = [.. keys.Take(Math.Max(1, (int)((w + FamilySpace.S1) / (size + FamilySpace.S1))))];

                // [S-21083] Alone they stand at the right end, a skip glyph's ink on the inset, as on every line; in a box too small for that in the middle.
                var ends = fw >= Tile && !Progress && !At && !Left;
                var inset = fw < Wide && fh < Card ? Tight : Inset;
                var x = ends ? w - inset + (keys[^1] == MusicSlot.PlayPause ? 0 : (size - FamilyShape.Icon) / 2) - Across(size) : Middle(w, Across(size));
                foreach (var key in keys)
                {
                    Spots.Add(keys.Count == 1 && bare && !ends ? new MusicSpot(key, 0, 0, w, h) { Bare = true } : new MusicSpot(key, x, Middle(h, size), size, size) { Bare = bare });
                    x += size + FamilySpace.S1;
                }

                Side = ends ? inset : 0;
                if (fh >= Card && fw >= Card && !ends)
                {
                    Side = side;
                    Runs(Middle(h, size) + size);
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
                Spots.Add(fh < Line ? new MusicSpot(MusicSlot.Line, x, Middle(h, Rail), end - x, Rail) : new MusicSpot(MusicSlot.Slider, x, y, end - x, SliderBand));
            }
        }

        // ---- the parts the forms share

        /// <summary>[S-21084] Whether a deck stands its times over its buttons: judged by the card's own box, and by the room the widest time needs beside them.</summary>
        private bool DeckNarrow(double wide)
        {
            var own = wide - _taken;
            return own < DeckWide || (Keys.Count > 0 && Middle(own, KeysWidth(Keys)) < Math.Max(At ? AtWidth : 0, Left ? LeftWidth : 0));
        }

        /// <summary>Whether both times stand on one line of a deck this wide.</summary>
        private bool Both(double wide) => !At || !Left || AtWidth + Gap + LeftWidth <= wide - _taken;

        private double DeckHeight(double wide)
        {
            var slider = Progress ? SliderBand : 0;
            var times = At || Left ? Tall(Caption) : 0;
            var keys = Keys.Count > 0 ? Button : 0;
            if (DeckNarrow(wide))
            {
                return slider + times + (keys > 0 && slider + times > 0 && fh >= CardForms.Of(164) ? FamilySpace.S1 : 0) + keys;
            }

            var row = Math.Max(times, keys);
            return slider + (slider > 0 && row > 0 ? FamilySpace.S1 : 0) + row;
        }

        /// <summary>[S-21084] The seek slider over its times and buttons, from <paramref name="y"/> down.</summary>
        private void Deck(double x, double wide, double y)
        {
            var foot = y + DeckHeight(wide);
            if (Progress)
            {
                Spots.Add(new MusicSpot(MusicSlot.Slider, x, y, wide, SliderBand));
                y += SliderBand;
            }

            var narrow = DeckNarrow(wide);
            var keys = Keys;
            var row = narrow || keys.Count == 0 ? Tall(Caption) : Button;
            if (!narrow && Progress && (At || Left || keys.Count > 0))
            {
                y += FamilySpace.S1;
            }

            var text = y + Middle(row, Tall(Caption));
            // Where larger text leaves no room for both times the elapsed one goes first.
            if (At && Both(wide))
            {
                Spots.Add(Text(MusicSlot.Elapsed, says.Elapsed, Caption, ColourRole.TextSecondary, x, text, AtWidth));
            }

            if (Left)
            {
                Spots.Add(Text(MusicSlot.Left, says.Left, Caption, ColourRole.TextSecondary, x + wide - LeftWidth, text, LeftWidth) with { Align = MusicAlign.End });
            }

            if (keys.Count > 0 && (Progress || At || Left))
            {
                Place(keys, x + Middle(wide, KeysWidth(keys)), foot - Button);
            }
            else
            {
                // With no slider and no time over or beside them they stand under the names' start.
                StartKeys(keys, x, foot - Button);
            }
        }

        /// <summary>
        /// [S-21093] The running line, 8 under <paramref name="bottom"/>, the foot of what it belongs to, and never lower than at the card's
        /// foot: a card higher than its content has its bare room under the line.
        /// </summary>
        private void Runs(double bottom)
        {
            if (Progress)
            {
                Spots.Add(new MusicSpot(MusicSlot.Line, Side, Math.Min(h - LineFoot, bottom + Gap), w - (2 * Side), Rail));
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
            if (keys.Count == 0)
            {
                return w - Inset;
            }

            var end = w - Inset;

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
        /// [S-21087] The title over one line of the rest, centred on <paramref name="middle"/>: the artist, and in a card wide enough the
        /// album and the player after it, one text that may end in an ellipsis.
        /// </summary>
        private void Pair(double x, double middle, double room, bool album, TypeStep? lead = null, bool played = false, bool wraps = false)
        {
            if (!Named || room <= 0)
            {
                return;
            }

            var first = lead ?? Strong;
            var under = Names.Skip(1).Take(album ? 2 : 1).ToList();
            if (played && says.Player.Length > 0)
            {
                under.Add(says.Player);
            }

            var lines = wraps && Halved(first, room) ? 2 : 1;
            var y = middle - Math.Floor(((lines * Tall(first)) + (under.Count > 0 ? Tall(Caption) : 0)) / 2);
            Spots.Add(Text(MusicSlot.Title, Names[0], first, ColourRole.TextPrimary, x, y, room, lines));
            if (under.Count > 0)
            {
                Spots.Add(Text(MusicSlot.Byline, Joined(under, Caption, room - _wider), Caption, ColourRole.TextSecondary, x, y + (lines * Tall(first)), room));
            }
        }

        /// <summary>
        /// [S-21087] The names on one line, each after the first only where <see cref="Said"/> letters of it (or all of a shorter one) stand in
        /// <paramref name="room"/>: one or two letters say nothing, so it leaves with its separator and the line ends with the name before it. A
        /// transparent card asks with the card's own room, so it says the same.
        /// </summary>
        private string Joined(IEnumerable<string> names, TypeStep step, double room)
        {
            var line = string.Empty;
            foreach (var name in names)
            {
                if (line.Length == 0)
                {
                    line = name;
                    continue;
                }

                var next = $"{line} · {name}";
                if (Fits(next, step, room))
                {
                    line = next;
                    continue;
                }

                // Cut inside this name, so nothing stands after it.
                return name.Length > Said && Fits($"{line} · {name[..Said]}…", step, room) ? next : line;
            }

            return line;
        }

        /// <summary>The fewest letters of a name behind another that still say it.</summary>
        private const int Said = 8;

        /// <summary>
        /// [S-21087] The names under each other in <paramref name="tall"/>: the title, the artist, the album, the player. [S-21082] From
        /// <see cref="Twice"/> on the title's second line has its room before the player and the album's own line, whether this title needs it or
        /// not, so no part waits for a short title. Returns their foot. A small card has two lines (<paramref name="most"/>); where
        /// <paramref name="joins"/>, a name without a line of its own follows the last one that has.
        /// </summary>
        private double Words(double x, double y, double room, double tall, TypeStep first, TypeStep second, int most = 2, bool played = false, bool joins = false)
        {
            if (!Named || tall < Tall(first))
            {
                return y;
            }

            var left = tall - Tall(first);
            var wanted = Math.Min(most, Names.Count) - 1;
            int Lines(double free) => Math.Clamp((int)(free / Tall(second)), 0, wanted);
            var held = Second && !_snug ? Tall(first) : 0;
            var extra = FamilySpace.S1 + Tall(Caption);
            var player = played && left - held - extra >= Math.Min(wanted, 1) * Tall(second);
            left -= player ? extra : 0;
            var lines = Math.Max(Lines(left - held), Math.Min(1, Lines(left)));
            left -= lines * Tall(second);

            var two = left >= Tall(first) && (Second ? Wraps(Names[0], first, room, 2) > 1 && Whole(Names[0], first, room) : Halved(first, room));
            Spots.Add(Text(MusicSlot.Title, Names[0], first, ColourRole.TextPrimary, x, y, room, two ? 2 : 1));
            y += Tall(first) * (two ? 2 : 1);
            for (var i = 1; i <= lines; i++)
            {
                Spots.Add(Text(i == 1 ? MusicSlot.Byline : MusicSlot.Album, i == lines && joins ? Joined(Names.Skip(i), second, room - _wider) : Names[i], second, ColourRole.TextSecondary, x, y, room));
                y += Tall(second);
            }

            if (player)
            {
                Spots.Add(Text(MusicSlot.Player, says.Player, Caption, ColourRole.TextTertiary, x, y + FamilySpace.S1, room));
                y += extra;
            }

            return y;
        }

        /// <summary>
        /// [S-21092] Whether a card narrower than <see cref="Brief"/> says its title on two lines, broken between words, because one that wide has it
        /// whole on one. A longer title is cut on one, as it is there.
        /// </summary>
        private bool Halved(TypeStep step, double room)
            => fw < Brief && Fits(Names[0], step, Brief - (2 * Inset)) && Wraps(Names[0], step, room, 2) > 1 && Whole(Names[0], step, room);

        /// <summary>By the width as it is: rounded up, a title a hair narrower than its room had a second line kept free and drew one.</summary>
        private bool Fits(string text, TypeStep step, double room) => measure(text, step) <= room;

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
