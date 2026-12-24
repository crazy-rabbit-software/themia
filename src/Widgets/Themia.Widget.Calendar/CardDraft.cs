using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.Calendar;

/// <summary>[S-21820] Where a part's words stand in its box.</summary>
public enum PartSide
{
    Start,
    Middle,
    End,
}

/// <summary>[S-21820] One part of a calendar's card: its box under the title bar, in whole DIPs, and the step of its words (null: a drawing, or a list with steps of its own).</summary>
public readonly record struct CardPart<T>(T Part, GraphBox Box, TypeStep? Step, PartSide Side, int Lines)
    where T : struct, Enum;

/// <summary>[S-21820] The least card of the month, the year and the week strip that has a title bar, and what a card without one keeps in its place.</summary>
public static class CardBar
{
    public const double LeastWidth = 180, LeastHeight = 170;

    /// <summary>The month's: under six weeks a row of the next event still stands, which its card without a bar says too.</summary>
    public const double MonthHeight = 200;

    /// <summary>A narrower card has its one line of words in the middle, up to its sides.</summary>
    public const double Middled = 60;

    /// <summary>From here the bar has its figure ("Week 52") before its buttons.</summary>
    public const double FigureWidth = 260, YearFigureWidth = 280;

    /// <summary>The bar's height at 100 %.</summary>
    public const double Band = 30;

    /// <summary>What stands over the face where the user hid the bar: with the face's own 6 the card's inset.</summary>
    public const double Lead = FamilySpace.Inset - 6;

    /// <summary>
    /// [S-20611] Where the face stands across a view <paramref name="width"/> wide on no card, which stands over its box by the family's inset at each side:
    /// all of it, but for the smallest forms. Those keep <see cref="FamilySpace.S1"/> alone at their sides, so they are laid over the box by that and no more.
    /// </summary>
    public static (double At, double Width) OnNoCard(double width)
    {
        var own = width - (2 * FamilySpace.InsetAt(width));
        var small = CardForms.Of(100);
        if (own >= small)
        {
            return (0, width);
        }

        // The least have their words in the middle, no inset at their sides: laid over the box alone.
        var over = own + (2 * FamilySpace.S1);
        var room = Math.Min(over < CardForms.Of(Middled) ? own : over, Math.Min(width, small - 1));
        return ((width - room) / 2, room);
    }

    /// <summary>Whether a card of this size, its bar counted, stands as the large ones do, under a bar or where the user hid it.</summary>
    public static bool Stands(double width, double height, double least = LeastHeight) => width >= CardForms.Of(LeastWidth) && height >= CardForms.Of(least);

    /// <summary>
    /// [S-20827] <paramref name="parts"/> beside the mark of a failed sync in the card's corner: a line that would run under it ends before it, so the
    /// card keeps its face; null where something else stands there.
    /// </summary>
    public static IReadOnlyList<CardPart<T>>? Beside<T>(IReadOnlyList<CardPart<T>> parts, GraphBox mark)
        where T : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(parts);
        var kept = new List<CardPart<T>>(parts.Count);
        foreach (var part in parts)
        {
            var box = part.Box;
            if (box.X + box.Width <= mark.X || box.Y >= mark.Y + mark.Height || box.Y + box.Height <= mark.Y)
            {
                kept.Add(part);
            }
            else if (part is { Step: not null, Side: PartSide.Start } && mark.X - 2 - box.X >= mark.Width)
            {
                kept.Add(part with { Box = box with { Width = Math.Floor(mark.X - 2 - box.X) } });
            }
            else
            {
                return null;
            }
        }

        return kept;
    }

    /// <summary>The bar's height in the card: none where it is too small for one or the user hid it.</summary>
    public static bool Shows(HeadPlace place, double width, double height, double least = LeastHeight) => place != HeadPlace.Hidden && Stands(width, height, least);
}

/// <summary>
/// [S-20820] [S-21820] The parts of one card, stood by its kind's rule in the design's own lengths. Every length that holds words grows with
/// the user's text size, so a rule is asked with the room at 100 % (<see cref="Width"/>, <see cref="Height"/>) and its boxes come back in the
/// card's own DIPs, whole, none past the card's foot or its end. Pure.
/// </summary>
internal sealed class CardDraft<T>
    where T : struct, Enum
{
    private readonly double _grown = CardForms.Grown;
    private readonly double _width;
    private readonly double _height;
    private readonly double _lead;
    private readonly List<CardPart<T>> _parts = [];

    /// <param name="width">The card's.</param>
    /// <param name="height">The card's whole height, its bar counted.</param>
    /// <param name="band">What of it is the bar's; 0: none.</param>
    /// <param name="least">From which height on its kind has a bar.</param>
    public CardDraft(double width, double height, double band, double least = CardBar.LeastHeight)
    {
        _width = double.IsFinite(width) ? Math.Max(0, width) : 0;
        var whole = double.IsFinite(height) ? Math.Max(0, height) : 0;
        Barred = CardBar.Stands(_width, whole, least);
        _lead = Barred && band <= 0 ? CardBar.Lead : 0;
        _height = Math.Max(0, whole - Math.Max(0, band));
        (Width, Height, Whole) = (_width / _grown, (_height / _grown) - _lead, whole / _grown);
    }

    /// <summary>The room under the bar, in the design's lengths; and the card's whole height.</summary>
    public double Width { get; }

    public double Height { get; }

    public double Whole { get; }

    /// <summary>Whether the card stands as the ones with a title bar do.</summary>
    public bool Barred { get; }

    /// <summary>Whether it stands so without one: the user hid the bar, and with it the figure it says.</summary>
    public bool Hidden => _lead > 0;

    public IReadOnlyList<CardPart<T>> Parts => _parts;

    /// <summary>
    /// [S-21820] A line of words stands at the card's inset, a small one's where the card is narrow; only the least boxes, 20 to 50 wide, have
    /// their one figure in the middle.
    /// </summary>
    public void Line(T part, double y, double end = 0)
    {
        var edge = Width < 100 ? FamilySpace.S1 : FamilySpace.Inset;
        if (Width < CardBar.Middled)
        {
            Words(part, 0, y, Width, FamilyType.Caption, PartSide.Middle);
        }
        else
        {
            Words(part, edge, y, Width - (2 * edge) - end, FamilyType.Caption);
        }
    }

    /// <summary>A length of the design in the card's DIPs, whole.</summary>
    public double Real(double length) => Math.Round(length * _grown);

    /// <summary>Words of <paramref name="lines"/> lines on <paramref name="step"/>.</summary>
    public void Words(T part, double x, double y, double width, TypeStep step, PartSide side = PartSide.Start, int lines = 1)
        => Stand(part, x, y, width, lines * step.LineHeight / _grown, step, side, lines);

    /// <summary>A drawing or a list.</summary>
    public GraphBox Room(T part, double x, double y, double width, double height) => Stand(part, x, y, width, height, null, PartSide.Start, 0);

    private GraphBox Stand(T part, double x, double y, double width, double height, TypeStep? step, PartSide side, int lines)
    {
        var (left, top) = (Math.Max(0, Real(x)), Math.Max(0, Real(y + _lead)));
        var box = new GraphBox(left, top, Math.Floor(Math.Min(Real(x + width), _width) - left), Math.Floor(Math.Min(Real(y + _lead + height), _height) - top));
        if (box.Width > 0 && box.Height > 0)
        {
            _parts.Add(new CardPart<T>(part, box, step, side, lines));
        }

        return box;
    }
}
