using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>[S-20604] How a lone row stands in its card, the richest first.</summary>
public enum RowForm
{
    /// <summary>Every part of the item, on the row's line: the row as a list draws it.</summary>
    Full,

    /// <summary>Every part, stood up: the lead, the value (its bar), the name, the subtitle, the controls under each other.</summary>
    FullStack,

    /// <summary>The lead, the name and the value on one line of text, without a second line, a bar or a slider.</summary>
    Name,

    /// <summary>The same three, stood up.</summary>
    NameStack,

    /// <summary>The lead and the value (the name, for an item without one).</summary>
    Brief,

    /// <summary>The same two, stood up.</summary>
    BriefStack,

    /// <summary>The lead, the figure and its unit under each other, each as wide as the others: a card much taller than wide (<see cref="RowForms.Column"/>).</summary>
    Column,

    /// <summary>[S-20607] The column without its unit, where that cannot be read under the figure.</summary>
    Digits,

    /// <summary>The lead, the name and the value of an item with controls or a button, without them: a card no button can be pressed in.</summary>
    Quiet,

    /// <summary>The same three, stood up.</summary>
    QuietStack,

    /// <summary>The lead and the value of such an item.</summary>
    QuietBrief,

    /// <summary>What the item is about alone: its value, else its name, else its controls.</summary>
    Bare,

    /// <summary>[S-20607] The short word of an item without a reading (<see cref="Item.Brief"/>: when a meeting starts), where its name cannot be read.</summary>
    Short,

    /// <summary>The figure without its unit, in the room the figure of the moment takes.</summary>
    Number,

    /// <summary>[S-20607] The start of a reading in the least cards: a time's hour over its minutes, an amount rounded ("419", "4k").</summary>
    Least,

    /// <summary>The lead alone, of an item without a reading: the card still says what it is.</summary>
    Mark,
}

/// <summary>[S-20604] What an item draws, as its row face measured it at scale 1. 0 is a part it does not draw.</summary>
public readonly record struct RowParts
{
    /// <summary>Whether it is the thin row (one line of text) or the row.</summary>
    public bool Thin { get; init; }

    /// <summary>Whether the subtitle stands after the title on its line: the thin row's, and a row's over a slider.</summary>
    public bool Inline { get => _inline || Thin; init => _inline = value; }

    private readonly bool _inline;

    /// <summary>The lead slot's side.</summary>
    public double Lead { get; init; }

    /// <summary>The lead's glyph in that slot, or the slot's side for a picture.</summary>
    public double Glyph { get; init; }

    public double Title { get; init; }

    public double Subtitle { get; init; }

    /// <summary>The end (the reading held to its kind's widest, the text, the button) with its arrow.</summary>
    public double End { get; init; }

    public double EndHeight { get; init; }

    /// <summary>The end's type size.</summary>
    public double EndText { get; init; }

    /// <summary>Whether the end is a reading: it is what the widget is about, so a stack draws it at the display size.</summary>
    public bool Reading { get; init; }

    /// <summary>Whether the end is a button (Join): something to press, never what the item is about.</summary>
    public bool Action { get; init; }

    /// <summary>The figure of the moment (the reading's, else the short word's) without unit and arrow.</summary>
    public double Number { get; init; }

    /// <summary>[S-20607] The short word of an item without a reading, whole.</summary>
    public double Short { get; init; }

    /// <summary>[S-20608] The column's figure (its unit) at <see cref="RowForms.StackValue"/>: as wide as the kind's widest, a line for each part.</summary>
    public double ColumnWidth { get; init; }

    public double ColumnHeight { get; init; }

    /// <summary>[S-20607] The column's figure without its unit.</summary>
    public double Digits { get; init; }

    /// <summary>[S-20607] The start of the reading alone (<see cref="RowForms.Least"/>), and its height.</summary>
    public double Least { get; init; }

    public double LeastHeight { get; init; }

    /// <summary>[S-20608] The type size of the column's unit, no wider than the figure where it can be; 0 for no unit.</summary>
    public double ColumnUnit { get; init; }

    /// <summary>[S-20609] The texts wrapped, at each of <see cref="RowForms.Wraps"/>; null: estimated from their one line.</summary>
    public IReadOnlyList<RowWrap>? Wrapped { get; init; }

    /// <summary>The width of a bar in the end's block, under the value.</summary>
    public double Bar { get; init; }

    /// <summary>What a bar under the row adds to its height.</summary>
    public double Under { get; init; }

    public double Controls { get; init; }

    public double ControlsHeight { get; init; }

    /// <summary>Whether its control is a switch, whose state its icon tells too (in the accent while on).</summary>
    public bool Switch { get; init; }

    /// <summary>The least travel of its slider.</summary>
    public double Slider { get; init; }

    /// <summary>What the trend arrow and its gap take of <see cref="End"/>.</summary>
    public double Arrow { get; init; }

    /// <summary>The height the row's parts have at its natural size.</summary>
    public double Line { get; init; }
}

/// <summary>[S-20609] The room an item's title and subtitle take wrapped at <paramref name="Most"/>, every word shown.</summary>
public readonly record struct RowWrap(double Most, double TitleWidth, double TitleHeight, double SubtitleWidth, double SubtitleHeight);

