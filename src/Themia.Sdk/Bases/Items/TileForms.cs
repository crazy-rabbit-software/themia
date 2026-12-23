using System.Collections.Concurrent;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>[S-20708] Which statement of its value a tile draws.</summary>
public enum TileSays
{
    /// <summary>None: the lead stands alone.</summary>
    Nothing,

    /// <summary>The shortest (<see cref="TileWords.Least"/>).</summary>
    Least,

    /// <summary>The shorter one (<see cref="TileWords.Short"/>).</summary>
    Short,

    /// <summary>The whole value with its unit.</summary>
    Whole,
}

/// <summary>[S-20700] How the parts it shows stand to each other.</summary>
public enum TileShape
{
    /// <summary>The tile's own places (<see cref="TileLayout.Slots"/>): the natural card.</summary>
    Tile,

    /// <summary>Under each other, centred.</summary>
    Stack,

    /// <summary>The lead and the control on one line, the value and the name under it.</summary>
    Head,

    /// <summary>The lead beside the value, the name under the value, the control at the end: a card wider than tall.</summary>
    Side,

    /// <summary>All on one line: a strip.</summary>
    Line,
}

/// <summary>[S-20700] What a lone tile's item draws, as its view measured it: every width for one DIP of type size. 0 is a part it does not have.</summary>
public readonly record struct TileParts
{
    /// <summary>The lead's drawn side in the natural card: its glyph, or the whole slot for a picture.</summary>
    public double Lead { get; init; }

    public double Least { get; init; }

    public double Short { get; init; }

    public double Whole { get; init; }

    /// <summary>The whole value as it is now, which a status mark may stand beside: old data does not run.</summary>
    public double Now { get; init; }

    /// <summary>The wider line of the whole value on two lines; 0: it is one word.</summary>
    public double Lines { get; init; }

    /// <summary>What the trend arrow and its gap take before the whole value beside a name.</summary>
    public double Arrow { get; init; }

    public double Title { get; init; }

    /// <summary>The wider line of the name on two lines; 0: it is one word.</summary>
    public double TitleLines { get; init; }

    public double Subtitle { get; init; }

    public bool Bar { get; init; }

    /// <summary>The control's (or an end's button's) width and height as it is built, and what of it must stay readable: its glyph, a switch's track.</summary>
    public double Control { get; init; }

    public double ControlHeight { get; init; }

    public double ControlGlyph { get; init; }

    /// <summary>[S-20709] There is no reading now: the least cards show the lead instead of dashes.</summary>
    public bool Missing { get; init; }

    /// <summary>[S-20701] The natural card would cut the value: it takes a form that holds it.</summary>
    public bool Cut { get; init; }
}

/// <summary>[S-20700] One set of the item's parts; each has all of the one before it.</summary>
public readonly record struct TileShows(TileSays Says, bool Lead = false, bool Control = false, bool Named = false, bool Rest = false);

/// <summary>[S-20700] A part's place in the card and the size it is drawn at: a text's type size, a glyph's or control's scale of its own.</summary>
public readonly record struct TilePart(TileBox Box, double Size)
{
    public bool Shown => Box.Width > 0;
}

/// <summary>[S-20700] A lone tile's face for its card, every part in the card's DIPs; a part without a width is not drawn.</summary>
public sealed record TilePlan(TileShows Shows, TileShape Shape)
{
    /// <summary>The value's type size (the name's, for an item without a value), a lone lead's glyph over <see cref="TileForms.LeadShare"/>.</summary>
    public double Size { get; init; }

    /// <summary>The lead: its size is its glyph's side, its box a picture's larger one.</summary>
    public TilePart Lead { get; init; }

    public TilePart Value { get; init; }

    public TilePart Title { get; init; }

    public TilePart Subtitle { get; init; }

    public TilePart Bar { get; init; }

    public TilePart Control { get; init; }

    public int ValueLines { get; init; } = 1;

    public int TitleLines { get; init; } = 1;

    /// <summary>Whether its texts are centred in their boxes.</summary>
    public bool Centred { get; init; }

    /// <summary>[S-20702] The status mark's right end and middle, in the card's DIPs; null: no room for it, the value says the age by its colour.</summary>
    public (double Right, double Middle)? Mark { get; init; }

