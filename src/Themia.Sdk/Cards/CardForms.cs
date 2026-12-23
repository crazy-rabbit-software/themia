using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Cards;

/// <summary>[S-21000] The form a control's card takes from its box.</summary>
public enum CardForm
{
    /// <summary>Under 30 high: one Caption line, or one mark.</summary>
    Strip,

    /// <summary>Under 60 high: one Body line, centred on the height.</summary>
    Line,

    /// <summary>Under 100 wide: a stack in the middle, the one centred form.</summary>
    Stack,

    /// <summary>Narrow and tall enough for it: a tile or a block on the inset.</summary>
    Block,

    /// <summary>Everything larger: the 60 high line at the top, rows under it.</summary>
    Head,

    /// <summary>From 600 wide: that line in the left half, rows in the right.</summary>
    Halves,
}

/// <summary>[S-21000] From which height a card under <paramref name="Under"/> wide is a <see cref="CardForm.Block"/>: a toggle's tile and a level's block differ.</summary>
public readonly record struct BlockReach(double Under, double From)
{
    /// <summary>A pressed card's tile (a toggle, a power button, a track).</summary>
    public static BlockReach Tile { get; } = new(160, 90);

    /// <summary>A level's block (brightness, volume).</summary>
    public static BlockReach Level { get; } = new(260, 100);
}

/// <summary>
/// [S-21000] The one table that picks a control's form from its card's shape, and the lengths the forms share. A length that holds a line
/// of text grows with the user's text size (never under its own at 100 %), and the shape is judged by the same factor: larger text makes a
/// card read as a smaller one, so nothing is written over its neighbour. Pure.
/// </summary>
public static class CardForms
{
    /// <summary>[S-21000] What larger text does to the lengths that hold it; smaller text leaves them.</summary>
    public static double Grown => Math.Max(1, FamilyType.TextScale);

    /// <summary>A row, and the least height of a card with a Body line.</summary>
    public static double Row => Of(30);

    /// <summary>The line every larger card keeps at its top.</summary>
    public static double Head => Of(60);

    /// <summary>The least width of anything but the centred stack.</summary>
    public static double Narrow => Of(100);

    /// <summary>The width from which a card has two halves.</summary>
    public static double Wide => Of(600);

    /// <summary>[S-21000] Where the right half's first row starts, so its text stands level with the name in the left half's line.</summary>
    public static double HalfTop => Of(7);

    /// <summary>A length of the design at the user's text size, whole.</summary>
    public static double Of(double length) => Math.Round(length * Grown);

    /// <summary>The form of a card <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static CardForm For(double width, double height, BlockReach block)
    {
        if (height < Row)
        {
            return CardForm.Strip;
        }

        if (height < Head)
        {
            return CardForm.Line;
        }

        if (width < Narrow)
        {
            return CardForm.Stack;
        }

        return width < Of(block.Under) && height >= Of(block.From) ? CardForm.Block
            : width >= Wide ? CardForm.Halves
            : CardForm.Head;
    }

    /// <summary>[S-21000] The two halves of a card <paramref name="width"/> wide: each keeps its own inset, so two of them lie between; on a transparent card (<paramref name="bare"/>), whose halves keep none, that room is left between them.</summary>
    public static (GraphBox Left, GraphBox Right) Halves(double width, double height, bool bare = false)
    {
        var gap = bare ? 2 * FamilySpace.Inset : 0;
        var half = Math.Floor((width - gap) / 2);
        return (new GraphBox(0, 0, half, height), new GraphBox(half + gap, 0, width - half - gap, height));
    }

    /// <summary>[S-21000] The inset at the sides: the family's, none on a transparent card, whose content reaches its edges (WR-127).</summary>
    public static double Side(bool bare) => bare ? 0 : FamilySpace.Inset;

    /// <summary>The top of a part <paramref name="size"/> high in the middle of <paramref name="room"/>, whole.</summary>
    public static double Middle(double room, double size) => Math.Round((room - size) / 2);
}