/// <summary>[S-20604] The form of a lone row for a box: which parts show and at what scale.</summary>
public readonly record struct RowFit(RowForm Form, double Scale)
{
    /// <summary>The insets it keeps in its card, in the card's DIPs.</summary>
    public (double X, double Y) Inset { get; init; }

    /// <summary>What it was picked for.</summary>
    public FormNeed Need { get; init; }

    /// <summary>[S-20608] The height its parts leave of the card's, at scale 1.</summary>
    public double Spare { get; init; }

    /// <summary>
    /// [S-20608] What it puts between its <paramref name="groups"/> (the lead, the value, the texts, the controls) of <see cref="Spare"/>, at
    /// scale 1: a column shares it all evenly; a stack only what is past its own height, so a card just taller than its parts keeps them together.
    /// </summary>
    public double Between(int groups) => !Stacked || groups < 2 ? 0 : Math.Max(0, Form is RowForm.Column or RowForm.Digits ? Spare : Spare - Need.Height) / (groups + 1);

    /// <summary>[S-20609] Whether its texts run over as many lines as they need, never cut.</summary>
    public bool Wraps { get; init; }

    /// <summary>[S-20612] Whether the card has room for its status mark.</summary>
    public bool Marked { get; init; }

    /// <summary>Whether its parts stand on the row's line, the value at its end.</summary>
    public bool Across => Form is RowForm.Full or RowForm.Name or RowForm.Brief or RowForm.Quiet or RowForm.QuietBrief;

    public bool Stacked => Form is RowForm.FullStack or RowForm.NameStack or RowForm.BriefStack or RowForm.QuietStack or RowForm.Column or RowForm.Digits;

    public bool Title => Form is RowForm.Full or RowForm.FullStack or RowForm.Name or RowForm.NameStack or RowForm.Quiet or RowForm.QuietStack;

    /// <summary>The second line, the bar and the slider.</summary>
    public bool Extras => Form is RowForm.Full or RowForm.FullStack;

    /// <summary>The item's controls, beside its value.</summary>
    public bool Controls => Form < RowForm.Column;

    /// <summary>The value's trend arrow: with the whole item only, so it never takes a name's room.</summary>
    public bool Arrow => Extras;

    public bool Lead => Form < RowForm.Bare || Form == RowForm.Mark;

    public bool Unit => Form is not (RowForm.Number or RowForm.Digits or RowForm.Least);
}

/// <summary>
/// [S-20604] The forms of the row and the thin row drawn alone in a card (WR-156, WR-157), over <see cref="FormFit"/>: the whole
/// item; without its second line and bar; its icon and value; the value; the figure; the icon. Where the card is far from a
/// row's shape the parts stand under each other, the value at <see cref="FamilyType.Title"/>, long texts on more than one line
/// ([S-20609]). At the natural size it is the very row a list draws, at scale 1. A list's rows never come here: their height is
/// the list's. Pure.
/// </summary>
public static class RowForms
{
    /// <summary>A name is cut to no less than this before its form gives way: the start a reader knows it by (<see cref="ItemLayout.LineRoom"/>'s).</summary>
    public const double NameLeast = 96;

    /// <summary>The most of a name that shares a line with a slider.</summary>
    public const double NameMost = 192;

    /// <summary>The start of a text that is still worth its room: a name alone, a thin row's second text.</summary>
    public const double NameStart = 48;

    /// <summary>The lead slot's side in a stack, over the value.</summary>
    public const double StackLead = 44;

    /// <summary>The lead slot's side on a row's one line of text (<see cref="RowForm.Name"/>, <see cref="RowForm.Brief"/>).</summary>
    public const double LineLead = ItemLayout.DenseLead;

    /// <summary>[S-20609] The widths a stack's texts are wrapped at: the one its card draws largest is taken.</summary>
    public static IReadOnlyList<double> Wraps { get; } = [96, 144, 192];

    /// <summary>A control's glyph at scale 1, in either row's square; a switch is read by its track, as tall.</summary>
    private const double ControlGlyph = FamilyShape.Icon;

    /// <summary>[S-20608] How much taller than wide a card is that stands a figure's parts under each other.</summary>
    public const double ColumnShape = 2;

    /// <summary>
    /// [S-20609] What texts on more than one line are worth against the same on one: a line stays one until it is drawn a fifth smaller than two.
    /// </summary>
    private const double WrapWorth = 0.8;

    /// <summary>What a line of an item without a reading is worth against its stack: in a card as tall as it is wide the stack fills more.</summary>
    private const double LineWorth = 0.7;

    /// <summary>A stack's reading: its type over the row's.</summary>
    public static TypeStep StackValue => FamilyType.Title;

    /// <summary>The start of a second line that still says something: a line with less room for it is the next form's.</summary>
    private const double SecondLeast = 80;

