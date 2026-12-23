using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Head;

/// <summary>[S-20791] What a widget with a title bar draws in its box, from everything to the one thing that matters.</summary>
public enum HeadForm
{
    /// <summary>The title bar and the body (the bar's search leaves by itself, <see cref="HeadForms.Bar"/>).</summary>
    Bar,

    /// <summary>The body alone: the title bar gave way to an item.</summary>
    Body,

    /// <summary>The kind's headline as a lone item: not one item of the body fits.</summary>
    Headline,
}

/// <summary>
/// [S-20791] The room the body needs to be worth drawing: one item. <paramref name="Column"/>: the width in which its lines still
/// stand as a column of their marks, <see cref="HeadForms.Marks"/> of them at least (0: they do not). <paramref name="Single"/>: the width
/// from which one alone says more than the headline would, its name and what stands at its end; narrower, two at least (0: any). <paramref name="Own"/>: the body has its own forms for a smaller box (a
/// curve down to today alone, a month down to its day), so it is drawn there instead of the headline: the room is that of its
/// smallest form worth a title bar over it.
/// </summary>
public readonly record struct HeadItem(double Width, double Height, double Column = 0, bool Own = false, double Single = 0)
{
    /// <summary>A list's row <paramref name="named"/> wide with the start of its name, down to its lead where it has one that tells it apart.</summary>
    public static HeadItem Row(double named, double height, bool lead)
        => new(named, height, lead ? FamilyShape.Icon + (2 * FamilySpace.LeastInset) : 0, Single: named + (4 * FamilySpace.S3));
}

/// <summary>[S-20792] What stands in the title bar's one line: its search, its chevron, the overview (rolled up), and the title's type.</summary>
public readonly record struct HeadLine(bool Search, bool Chevron, bool Overview, bool Title, double Type);

/// <summary>
/// [S-20791] The one order in which a widget with a title bar gives its chrome up (WR-157: "design them in a way that they still
/// show useful information even when they are very very small"): the search button, then the title bar, then the list; content
/// before chrome. By the box and the one size of an item alone, never by how many items there are or whether they are read, so
/// nothing moves while a list loads. Pure.
/// </summary>
public static class HeadForms
{
    /// <summary>[S-20791] The least of a title worth a bar: about seven letters at the smallest type; a shorter one its whole width.</summary>
    public const double LeastTitle = 3 * FamilySpace.Inset;

    /// <summary>[S-20791] The fewest marks that read as a column of them: fewer say less than the headline.</summary>
    public const int Marks = 3;

    /// <summary>
    /// The form of a box <paramref name="width"/> by <paramref name="height"/>: the bar <paramref name="band"/> high (0: hidden) with
    /// a title <paramref name="title"/> wide at its natural type, over a body whose one item is <paramref name="item"/>.
    /// </summary>
    public static HeadForm Fit(double width, double height, double band, double title, HeadItem item)
    {
        var wide = width + LayoutMath.Tolerance >= item.Width;
        var column = item.Column > 0 && width + LayoutMath.Tolerance >= item.Column;
        var least = !wide ? Marks * item.Height : width + LayoutMath.Tolerance >= item.Single ? item.Height : 2 * item.Height;
        if (!(wide || column) || height + LayoutMath.Tolerance < least)
        {
            return item.Own ? HeadForm.Body : HeadForm.Headline;
        }

        var shown = Math.Min(LeastTitle, title * SmallestType / FamilyType.BodyStrong.FontSize);
        return band > 0 && height + LayoutMath.Tolerance >= band + least && FamilySpace.Within(width) + LayoutMath.Tolerance >= shown
            ? HeadForm.Bar
            : HeadForm.Body;
    }

    private const double SmallestType = ScaleFloor.Text;

    /// <summary>
    /// [S-20792] What stands on the bar's line in <paramref name="room"/>, the title <paramref name="title"/> wide at its natural type
    /// and the kind's parts <paramref name="parts"/>: the search leaves first, then the chevron, then the title's type goes down to
    /// the floor; a rolled-up bar's <paramref name="number"/> (its overview as a number, 0: none) stands in place of a title that is
    /// not whole even there. Only a title with nothing to stand for it is cut.
    /// </summary>
    public static HeadLine Bar(double room, double title, double parts, double search, double chevron, double number = 0)
    {
        var natural = FamilyType.BodyStrong.FontSize;
        var left = room - parts;
        if (title + search + chevron <= left + LayoutMath.Tolerance)
        {
            return new HeadLine(search > 0, chevron > 0, true, true, natural);
        }

        if (title + chevron <= left + LayoutMath.Tolerance)
        {
            return new HeadLine(false, chevron > 0, false, true, natural);
        }

        // One spare: small type draws a hair wider than its scale.
        var scale = title > 0 ? Math.Max(0, left) / (title + FamilySpace.LeastInset) : 1;
        var type = Math.Clamp(Math.Floor(natural * scale * 2) / 2, SmallestType, natural);
        return type / natural <= scale || number <= 0 || number > left + LayoutMath.Tolerance
            ? new HeadLine(false, false, false, true, type)
            : new HeadLine(false, false, true, false, natural);
    }
}