    /// <summary>[S-20702] The parts moved <paramref name="by"/> to the left.</summary>
    internal TilePlan Shifted(double by)
    {
        TilePart Move(TilePart part) => part.Shown ? part with { Box = part.Box with { X = part.Box.X - by } } : part;
        return this with { Lead = Move(Lead), Value = Move(Value), Title = Move(Title), Subtitle = Move(Subtitle), Bar = Move(Bar), Control = Move(Control) };
    }

    internal IEnumerable<TileBox> Boxes => new[] { Lead, Value, Title, Subtitle, Bar, Control }.Where(part => part.Shown).Select(part => part.Box);
}

/// <summary>
/// [S-20700] The forms of a single item's tile (WR-156, WR-157), over <see cref="GrowingFit"/>. The natural card is the tile a grid
/// draws, scaled as one ([S-18685]). Any other card draws one of a few sets of the item's parts, each with all of the one before
/// it: the shortest figure, a shorter value, the whole of it, its lead (an item's control before that), its name, its second line
/// and bar; stood under each other, beside each other or on one line, whichever draws the value largest. Every size follows from the value's
/// size, and a larger card never has fewer parts, a smaller value, a smaller glyph or a text cut that a smaller one shows whole
/// ([S-20707]). Pure.
/// </summary>
public static class TileForms
{
    /// <summary>The lead's glyph over the value's type size where the value is large.</summary>
    public const double LeadShare = 8.0 / 7;

    /// <summary>A line of the value over its type size: from the tallest letter to the lowest, without the type's own leading.</summary>
    private const double ValueLine = 1.3;
    private const double TextLine = 1.35;
    private const double NameShare = 0.6;
    private const double SecondShare = 0.45;

    /// <summary>A control's height over the value's type size.</summary>
    private const double ControlShare = 1.25;
    private const double BarShare = 0.25;
    private const double Tight = 0.15;
    private const double Loose = 0.4;
    private const double Between = 0.5;

    /// <summary>The least part of a value's size its name is drawn at: a narrow card has a smaller value, not a name nobody reads beside it.</summary>
    private const double NameLeast = 0.35;

    /// <summary>What a value on two lines, and a name on two lines, must gain in size over one line.</summary>
    private const double Broken = 0.85;
    private const double BrokenName = 0.95;

    /// <summary>The largest value on one line with its name: a strip's. A taller card has the room for the name under it.</summary>
    private static double LineMost => FamilyType.BodyStrong.FontSize;

    /// <summary>The least room a bar on one line with the texts takes, over the value's size.</summary>
    private const double BarLeast = 3;

    /// <summary>Wider than this many times its height, a card stands its parts beside each other where both ways hold the value.</summary>
    private const double Wide = 1.7;

    private static double Floor => ScaleFloor.Text;

    /// <summary>The least card's side.</summary>
    private const double LeastSide = 20;

    /// <summary>The least size of a value its name joins: a larger value says more than a name beside a small one.</summary>
    private const double NamedValue = 11;

    /// <summary>The widest text for one DIP of type that the least card holds.</summary>
    public static double LeastWidth => (LeastSide - (2 * (FamilySpace.LeastInset - 1))) / LeastValue;

    /// <summary>The least size a value is drawn at: the text floor less what the eye does not see.</summary>
    public static double LeastValue => ScaleFloor.Text - LayoutMath.Tolerance;

    private static readonly ConcurrentDictionary<(TileParts Parts, bool Bare), (IReadOnlyList<TileShows> Levels, GrowingFit Fit)> Known = [];

    /// <summary>Whether a card is the natural one (to half a grid step).</summary>
    public static bool Natural(double width, double height)
        => Math.Abs(width - TileLayout.Width) < 5 && Math.Abs(height - TileLayout.Natural) < 5;