    /// <summary>
    /// [S-20612] The form of <paramref name="parts"/> in a card whose status mark (stale, failed) takes <paramref name="mark"/> of a line's
    /// width, in the card's DIPs: before the value, or in a corner nothing reaches. A card with no room for it beside its icon and value
    /// is drawn without (<see cref="RowFit.Marked"/>): what it reads comes first.
    /// </summary>
    public static RowFit Fit(RowParts parts, double width, double height, double mark)
    {
        var plain = Of(parts, width, height, 0);
        if (!(mark > 0))
        {
            return plain;
        }

        var marked = Of(parts, width, height, mark);
        return marked.Need.Detail >= Math.Min(MarkDetail, plain.Need.Detail) && (marked.Across || Corner(parts, marked, width, mark))
            ? marked with { Marked = true }
            : plain;
    }

    /// <summary>The icon and the value: what a card keeps beside its status mark.</summary>
    private const int MarkDetail = 10;

    /// <summary>Whether a mark in the card's top end corner stands over none of the parts down its middle.</summary>
    private static bool Corner(RowParts parts, RowFit fit, double width, double mark)
    {
        var side = mark - FamilySpace.S2;
        var left = width - FamilySpace.Inset - side - FamilySpace.S1;
        var top = (fit.Lead && parts.Lead > 0 ? LeadSide(parts, fit.Form) : fit.Need.Width) * fit.Scale;
        var over = fit.Inset.Y + (fit.Spare * fit.Scale / 5);
        return left >= 0 && (left >= (width + top) / 2 || over >= FamilySpace.S1 + side);
    }

    /// <summary>The form of <paramref name="parts"/> in a card of <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static RowFit Fit(RowParts parts, double width, double height) => Of(parts, width, height, 0);

    private static RowFit Of(RowParts parts, double width, double height, double mark)
    {
        var ways = Ways(parts);
        var whole = WholeOf(parts);
        if (ways.Count == 0)
        {
            return new RowFit(RowForm.Full, 1);
        }

        // [S-20613] Every smaller card first, so none draws what the item is about larger than this one.
        var (across, down) = (Sides(width), Sides(height));
        var over = new double[across.Count];
        var taken = (Way: ways[^1], Scale: 0.0, Main: 0.0);
        foreach (var y in down)
        {
            var before = 0.0;
            for (var x = 0; x < across.Count; x++)
            {
                taken = Taken(ways, whole, across[x], y, mark, Math.Max(before, over[x]));
                before = Math.Max(Math.Max(before, over[x]), taken.Main);
                over[x] = before;
            }
        }

        var need = taken.Way.Line ? Beside(taken.Way.Need, width, mark) : taken.Way.Need;
        return new RowFit(taken.Way.Form, taken.Scale)
        {
            Inset = (need.InsetAt(width), need.InsetAt(height)),
            Need = need,
            Spare = taken.Scale > 0 ? Math.Max(0, ((height - (2 * need.InsetAt(height))) / taken.Scale) - need.Height) : 0,
            Wraps = taken.Way.Wraps,
        };
    }

    /// <summary>One way an item can stand: its form's room and the size at scale 1 of what it is about (0: none of it that counts).</summary>
    private readonly record struct Way(RowForm Form, FormNeed Need, bool Wraps, double Main)
    {
        public bool Line => new RowFit(Form, 1).Across;

        /// <summary>A text cut at the natural size: at that size or not at all.</summary>
        public bool AtOne => Need.Cut > 0 && Need.Cut < Need.Width;
    }

    /// <summary>[S-20613] The cards a card is compared with, up to itself: every cell of the grid to 400, coarser over that.</summary>
    private static List<double> Sides(double length)
    {
        var sides = new List<double>(64);
        for (var at = 20.0; at < length && at < 4000; at += at < 400 ? 10 : at < 800 ? 20 : 100)
        {
            sides.Add(at);
        }

        sides.Add(length);
        return sides;
    }

    /// <summary>
    /// What an item's ways are held against: the type size of what it is about in a stack (<paramref name="Stood"/>), the height of the whole item
    /// stood up (<paramref name="Block"/>), the least width of it beside each other for each unit its line draws the value at
    /// (<paramref name="Beside"/>, 0: no matter), its card's natural height, and its lines' limit where they leave something out.
    /// </summary>
    private readonly record struct Whole(double Stood, double Block, double Beside, double Height, double LineMost, double FigureLeast, double PartLeast);

    private static Whole WholeOf(RowParts parts)
    {
        var block = Need(parts, RowForm.FullStack) ?? Need(parts, RowForm.NameStack) ?? Need(parts, RowForm.BriefStack);

        // An item with nothing but its name to leave out keeps that.
        var beside = !parts.Reading || parts.EndText <= 0 || Need(parts, RowForm.NameStack) is null ? 0
            : Needs(parts, RowForm.Full).Select(n => n.Need.Width).DefaultIfEmpty(0).Min() / parts.EndText;
        return new Whole(
            parts.Reading ? StackValue.FontSize : FamilyType.Body.FontSize,
            block?.Height ?? 0,
            beside,
            parts.Line + (2 * FamilySpace.Inset),
            // As large as a stack whose name is just legible draws the value, so neither blocks the other.
            parts.Reading && parts.EndText > 0 ? StackValue.FontSize * ScaleFloor.Text / FamilyType.Body.FontSize / parts.EndText : 0.9,
            parts.Reading ? 10 : ScaleFloor.Text,
            // An item without a reading keeps one size of its name until it is whole.
            parts.Reading ? 0 : 0.9 * FamilyType.Body.FontSize);
    }

