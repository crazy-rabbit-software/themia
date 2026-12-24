using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.RecycleBin;

/// <summary>[S-21694] A part of the Recycle Bin's card.</summary>
public enum BinPart
{
    /// <summary>"Recycle Bin", or "Bin".</summary>
    Name,

    /// <summary>The bin's glyph in a line with no room for a name.</summary>
    Mark,

    /// <summary>The size with its unit, or the word standing for it.</summary>
    Figure,

    /// <summary>"37 items".</summary>
    Count,

    /// <summary>The size's figure in a box too narrow for its unit beside it.</summary>
    Number,

    /// <summary>The unit under that figure.</summary>
    Unit,

    /// <summary>What the size comes from, else the oldest.</summary>
    Line,

    /// <summary>The oldest, where the cause stands in the line.</summary>
    Oldest,

    /// <summary>"The Recycle Bin is empty", in place of the block.</summary>
    Message,

    /// <summary>"Largest".</summary>
    LargestHead,

    /// <summary>"Deleted last".</summary>
    LastHead,

    /// <summary>The rows, the largest first.</summary>
    Largest,

    /// <summary>The rows, the last deleted first.</summary>
    Last,
}

/// <summary>Where a text stands in its box.</summary>
public enum BinSide
{
    Left,
    Middle,
    Right,
}

/// <summary>[S-21694] One part where the rule puts it: its box, its words and their step (a list has neither), a figure's unit.</summary>
public readonly record struct BinPlace(BinPart Part, GraphBox Box, string Text = "", TypeStep Step = default, BinSide Side = BinSide.Left, string Unit = "");

/// <summary>[S-21694] What the rule measures a text by: its width on a step, whole.</summary>
public delegate double BinRuler(string text, TypeStep step);

/// <summary>
/// [S-21694] [S-21695] The one rule of the Recycle Bin's card: which parts show in a box, where, on which step. A strip is a line of
/// Caption, a row a line of Body, a small square a stack in its middle, a tile the size on the inset; from 180 by 90 the card has the
/// title bar and under it the block that does not scroll (the size and the count on one base line, its context), then the
/// rows. A larger card never says less nor says it smaller. Pure: whole DIPs, no WinUI type.
/// </summary>
public static class BinCard
{
    /// <summary>The block under the title bar.</summary>
    public static double Block => CardForms.Of(60);

    /// <summary>A row of the lists, and the heading over one.</summary>
    public static double Row => CardForms.Of(40);

    public static double Heading => CardForms.Of(30);

    /// <summary>The side of a card one line high, and of one that has only its figure.</summary>
    private const double LineSide = 5, BareSide = FamilySpace.LeastInset;

    /// <summary>The glyph in a line, as tall as its letters' step.</summary>
    public static double MarkSide => CardForms.Of(FamilyType.CaptionSize);

    /// <summary>[S-21694] The least card with the title bar.</summary>
    public static (double Width, double Height) Barred => (CardForms.Of(180), CardForms.Of(90));

    /// <summary>[S-21695] The least height with rows under the block.</summary>
    public static double Listed => CardForms.Of(130);

    /// <summary>[S-21694] Whether a card of this size has the title bar and the block (the bar may be hidden or at the foot).</summary>
    public static bool Large(double width, double height) => width >= Barred.Width && height >= Barred.Height;

    /// <summary>[S-21690] Whether a card of this size says something of the items: the least with a line of context.</summary>
    public static bool SaysItems(double width, double height) => width >= CardForms.Narrow && height >= Barred.Height;

    /// <summary>
    /// The parts of a card <paramref name="width"/> by <paramref name="height"/> whose body is <paramref name="room"/> high under its
    /// bar (the whole height where there is none), in the body's own DIPs. <paramref name="bare"/>: on no card, no inset at the sides.
    /// </summary>
    public static IReadOnlyList<BinPlace> Lay(double width, double height, double room, BinWords words, BinRuler ruler, bool bare = false)
    {
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(ruler);
        var card = new Card(Math.Floor(width), Math.Floor(room), words, ruler, bare);
        return Large(width, height) ? Body(card, height)
            : height >= Barred.Height && width >= CardForms.Narrow ? Tile(card)
            : height >= CardForms.Head ? Square(card)
            : Line(card);
    }