    /// <summary>
    /// The face of <paramref name="parts"/> in a card of that size, or null for the natural card's own tile. <paramref name="bare"/>: a
    /// Transparent card, whose content has no inset ([S-20704]); <paramref name="mark"/>: the room its status mark takes (0: none).
    /// </summary>
    public static TilePlan? Fit(TileParts parts, double width, double height, bool bare = false, double mark = 0)
    {
        if (Natural(width, height) && !parts.Cut)
        {
            return null;
        }

        if (Known.Count > 512)
        {
            Known.Clear();
        }

        var (levels, fit) = Known.GetOrAdd((parts, bare), static key => Build(key.Parts, key.Bare));
        var (level, size) = fit.Fit(width, height);
        var shows = levels[level];
        if (size < LeastValue && shows.Says != TileSays.Nothing)
        {
            // Only an item with neither a lead nor a short statement: its text at the floor, cut.
            var room = new TileBox(FamilySpace.LeastInset, (height - (ValueLine * Floor)) / 2, width - (2 * FamilySpace.LeastInset), ValueLine * Floor);
            return new TilePlan(shows, TileShape.Stack) { Size = LeastValue, Value = new TilePart(room, Floor), Centred = true };
        }

        var shapes = Shapes(parts, shows, width >= height * Wide).ToList();
        var plan = shapes.Select(shape => Lay(parts, shows, shape, size * 0.9999, width, height, bare)).FirstOrDefault(laid => laid is not null)
            ?? shapes.Select(shape => (Shape: shape, Size: SizeOf(parts, shows, shape, width, height, bare))).OrderByDescending(s => s.Size)
                .Select(s => Lay(parts, shows, s.Shape, s.Size * 0.9999, width, height, bare)).First(laid => laid is not null)!;
        return mark > 0 ? Marked(plan, parts, width, height, bare, mark) : plan;
    }

    /// <summary>The sets of parts of an item, the least first.</summary>
    public static IReadOnlyList<TileShows> Levels(TileParts parts)
    {
        var (lead, control, named) = (parts.Lead > 0, parts.Control > 0, parts.Title > 0);
        var valued = parts.Whole > 0;
        var alone = new TileShows(TileSays.Nothing, Lead: true);
        var levels = new List<TileShows>();
        void Add(TileShows shows)
        {
            if (levels.Count == 0 || levels[^1] != shows)
            {
                levels.Add(shows);
            }
        }

        if (!valued || parts.Missing)
        {
            if (lead)
            {
                Add(alone);
            }

            Add(new TileShows(TileSays.Whole, lead));
        }
        else
        {
            // The lead first where not even the shortest figure fits the least card.
            if (lead && parts.Least > LeastWidth)
            {
                Add(alone);
            }

            if (parts.Least < parts.Short)
            {
                Add(new TileShows(TileSays.Least));
            }

            if (parts.Short < parts.Whole)
            {
                Add(new TileShows(TileSays.Short));
                if (control)
                {
                    Add(new TileShows(TileSays.Short, Control: true));
                }
            }
            else
            {
                Add(new TileShows(TileSays.Whole));
            }

            if (!control)
            {
                Add(new TileShows(TileSays.Whole));
            }
        }

        if (control)
        {
            Add(new TileShows(TileSays.Whole, Control: true, Lead: levels.Count > 0 && levels[^1] is { Lead: true, Says: TileSays.Whole }));
        }
        else
        {
            Add(new TileShows(TileSays.Whole, lead));
        }

        if (named && valued)
        {
            Add(new TileShows(TileSays.Whole, lead, control, Named: true));
        }

        Add(new TileShows(TileSays.Whole, lead, control, named && valued));
        if (parts.Subtitle > 0 || parts.Bar)
        {
            Add(new TileShows(TileSays.Whole, lead, control, named && valued, Rest: true));
        }

        return levels;
    }

    private static (IReadOnlyList<TileShows> Levels, GrowingFit Fit) Build(TileParts parts, bool bare)
    {
        var levels = Levels(parts);
        var growing = levels.Select((shows, i) =>
        {
            var share = shows.Rest || shows.Named ? 0.74 : shows.Lead && i > 0 && levels[i - 1].Says == TileSays.Whole ? 0.8 : i > 0 && levels[i - 1].Says == TileSays.Nothing ? 0.3 : 0.7;
            return new GrowingLevel((width, height) => Shapes(parts, shows, false).Max(shape => SizeOf(parts, shows, shape, width, height, bare)), shows.Named ? NamedValue : LeastValue, share);
        }).ToList();

        // Every card over the natural one, which has every part, has them too.
        return (levels, new GrowingFit(growing, [(TileLayout.Width + 10, TileLayout.Natural), (TileLayout.Width, TileLayout.Natural + 10), (200, 160)]));
    }

    /// <summary>One way to stand a set of parts: the shape and the lines of its value and its name.</summary>
    private readonly record struct Stand(TileShape Shape, int Value, int Title);