    private static List<Way> Ways(RowParts parts)
        => [.. Enum.GetValues<RowForm>().SelectMany(form => Needs(parts, form).Select(n => new Way(form, n.Need, n.Wraps, n.Need is { Detail: < FigureDetail, Cut: > 0 } ? 0 : Main(parts, form))))];

    /// <summary>The size of what the item is about as <paramref name="form"/> draws it at scale 1; 0 where it draws none of it.</summary>
    private static double Main(RowParts parts, RowForm form)
    {
        var stacked = new RowFit(form, 1).Stacked;
        return form is RowForm.Mark or RowForm.Short || (!parts.Reading && (form is RowForm.Number or RowForm.Column or RowForm.Digits || parts.Title <= 0)) ? 0
            : !parts.Reading ? FamilyType.Body.FontSize
            : stacked ? StackValue.FontSize : parts.EndText;
    }

    /// <summary>
    /// [S-20613] The scale <paramref name="way"/> is drawn at. The whole item fills its card. A form that leaves something out grows only as far as
    /// the whole one is drawn in a card that tall, and never past its own type: a bigger card adds what is missing before it adds size.
    /// </summary>
    private static double ScaleOf(Way way, Whole whole, double width, double height, double mark)
    {
        var need = way.Line && mark > 0 ? Beside(way.Need, width, mark) : way.Need;
        if (way.AtOne)
        {
            return FormFit.ScaleOf(need with { Width = need.Cut, Cut = 0 }, width, height) >= 0.999 ? 1 : 0;
        }

        var scale = FormFit.ScaleOf(need, width, height);
        if (way.Main <= 0 || whole.Block <= 0)
        {
            return scale;
        }

        var stack = whole.Stood / way.Main;
        double Stands(double tall) => Math.Max(0, tall - (2 * FamilySpace.InsetAt(tall))) / whole.Block;
        if (way.Need.Detail >= WholeDetail)
        {
            // Beside each other no larger than the same parts stood up in the squarest card that draws them so, and the other way round.
            return way.Line ? Math.Min(scale, Math.Max(1, Stands(width / LineShape) * stack))
                : whole.Beside > 0 ? Math.Min(scale, Math.Max(0, (LineShape * height) - (2 * FamilySpace.Inset)) / whole.Beside / way.Main) : scale;
        }

        // A part of the item grows with the card's height, but no larger than the whole item is drawn in a card that tall and wide enough for its line:
        // a wider card would lose the value's size or what a lower one already shows.
        var beside = whole.Beside > 0 ? Math.Max(0, (LineShape * height) - (2 * FamilySpace.Inset)) / whole.Beside / way.Main : double.PositiveInfinity;
        if (way.Line)
        {
            return Math.Min(scale, Math.Max(whole.LineMost, Math.Min(beside, Math.Min(1, height / PartHeight) * stack)));
        }

        var least = Math.Max(way.Need.Text > 0 ? ScaleFloor.Text / way.Need.Text : 0, way.Need.Glyph > 0 ? ScaleFloor.Glyph / way.Need.Glyph : 0);
        var figure = whole.FigureLeast / way.Main;
        return Math.Min(scale, Math.Max(least, way.Need.Detail < FigureDetail ? figure : Math.Max(Math.Max(figure, whole.PartLeast / way.Main), Math.Min(beside, Math.Min(Stands(height), Math.Min(1, height / PartHeight)) * stack))));
    }

    private const int WholeDetail = 14;

    /// <summary>[S-20613] A card at least this much wider than tall stands an item's parts beside each other, any other under each other: the box says it, not the item's texts.</summary>
    public const double LineShape = 2;

    /// <summary>
    /// The height from which a stack that leaves something out has its natural size: under it a card twice as wide, which stands the parts beside
    /// each other, would draw the value smaller.
    /// </summary>
    private const double PartHeight = 150;

    /// <summary>From here on a form shows more than a figure, a name or a word alone, which stay small until an icon or a unit stands beside them.</summary>
    private const int FigureDetail = 5;

    /// <summary>
    /// [S-20613] The way for one card: of those that are legible and draw what the item is about no smaller than <paramref name="floor"/> (the most
    /// any smaller card does), the one that says most; of two that say the same the one its shape asks for, then the one drawn larger.
    /// </summary>
    private static (Way Way, double Scale, double Main) Taken(List<Way> ways, Whole whole, double width, double height, double mark, double floor)
    {
        var line = width >= LineShape * height;
        var column = height >= ColumnShape * width;
        var best = -1;
        var (bestScale, bestRank) = (0.0, double.NegativeInfinity);
        for (var i = 0; i < ways.Count; i++)
        {
            var way = ways[i];
            var scale = ScaleOf(way, whole, width, height, mark);
            if (scale <= 0 || !FormFit.Legible(way.Need, scale))
            {
                continue;
            }

            var main = way.Main * scale;
            var size = way.Need.Reads > 0 ? way.Need.Reads * scale : main;
            var rank = (way.Need.Detail * 1e4) + (way.Line == line ? 5e3 : 0) + Math.Min(size, 4e3);

            // [S-20609] A text is cut in a card of the row's own height, which keeps its type size; a taller one shows it whole.
            rank += !way.AtOne ? 0 : height <= whole.Height + 0.5 ? 4e3 : -5e3;

            // Smaller than in a smaller card, or a column in a line's card: only where nothing else stands. In a square card a column is worth a little more than the value alone.
            rank -= main < floor - 0.01 ? 2e6 : 0;
            rank -= way.Form is not (RowForm.Column or RowForm.Digits) || column ? 0 : line ? 1e6 : 5e4;
            if (rank > bestRank)
            {
                (best, bestScale, bestRank) = (i, scale, rank);
            }
        }

        best = best < 0 ? ways.Count - 1 : best;
        bestScale = bestScale > 0 ? bestScale : FormFit.ScaleOf(ways[best].Need with { Cut = 0 }, width, height);
        return (ways[best], bestScale, ways[best].Main * bestScale);
    }