    /// <summary>[S-21698] Whether the card is one item, which lights whole: not where rows stand on it, which open and light one by one.</summary>
    public static bool LightsWhole(IEnumerable<BinPlace> places) => !places.Any(p => p.Part is BinPart.Largest or BinPart.Last);

    /// <summary>The words and the room, with the figure measured whole.</summary>
    private readonly record struct Card(double Width, double Height, BinWords Words, BinRuler Ruler, bool Bare)
    {
        public double Side(double side) => Bare ? 0 : side;

        /// <summary>The figure on <paramref name="step"/> with its unit on the step that belongs to it.</summary>
        public double Figure(TypeStep step) => Wide(new ReadoutText(Words.Value, Words.Unit), step);

        /// <summary>The room the figure is given on <paramref name="step"/>: its widest, so no form changes with it.</summary>
        public double Held(TypeStep step) => Widest(Words.Widest.Sizes, Figure(step), step);

        /// <summary>The same of the two digits of the least boxes, with their unit.</summary>
        public double HeldLeast(TypeStep step) => Widest(Words.Widest.Leasts, Wide(new ReadoutText(Words.Least, Words.LeastUnit), step), step);

        /// <summary>The same without it.</summary>
        public double HeldDigits(TypeStep step) => Widest([.. Words.Widest.Leasts.Select(l => l with { Unit = string.Empty })], Wide(Words.Least, step), step);

        public double HeldCount => Words.Count.Length > 0 ? Math.Max(Wide(Words.Count, FamilyType.Caption), Wide(Words.Widest.Count, FamilyType.Caption)) : 0;

        private double Wide(ReadoutText text, TypeStep step) => Math.Ceiling(Ruler(text.Value, step) + (text.Unit.Length > 0 ? Ruler(text.Unit, BinCard.Unit(step)) : 0));

        private double Widest(IEnumerable<ReadoutText> held, double own, TypeStep step)
        {
            var self = this;
            return Math.Max(own, held.Select(h => self.Wide(h, step)).DefaultIfEmpty().Max());
        }

        public double Wide(string text, TypeStep step) => text.Length > 0 ? Math.Ceiling(Ruler(text, step)) : 0;
    }

    /// <summary>The unit beside a figure: Body beside a Title or larger, the figure's own size beside a smaller one, never strong.</summary>
    public static TypeStep Unit(TypeStep figure) => FamilyType.Regular(FamilyType.BaseOf(figure) >= FamilyType.TitleSize ? FamilyType.Body : figure);

    private static TypeStep Strong(TypeStep step) => step with { SemiBold = true };

    /// <summary>The step a figure is said on: a word in its place is never strong nor larger than Body.</summary>
    private static TypeStep Said(Card card, TypeStep step)
        => !card.Words.Quiet ? step : FamilyType.BaseOf(step) > FamilyType.CaptionSize ? FamilyType.Body : FamilyType.Caption;

    private static double High(TypeStep step) => Math.Ceiling(step.LineHeight);

    /// <summary>How far under its line's top a step's letters stand: what puts two steps on one base line.</summary>
    private static double Base(TypeStep step) => Math.Round(step.LineHeight * 0.8);

    // ---- one line ([S-21694]) ---------------------------------------------------------------------------

