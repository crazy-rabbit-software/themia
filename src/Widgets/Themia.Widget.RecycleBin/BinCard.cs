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

    /// <summary>The size with its unit, or the word standing for it.</summary>
    Figure,

    /// <summary>"37 items".</summary>
    Count,

    /// <summary>The count's figure alone.</summary>
    Number,

    /// <summary>What the size comes from, or the oldest.</summary>
    Line,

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

/// <summary>[S-21694] One part where the rule puts it: its box, its words and their step (a list has neither).</summary>
public readonly record struct BinPlace(BinPart Part, GraphBox Box, string Text = "", TypeStep Step = default, BinSide Side = BinSide.Left);

/// <summary>[S-21694] What the rule measures a text by: its width on a step, whole.</summary>
public delegate double BinRuler(string text, TypeStep step);

/// <summary>
/// [S-21694] [S-21695] The one rule of the Recycle Bin's card: which parts show in a box, where, on which step. A strip is a line of
/// Caption, a row a line of Body, a small square a stack in its middle, a tile the size on the inset; from 180 by 90 the card has the
/// title bar and under it the block that does not scroll (the size and the count on one base line, one line of context), then the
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

    /// <summary>The words and the room, with the figure measured whole.</summary>
    private readonly record struct Card(double Width, double Height, BinWords Words, BinRuler Ruler, bool Bare)
    {
        public double Side(double side) => Bare ? 0 : side;

        /// <summary>The figure on <paramref name="step"/> with its unit on the step that belongs to it.</summary>
        public double Figure(TypeStep step) => Math.Ceiling(Ruler(Words.Value, step) + (Words.Unit.Length > 0 ? Ruler(Words.Unit, BinCard.Unit(step)) : 0));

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
        var row = Said(card, beside + card.Figure(Said(card, FamilyType.BodyStrong)) <= card.Width ? FamilyType.BodyStrong : caption);
        var step = strip ? Said(card, caption) : row;
        var figure = card.Figure(step);
        var near = card.Side(LineSide);
        var far = card.Side(FamilySpace.Inset);
        (string Name, TypeStep Step, double Side, bool Count)[] forms =
        [
            (card.Words.Name, FamilyType.BodyStrong, far, true),
            (card.Words.Name, FamilyType.BodyStrong, far, false),
            (card.Words.Name, FamilyType.Caption, near, false),
            (card.Words.Short, FamilyType.Caption, near, false),
        ];
        foreach (var form in forms)
        {
            var counted = form.Count && card.Words.Count.Length > 0;
            var (said, count) = (card.Wide(form.Name, form.Step), counted ? card.Wide(card.Words.Count, FamilyType.Caption) : 0);
            var gap = form.Step == FamilyType.Caption ? FamilySpace.S2 : FamilySpace.S3;
            if ((2 * form.Side) + said + (counted ? FamilySpace.S2 + count : 0) + gap + card.Figure(row) > card.Width || (form.Count && !counted))
            {
                continue;
            }

            var (name, side) = strip ? (form.Step == FamilyType.Caption ? form.Step : caption, near) : (form.Step, form.Side);
            said = card.Wide(form.Name, name);
            var top = CardForms.Middle(card.Height, High(name));
            var places = new List<BinPlace>
            {
                new(BinPart.Name, new GraphBox(side, top, said, High(name)), form.Name, name),
                new(BinPart.Figure, new GraphBox(card.Width - side - figure, top + Base(name) - Base(step), figure, High(step)), card.Words.Value, step, BinSide.Right),
            };
            if (counted)
            {
                places.Add(new BinPlace(BinPart.Count, new GraphBox(side + said + FamilySpace.S2, top + Base(name) - Base(FamilyType.Caption), count, High(FamilyType.Caption)), card.Words.Count, FamilyType.Caption));
            }

            return places;
        }

        return Least(card, step);
    }

    /// <summary>The figure alone, else the count's, else what there is of it.</summary>
    private static List<BinPlace> Least(Card card, TypeStep step)
    {
        var room = card.Width - (2 * card.Side(BareSide));
        var number = Strong(FamilyType.Caption);
        var whole = card.Figure(step) <= room || card.Words.Number.Length == 0;
        var (part, text, at) = whole ? (BinPart.Figure, card.Words.Value, step) : (BinPart.Number, card.Words.Number, number);
        return [new BinPlace(part, new GraphBox(card.Side(BareSide), CardForms.Middle(card.Height, High(at)), room, High(at)), text, at, BinSide.Middle)];
    }

    // ---- 60 to 90 high, and anything narrow ([S-21694]) -------------------------------------------------

    private static List<BinPlace> Square(Card card)
    {
        var side = card.Side(FamilySpace.Inset);
        var (body, caption) = (FamilyType.Body, FamilyType.Caption);
        var said = Math.Max(card.Wide(card.Words.Name, body), card.Wide(card.Words.Count, caption));
        if (card.Width >= CardForms.Narrow)
        {
            foreach (var step in new[] { Said(card, card.Width >= CardForms.Of(200) ? FamilyType.Title : FamilyType.BodyStrong), Said(card, FamilyType.BodyStrong) })
            {
                var figure = card.Figure(step);
                if ((2 * side) + said + FamilySpace.ColumnGap + figure > card.Width)
                {
                    continue;
                }

                var counted = card.Words.Count.Length > 0;
                var top = CardForms.Middle(card.Height, High(body) + (counted ? High(caption) : 0));
                var places = new List<BinPlace>
                {
                    new(BinPart.Name, new GraphBox(side, top, said, High(body)), card.Words.Name, body),
                    new(BinPart.Figure, new GraphBox(card.Width - side - figure, CardForms.Middle(card.Height, High(step)), figure, High(step)), card.Words.Value, step, BinSide.Right),
                };
                if (counted)
                {
                    places.Add(new BinPlace(BinPart.Count, new GraphBox(side, top + High(body), said, High(caption)), card.Words.Count, caption));
                }

                return places;
            }
        }

        return Stack(card);
    }

    private static List<BinPlace> Stack(Card card)
    {
        var step = Said(card, FamilyType.BodyStrong);
        var room = card.Width - (2 * card.Side(BareSide));
        if (card.Figure(step) > room)
        {
            step = Said(card, Strong(FamilyType.Caption));
        }

        var caption = FamilyType.Caption;
        var name = card.Wide(card.Words.Name, caption) <= room ? card.Words.Name : card.Words.Short;
        if (card.Figure(step) > room || card.Wide(name, caption) > room)
        {
            return Least(card, step);
        }

        var count = card.Words.Count.Length > 0 && card.Height >= CardForms.Of(76) && card.Wide(card.Words.Count, caption) <= room;
        var high = High(caption) + High(step) + (count ? High(caption) : 0);
        var top = Math.Min(FamilySpace.Inset, CardForms.Middle(card.Height, high));
        var left = card.Side(BareSide);
        var places = new List<BinPlace>
        {
            new(BinPart.Name, new GraphBox(left, top, room, High(caption)), name, caption, BinSide.Middle),
            new(BinPart.Figure, new GraphBox(left, top + High(caption), room, High(step)), card.Words.Value, step, BinSide.Middle),
        };
        if (count)
        {
            places.Add(new BinPlace(BinPart.Count, new GraphBox(left, top + High(caption) + High(step), room, High(caption)), card.Words.Count, caption, BinSide.Middle));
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
        void Add(BinPart part, string text, TypeStep at, double gap = 0)
        {
            y += gap;
            places.Add(new BinPlace(part, new GraphBox(side, y, room, High(at)), text, at));
            y += High(at);
        }

        Add(BinPart.Name, name, caption);
        Add(BinPart.Figure, card.Words.Value, step);
        if (card.Words.Count.Length > 0)
        {
            Add(BinPart.Count, card.Words.Count, caption, FamilySpace.S1);
        }

        // The cause only where the block of a wider card has its line for it too: not with a count that has to take that line there.
        var beside = card.Figure(FamilyType.Big28) + FamilySpace.ColumnGap + card.Wide(card.Words.Count, caption) <= Barred.Width - (2 * side);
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
            return card.Words.Number.Length > 0 ? FamilyType.BodyStrong : FamilyType.Body;
        }

        return card.Figure(FamilyType.Big28) <= room ? FamilyType.Big28
            : card.Figure(FamilyType.Title) <= room ? FamilyType.Title
            : FamilyType.BodyStrong;
    }

    // ---- under the title bar ([S-21694] [S-21695]) ------------------------------------------------------

    private static List<BinPlace> Body(Card card, double height)
    {
        var side = card.Side(FamilySpace.Inset);
        var words = card.Words;

        // Empty: one sentence in the middle, in place of the block.
        if (words.Quiet && words.Number.Length > 0)
        {
            var line = High(FamilyType.Body);
            return [new BinPlace(BinPart.Message, new GraphBox(side, CardForms.Middle(card.Height, line), card.Width - (2 * side), line), string.Empty, FamilyType.Body, BinSide.Middle)];
        }

        var listed = height >= Listed && words.Rows > 0;
        var beside = listed && card.Width >= CardForms.Of(760) && height < CardForms.Of(300);
        var wide = (beside ? CardForms.Of(240) : card.Width) - (2 * side);
        var places = Head(card, side, wide, listed ? words.Oldest : words.Cause);
        if (!listed)
        {
            return places;
        }

        var (left, top) = beside ? (CardForms.Of(240), 0d) : (0d, Block);
        var (room, across) = (card.Height - top, card.Width - left);
        if (words.Rows > 1 && (beside || (card.Width >= CardForms.Wide && card.Height >= CardForms.Of(180))))
        {
            var half = Math.Floor(across / 2);
            var (first, second) = (left, left + half);
            Column(BinPart.LargestHead, BinPart.Largest, first, half);
            Column(BinPart.LastHead, BinPart.Last, second, across - half);
            return places;
        }

        places.Add(new BinPlace(BinPart.Largest, new GraphBox(left, top, across, room)));
        return places;

        void Column(BinPart head, BinPart rows, double x, double width)
        {
            var line = High(FamilyType.BodyStrong);
            places.Add(new BinPlace(head, new GraphBox(x + side, top + CardForms.Middle(Heading, line), width - (2 * side), line), string.Empty, FamilyType.BodyStrong));
            places.Add(new BinPlace(rows, new GraphBox(x, top + Heading, width, room - Heading)));
        }
    }

    /// <summary>The block: 4 over it, the size and the count on one base line, the line under them.</summary>
    private static List<BinPlace> Head(Card card, double side, double room, string context)
    {
        var words = card.Words;
        var step = words.Quiet ? FamilyType.Body : Largest(card, room);
        var (big, caption) = (FamilyType.Big28, FamilyType.Caption);
        var (top, under) = (FamilySpace.S1, FamilySpace.S1 + High(FamilyType.Big28));
        var figure = Math.Min(room, card.Figure(step));
        var count = card.Wide(words.Count, caption);
        var places = new List<BinPlace> { new(BinPart.Figure, new GraphBox(side, top + Base(big) - Base(step), figure, High(step)), words.Value, step) };
        var on = count > 0 && figure + FamilySpace.ColumnGap + count <= room;
        if (on)
        {
            places.Add(new BinPlace(BinPart.Count, new GraphBox(side + figure + FamilySpace.ColumnGap, top + Base(big) - Base(caption), count, High(caption)), words.Count, caption));
        }

        var line = on || count <= 0 ? (BinPart.Line, context) : (BinPart.Count, words.Count);
        if (line.Item2.Length > 0)
        {
            places.Add(new BinPlace(line.Item1, new GraphBox(side, under, room, High(caption)), line.Item2, caption));
        }

        return places;
    }

    /// <summary>[S-21695] The rows a list <paramref name="height"/> high begins: a cut one at its foot counts.</summary>
    public static int Fit(double height) => Math.Max(1, (int)Math.Ceiling(height / Row));

    /// <summary>[S-21694] A new card: one row, as wide as the lists.</summary>
    public static WidgetSizing Sizing { get; } = WidgetSizing.Of(300, 60);
}