    /// <summary>A line's need as wide as its card must be over the mark's room, which is not drawn at the line's scale.</summary>
    private static FormNeed Beside(FormNeed need, double width, double room)
    {
        if (!(room > 0))
        {
            return need;
        }

        var inner = width - (2 * need.InsetAt(width));
        var more = inner / Math.Max(1, inner - room);
        return need with { Width = need.Width * more, Cut = need.Cut * more };
    }

    /// <summary>What <paramref name="form"/> needs of <paramref name="parts"/>, its texts whole on one line each; null where the item has nothing to draw it with.</summary>
    public static FormNeed? Need(RowParts parts, RowForm form)
    {
        var one = parts with { Wrapped = [new RowWrap(double.PositiveInfinity, parts.Title, FamilyType.Body.LineHeight, parts.Subtitle, parts.Subtitle > 0 ? (parts.Thin ? FamilyType.Body : FamilyType.Caption).LineHeight : 0)] };
        return Needs(one, form).Select(n => (FormNeed?)n.Need).FirstOrDefault();
    }

    /// <summary>The lead slot's side in <paramref name="form"/>.</summary>
    public static double LeadSide(RowParts parts, RowForm form) => form switch
    {
        RowForm.FullStack or RowForm.NameStack or RowForm.BriefStack or RowForm.QuietStack => StackLead,

        // [S-20608] No wider than the figure under it, so the width is the figure's.
        RowForm.Column or RowForm.Digits => Math.Clamp(parts.ColumnWidth, LineLead, StackLead),
        RowForm.Name or RowForm.Brief or RowForm.Quiet or RowForm.QuietBrief => Math.Min(parts.Lead, LineLead),
        _ => parts.Lead,
    };