    private static List<BinPlace> Line(Card card)
    {
        var (caption, strip) = (Strong(FamilyType.Caption), card.Height < CardForms.Row);

        // A row's size is Strong where the short name still stands beside it; before that it is the strip's. The strip says what a row
        // as wide does, on Caption: so a higher line never says less.
        var beside = (2 * card.Side(LineSide)) + card.Wide(card.Words.Short, FamilyType.Caption) + FamilySpace.S2;
        var row = Said(card, beside + card.Held(Said(card, FamilyType.BodyStrong)) <= card.Width ? FamilyType.BodyStrong : caption);
        var step = strip ? Said(card, caption) : row;
        var figure = card.Figure(step);
        var near = card.Side(LineSide);
        var far = card.Side(FamilySpace.Inset);
        (string Name, TypeStep Step, double Side, bool Count)[] forms =
        [
            (card.Words.Name, FamilyType.BodyStrong, far, true),
            (card.Words.Name, FamilyType.BodyStrong, far, false),
            (card.Words.Name, FamilyType.Caption, far, false),
            (card.Words.Name, FamilyType.Caption, near, false),
            (card.Words.Short, FamilyType.Caption, far, false),
            (card.Words.Short, FamilyType.Caption, near, false),
        ];
        foreach (var form in forms)
        {
            var counted = form.Count && card.Words.Count.Length > 0;
            var (said, count) = (card.Wide(form.Name, form.Step), counted ? card.HeldCount : 0);
            var gap = form.Step == FamilyType.Caption ? FamilySpace.S2 : FamilySpace.S3;
            if ((2 * form.Side) + said + (counted ? FamilySpace.S2 + count : 0) + gap + card.Held(row) > card.Width || (form.Count && !counted))
            {
                continue;
            }

            var (name, side) = strip ? (form.Step == FamilyType.Caption ? form.Step : caption, near) : (form.Step, form.Side);
            said = card.Wide(form.Name, name);
            var top = CardForms.Middle(card.Height, High(name));
            var places = new List<BinPlace>
            {
                new(BinPart.Name, new GraphBox(side, top, said, High(name)), form.Name, name),
                new(BinPart.Figure, new GraphBox(card.Width - side - figure, top + Base(name) - Base(step), figure, High(step)), card.Words.Value, step, BinSide.Right, card.Words.Unit),
            };
            if (counted)
            {
                places.Add(new BinPlace(BinPart.Count, new GraphBox(side + said + FamilySpace.S2, top + Base(name) - Base(FamilyType.Caption), count, High(FamilyType.Caption)), card.Words.Count, FamilyType.Caption));
            }

            return places;
        }

        // No room for a word beside the widest size: the glyph names it.
        var mark = card.Words.Quiet ? 0 : MarkSide;
        if (mark > 0 && (2 * near) + mark + FamilySpace.S1 + card.Held(step) <= card.Width)
        {
            var top = CardForms.Middle(card.Height, High(step));
            return
            [
                new BinPlace(BinPart.Mark, new GraphBox(near, CardForms.Middle(card.Height, mark), mark, mark)),
                new BinPlace(BinPart.Figure, new GraphBox(card.Width - near - figure, top, figure, High(step)), card.Words.Value, step, BinSide.Right, card.Words.Unit),
            ];
        }

        return Least(card, step);
    }

    /// <summary>
    /// The size alone in its shortest whole form: as it is, in two digits, those over their unit, those. Where larger text leaves no room
    /// for these either, the bin's glyph: a cut figure would be another figure.
    /// </summary>
    private static List<BinPlace> Least(Card card, TypeStep step)
    {
        var side = card.Side(BareSide);
        var room = card.Width - (2 * side);
        var (words, caption) = (card.Words, FamilyType.Caption);
        BinPlace One(BinPart part, string text, string unit, TypeStep at)
            => new(part, new GraphBox(side, CardForms.Middle(card.Height, High(at)), room, High(at)), text, at, BinSide.Middle, unit);
        if (card.Held(step) <= room)
        {
            return [One(BinPart.Figure, words.Value, words.Unit, step)];
        }

        if (words.LeastUnit.Length > 0 && card.HeldLeast(Strong(caption)) <= room)
        {
            return [One(BinPart.Figure, words.Least, words.LeastUnit, Strong(caption))];
        }

        var number = card.HeldDigits(Strong(caption)) <= room ? Strong(caption) : caption;
        if (words.Least.Length == 0)
        {
            return [One(BinPart.Number, "…", string.Empty, caption)];
        }

        if (card.HeldDigits(number) > room)
        {
            var mark = Math.Min(MarkSide, Math.Min(card.Width, card.Height) - (2 * FamilySpace.S1));
            return [new BinPlace(BinPart.Mark, new GraphBox(CardForms.Middle(card.Width, mark), CardForms.Middle(card.Height, mark), mark, mark))];
        }

        var (unit, line) = (words.LeastUnit.Trim(), High(caption));
        if (unit.Length == 0 || card.Height < CardForms.Of(40) || card.Wide(unit, caption) > room)
        {
            return [One(BinPart.Number, words.Least, string.Empty, number)];
        }

        var top = Math.Min(FamilySpace.Inset, CardForms.Middle(card.Height, 2 * line));
        return
        [
            new BinPlace(BinPart.Number, new GraphBox(side, top, room, line), words.Least, number, BinSide.Middle),
            new BinPlace(BinPart.Unit, new GraphBox(side, top + line, room, line), unit, caption, BinSide.Middle),
        ];
    }