    private static IEnumerable<Stand> Shapes(TileParts parts, TileShows shows, bool wide)
    {
        var parted = shows.Lead || shows.Control || shows.Named;
        var broken = shows.Says == TileSays.Whole && (parts.Whole > 0 ? parts.Lines : parts.TitleLines) > 0;
        var two = shows.Named && parts.TitleLines > 0;
        TileShape[] shapes = !parted && !shows.Rest ? [TileShape.Stack]
            : shows.Named && shows.Control ? wide ? [TileShape.Side, TileShape.Line, TileShape.Head, TileShape.Stack] : [TileShape.Stack, TileShape.Head, TileShape.Side, TileShape.Line]
            : wide ? [TileShape.Side, TileShape.Line, TileShape.Stack] : [TileShape.Stack, TileShape.Side, TileShape.Line];
        foreach (var (value, title) in new[] { (1, 1), (1, 2), (2, 1), (2, 2) })
        {
            if ((value > 1 && !broken) || (title > 1 && !two))
            {
                continue;
            }

            foreach (var shape in shapes)
            {
                if (shape != TileShape.Line || (value == 1 && title == 1))
                {
                    yield return new Stand(shape, value, title);
                }
            }
        }
    }

    private static double SizeOf(TileParts parts, TileShows shows, Stand stand, double width, double height, bool bare)
        => GrowingFit.Largest(size => Lay(parts, shows, stand, size, width, height, bare, measure: true) is not null, Math.Min(width, height) * 1.2)
            * (stand.Value > 1 ? Broken : 1) * (stand.Title > 1 ? BrokenName : 1);

    /// <summary>The largest size at which texts of <paramref name="em"/> fit in <paramref name="room"/>, between the floor and <paramref name="wanted"/>.</summary>
    private static double Text(double wanted, double em, double room) => em <= 0 ? 0 : Math.Max(Floor, Math.Min(wanted, room / em));