    /// <summary>
    /// What <paramref name="form"/> needs of <paramref name="parts"/>, once for each way it can stand; none where the item has nothing to draw it with, or it would say no
    /// more than the next. A text that is whole says more than one cut, so a stack is cut only where nothing else is legible.
    /// </summary>
    private static IEnumerable<(FormNeed Need, bool Wraps)> Needs(RowParts parts, RowForm form)
    {
        var value = parts.Reading && parts.End > 0;
        var pressed = parts.Controls > 0 || parts.Action;

        // Without its buttons, and without an end that is not what it is about (a phone number, a track's times).
        var quiet = parts with { Controls = 0, ControlsHeight = 0, End = value ? parts.End : 0, EndHeight = value ? parts.EndHeight : 0, Action = false };
        var gives = pressed || (parts.End > 0 && !value);
        var named = parts.Title > 0;
        var stands = value || pressed || parts.Lead > 0;
        switch (form)
        {
            case RowForm.Full:
                return Lines(parts, form, 14, named, extras: true);
            case RowForm.FullStack:
                return named && stands ? Wrapped(parts, form, 14, extras: true) : [];
            case RowForm.Name:
                return named && (!parts.Thin || parts.Subtitle > 0 || parts.Slider > 0 || parts.Arrow > 0) ? Lines(parts, form, 12, named: true, extras: false) : [];
            case RowForm.NameStack:
                return named && stands && (parts.Subtitle > 0 || parts.Bar > 0 || parts.Under > 0 || parts.Slider > 0 || parts.Arrow > 0) ? Wrapped(parts, form, 12, extras: false) : [];
            case RowForm.Brief:
                return parts.Lead > 0 && value ? [(Line(parts, form, 10, named: false, extras: false), false)] : [];
            case RowForm.BriefStack:
                return parts.Lead > 0 && value ? [(Stack(parts, form, 10, null, extras: false), false)] : [];
            case RowForm.Column:
                return parts.ColumnWidth > 0 ? [(Column(parts, value), false)] : [];
            case RowForm.Digits:
                return parts.ColumnWidth > 0 && parts.ColumnUnit > 0 && parts.ColumnHeight > StackValue.LineHeight ? [(Column(parts with { ColumnUnit = 0, ColumnHeight = parts.ColumnHeight - StackValue.LineHeight, ColumnWidth = Math.Min(parts.ColumnWidth, parts.Digits > 0 ? parts.Digits : parts.ColumnWidth) }, value) with { Detail = value && parts.Lead > 0 ? 9 : 1 }, false)] : [];
            case RowForm.Quiet:
                return named && gives && (value || parts.Lead > 0) ? Lines(quiet, form, 8, named: true, extras: false) : [];
            case RowForm.QuietStack:
                return named && gives && (value || parts.Lead > 0) ? Wrapped(quiet, form, 8, extras: false) : [];
            case RowForm.QuietBrief:
                return parts.Lead > 0 && value && parts.Controls > 0 ? [(Line(quiet, form, 6, named: false, extras: false), false)] : [];
            case RowForm.Bare when value:
                return [(new FormNeed(4, parts.End - parts.Arrow, parts.EndHeight, parts.EndText) { Centred = true }, false)];
            case RowForm.Bare when named && parts.Switch && parts.Lead > 0:
                // [S-20607] What a toggle is about is whether it is on: its icon says it, its name does not.
                return [];
            case RowForm.Bare when named:
                // Its name: whole on one line or more, else its start.
                return
                [
                    .. Texts(parts).Select(w => (new FormNeed(4, w.TitleWidth, w.TitleHeight, FamilyType.Body.FontSize) { Centred = true }, true)),
                    (new FormNeed(4, parts.Title, FamilyType.Body.LineHeight, FamilyType.Body.FontSize) { Centred = true }, false),
                    (new FormNeed(3, parts.Title, FamilyType.Body.LineHeight, FamilyType.Body.FontSize)
                    {
                        Cut = Math.Min(parts.Title, parts.Lead > 0 || parts.Short > 0 ? NameLeast : NameStart),
                        Centred = true,
                    }, false),
                ];
            case RowForm.Bare:
                return parts.Controls > 0 ? [(new FormNeed(4, parts.Controls, parts.ControlsHeight, 0, ControlGlyph) { Centred = true }, false)] : [];
            case RowForm.Short:
                return !value && parts.Short > 0 ? [(new FormNeed(2, parts.Short, FamilyType.Title.LineHeight, FamilyType.Title.FontSize) { Centred = true }, false)] : [];
            case RowForm.Number:
                return parts.Number <= 0 ? []
                    : value ? [(new FormNeed(1, parts.Number, parts.EndHeight, parts.EndText) { Centred = true }, false)]
                    : [(new FormNeed(1, parts.Number, FamilyType.Title.LineHeight, FamilyType.Title.FontSize) { Centred = true }, false)];
            case RowForm.Least:
                return value && parts.Least > 0 ? [(new FormNeed(0, parts.Least, parts.LeastHeight, parts.EndText) { Centred = true }, false)] : [];
            default:
                return value && parts.Least > 0 ? []
                    : parts.Lead > 0 ? [(new FormNeed(0, parts.Lead, parts.Lead, 0, parts.Glyph) { Centred = true }, false)]
                    // Without an icon, its buttons: a track's play is more than two letters of its name.
                    : named && parts.Controls > 0 ? [(new FormNeed(0, parts.Controls, parts.ControlsHeight, 0, ControlGlyph) { Centred = true }, false)] : [];
        }
    }

    /// <summary>[S-20609] The texts at each width of <see cref="Wraps"/>.</summary>
    private static IEnumerable<RowWrap> Texts(RowParts parts)
        => parts.Wrapped ?? Wraps.Select(most => new RowWrap(
            most,
            Math.Min(parts.Title, most),
            Math.Ceiling(parts.Title / most) * FamilyType.Body.LineHeight,
            Math.Min(parts.Subtitle, most),
            Math.Ceiling(parts.Subtitle / most) * (parts.Thin ? FamilyType.Body : FamilyType.Caption).LineHeight));

    private static IEnumerable<(FormNeed Need, bool Wraps)> Wrapped(RowParts parts, RowForm form, int detail, bool extras)
        => Texts(parts).Select(w =>
        {
            var need = Stack(parts, form, detail, w, extras);
            var one = w.TitleHeight <= FamilyType.Body.LineHeight && (!extras || w.SubtitleHeight <= FamilyType.Body.LineHeight);
            return (one ? need : need with { Reads = need.Reads * WrapWorth }, true);
        });

    /// <summary>[S-20609] The parts side by side: the texts on one line each (cut at the natural size), or wrapped beside the rest where the card is tall enough.</summary>
    private static IEnumerable<(FormNeed Need, bool Wraps)> Lines(RowParts parts, RowForm form, int detail, bool named, bool extras)
    {
        var line = Line(parts, form, detail, named, extras);

        // Cut only at the natural size: over it the texts are whole, under it another form says more than a start.
        var cut = line.Cut > 0 && line.Cut < line.Width;
        var whole = line with { Cut = 0 };
        IEnumerable<(FormNeed Need, bool Wraps)> ones = cut ? [(whole, false), (line with { Reads = line.Reads }, false)] : [(whole, false)];
        if (!named || (extras && parts.Slider > 0))
        {
            return ones;
        }

        var subtitle = extras && parts.Subtitle > 0;
        var one = parts.Inline && subtitle ? parts.Title + FamilySpace.S2 + parts.Subtitle : Math.Max(parts.Title, subtitle ? parts.Subtitle : 0);
        return
        [
            .. ones,
            .. Texts(parts).Select(w => (line with
            {
                Width = line.Width - one + Math.Max(w.TitleWidth, subtitle ? w.SubtitleWidth : 0),
                Height = Math.Max(line.Height, w.TitleHeight + (subtitle ? w.SubtitleHeight : 0) + (extras ? parts.Under : 0)),
                Cut = 0,
                Reads = line.Reads * WrapWorth,
            }, true)),
        ];
    }