    // ---- 60 to 90 high, and anything narrow ([S-21694]) -------------------------------------------------

    private static List<BinPlace> Square(Card card)
    {
        var side = card.Side(FamilySpace.Inset);
        var (body, caption) = (FamilyType.Body, FamilyType.Caption);
        if (card.Width >= CardForms.Narrow)
        {
            // The name gives way before the size does.
            foreach (var (name, step) in new[]
            {
                (body, Said(card, card.Width >= CardForms.Of(200) ? FamilyType.Title : FamilyType.BodyStrong)),
                (body, Said(card, FamilyType.BodyStrong)),
                (caption, Said(card, FamilyType.BodyStrong)),
            })
            {
                var said = Math.Max(card.Wide(card.Words.Name, name), card.HeldCount);
                var figure = card.Figure(step);
                if ((2 * side) + said + FamilySpace.ColumnGap + card.Held(step) > card.Width)
                {
                    continue;
                }

                var counted = card.Words.Count.Length > 0;
                var top = CardForms.Middle(card.Height, High(name) + (counted ? High(caption) : 0));
                var places = new List<BinPlace>
                {
                    new(BinPart.Name, new GraphBox(side, top, said, High(name)), card.Words.Name, name),
                    new(BinPart.Figure, new GraphBox(card.Width - side - figure, CardForms.Middle(card.Height, High(step)), figure, High(step)), card.Words.Value, step, BinSide.Right, card.Words.Unit),
                };
                if (counted)
                {
                    places.Add(new BinPlace(BinPart.Count, new GraphBox(side, top + High(name), said, High(caption)), card.Words.Count, caption));
                }

                return places;
            }
        }

        return Stack(card);
    }

    /// <summary>
    /// Name, size and count one under the other. From 80 wide they begin at the left as the tile's do, on its inset or what the widest
    /// size leaves of it; narrower boxes have no inset to begin on, and the lines stand in the middle.
    /// </summary>
    private static List<BinPlace> Stack(Card card)
    {
        var step = Said(card, FamilyType.BodyStrong);
        var room = card.Width - (2 * card.Side(BareSide));
        if (card.Held(step) > room)
        {
            step = Said(card, Strong(FamilyType.Caption));
        }

        var caption = FamilyType.Caption;
        var name = card.Wide(card.Words.Name, caption) <= room ? card.Words.Name : card.Words.Short;
        if (card.Held(step) > room || card.Wide(name, caption) > room)
        {
            return Least(card, step);
        }

        var count = card.Words.Count.Length > 0 && card.Height >= CardForms.Of(76) && card.HeldCount <= room;
        var high = High(caption) + High(step) + (count ? High(caption) : 0);
        var top = Math.Min(FamilySpace.Inset, CardForms.Middle(card.Height, high));
        var (left, side) = (card.Side(BareSide), BinSide.Middle);
        if (card.Width >= CardForms.Of(80))
        {
            var widest = Math.Max(card.Held(step), Math.Max(card.Wide(name, caption), count ? card.HeldCount : 0));
            (left, side) = (Math.Max(left, card.Side(Math.Min(FamilySpace.Inset, Math.Floor((card.Width - widest) / 2)))), BinSide.Left);
            room = card.Width - (2 * left);
        }

        var places = new List<BinPlace>
        {
            new(BinPart.Name, new GraphBox(left, top, room, High(caption)), name, caption, side),
            new(BinPart.Figure, new GraphBox(left, top + High(caption), room, High(step)), card.Words.Value, step, side, card.Words.Unit),
        };
        if (count)
        {
            places.Add(new BinPlace(BinPart.Count, new GraphBox(left, top + High(caption) + High(step), room, High(caption)), card.Words.Count, caption, side));
        }

        return places;
    }