    /// <summary>
    /// The parts of a set in a shape for a value of <paramref name="size"/>, centred in the card; null where they have no room. A
    /// name or second line too wide at its share of the value is drawn smaller, whole, down to the text floor.
    /// </summary>
    private static TilePlan? Lay(TileParts parts, TileShows shows, Stand stand, double size, double width, double height, bool bare, bool measure = false)
    {
        var least = shows is { Says: TileSays.Least or TileSays.Short, Control: false };
        var (insetX, insetY) = bare ? (0, 0) : (FamilySpace.CentredInsetAt(width) - (least ? 1 : 0), FamilySpace.CentredInsetAt(height));
        var (roomX, roomY) = (width - (2 * insetX), height - (2 * insetY));
        if (size <= 0 || roomX <= 0 || roomY <= 0)
        {
            return size <= 0 && measure ? Holds : null;
        }

        var valued = parts.Whole > 0;
        var em = shows.Says switch
        {
            TileSays.Nothing => 0,
            TileSays.Least => parts.Least,
            TileSays.Short => parts.Short,
            _ when !valued => stand.Value > 1 ? parts.TitleLines : parts.Title,
            _ => (stand.Value > 1 ? parts.Lines : parts.Whole) + (shows.Named ? parts.Arrow : 0),
        };
        var line = stand.Shape == TileShape.Line;
        var valueWidth = em * size;
        var valueHeight = em > 0 ? stand.Value * ValueLine * size : 0;
        var glyph = shows.Lead && parts.Lead > 0 ? Math.Max(LeadShare * size, Math.Min(TileLayout.LeadGlyph, TileLayout.LeadGlyph / FamilyType.BodyStrong.FontSize * size)) : 0;
        var lead = glyph * parts.Lead / TileLayout.LeadGlyph;
        var scale = shows.Control && parts.Control > 0
            ? Math.Max((ScaleFloor.Glyph - LayoutMath.Tolerance) / Math.Max(ScaleFloor.Glyph, parts.ControlGlyph), ControlShare * size / Math.Max(1, parts.ControlHeight)) : 0;
        var (control, controlHeight) = (parts.Control * scale, parts.ControlHeight * scale);
        var nameEm = shows.Named ? stand.Title > 1 ? parts.TitleLines : parts.Title : 0;
        var secondEm = shows.Rest ? parts.Subtitle : 0;
        var (name, second) = (Math.Max(Floor, (line ? 0.85 : NameShare) * size), Math.Max(Floor, (line ? 0.7 : SecondShare) * size));
        var nameLeast = nameEm > 0 ? Math.Max(Floor, NameLeast * size) : 0;
        var bar = shows.Rest && parts.Bar ? Math.Max(FamilyShape.Track * 0.75, BarShare * size) : 0;
        var gap = Between * size;

        if (line)
        {
            if (shows.Named && size > LineMost)
            {
                return null;
            }

            var floors = (nameEm * nameLeast) + (secondEm * Floor);
            var spaces = -gap + (lead > 0 ? gap : 0) + (nameEm > 0 ? 1.6 * gap : 0) + (em > 0 ? gap : 0) + (secondEm > 0 ? 1.6 * gap : 0) + (control > 0 ? gap : 0) + (bar > 0 ? (BarLeast * size) + gap : 0);
            var tall = new[] { valueHeight, lead, controlHeight, nameEm > 0 ? TextLine * nameLeast : 0, secondEm > 0 ? TextLine * Floor : 0 }.Max();
            if (lead + valueWidth + floors + spaces + control > roomX || tall > roomY)
            {
                return null;
            }

            if (measure)
            {
                return Holds;
            }

            // The name and the second line share what the rest leaves.
            var left = roomX - lead - valueWidth - spaces - control - floors;
            name = nameEm > 0 ? Math.Min(Math.Min(name, roomY / TextLine), nameLeast + (left / nameEm)) : 0;
            left -= nameEm * (name - nameLeast);
            second = secondEm > 0 ? Math.Min(Math.Min(second, roomY / TextLine), Floor + (Math.Max(0, left) / secondEm)) : 0;
            left -= secondEm * (second - (secondEm > 0 ? Floor : 0));
            var barWidth = bar > 0 ? (BarLeast * size) + Math.Max(0, left) : 0;
            var whole = roomX - (bar > 0 ? 0 : Math.Max(0, left));
            var x = insetX + ((roomX - whole) / 2);
            var first = true;
            TileBox Next(double wide, double high, double before)
            {
                if (wide <= 0)
                {
                    return default;
                }

                x += first ? 0 : before;
                first = false;
                var box = new TileBox(x, (height - high) / 2, wide, high);
                x += wide;
                return box;
            }

            return new TilePlan(shows, TileShape.Line)
            {
                Size = size,
                Lead = new TilePart(Next(lead, lead, 0), glyph),
                Title = new TilePart(Next(nameEm * name, TextLine * name, gap), name),
                Value = new TilePart(Next(valueWidth, valueHeight, nameEm > 0 ? 1.6 * gap : gap), size),
                Subtitle = new TilePart(Next(secondEm * second, TextLine * second, 1.6 * gap), second),
                Bar = new TilePart(Next(barWidth, bar, gap), bar / FamilyShape.Track),
                Control = new TilePart(Next(control, controlHeight, gap), scale),
            };
        }

        var side = stand.Shape == TileShape.Side;
        var head = stand.Shape == TileShape.Head;
        var texts = side ? roomX - (lead > 0 ? lead + gap : 0) - (control > 0 ? control + gap : 0) : roomX;
        var textsHeight = valueHeight + (nameEm > 0 ? stand.Title * TextLine * name : 0) + (secondEm > 0 ? TextLine * second : 0);
        var barHeight = bar > 0 ? (Loose * size) + bar : 0;
        var band = head ? Math.Max(lead, controlHeight) : 0;
        var above = head ? band + (Tight * size) : !side && lead > 0 ? lead + (textsHeight > 0 ? Tight * size : 0) : 0;
        var below = !side && !head && control > 0 ? (Loose * size) + controlHeight : 0;
        var block = side ? Math.Max(textsHeight, Math.Max(lead, controlHeight)) + barHeight : above + textsHeight + barHeight + below;
        var across = Math.Max(valueWidth, Math.Max(nameEm * nameLeast, secondEm * Floor));
        if (across > texts || block > roomY || (head ? lead + gap + control : Math.Max(lead, control)) > roomX)
        {
            return null;
        }

        if (measure)
        {
            return Holds;
        }

        // A text drawn smaller than its share takes a smaller line, and the parts stand that much closer.
        name = Text(name, nameEm, texts);
        second = Text(second, secondEm, texts);
        var drawn = valueHeight + (nameEm > 0 ? stand.Title * TextLine * name : 0) + (secondEm > 0 ? TextLine * second : 0);
        block = side ? Math.Max(drawn, Math.Max(lead, controlHeight)) + barHeight : block - textsHeight + drawn;
        textsHeight = drawn;
        var top = (height - block) / 2;
        var column = side ? Math.Max(valueWidth, Math.Max(nameEm * name, secondEm * second)) : roomX;
        var start = side ? (width - (column + (lead > 0 ? lead + gap : 0) + (control > 0 ? control + gap : 0))) / 2 : insetX;
        var end = width - start;
        var textStart = side && lead > 0 ? start + lead + gap : start;

        // Beside a lead the texts start at one edge; under each other each is centred on its own width.
        TileBox Row(double wide, double at, double high) => side ? new TileBox(textStart, at, wide, high) : new TileBox((width - wide) / 2, at, wide, high);
        var inner = side ? block - barHeight : 0;
        var plan = new TilePlan(shows, stand.Shape) { Size = size, ValueLines = stand.Value, TitleLines = stand.Title, Centred = !side };
        var y = side ? top + ((inner - textsHeight) / 2) : top + above;
        plan = plan with
        {
            Lead = lead <= 0 ? default : new TilePart(side || head ? new TileBox(head && control <= 0 ? (width - lead) / 2 : start, top + (((side ? inner : band) - lead) / 2), lead, lead) : new TileBox((width - lead) / 2, top, lead, lead), glyph),
            Value = em <= 0 ? default : new TilePart(Row(valueWidth, y, valueHeight), size),
        };
        y += valueHeight;
        if (nameEm > 0)
        {
            var room = stand.Title * TextLine * name;
            plan = plan with { Title = new TilePart(Row(nameEm * name, y, room), name) };
            y += room;
        }

        if (secondEm > 0)
        {
            var room = TextLine * second;
            plan = plan with { Subtitle = new TilePart(Row(secondEm * second, y, room), second) };
            y += room;
        }

        if (bar > 0)
        {
            var at = (side ? top + inner : y) + (Loose * size);
            plan = plan with { Bar = new TilePart(new TileBox(insetX, at, roomX, bar), bar / FamilyShape.Track) };
            y = at + bar;
        }

        if (control > 0)
        {
            plan = plan with
            {
                Control = new TilePart(
                    side ? new TileBox(end - control, top + ((inner - controlHeight) / 2), control, controlHeight)
                    : head ? new TileBox(lead > 0 ? end - control : (width - control) / 2, top + ((band - controlHeight) / 2), control, controlHeight)
                    : new TileBox((width - control) / 2, y + (Loose * size), control, controlHeight),
                    scale),
            };
        }

        return plan;
    }