    /// <summary>[S-20608] The lead, the figure and its unit under each other. A reading says as much so as beside its icon; a short word, less than the name.</summary>
    private static FormNeed Column(RowParts parts, bool value)
    {
        var lead = parts.Lead > 0 ? LeadSide(parts, RowForm.Column) : 0;
        return new FormNeed(value ? lead > 0 ? 10 : 4 : 2, Math.Max(lead, parts.ColumnWidth), (lead > 0 ? lead + FamilySpace.S2 : 0) + parts.ColumnHeight, parts.ColumnUnit > 0 ? Math.Min(parts.ColumnUnit, StackValue.FontSize) : StackValue.FontSize, Glyph(parts with { Controls = 0 }, lead))
        {
            Centred = true,
            Reads = StackValue.FontSize,
        };
    }

    /// <summary>The parts side by side: 8 after the lead, 12 before the end and before the controls.</summary>
    private static FormNeed Line(RowParts parts, RowForm form, int detail, bool named, bool extras)
    {
        var lead = parts.Lead > 0 ? LeadSide(parts, form) : 0;
        var subtitle = extras ? parts.Subtitle : 0;
        var name = !named ? 0 : parts.Inline && subtitle > 0 ? parts.Title + FamilySpace.S2 + subtitle : Math.Max(parts.Title, subtitle);
        // On the thin row's one line the name and the slider share the room (ItemSliders.Split): whole, the name's share holds it.
        var shared = parts.Thin && named;
        var slider = !extras || parts.Slider <= 0 ? 0 : parts.Slider + (shared ? ItemSliders.NameLeast + ItemSliders.Gap : 0);
        var whole = Math.Max(slider > 0 && shared ? (Math.Min(name, NameMost) + ItemSliders.Gap) / (1 - ItemSliders.Share) : name, slider);
        // A thin row's second text follows the name on its line: a line with no room for its start is the next form's.
        var second = parts.Thin && subtitle > 0 && slider <= 0 ? FamilySpace.S2 + Math.Min(subtitle, NameStart) : 0;
        var under = parts.Inline ? 0 : Math.Min(subtitle, SecondLeast);
        var cut = Math.Max(Math.Max(Math.Min(parts.Title, NameLeast) + second, under), slider);
        whole = Math.Max(whole, cut);
        var end = Math.Max(parts.End - (new RowFit(form, 1).Arrow ? 0 : parts.Arrow), extras ? parts.Bar : 0);

        var room = lead;
        room += room > 0 && (named || slider > 0) ? FamilySpace.GlyphGap : 0;
        var rest = (end > 0 ? FamilySpace.S3 + end : 0) + (parts.Controls > 0 ? FamilySpace.S3 + parts.Controls : 0);
        var height = extras ? parts.Line : Math.Max(Math.Max(lead, FamilyType.Body.LineHeight), Math.Max(parts.EndHeight, parts.ControlsHeight));
        var text = named ? (subtitle > 0 && !parts.Thin ? FamilyType.Caption.FontSize : FamilyType.Body.FontSize) : double.PositiveInfinity;
        text = Math.Min(text, end > 0 ? parts.EndText : double.PositiveInfinity);
        return new FormNeed(detail, room + (named || slider > 0 ? whole : 0) + rest, height, double.IsFinite(text) ? text : 0, Glyph(parts, lead))
        {
            Cut = named || slider > 0 ? room + cut + rest : 0,
            Reads = parts.Reading ? parts.EndText : FamilyType.Body.FontSize * LineWorth,
        };
    }

    /// <summary>The parts under each other: the lead, 8, the value (its bar and 4), the name, the subtitle, 12, the controls or the button.</summary>
    private static FormNeed Stack(RowParts parts, RowForm form, int detail, RowWrap? texts, bool extras)
    {
        var lead = parts.Lead > 0 ? StackLead : 0;
        var grown = parts.Reading && parts.EndText > 0 ? StackValue.FontSize / parts.EndText : 1;
        // As much room after the value as its arrow takes before it: the value stands in the middle, over its name.
        var arrow = new RowFit(form, 1).Arrow ? 2 * parts.Arrow : 0;
        var end = ((parts.End - parts.Arrow) * grown) + arrow;
        var subtitle = extras && parts.Subtitle > 0;
        var name = texts is { } wrapped ? Math.Max(wrapped.TitleWidth, subtitle ? wrapped.SubtitleWidth : 0) : 0;
        var bar = extras ? parts.Bar : 0;
        var slider = extras ? parts.Slider : 0;
        var width = Math.Max(name, Math.Max(Math.Max(lead, end), Math.Max(Math.Max(bar, slider), parts.Controls)));

        var height = lead > 0 ? lead + FamilySpace.S2 : 0;
        height += parts.End > 0 ? parts.Reading ? StackValue.LineHeight : parts.EndHeight : 0;
        height += bar > 0 ? FamilySpace.S2 + FamilyShape.Track + FamilySpace.S1 : 0;
        height += texts is { } t ? t.TitleHeight + (subtitle ? t.SubtitleHeight : 0) : 0;
        height += slider > 0 ? ItemSliders.Band : 0;
        height += extras && parts.Under > 0 ? FamilySpace.S2 + FamilyShape.Track : 0;
        height += parts.Action ? FamilySpace.S3 : 0;
        height += parts.Controls > 0 ? FamilySpace.S3 + parts.ControlsHeight : 0;

        var text = texts is null ? double.PositiveInfinity : subtitle && !parts.Thin ? FamilyType.Caption.FontSize : FamilyType.Body.FontSize;
        text = Math.Min(text, parts.End > 0 ? parts.EndText * grown : double.PositiveInfinity);
        return new FormNeed(detail, width, height, double.IsFinite(text) ? text : 0, Glyph(parts, lead))
        {
            Centred = texts is null,
            Reads = parts.Reading ? parts.EndText * grown : FamilyType.Body.FontSize,
        };
    }