    // ---- the tile ([S-21694]) ---------------------------------------------------------------------------

    private static List<BinPlace> Tile(Card card)
    {
        var side = card.Side(FamilySpace.Inset);
        var room = card.Width - (2 * side);
        var caption = FamilyType.Caption;
        var step = Largest(card, room);
        var name = card.Wide(card.Words.Name, caption) <= room ? card.Words.Name : card.Words.Short;
        var high = High(caption) + High(step) + (card.Words.Count.Length > 0 ? FamilySpace.S1 + High(caption) : 0);
        var y = Math.Min(FamilySpace.Inset, CardForms.Middle(card.Height, high));
        var places = new List<BinPlace>();
        void Add(BinPart part, string text, TypeStep at, double gap = 0, string unit = "")
        {
            y += gap;
            places.Add(new BinPlace(part, new GraphBox(side, y, room, High(at)), text, at, Unit: unit));
            y += High(at);
        }

        Add(BinPart.Name, name, caption);
        Add(BinPart.Figure, card.Words.Value, step, unit: card.Words.Unit);
        if (card.Words.Count.Length > 0)
        {
            Add(BinPart.Count, card.Words.Count, caption, FamilySpace.S1);
        }

        // The cause only where the block of a wider card has its line for it too: not with a count that has to take that line there.
        var beside = card.Held(FamilyType.Big28) + FamilySpace.ColumnGap + card.HeldCount <= Barred.Width - (2 * side);
        if (beside && card.Words.Cause.Length > 0 && card.Wide(card.Words.Cause, caption) <= room && y + High(caption) + FamilySpace.Inset <= card.Height)
        {
            Add(BinPart.Line, card.Words.Cause, caption);
        }

        return places;
    }

    /// <summary>The largest step the figure stands whole on in <paramref name="room"/>, Big 28 at most; an empty bin's word Strong.</summary>
    private static TypeStep Largest(Card card, double room)
    {
        if (card.Words.Quiet)
        {
            return card.Words.Least.Length > 0 ? FamilyType.BodyStrong : FamilyType.Body;
        }

        return card.Held(FamilyType.Big28) <= room ? FamilyType.Big28
            : card.Held(FamilyType.Title) <= room ? FamilyType.Title
            : FamilyType.BodyStrong;
    }

    // ---- under the title bar ([S-21694] [S-21695]) ------------------------------------------------------

    private static List<BinPlace> Body(Card card, double height)
    {
        var side = card.Side(FamilySpace.Inset);
        var words = card.Words;

        // Empty: the word in the middle, in place of the block; the whole sentence where no title bar names the bin.
        if (words.Quiet && words.Least.Length > 0)
        {
            var line = High(FamilyType.Body);
            return [new BinPlace(BinPart.Message, new GraphBox(side, CardForms.Middle(card.Height, line), card.Width - (2 * side), line), card.Height < height ? words.Value : string.Empty, FamilyType.Body, BinSide.Middle)];
        }

        var listed = height >= Listed && words.Rows > 0;
        var beside = listed && card.Width >= CardForms.Of(760) && height < CardForms.Of(300);
        var wide = (beside ? CardForms.Of(240) : card.Width) - (2 * side);

        // Without a title bar over it the block's first letters stand on the card's inset.
        var down = card.Height >= height && !beside ? FamilySpace.S2 : 0;
        var places = Head(card, side, wide, beside).ConvertAll(p => p with { Box = p.Box with { Y = p.Box.Y + down } });
        if (!listed)
        {
            return places;
        }

        var (left, top) = beside ? (CardForms.Of(240), 0d) : (0d, Block + down);
        var (room, across) = (card.Height - top, card.Width - left);
        if (words.Rows > 1 && (beside || (card.Width >= CardForms.Wide && card.Height >= CardForms.Of(180))))
        {
            // On no card every row is a card of its own: the two columns stand apart as the rows do.
            var gap = Between(card.Bare);
            var half = Math.Floor((across - gap) / 2);
            Column(BinPart.LargestHead, BinPart.Largest, left, half);
            Column(BinPart.LastHead, BinPart.Last, left + half + gap, across - half - gap);
            return places;
        }

        // The first row's own card keeps off the block's last line.
        var off = card.Bare && !beside ? FamilySpace.S2 : 0;
        places.Add(new BinPlace(BinPart.Largest, new GraphBox(left, top + off, across, room - off)));
        return places;

        void Column(BinPart head, BinPart rows, double x, double width)
        {
            var line = High(FamilyType.BodyStrong);
            places.Add(new BinPlace(head, new GraphBox(x + side, top + CardForms.Middle(Heading, line), width - (2 * side), line), string.Empty, FamilyType.BodyStrong));
            places.Add(new BinPlace(rows, new GraphBox(x, top + Heading, width, room - Heading)));
        }
    }

