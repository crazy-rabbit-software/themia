using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Cards;

/// <summary>
/// [S-21001] The frame of the 60 high line, which every larger card keeps at its top: a mark at the start, the name (Body) over one line of
/// context (Caption), the two centred on the 60, and what stands at the end. Without a context the name stands alone on the middle.
/// </summary>
/// <param name="Mark">The mark's box; empty without one.</param>
/// <param name="Name">The name's line.</param>
/// <param name="Context">The context's line; empty without one.</param>
/// <param name="End">The box at the end; empty without one.</param>
public readonly record struct TopLine(GraphBox Mark, GraphBox Name, GraphBox Context, GraphBox End)
{
    /// <summary>
    /// The frame in a card <paramref name="width"/> wide: a mark <paramref name="mark"/> across (0: none) with <paramref name="gap"/> to the
    /// text, <paramref name="context"/> whether there is a second line, a part <paramref name="end"/> wide and <paramref name="endHeight"/>
    /// high at the end, 12 from the text (0: none).
    /// </summary>
    public static TopLine Of(double width, double mark, double gap, bool context, double end = 0, double endHeight = 0, bool bare = false)
    {
        var side = CardForms.Side(bare);
        var (name, under) = (Math.Ceiling(FamilyType.Body.LineHeight), context ? Math.Ceiling(FamilyType.Caption.LineHeight) : 0);
        var x = side + (mark > 0 ? mark + gap : 0);
        var text = Room(width, x, end, bare);
        var top = CardForms.Middle(CardForms.Head, name + under);
        return new TopLine(
            mark > 0 ? new GraphBox(side, CardForms.Middle(CardForms.Head, mark), mark, mark) : default,
            new GraphBox(x, top, text, name),
            context ? new GraphBox(x, top + name, text, under) : default,
            end > 0 ? new GraphBox(width - side - end, CardForms.Middle(CardForms.Head, endHeight), end, endHeight) : default);
    }

    /// <summary>The width the texts have from <paramref name="x"/> on: what a text is measured against before it is chosen.</summary>
    public static double Room(double width, double x, double end = 0, bool bare = false)
        => Math.Max(0, width - CardForms.Side(bare) - x - (end > 0 ? end + FamilySpace.ColumnGap : 0));
}