    /// <summary>What <see cref="Lay"/> answers where only whether it fits is asked.</summary>
    private static readonly TilePlan Holds = new(default, TileShape.Stack);

    /// <summary>
    /// [S-20702] The status mark: at the card's top end corner, the parts moved aside for it where they have the room beside them;
    /// a card with no such room draws none, and its value in the colour of old data. It never changes the form or a size.
    /// </summary>
    private static TilePlan Marked(TilePlan plan, TileParts parts, double width, double height, bool bare, double mark)
    {
        var inset = bare ? 0 : FamilySpace.Inset;
        var right = width - inset;
        var middle = Math.Min(height / 2, (bare ? 0 : FamilySpace.S1) + (FamilyShape.Icon / 2));
        var foot = middle + (FamilyShape.Icon / 2) + 1;
        if (height < FamilyShape.Icon || width < FamilyShape.Icon + inset + FamilySpace.LeastInset)
        {
            return plan;
        }

        var free = right - mark;
        var value = plan.Value.Box;
        var says = plan is { Shows.Says: TileSays.Whole, ValueLines: 1 } && parts.Now > 0 ? Math.Min(value.Width, parts.Now * plan.Size) : value.Width;
        value = value with { X = plan.Centred ? value.X + ((value.Width - says) / 2) : value.X, Width = says };
        var under = plan.Boxes.Select(box => box == plan.Value.Box ? value : box).Where(box => box.Y < foot).ToList();
        var over = under.Count == 0 ? 0 : under.Max(box => box.X + box.Width) - free;
        if (over <= 0)
        {
            return plan with { Mark = (right, middle) };
        }

        var start = plan.Boxes.Min(box => box.X);
        return over <= start - (bare ? 0 : FamilySpace.LeastInset) && !plan.Bar.Shown ? plan.Shifted(over) with { Mark = (right, middle) } : plan;
    }
}