    /// <summary>
    /// The smallest glyph of a form: the lead's where its slot is drawn <paramref name="side"/> wide, and a control's: a button too
    /// small to read is too small to press.
    /// </summary>
    private static double Glyph(RowParts parts, double side)
    {
        var lead = parts.Lead > 0 && side > 0 ? parts.Glyph * side / parts.Lead : double.PositiveInfinity;
        var control = parts.Controls > 0 ? ControlGlyph : double.PositiveInfinity;
        var least = Math.Min(lead, control);
        return double.IsFinite(least) ? least : 0;
    }

    /// <summary>
    /// [S-20604] A reading's figure alone: its first one ("3.4" of "3.4 GB / 7.8 GB"), without a percent or a degree sign on
    /// either side of it (a Turkish "%55" is "55").
    /// </summary>
    public static string Number(string? value)
    {
        var figure = ReadoutRules.Parts(value)[0].Text;
        var start = 0;
        var end = figure.Length;
        while (start < end && IsMark(figure[start]))
        {
            start++;
        }

        while (end > start && IsMark(figure[end - 1]))
        {
            end--;
        }

        return figure[start..end];
    }

    /// <summary>
    /// [S-20608] A reading as a column draws it: its figure, a line for each part of a time ("1:14" is "1" over "14", "3d 5h" its days over its hours), and the
    /// unit after it (the mark beside it for a percentage written as one).
    /// </summary>
    public static (IReadOnlyList<string> Lines, string Unit) Column(string? value, string? unit)
    {
        var figure = Number(value);
        if (string.IsNullOrWhiteSpace(unit))
        {
            var parts = ReadoutRules.Parts(value);
            var mark = parts[0].Text.Trim().Trim([.. figure.Distinct()]).Trim();
            unit = mark.Length > 0 && mark.All(IsMark) ? mark : parts.Count > 1 ? parts[1].Text.Trim(' ', '/', '\u00a0', '\u202f') : string.Empty;
        }

        return (figure.Split([':', ' '], StringSplitOptions.RemoveEmptyEntries), unit.Trim());
    }

    /// <summary>The line of a time's part over the next, at the row's value type: figures reach under no line of text.</summary>
    public const double LeastLine = 0.86;

    /// <summary>
    /// [S-20607] The start of a reading, for a card that holds no more: a time's first two parts under each other, the days of "3d 5h", an
    /// amount without its decimals ("419" of 418.62) and in thousands from four figures on ("4k"). Empty for what is no figure.
    /// </summary>
    public static IReadOnlyList<string> Least(string? value)
    {
        var figure = Number(value);
        if (!figure.Any(char.IsDigit))
        {
            return [];
        }

        if (figure.Contains(':', StringComparison.Ordinal))
        {
            return [.. figure.Split(':', StringSplitOptions.RemoveEmptyEntries).Take(2)];
        }

        figure = figure.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
        var at = figure.LastIndexOfAny(['.', ',', '\u066b']);
        var decimals = at < 0 ? string.Empty : figure[(at + 1)..];
        var whole = at >= 0 && (decimals.Length != 3 || figure.TrimStart('-', '\u2212').StartsWith('0')) ? figure[..at] : figure;
        var digits = string.Concat(whole.Where(char.IsDigit));
        if (!decimals.All(char.IsAsciiDigit) || digits.Length is 0 or > 12 || !digits.All(char.IsAsciiDigit) || !figure.All(c => char.IsDigit(c) || c is '.' or ',' or '\'' or '\u2019' or '\u00a0' or '\u202f' or '-' or '\u2212'))
        {
            return [whole];
        }

        var amount = long.Parse(digits, System.Globalization.CultureInfo.InvariantCulture) + (whole.Length < figure.Length && decimals.Length > 0 && decimals[0] >= '5' ? 1 : 0);
        var sign = figure[0] is '-' or '\u2212' ? figure[..1] : string.Empty;
        string Of(double over, string mark) => sign + Math.Round(amount / over, MidpointRounding.AwayFromZero).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + mark;
        return [amount < 1000 ? Of(1, string.Empty) : amount < 999_500 ? Of(1000, "k") : amount < 999_500_000 ? Of(1e6, "M") : Of(1e9, "B")];
    }

    private static bool IsMark(char c) => c is '%' or '٪' or '°' || char.IsWhiteSpace(c);
}