    /// <summary>
    /// The block: 4 over it, the size and the count on one base line, under them what the size comes from and after it the oldest where
    /// both stand whole; a block beside the rows (<paramref name="tall"/>) has a line for each.
    /// </summary>
    private static List<BinPlace> Head(Card card, double side, double room, bool tall)
    {
        var words = card.Words;
        var step = words.Quiet ? FamilyType.Body : Largest(card, room);
        var (big, caption) = (FamilyType.Big28, FamilyType.Caption);
        var (top, under) = (FamilySpace.S1, FamilySpace.S1 + High(FamilyType.Big28));
        var figure = Math.Min(room, card.Figure(step));
        var count = card.Wide(words.Count, caption);
        var places = new List<BinPlace> { new(BinPart.Figure, new GraphBox(side, top + Base(big) - Base(step), figure, High(step)), words.Value, step, Unit: words.Unit) };
        var on = count > 0 && card.Held(step) + FamilySpace.ColumnGap + card.HeldCount <= room;
        if (on)
        {
            places.Add(new BinPlace(BinPart.Count, new GraphBox(side + figure + FamilySpace.ColumnGap, top + Base(big) - Base(caption), count, High(caption)), words.Count, caption));
        }

        if (!on && count > 0)
        {
            places.Add(new BinPlace(BinPart.Count, new GraphBox(side, under, room, High(caption)), words.Count, caption));
            under += High(caption);
            if (!tall)
            {
                return places;
            }
        }

        if (words.Cause.Length == 0)
        {
            return places;
        }

        var (cause, oldest) = (card.Wide(words.Cause, caption), words.Oldest == words.Cause ? 0 : card.Wide(words.Oldest, caption));
        var both = oldest > 0 && cause + FamilySpace.ColumnGap + oldest <= room;
        places.Add(new BinPlace(BinPart.Line, new GraphBox(side, under, both ? cause : room, High(caption)), words.Cause, caption));
        if (both)
        {
            places.Add(new BinPlace(BinPart.Oldest, new GraphBox(side + cause + FamilySpace.ColumnGap, under, oldest, High(caption)), words.Oldest, caption));
        }
        else if (tall && oldest > 0)
        {
            places.Add(new BinPlace(BinPart.Oldest, new GraphBox(side, under + High(caption), room, High(caption)), words.Oldest, caption));
        }

        return places;
    }

    /// <summary>The room between two rows, and two columns: one block on no card, where each row is a card of its own.</summary>
    private static double Between(bool bare) => bare ? CardForms.Of(ItemGrid.DefaultCell) : 0;

    /// <summary>[S-21695] The rows a list <paramref name="height"/> high begins: a cut one at its foot counts.</summary>
    public static int Fit(double height, bool bare = false) => Math.Max(1, (int)Math.Ceiling(height / (Row + Between(bare))));

    /// <summary>[S-21694] A new card: one row, as wide as the lists.</summary>
    public static WidgetSizing Sizing { get; } = WidgetSizing.Of(300, 60);
}
