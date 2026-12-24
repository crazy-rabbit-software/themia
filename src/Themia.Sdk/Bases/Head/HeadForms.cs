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
/// [S-22485] The line of a bar that is let down: what stands on it, which of the phrase's wordings (-1: none), whether the title is its shorter word,
/// and [S-21130] whether the mark before it and the words after it stand.
/// </summary>
/// <param name="Spare">The room left where all of it stands, the words after the title not counted; else 0.</param>
public readonly record struct HeadSaid(HeadLine Line, int Phrase, bool Short, bool Lead, bool More, double Spare);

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
    /// [S-21610] Whether a card <paramref name="width"/> by <paramref name="height"/> is a list, its title bar over its items: from 160 wide and 100 tall,
    /// a narrow one from 110 wide and 200 tall. Smaller is the kind's small forms (<c>HeadFrame.SmallFace</c>).
    /// </summary>
    /// <param name="across">Its items stand beside one another (a Horizontal list): a narrow card however high holds one of them, so its tile stands there, which names more.</param>
    public static bool IsList(double width, double height, bool across = false)
    {
        bool Holds(double w, double h) => width + LayoutMath.Tolerance >= w && height + LayoutMath.Tolerance >= h;
        return Holds(ListWide, ListTall) || (!across && Holds(NarrowWide, NarrowTall));
    }

    private const double ListWide = 160, ListTall = 100, NarrowWide = 110, NarrowTall = 200;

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

    /// <summary>[S-21603] The least gap between the title and the phrase, and what the phrase keeps before a button's box or the status mark.</summary>
    public const double PhraseGap = FamilySpace.ColumnGap, PhraseEnd = FamilySpace.S2;

    /// <summary>[S-22485] The least of a title beside a figure: two letters of the smallest type and the ellipsis.</summary>
    public const double LeastLetters = FamilySpace.S6;

    /// <summary>[S-21130] What the mark before the title takes: an icon and the gap to its words.</summary>
    public const double LeadRoom = FamilyShape.Icon + FamilySpace.GlyphGap;

    /// <summary>
    /// [S-22485] What stands on the line of a bar that is let down, in <paramref name="room"/> (between its insets). The phrase's figure is the
    /// answer, the title a name, all else an aid to them. The one order, first to leave first: the words after the title
    /// (<paramref name="more"/>, whole or not at all), the search, the chevron, the phrase's words down to its figure (<paramref name="phrase"/>, the
    /// widths of its wordings, fullest first; empty: no phrase), the mark before the title (<paramref name="lead"/>), the title for the kind's
    /// shorter word (<paramref name="shorter"/>; 0: none), the title's type, its letters; the figure leaves only where
    /// <see cref="LeastLetters"/> do not fit beside it. A phrase without a <paramref name="figure"/> leaves before the title gives anything up. What
    /// left stays gone in every narrower bar, so a wider one never says less.
    /// </summary>
    /// <param name="parts">The kind's parts, without the gap they bring to a phrase before them; 0: none.</param>
    /// <param name="let">[S-22486] A button of the kind's own has left: all that leaves before it stays gone, its room is the title's.</param>
    public static HeadSaid Say(double room, double title, double shorter, double parts, double search, double chevron, IReadOnlyList<double> phrase, bool figure, bool lead = false, double more = 0, bool let = false)
    {
        ArgumentNullException.ThrowIfNull(phrase);
        if (let)
        {
            (search, chevron, lead, more) = (0, 0, false, 0);
        }

        var natural = FamilyType.BodyStrong.FontSize;
        var plain = new HeadLine(false, false, false, true, natural);
        var mark = lead ? LeadRoom : 0;
        var last = phrase.Count - 1;
        bool Holds(double needed) => needed <= room + LayoutMath.Tolerance;
        double Needs(int wording, bool button) => parts + (wording < 0 ? 0 : PhraseGap + phrase[wording] + (button || parts > 0 ? PhraseEnd : 0));
        var full = let ? last : Math.Min(0, last);

        var whole = mark + title + Needs(full, search + chevron > 0) + search + chevron;
        if (Holds(whole))
        {
            // The status comes and goes in a button's room and moves nothing: the words leave it that.
            var said = more > 0 && Holds(whole + FamilySpace.GlyphGap + more + FamilyShape.LineButton);
            return new HeadSaid(plain with { Search = search > 0, Chevron = chevron > 0 }, full, false, lead, said, room - whole);
        }

        if (Holds(mark + title + Needs(full, chevron > 0) + chevron))
        {
            return new HeadSaid(plain with { Chevron = chevron > 0 }, full, false, lead, false, 0);
        }

        for (var i = full; i <= last; i++)
        {
            if (Holds(mark + title + Needs(i, false)))
            {
                return new HeadSaid(plain, i, false, lead, false, 0);
            }
        }

        if (Holds(title + Needs(last, false)))
        {
            return new HeadSaid(plain, last, false, false, false, 0);
        }

        if (figure && last >= 0)
        {
            var left = room - Needs(last, false);
            var named = shorter > 0 && shorter < title;
            var name = named ? shorter : title;
            if (left + LayoutMath.Tolerance >= Math.Min(name, LeastLetters))
            {
                return new HeadSaid(plain with { Type = name <= left + LayoutMath.Tolerance ? natural : TypeIn(left, name) }, last, named, false, false, 0);
            }
        }

        var cut = Shortens(room, title, parts, shorter);
        return new HeadSaid(Bar(room, cut ? shorter : title, parts, 0, 0) with { Overview = false }, -1, cut, false, false, 0);
    }

    /// <summary>[S-20792] The type a name <paramref name="title"/> wide stands at in <paramref name="left"/>: by half points, never under the smallest.</summary>
    private static double TypeIn(double left, double title)
        => Math.Clamp(Math.Floor(FamilyType.BodyStrong.FontSize * TypeScale(left, title) * 2) / 2, SmallestType, FamilyType.BodyStrong.FontSize);

    /// <summary>One spare: small type draws a hair wider than its scale.</summary>
    private static double TypeScale(double left, double title) => title > 0 ? Math.Max(0, left) / (title + FamilySpace.LeastInset) : 1;

    /// <summary>
    /// [S-22484] Whether the kind's shorter word (<paramref name="shorter"/> wide; 0: it has none) stands for the title: once the search, the chevron and
    /// the overview have left and the title still does not fit whole at its natural type. Before its type goes down and before it is cut.
    /// </summary>
    public static bool Shortens(double room, double title, double parts, double shorter)
        => shorter > 0 && shorter < title && title > room - parts + LayoutMath.Tolerance;

    /// <summary>
    /// [S-22483] How far a text of another step on the title's line moves down (up is negative) to stand on the title's baseline, in whole device
    /// pixels at <paramref name="scale"/>: a line of two steps shares its baseline, not its middle or its top. Each text is where its box's top is
    /// in the bar, with its baseline as its own font measures it; 0 while either is not measured.
    /// </summary>
    public static double OntoBaseline(double titleTop, double titleBaseline, double top, double baseline, double scale)
        => titleBaseline > 0 && baseline > 0 ? ItemSize.OnPixels(titleTop + titleBaseline, scale) - ItemSize.OnPixels(top + baseline, scale) : 0;

    /// <summary>[S-20960] The room an overview in words asks for beside the title: its shortest whole wording's where that fits, else the one cut short.</summary>
    public static double Overview(double left, double whole, double brief) => whole <= left + LayoutMath.Tolerance ? whole : brief;

    /// <summary>
    /// [S-20792] What stands on the bar's line in <paramref name="room"/>, the title <paramref name="title"/> wide at its natural type
    /// and the kind's parts <paramref name="parts"/>: the search leaves first, then the chevron, then a rolled-up bar's overview
    /// (<paramref name="overview"/>: its number or one icon; 0: none), then the title's type goes down to the floor and it is cut.
    /// A rolled-up bar (<paramref name="mark"/>) with no room for seven letters of a title that is not whole says its overview's
    /// count or glyph in its place. A wider bar never shows less.
    /// </summary>
    public static HeadLine Bar(double room, double title, double parts, double search, double chevron, double overview = 0, bool mark = false)
    {
        var natural = FamilyType.BodyStrong.FontSize;
        var left = room - parts;
        var needed = title + overview;
        if (needed + search + chevron <= left + LayoutMath.Tolerance)
        {
            return new HeadLine(search > 0, chevron > 0, true, true, natural);
        }

        if (needed + chevron <= left + LayoutMath.Tolerance)
        {
            return new HeadLine(false, chevron > 0, overview > 0, true, natural);
        }

        if (needed <= left + LayoutMath.Tolerance)
        {
            return new HeadLine(false, false, overview > 0, true, natural);
        }

        var scale = TypeScale(left, title);
        var type = TypeIn(left, title);
        return !mark || type / natural <= scale || left + LayoutMath.Tolerance >= LeastTitle
            ? new HeadLine(false, false, false, true, type)
            : new HeadLine(false, false, true, false, natural);
    }

    /// <summary>
    /// [S-22486] The room the kind's parts fold to beside the title and the phrase. A part stands only where the search and the chevron stand beside it
    /// too: else it would take their place in a wider bar and give it back in a narrower one. In a line whose name gives way first
    /// (<paramref name="nameFirst"/>, the calendar's) the buttons stand before the title's letters and only its labels (<c>Labels</c>) wait for that room.
    /// </summary>
    /// <param name="least">What is the phrase's whatever the parts are.</param>
    /// <param name="search">The search with its gap, <paramref name="button"/> without it; 0: none.</param>
    public static (double Width, double Labels) Folds(double room, double least, double search, double chevron, double button, bool lead, bool nameFirst)
    {
        // Never 0: that is a line not measured, whose parts all stand.
        var all = Math.Max(1, room - (lead ? LeadRoom : 0) - search - chevron - HeadLayout.ButtonOverhang - least);
        return (nameFirst ? Math.Max(1, room - (least > 0 ? 0 : button) - HeadLayout.ButtonOverhang - least) : all, all);
    }

    /// <summary>
    /// [S-22484] [S-21130] The line of a rolled-up bar: <see cref="Bar"/>'s own order, then the mark before the title (<paramref name="lead"/>), then the
    /// title for the kind's shorter word, both before its type goes down. What left stays gone: neither the mark's room nor the shorter word brings the
    /// overview or a button back.
    /// </summary>
    public static HeadSaid Up(double room, double title, double shorter, double parts, double search, double chevron, double overview, bool mark, bool lead)
    {
        var beside = room - (lead ? LeadRoom : 0);
        if (title + parts <= beside + LayoutMath.Tolerance)
        {
            // The title is whole: what does not fit beside it leaves, its type stays.
            var full = Bar(beside, title, parts, search, chevron, overview, mark);
            var whole = full.Title && full.Type >= FamilyType.BodyStrong.FontSize;
            return new HeadSaid(whole ? full : new HeadLine(false, false, false, true, FamilyType.BodyStrong.FontSize), -1, false, lead, false, 0);
        }

        var cut = Shortens(room, title, parts, shorter);
        var line = Bar(room, cut ? shorter : title, parts, 0, 0, 0, mark);
        return new HeadSaid(line.Title ? line with { Overview = false } : line, -1, cut, false, false, 0);
    }
}
