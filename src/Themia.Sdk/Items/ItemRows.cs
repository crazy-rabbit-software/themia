using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>[S-21594] How wide a text is on a step (rounded up to whole DIPs), and how far under its line's top a step's letters stand.</summary>
public readonly record struct ItemMeasure(Func<string, TypeStep, double> Wide, Func<TypeStep, double> Baseline)
{
    /// <summary>A fact's width on <paramref name="step"/>, each run at its own weight; at least its <see cref="ItemFact.Hold"/>'s.</summary>
    public double Of(ItemFact? fact, TypeStep step)
    {
        var width = Drawn(fact, step);
        if (fact is null || fact.Hold.Length == 0)
        {
            return width;
        }

        // Held at the weight of its strongest run, beside its arrow.
        var arrow = fact.Runs.Any(r => r.Icon && r.Text.Length > 0) ? Math.Ceiling(step.FontSize) + Wide(" ", step) : 0;
        var strong = step with { SemiBold = fact.Runs.Any(r => r.Strong) };
        foreach (var form in fact.Hold.Split('\n'))
        {
            width = Math.Max(width, arrow + Wide(form, strong));
        }

        return width;
    }

    /// <summary>
    /// [S-21592] Whether <paramref name="text"/> on lines of <paramref name="room"/> would break a word inside: one of its words is wider than a line. Then it stands
    /// on one line and ends in an ellipsis. A line may end after a space, a hyphen or a slash, and between the letters of a script written without spaces.
    /// </summary>
    public bool Breaks(string text, TypeStep step, double room)
    {
        ArgumentNullException.ThrowIfNull(text);
        for (int from = 0, i = 0; i <= text.Length; i++)
        {
            if (i < text.Length && !char.IsWhiteSpace(text[i]) && text[i] is not ('-' or '/') && !Spaceless(text[i]))
            {
                continue;
            }

            var word = text[from..(i < text.Length && !char.IsWhiteSpace(text[i]) ? i + 1 : i)];
            if (word.Length > 0 && Wide(word, step) > room)
            {
                return true;
            }

            from = i + 1;
        }

        return false;
    }

    /// <summary>Thai to Khmer and the scripts of East Asia, whose words have no space between them.</summary>
    private static bool Spaceless(char c) => c is (>= '\u0E00' and <= '\u109F') or (>= '\u1780' and <= '\u17FF') or (>= '\u2E80' and <= '\uD7FF') or (>= '\uF900' and <= '\uFAFF');

    /// <summary>[S-21593] The width of the words that are drawn: what stands beside them is placed by it; whether a part stands is <see cref="Of"/>'s.</summary>
    public double Drawn(ItemFact? fact, TypeStep step)
    {
        if (fact is null)
        {
            return 0;
        }

        var width = 0.0;
        foreach (var run in fact.Runs)
        {
            // [S-21613] A glyph of the icon font is as wide as it is tall.
            width += run.Text.Length == 0 ? 0 : run.Icon ? Math.Ceiling(step.FontSize) : Wide(run.Text, step with { SemiBold = run.Strong });
        }

        return width;
    }
}

/// <summary>[S-21594] Which of an item's texts a piece is: one element of the view each.</summary>
public enum ItemPieceAt
{
    Name,

    /// <summary>The fact behind the name (Compact).</summary>
    Also,

    /// <summary>The item's end, on line 1 or, where it moved, on the last line.</summary>
    End,

    /// <summary>[S-21612] The context before the end ("Contoso Chat ·" before "3m").</summary>
    Before,

    Second,

    SecondAfter,

    SecondEnd,

    Third,

    ThirdAfter,

    ThirdEnd,

    /// <summary>A sentence item's text beside its name's column (<see cref="ItemWide"/>).</summary>
    Text,

    /// <summary>The words under it.</summary>
    Words,

    /// <summary>A cell's facts under its name, and a table's cells: told apart by <see cref="ItemPiece.Index"/>.</summary>
    Fact,
}

/// <summary>[S-21594] One text of an item where it stands: whole DIPs from the item's top left.</summary>
/// <param name="Lines">The most lines it takes.</param>
/// <param name="Align">Where its words stand in its box.</param>
/// <param name="Index">Which of several <see cref="ItemPieceAt.Fact"/>s.</param>
/// <param name="Glyph">A table's glyph cell; null for a text.</param>
public sealed record ItemPiece(ItemPieceAt At, GraphBox Box, ItemFact Words, TypeStep Step, int Lines = 1, InkAlign Align = InkAlign.Start, int Index = 0, string? Glyph = null);

/// <summary>[S-21594] An item laid: its lead, its texts, its bar, button, controls and slider, each where it stands (null: not drawn).</summary>
public sealed record ItemRowLay(IReadOnlyList<ItemPiece> Pieces)
{
    public GraphBox? Lead { get; init; }

    public GraphBox? Bar { get; init; }

    public GraphBox? Button { get; init; }

    public GraphBox? Controls { get; init; }

    public GraphBox? Slider { get; init; }

    /// <summary>Where its text starts, from its left edge: the design's divider starts there.</summary>
    public double TextStart { get; init; }

    public ItemPiece? this[ItemPieceAt at] => Pieces.FirstOrDefault(p => p.At == at);
}

/// <summary>
/// [S-21591]..[S-21600] The one list item (owner, 2026-12-23: "there is just not enough information density in them. also the paddings on
/// the sides are not equal everywhere as well ... also the icons are just very large when you have large items"): where every part of
/// an item stands in a row of a List and of a Table. 12 left and 12 right in every size and width; each line with two ends, on whole
/// DIPs; the lines a contiguous stack centred in the item's one height; no width changes a height. Pure.
/// </summary>
public static class ItemRows
{
    /// <summary>Under it an item is its name and the left of its second line.</summary>
    public const double Slim = 160;

    /// <summary>Under it the lead leaves and the end moves to the last line.</summary>
    public const double Narrow = 240;

    /// <summary>From it a bar on line 2 is twice as long.</summary>
    public const double Roomy = 400;

    /// <summary>[S-21601] A sentence item's name column in a wide card, and the least its text keeps beside it: some eighty letters, a mail's first words whole.</summary>
    public const double WideColumn = 200, WideText = 480;

    /// <summary>
    /// [S-21601] From it a sentence item has a column for its name: where <see cref="WideText"/> is left beside a person and it, so what one line under the name said whole
    /// is not cut in the narrower column.
    /// </summary>
    public const double WideFrom = (2 * FamilySpace.Inset) + FamilyShape.IconLarge + FamilySpace.GlyphGap + WideColumn + FamilySpace.S4 + WideText;

    /// <summary>The least of a cut text worth drawing behind another, and what a name keeps before its end leaves.</summary>
    public const double TextLeast = 96;

    /// <summary>
    /// [S-21612] What a name keeps before a part that joins its line at the right end (a context before the age): 32 letters of Body, a letter half its size
    /// wide. One measure for every kind and item size, so a name of up to 32 letters that is whole is not cut a step wider.
    /// </summary>
    public const double NameWhole = 32 * FamilyType.BodySize / 2;

    /// <summary>[S-21596] What a name keeps before a reading in a narrow card: "100 %" stands from 110 wide, as on the card's tile.</summary>
    public const double ReadingLeast = 32;

    /// <summary>[S-21592] The pitch of a headline's lines in Regular: two of them are as tall as a name and its fact, so the first line and the end stand where they do in every other row.</summary>
    public const double HeadlinePitch = 18;

    /// <summary>[S-21595] The bar on line 2: 60, from <see cref="Roomy"/> 120.</summary>
    public static double DenseBar(double width) => width >= Roomy ? 120 : 60;

    /// <summary>The gap before an end, a button, a column.</summary>
    private const double Gap = FamilySpace.ColumnGap;

    /// <summary>[S-21618] From where an item's one line has its slider, and from where also the word for its state, in a column at least this wide.</summary>
    public const double SliderFrom = 260, StateFrom = 380, StateColumn = 48;

    /// <summary>[S-21618] The most of the row a name takes before a slider: a kind that has a shorter wording for a name measures it against this.</summary>
    public const double NameShare = 0.4;

    /// <summary>How wide a text in Caption is of what it is in Body at most: its letters are drawn a little wider than their size.</summary>
    private const double CaptionShare = 0.9;

    /// <summary>The room over and under a bar between two lines.</summary>
    private const double BarBand = 6;

    /// <summary>
    /// [S-21593] An end as a fact: a reading's figure strong and primary (or in its warning's colour) and its unit after it, a context
    /// secondary, a second value after it. [S-21613] A reading's arrow leads it, secondary; one whose way is not known takes no room, as the
    /// end stands on the right.
    /// </summary>
    public static ItemFact? EndFact(ItemEnd? end)
    {
        if (end is null or { Kind: ItemEndKind.Action } || end.Value.Length == 0)
        {
            return null;
        }

        if (end.Kind == ItemEndKind.Text)
        {
            return (end.Second.Length == 0 ? new ItemFact(end.Value, end.Role) : new ItemFact([new ItemRun(end.Value, end.Role), new ItemRun("  " + end.Second)])) with { Hold = end.Hold };
        }

        var unit = ReadoutRules.Behind(end.Unit);
        var parts = unit.Length > 0 ? [(end.Value, true), (unit, false)] : ReadoutRules.Parts(end.Value);
        var words = parts.Select(p => p.Item2 ? new ItemRun(p.Item1, end.Role, true) : new ItemRun(p.Item1));
        return new ItemFact(end.Arrow is { Length: > 0 } arrow ? [new ItemRun(arrow) { Icon = true }, new ItemRun(" "), .. words] : [.. words]) { Hold = end.Hold };
    }

    /// <summary>
    /// [S-21593] An item's end as it is drawn: a figure whose bar warns (a full drive's, a low battery's) wears the bar's colour, unless
    /// its own end warns already or the bar is among <paramref name="hidden"/>.
    /// </summary>
    public static ItemEnd? EndOf(Item item, IReadOnlyCollection<ItemPart> hidden)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(hidden);
        return hidden.Contains(ItemPart.End) || item.End is not { } end ? null
            : end.Kind == ItemEndKind.Reading && !GaugeSegments.Warns(end.Role) && !hidden.Contains(ItemPart.Bar) && item.Bar is { } bar && GaugeSegments.Warns(bar.Role) ? end with { Role = bar.Role }
            : end;
    }

    /// <summary>The step an end is drawn on: a reading Body, a context Caption unless it is <see cref="ItemEnd.Large"/>.</summary>
    public static TypeStep EndStep(ItemEnd end)
    {
        ArgumentNullException.ThrowIfNull(end);
        return end.Kind == ItemEndKind.Reading || end.Large ? FamilyType.Body : FamilyType.Caption;
    }

    /// <summary>An end's width; 0 for none or a button.</summary>
    public static double EndWide(ItemEnd? end, ItemMeasure measure) => EndFact(end) is { } fact ? measure.Of(fact, EndStep(end!)) : 0;

    /// <summary>
    /// [S-21596] Whether an item says its narrow lines: under <see cref="Narrow"/>, and where its kind states lines for it (<see cref="ItemLines.Slim"/>) as long as
    /// the list's widest end (<paramref name="ends"/>) leaves less than <see cref="TextLeast"/> for the name: a wider card never cuts a name to say the end beside it.
    /// </summary>
    public static bool IsNarrow(ItemLines lines, ItemDensity density, double width, double ends)
    {
        ArgumentNullException.ThrowIfNull(lines);
        return width < Narrow || (lines.Slim is not null && ends > 0
            && width - ItemLeads.TextStart(ItemLeads.Side(lines.Lead, density)) - ends - Gap - FamilySpace.Inset < TextLeast);
    }

    /// <summary>
    /// [S-21596] The width from which every narrow sentence item says an end <paramref name="ends"/> wide on its first line, whatever leads it: the name
    /// keeps its <see cref="TextLeast"/> before it.
    /// </summary>
    public static double EndFrom(double ends) => ItemLeads.TextStart(FamilyShape.IconLarge) + TextLeast + Gap + ends + FamilySpace.Inset;

    /// <summary>[S-21597] A button's width for its words.</summary>
    public static double ButtonWide(string words, ItemMeasure measure)
    {
        var button = ItemLayout.ActionButton(ItemStyle.ColumnList);
        return Math.Ceiling(measure.Wide(words, button.Type) + (2 * (button.Padding + FamilyShape.Hairline)));
    }

    /// <summary>
    /// Lay <paramref name="item"/> saying <paramref name="lines"/> in <paramref name="density"/> in a row <paramref name="width"/> x <paramref name="height"/>.
    /// </summary>
    /// <param name="mark">[S-12834] The room the status mark takes at the right of line 1, before the end.</param>
    /// <param name="controls">The width of the item's controls; 0 for none.</param>
    /// <param name="names">[S-21618] The widest name of the list, which a slider on line 1 stands after, so they line up; 0: the item's own.</param>
    /// <param name="held">The widest end of the list, which a bar or a slider on line 1 stands before, so they line up, and by which every item's parts come and go alike; 0: the item's own.</param>
    /// <param name="like">The widest end of this item's kind of end in the list (a reading's among the readings): whether it stands in a narrow card follows that, so a status word pushes no figure out; 0: the item's own.</param>
    /// <param name="from">[S-21619] Where a control row's words start: the items' text start; 0: its own.</param>
    /// <param name="contexts">[S-21612] The widest context before an end in the list (<see cref="ItemLines.Before"/>), by which it stands in every row or in none; 0: the item's own.</param>
    public static ItemRowLay Lay(Item item, ItemLines lines, ItemDensity density, double width, double height, ItemMeasure measure, IReadOnlyCollection<ItemPart>? hidden = null, double mark = 0, double controls = 0, double held = 0, double names = 0, double from = 0, double like = 0, double contexts = 0)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(lines);
        hidden ??= [];
        lines = hidden.Contains(ItemPart.Lead) ? lines with { Lead = ItemLeadKind.None } : lines;
        width = double.IsFinite(width) ? Math.Max(0, width) : 0;
        height = double.IsFinite(height) ? Math.Max(0, height) : 0;
        var inset = FamilySpace.InsetAt(width);
        var narrow = IsNarrow(lines, density, width, Math.Max(held, EndWide(EndOf(item, hidden), measure)));
        var across = narrow ? Math.Min(width, Narrow - 1) : width;

        // Too narrow for a word: the lead alone, in the middle.
        if (width < RowNarrow.Named(narrow ? ItemLeads.SideAt(lines.Lead, density, across, lines.KeepsLead) : 0) && item.Lead is not null && lines.Lead != ItemLeadKind.None)
        {
            var alone = Math.Min(Math.Max(FamilyShape.Icon, ItemLeads.Side(lines.Lead, density)), Math.Min(FamilySpace.Within(width), height));
            return new ItemRowLay([]) { Lead = new GraphBox(Whole((width - alone) / 2), Whole((height - alone) / 2), alone, alone), TextStart = 0 };
        }

        var side = ItemLeads.SideAt(lines.Lead, density, across, lines.KeepsLead);
        if (narrow && lines.Slim is { } slim)
        {
            lines = slim;
        }

        var start = Math.Max(inset + (side > 0 ? side + FamilySpace.GlyphGap : 0), Math.Min(from, Math.Max(0, width - RowNarrow.NameLeast - inset)));
        var right = Math.Max(start, width - inset);
        var end = lines.SaysEnd ? null : EndOf(item, hidden);
        var bar = hidden.Contains(ItemPart.Bar) || item.Slider is not null ? null : item.Bar;
        var pieces = new List<ItemPiece>();
        GraphBox? button = null, buttons = null, track = null, slider = null;
        (ItemFact Words, double Wide)? context = null;

        // ---- what stands centred at the right: a button, the controls. The lines end 12 before it.
        if (end is { Kind: ItemEndKind.Action } && !narrow)
        {
            var (wide, tall) = (ButtonWide(end.Value, measure), ItemLayout.ActionButton(ItemStyle.ColumnList).Height);
            button = new GraphBox(right - wide, Whole((height - tall) / 2), wide, tall);
            right -= wide + Gap;
        }

        if (controls > 0 && right - start - controls - Gap >= Math.Min(TextLeast, RowNarrow.NameLeast + inset))
        {
            var tall = Math.Min(height, ItemControls.SlotSquare);
            buttons = new GraphBox(right - controls, Whole((height - tall) / 2), controls, tall);
            right -= controls + Gap;
        }

        // ---- the end: on line 1, on the last line, or gone.
        var words = EndFact(end);
        var wideWords = words is null ? 0 : EndWide(end, measure);
        var hold = Math.Max(held, wideWords);
        var slid = item.Slider is not null;
        var reads = end is { Kind: ItemEndKind.Reading };
        var alike = Math.Max(like, wideWords);

        // The second line of a sentence item is its own words (a subject, a message): its end stands on line 1 once the name keeps its least, so it cuts none
        // of them and hangs under no name alone. A state or a feed's age moves to the last line.
        var speaks = lines.Wide is not null || lines.EndFirst;

        // [S-21596] A card's tile says its reading from 110 wide, so an item says it at every width that holds it.
        var onLast = words is not null && !slid && density != ItemDensity.Compact && (narrow ? !speaks && (width >= Slim || (reads && right - start >= alike)) : lines.EndLast);
        var onFirst = words is not null && !onLast && (slid ? width >= Slim && density != ItemDensity.Compact
            : !narrow || ((density == ItemDensity.Compact || (speaks && width >= Slim)) && right - start - alike - Gap >= (reads ? ReadingLeast : TextLeast)));

        // The first line's right edge for the name: before the end, before the mark.
        var body = FamilyType.Body;
        var caption = FamilyType.Caption;
        // [S-21596] Beside a reading in a narrow card of one line the name is a Caption and 8 before it, by the width alone, where Body would leave it less than 96:
        // eight letters or so are whole at 120, where they were four.
        var brief = narrow && reads && onFirst && density == ItemDensity.Compact && right - start - alike - Gap < TextLeast;
        var first = right - (onFirst ? wideWords + (brief ? FamilySpace.S2 : Gap) : 0) - Math.Max(0, mark);
        var name = Name(item);
        var nameStep = (brief ? caption : body) with { SemiBold = item.Strong };
        var wide_ = !narrow && width >= WideFrom ? lines.Wide : null;

        // [S-21592] An item that is its words may take two lines of them in Regular: all its list's rows hold the room of both.
        var headline = density == ItemDensity.Regular && (lines.Sentence || (wide_ is { Words: null } && Math.Max(lines.Second?.Rows ?? 1, lines.Third?.Rows ?? 1) > 1));
        if (headline)
        {
            nameStep = nameStep with { LineHeight = HeadlinePitch };
        }

        // [S-21612] A context before the end, whole or not at all, by the width alone; a wide item that says it under its name does not say it twice.
        if (onFirst && lines.Before is { IsEmpty: false } before && (wide_?.Under is null || density == ItemDensity.Compact)
            && measure.Of(before, caption) is var needed && first - (hold - wideWords) - Math.Max(contexts, needed) - FamilySpace.S1 - (wide_ is null ? start : AsideText())
                >= (wide_ is null ? NameWhole : TextLeast))
        {
            context = (before, needed);
            first -= needed + FamilySpace.S1;
        }

        if (wide_ is not null)
        {
            Aside(wide_, first);
            return Done();
        }

        if (density == ItemDensity.Compact)
        {
            Compact();
            return Done();
        }

        Stack();
        return Done();

        // ---- the forms ------------------------------------------------------------------------------------

        ItemRowLay Done() => new(pieces)
        {
            Lead = side > 0 ? LeadBox() : null,
            Bar = track,
            Button = button,
            Controls = buttons,
            Slider = slider,
            TextStart = start,
        };

        GraphBox LeadBox()
        {
            // 16 stands centred on line 1, 32 in the item.
            var line = pieces.FirstOrDefault(p => p.At == ItemPieceAt.Name)?.Box;
            if (wide_ is not null && side > FamilyShape.Icon && line is { } named)
            {
                // Beside the name and the fact under it: the text beside them may be a line longer.
                var tall = named.Height + (density != ItemDensity.Compact && wide_.Under is not null ? caption.LineHeight : 0);
                return new GraphBox(inset, Whole(Math.Clamp(named.Y + ((tall - side) / 2), 0, Math.Max(0, height - side))), side, side);
            }

            var y = side > FamilyShape.Icon || line is null ? (height - side) / 2 : line.Value.Y + ((nameStep.LineHeight - side) / 2);
            return new GraphBox(inset, Whole(y), side, side);
        }

        void Compact()
        {
            var y = Whole((height - body.LineHeight) / 2);
            if (slid)
            {
                Slides(y);
                return;
            }

            if (bar is not null && lines.LineBar > 0 && !narrow)
            {
                var x = right - hold - Gap - lines.LineBar;
                track = new GraphBox(x, Whole((height - FamilyShape.Track) / 2), lines.LineBar, FamilyShape.Track);
                first = x - Gap - Math.Max(0, mark);
            }

            FirstLine(y, 1);
            if (narrow || lines.Also is not { } also || width < lines.AlsoFrom)
            {
                return;
            }

            // [S-21592] The room both share, by the list's widest end. The name stands whole first, a text behind it takes what is left and ends in an
            // ellipsis. One that is never cut (a figure) says more than the end of a long name: it stands by the width alone, and the name is cut before it.
            var room = Math.Min(first, right - (hold > 0 ? hold + Gap : 0) - Math.Max(0, mark)) - start - FamilySpace.S2;
            var needs = measure.Of(also, caption);
            var named = measure.Of(name, nameStep);
            if (room + Math.Max(0, mark) < 2 * TextLeast || (also.Uncut ? room - needs < TextLeast : room - named < Math.Min(RowNarrow.NameLeast, needs)))
            {
                return;
            }

            named = also.Uncut ? Math.Min(named, room - needs) : named;

            // One spare: a text drawn on the screen's pixels may be a hair wider than its measure.
            pieces[0] = pieces[0] with { Box = pieces[0].Box with { Width = named + 1 } };
            pieces.Add(new ItemPiece(ItemPieceAt.Also, new GraphBox(start + named + FamilySpace.S2, y + Drop(), Math.Min(room - named, needs), caption.LineHeight), also, caption));
        }

        // [S-21618] One line with a slider: the name, what it is doing in a column of its own, the slider to the right; every row's at one place.
        // Under 260 the name over a bar that says the level, for the slider would have no travel worth it. A slider comes, up to 380, only where its column holds
        // the list's widest name as whole as the line over the bar did: there in Caption, in Body once that holds it.
        void Slides(double y)
        {
            var widest = Math.Max(names, measure.Of(name, nameStep));
            var share = Whole(width * NameShare);
            if (width < SliderFrom || (width < StateFrom && Math.Ceiling(widest * CaptionShare) > share))
            {
                var over = Whole((height - caption.LineHeight - FamilySpace.LeastInset - FamilyShape.Track) / 2);
                pieces.Add(new ItemPiece(ItemPieceAt.Name, new GraphBox(start, over, Math.Max(0, first - start), caption.LineHeight), name, caption with { SemiBold = item.Strong }));
                track = new GraphBox(start, over + caption.LineHeight + FamilySpace.LeastInset, Math.Max(0, first - start), FamilyShape.Track);
                return;
            }

            var small = widest > share;
            var column = small ? share : Whole(widest);
            var x = start + column + Gap;
            pieces.Add(new ItemPiece(ItemPieceAt.Name, new GraphBox(start, small ? y + Drop() : y, column, small ? caption.LineHeight : body.LineHeight), name, small ? caption with { SemiBold = item.Strong } : nameStep));
            if (width >= StateFrom && hold > 0)
            {
                var state = Math.Max(StateColumn, hold);
                if (words is not null)
                {
                    pieces.Add(new ItemPiece(ItemPieceAt.End, new GraphBox(x, y + Drop(), state, caption.LineHeight), words, caption));
                }

                x += state + Gap;
            }

            slider = new GraphBox(x, Whole((height - ItemSliders.Band) / 2), Math.Max(0, first - x), ItemSliders.Band);
        }

        void Stack()
        {
            var sentence = headline && measure.Of(name, nameStep) > first - start && !measure.Breaks(name.Text, nameStep, first - start);
            var third = density == ItemDensity.Regular ? lines.Third : null;

            // [S-21595] A bar on the whole width takes the room of line 2: the name, the bar, the last line.
            var second = sentence || (density == ItemDensity.Regular && bar is not null && !narrow && third is { IsEmpty: false }) ? null : lines.Second;
            if (item.Slider is not null)
            {
                second = null;
            }

            // The rows under the name: each line of facts, the bar between two of them.
            var facts = new List<(ItemLine Line, ItemPieceAt At, bool Bar)>();
            var beside = density == ItemDensity.Dense && bar is not null && !narrow && second?.Right is null;
            if (second is { IsEmpty: false } || beside)
            {
                facts.Add((second ?? new ItemLine([]), ItemPieceAt.Second, beside));
            }

            if (third is { IsEmpty: false })
            {
                facts.Add((third, ItemPieceAt.Third, false));
            }

            // [S-21596] A moved end takes the last line's right, in Caption; a line of its own where the item has no other.
            if (onLast)
            {
                // A headline's end keeps the line under line 2's place, whatever stands there.
                if (facts.Count == 0 || (headline && facts[^1].At == ItemPieceAt.Second))
                {
                    facts.Add((new ItemLine([]), headline ? ItemPieceAt.Third : ItemPieceAt.Second, false));
                }

                facts[^1] = (facts[^1].Line with { Right = words }, facts[^1].At, false);
            }

            // Two lines of one text have room in Regular alone, and only where no other line stands under them.
            if (density != ItemDensity.Regular || headline || facts.Count > 1)
            {
                facts = [.. facts.Select(f => f with { Line = f.Line with { Rows = 1 } })];
            }

            var laid = facts.Select(f => (f.At, f.Bar, Fact: Fact(f.Line, f.Bar, moved: onLast && f.At == facts[^1].At))).Where(f => f.Bar || !f.Fact.IsEmpty).ToList();
            var under = density == ItemDensity.Regular && bar is not null && !narrow;
            var slides = item.Slider is not null && right - start >= ItemSliders.Least;

            // The lines that are there, no place held for one that is not.
            var nameTall = sentence ? 2 * HeadlinePitch : body.LineHeight;
            var tall = nameTall + laid.Sum(f => f.Fact.Tall) + (slides ? ItemSliders.Band : 0)
                + (under ? BarBand + FamilyShape.Track + (laid.Count > 0 ? BarBand : 0) : 0);

            // [S-21594] The letters stand in the middle, not their lines: a first line has more over its capitals than a last one has under its base line.
            var over = measure.Baseline(nameStep) - (nameStep.FontSize * LineInk.FaceCap);
            var lift = laid.Count > 0 || sentence ? over - (caption.LineHeight - measure.Baseline(caption)) : 0;
            var y = Whole(Math.Max(0, (height - tall - lift) / 2));
            FirstLine(y, sentence ? 2 : 1);
            y += nameTall;
            if (slides)
            {
                slider = new GraphBox(start, y, right - start, ItemSliders.Band);
                y += ItemSliders.Band;
            }

            // The bar stands under the name and what is on line 2, over the last line.
            for (var i = 0; i < laid.Count; i++)
            {
                if (under && i == laid.Count - 1)
                {
                    Bar();
                }

                var (at, withBar, fact) = laid[i];
                Put(at, fact, y);
                if (withBar)
                {
                    var long_ = DenseBar(width);
                    track = new GraphBox(right - long_, Whole(y + ((caption.LineHeight - FamilyShape.Track) / 2)), long_, FamilyShape.Track);
                }

                y += fact.Tall;
            }

            if (under && laid.Count == 0)
            {
                Bar();
            }

            void Bar()
            {
                track = new GraphBox(start, y + BarBand, right - start, FamilyShape.Track);
                y += BarBand + FamilyShape.Track + BarBand;
            }
        }

        // The name, and the end on its base line.
        void FirstLine(double y, int most)
        {
            var down = brief ? Whole(measure.Baseline(body) - measure.Baseline(nameStep)) : 0;
            pieces.Add(new ItemPiece(ItemPieceAt.Name, new GraphBox(start, y + down, Math.Max(0, first - start), nameStep.LineHeight * most), name, nameStep, most));
            if (onFirst)
            {
                var step = EndStep(end!);
                pieces.Add(new ItemPiece(ItemPieceAt.End, new GraphBox(right - wideWords, y + (step == caption ? Drop() : 0), wideWords, step.LineHeight), words!, step, Align: InkAlign.End));
                Before(y);
            }
        }

        void Before(double y)
        {
            if (context is { } said)
            {
                pieces.Add(new ItemPiece(ItemPieceAt.Before, new GraphBox(right - measure.Drawn(words, EndStep(end!)) - FamilySpace.S1 - said.Wide, y + Drop(), said.Wide, caption.LineHeight), said.Words, caption, Align: InkAlign.End));
            }
        }

        // Where a wide sentence item's text starts, after its name's column.
        double AsideText() => start + WideColumn + FamilySpace.S4;

        // How far under the name's line a Caption line starts so that both stand on one base line.
        double Drop() => Whole(measure.Baseline(nameStep) - measure.Baseline(caption));

        // One line of facts: which wording stands, how wide, how tall.
        LaidFact Fact(ItemLine line, bool withBar, bool moved)
        {
            var apart = line.LeftFrom > 0 && width >= line.LeftFrom;
            line = line.LeftFrom > 0 && !apart ? line with { Left = [], After = null } : line;
            var tail = narrow && !moved ? null : line.Right;
            if (tail is null && line.Left.Count == 0)
            {
                tail = line.Right;
            }

            var tailWide = measure.Of(tail, caption);
            var room = right - start - (withBar ? DenseBar(width) + Gap : tail is null ? 0 : tailWide + FamilySpace.S2);
            var left = line.Left.FirstOrDefault(f => measure.Of(f, caption) <= room);
            if (left is null && line.Left.Count > 0)
            {
                if (moved && width < Slim)
                {
                    // Under 160 a figure's room is not shared with the start of a word.
                    return new LaidFact(null, 0, tail, tailWide, false, null, 0, caption.LineHeight, true);
                }

                // None stands whole: the shortest is cut, so the right part keeps its place in every row of the list.
                left = room >= RowNarrow.NameLeast ? line.Left.Where(f => !f.Uncut).MinBy(f => measure.Of(f, caption)) : null;
            }

            if (left is null && tail is not null && line.Left.Count == 0 && !moved && !withBar && !apart)
            {
                return new LaidFact(null, 0, tail, Math.Min(tailWide, right - start), !ReferenceEquals(tail, words), null, 0, caption.LineHeight, false);
            }

            var needs = measure.Of(left, caption);
            var wraps = line.Rows > 1 && needs > room && !measure.Breaks(left!.Text, caption, room);
            var wide = Math.Min(needs, room);

            // The room of the lead that comes from 240 is counted before it is there, or what follows would go as the card widens.
            var coming = narrow ? Math.Max(0, ItemLeads.TextStart(ItemLeads.Side(lines.Lead, density)) - start) : 0;
            var after = !wraps && left is not null && line.After is { IsEmpty: false } more && needs <= room && room - coming - needs - FamilySpace.S2 >= Math.Min(TextLeast, measure.Of(more, caption)) ? more : null;
            return new LaidFact(left, wraps ? room : wide, tail, tailWide, false, after, after is null ? 0 : Math.Min(room - needs - FamilySpace.S2, measure.Of(after, caption)), caption.LineHeight * (wraps ? line.Rows : 1), moved);
        }

        void Put(ItemPieceAt at, LaidFact fact, double y)
        {
            var (after, tail) = at == ItemPieceAt.Second ? (ItemPieceAt.SecondAfter, ItemPieceAt.SecondEnd) : (ItemPieceAt.ThirdAfter, ItemPieceAt.ThirdEnd);
            if (fact.Left is { } left)
            {
                pieces.Add(new ItemPiece(at, new GraphBox(start, y, fact.LeftWide, fact.Tall), left, caption, (int)Math.Round(fact.Tall / caption.LineHeight)));
            }

            if (fact.After is { } more)
            {
                pieces.Add(new ItemPiece(after, new GraphBox(start + Math.Min(fact.LeftWide, measure.Drawn(fact.Left, caption)) + FamilySpace.S2, y, fact.AfterWide, caption.LineHeight), more, caption));
            }

            if (fact.Right is { } last)
            {
                var wide = Math.Min(fact.RightWide, right - start);
                var foot = y + fact.Tall - caption.LineHeight;
                pieces.Add(fact.RightAtLeft
                    ? new ItemPiece(tail, new GraphBox(start, foot, wide, caption.LineHeight), last, caption)
                    : new ItemPiece(fact.Moved ? ItemPieceAt.End : tail, new GraphBox(right - wide, foot, wide, caption.LineHeight), last, caption, Align: InkAlign.End));
            }
        }

        // [S-21601] A sentence item in a wide card.
        void Aside(ItemWide aside, double edge)
        {
            var text = AsideText();
            var compact = density == ItemDensity.Compact;
            var tail = onLast ? right - wideWords - Gap : right;

            // A larger card never says less: the text has as many lines as the item gives it when it is narrower.
            var room = (onFirst ? edge : tail) - text;
            var sentence = headline && aside.Words is null && measure.Of(aside.Text, body) > room && !measure.Breaks(aside.Text.Text, body, room);
            var rows = density == ItemDensity.Regular && aside.Words is { } long_ && measure.Of(long_, caption) > tail - text && !measure.Breaks(long_.Text, caption, tail - text) ? 2 : 1;
            var words2 = body with { LineHeight = nameStep.LineHeight };
            var tall = compact ? body.LineHeight
                : Math.Max(
                    aside.Words is not null ? body.LineHeight + (caption.LineHeight * rows) : sentence ? 2 * HeadlinePitch : body.LineHeight,
                    body.LineHeight + (aside.Under is null ? 0 : caption.LineHeight));
            var y = Whole((height - tall) / 2);
            pieces.Add(new ItemPiece(ItemPieceAt.Name, new GraphBox(start, y, WideColumn, nameStep.LineHeight), name, nameStep));
            pieces.Add(new ItemPiece(ItemPieceAt.Text, new GraphBox(text, y, Math.Max(0, (onFirst ? edge : right - Math.Max(0, mark) - (onLast && compact ? wideWords + Gap : 0)) - text), words2.LineHeight * (sentence ? 2 : 1)), aside.Text, words2, sentence ? 2 : 1));
            if (!compact && aside.Under is { } under)
            {
                pieces.Add(new ItemPiece(ItemPieceAt.Second, new GraphBox(start, y + body.LineHeight, WideColumn, caption.LineHeight), under, caption));
            }

            if (!compact && aside.Words is { } words_)
            {
                pieces.Add(new ItemPiece(ItemPieceAt.Words, new GraphBox(text, y + body.LineHeight, Math.Max(0, tail - text), caption.LineHeight * rows), words_, caption, rows));
            }

            if (words is null)
            {
                return;
            }

            // The end on the first line, whatever line it takes narrower: the text's column has its own second line.
            var step = EndStep(end!);
            pieces.Add(new ItemPiece(ItemPieceAt.End, new GraphBox(right - wideWords, y + (step == caption ? Drop() : 0), wideWords, step.LineHeight), words, step, Align: InkAlign.End));
            Before(y);
        }
    }

    /// <summary>The name's words: primary, secondary where muted (read), tertiary where done.</summary>
    public static ItemFact Name(Item item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new ItemFact(item.Title, item.Done ? ColourRole.TextTertiary : item.Muted ? ColourRole.TextSecondary : ColourRole.TextPrimary, item.Strong);
    }

    private readonly record struct LaidFact(ItemFact? Left, double LeftWide, ItemFact? Right, double RightWide, bool RightAtLeft, ItemFact? After, double AfterWide, double Tall, bool Moved)
    {
        public bool IsEmpty => Left is null && Right is null;
    }

    internal static double Whole(double v) => Math.Round(v, MidpointRounding.AwayFromZero);

    // ---- a table's row ([S-21606]) ----------------------------------------------------------------------------

    /// <summary>A table's bar beside its reading.</summary>
    public const double TableBar = 40;

    /// <summary>
    /// [S-21606] A table's row: each part in its column (<see cref="ItemTable.Choose"/>, or a folder's own), the name Body, a reading Body
    /// with its bar 40 wide at the column's start, every other cell Caption on the name's base line.
    /// </summary>
    public static ItemRowLay Table(Item item, IReadOnlyList<ItemColumn> columns, double height, ItemMeasure measure, IReadOnlyCollection<ItemPart>? hidden = null, double inset = FamilySpace.Inset)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(columns);
        hidden ??= [];
        var (body, caption) = (FamilyType.Body, FamilyType.Caption);
        var y = Whole((height - body.LineHeight) / 2);
        var drop = Whole(measure.Baseline(body) - measure.Baseline(caption));
        var pieces = new List<ItemPiece>();
        GraphBox? lead = null, button = null, track = null;
        var text = inset;
        foreach (var column in columns)
        {
            var x = inset + column.X;
            if (column.Cell >= 0)
            {
                if (column.Cell < item.Cells.Count && item.Cells[column.Cell] is var cell)
                {
                    pieces.Add(new ItemPiece(ItemPieceAt.Fact, new GraphBox(x, cell.Glyph is null ? y + drop : Whole((height - FamilyShape.Icon) / 2), column.Width, FamilyShape.Icon), new ItemFact(cell.Text, cell.Role), caption, Align: cell.End ? InkAlign.End : InkAlign.Start, Index: column.Cell, Glyph: cell.Glyph));
                }

                continue;
            }

            switch (column.Part)
            {
                case ItemPart.Lead:
                    lead = new GraphBox(x, Whole((height - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon);
                    break;
                case ItemPart.Title:
                    text = x;
                    pieces.Add(new ItemPiece(ItemPieceAt.Name, new GraphBox(x, y, column.Width, body.LineHeight), Name(item), body with { SemiBold = item.Strong }));
                    break;
                case ItemPart.Subtitle when item.Subtitle.Length > 0:
                    pieces.Add(new ItemPiece(ItemPieceAt.Second, new GraphBox(x, y + drop, column.Width, caption.LineHeight), new ItemFact(item.Subtitle, item.SubtitleRole), caption));
                    break;
                case ItemPart.Note when item.Note.Length > 0:
                    pieces.Add(new ItemPiece(ItemPieceAt.Third, new GraphBox(x, y + drop, column.Width, caption.LineHeight), new ItemFact(item.Note), caption));
                    break;
                case ItemPart.End when EndOf(item, hidden) is { Kind: ItemEndKind.Action } action:
                    var (wide, tall) = (Math.Min(column.Width, ButtonWide(action.Value, measure)), ItemLayout.ActionButton(ItemStyle.ColumnList).Height);
                    button = new GraphBox(x + column.Width - wide, Whole((height - tall) / 2), wide, tall);
                    break;
                case ItemPart.End:
                    if (item.Bar is not null && !column.Barless && !hidden.Contains(ItemPart.Bar))
                    {
                        track = new GraphBox(x, Whole((height - FamilyShape.Track) / 2), Math.Min(column.Width, TableBar), FamilyShape.Track);
                    }

                    if (EndOf(item, hidden) is { } last && EndFact(last) is { } end)
                    {
                        var step = EndStep(last);
                        var from = track is null ? x : x + TableBar + FamilySpace.S2;
                        pieces.Add(new ItemPiece(ItemPieceAt.End, new GraphBox(from, y + (step == caption ? drop : 0), Math.Max(0, x + column.Width - from), step.LineHeight), end, step, Align: InkAlign.End));
                    }

                    break;
                case ItemPart.Bar when item.Bar is not null:
                    track = new GraphBox(x, Whole((height - FamilyShape.Track) / 2), column.Width, FamilyShape.Track);
                    break;
            }
        }

        return new ItemRowLay([.. pieces.Where(p => p.Box.Width > 0)]) { Lead = lead, Bar = track, Button = button, TextStart = text };
    }

    // ---- a cell of a Grid or a Horizontal list ([S-21604]) ------------------------------------------------------

    /// <summary>[S-21604] A cell's own insets: 6 over the picture, 2 under it, 4 at the sides (below); 12 at the sides (beside).</summary>
    private const double CellOver = 6, CellUnder = 2, CellSide = FamilySpace.S1;

    /// <summary>A text's first word with the ellipsis after it.</summary>
    private static string FirstWord(ItemFact fact) => fact.Text.Split(' ')[0] + "\u2026";

    /// <summary>
    /// [S-21604] An item in the desktop icon's cell: its picture (never over 48), its name, then what its item size has room for: a figure
    /// (with its bar in a Large cell) or facts, as many as stand whole down the cell. In a cell a low card made lower the name and the figure
    /// stay: the bar leaves, then a name's second line, then the picture is a mark, then it leaves.
    /// </summary>
    public static ItemRowLay Cell(Item item, ItemIconCell cell, double width, double height, ItemMeasure measure, IReadOnlyCollection<ItemPart>? hidden = null)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(cell);
        hidden ??= [];
        var (body, caption) = (FamilyType.Body, FamilyType.Caption);
        var side = Math.Min(cell.IconSide, Math.Min(width, height));
        if (cell.Layout == DesktopIconLayout.IconOnly)
        {
            return new ItemRowLay([]) { Lead = new GraphBox(Whole((width - side) / 2), Whole((height - side) / 2), side, side) };
        }

        var beside = cell.Layout == DesktopIconLayout.Beside;
        var large = cell.Size == DesktopIconSize.Large;
        var small = cell.Size == DesktopIconSize.Small;
        if (beside)
        {
            // A card narrower than its cells keeps the words, not the picture: 32, then a mark, a person's picture gone, as in a narrow row.
            var smallest = item.Lead?.Monogram is null ? Math.Min(side, FamilyShape.Icon) : 0;
            side = new[] { side, Math.Min(side, FamilyShape.IconLarge), smallest }.First(p => p <= smallest || width - (2 * FamilySpace.Inset) - p - FamilySpace.GlyphGap >= TextLeast);
        }

        var (x, right) = beside ? (FamilySpace.Inset + (side > 0 ? side + FamilySpace.GlyphGap : 0), width - FamilySpace.Inset) : (CellSide, width - CellSide);
        var room = Math.Max(0, right - x);
        var align = beside ? InkAlign.Start : InkAlign.Center;

        var nameStep = (beside ? small ? caption : large ? FamilyType.BodyStrong : body : large ? body : caption) is var step && item.Strong ? step with { SemiBold = true } : step;
        var name = Name(item) is var words && nameStep.SemiBold ? new ItemFact(words.Text, words.Runs[0].Role, true) : words;

        // A pixel more or less at another scale decides where a line of exactly the room breaks: one that is a hair over it stands on one line, 1 further out at each side.
        var hair = !beside && measure.Of(name, nameStep) is var named && named > room && named <= room + 1 ? 1 : 0;
        var nameLines = !beside && measure.Of(name, nameStep) > room + hair && !measure.Breaks(name.Text, nameStep, room) ? 2 : 1;

        var figure = cell.Value ? EndFact(EndOf(item, hidden)) : null;
        var figureStep = small || (beside && !large) ? caption : body;
        if (figure is not null && item.End!.Kind == ItemEndKind.Text)
        {
            // A figure that is a word ("--") is the figure all the same.
            figureStep = caption;
        }

        var barTall = FamilyShape.Track + (2 * FamilySpace.S1);
        var least = nameStep.LineHeight + (figure is null ? 0 : figureStep.LineHeight);
        var figured = !cell.Value || hidden.Contains(ItemPart.End) ? 0 : (small || (beside && !large) ? caption : body).LineHeight;
        double Over(double picture) => beside || picture <= 0 ? 0 : CellOver + picture + CellUnder;
        bool Holds(double tall) => tall <= height + LayoutMath.Tolerance;
        if (!beside)
        {
            // By the first line of a name and the room of a figure, whatever this item says: every cell of a list has the same picture.
            side = new[] { side, Math.Min(side, FamilyShape.Icon), 0 }.First(p => p <= 0 || Holds(Over(p) + nameStep.LineHeight + figured));
        }

        nameLines = Holds(Over(side) + least + (nameStep.LineHeight * (nameLines - 1))) ? nameLines : 1;
        var bar = figure is not null && large && item.Bar is not null && !hidden.Contains(ItemPart.Bar) && Holds(Over(side) + least + (nameStep.LineHeight * (nameLines - 1)) + barTall);
        var plain = ItemLines.Of(item, ItemDensity.Regular, hidden);
        var facts = item.Facts ?? [.. new[] { plain.Second, plain.Third }.OfType<ItemLine>().SelectMany(l => l.Left.TakeLast(1))];
        var most = beside ? (small ? 1 : large ? 4 : 2) - (figure is null ? 0 : 1) - (bar ? 1 : 0)
            : large ? (figure is null ? 3 : 1)
            : figure is null && !small ? 1 : 0;

        var top = Over(side);
        var used = (nameStep.LineHeight * nameLines) + (figure is null ? 0 : figureStep.LineHeight) + (bar ? barTall : 0);
        // [S-21604] How many facts there are follows the cell, never the name: beside a name on one line there is the room of its second.
        var taken = used + (beside ? 0 : nameStep.LineHeight * (2 - nameLines));

        // A fact that stands whole goes before one that would be cut; where none does, the first that may be and still says its first word, cut.
        var said = facts.Where(f => !f.IsEmpty).ToList();
        var whole = said.Where(f => measure.Of(f, caption) <= room).ToList();
        var shown = (whole.Count > 0 ? whole : said.Where(f => !f.Uncut && measure.Wide(FirstWord(f), caption) <= room).Take(1)).Take(Math.Max(0, Math.Min(most, (int)Math.Floor((height - top - taken + LayoutMath.Tolerance) / caption.LineHeight)))).ToList();
        used += shown.Count * caption.LineHeight;

        var y = beside || side <= 0 ? Whole(Math.Max(0, (height - used) / 2)) : top;
        var pieces = new List<ItemPiece> { new(ItemPieceAt.Name, new GraphBox(x - hair, y, room + (2 * hair), nameStep.LineHeight * nameLines), name, nameStep, nameLines, align) };
        y += nameStep.LineHeight * nameLines;
        if (figure is not null)
        {
            pieces.Add(new ItemPiece(ItemPieceAt.End, new GraphBox(x, y, room, figureStep.LineHeight), figure, figureStep, Align: align));
            y += figureStep.LineHeight;
        }

        GraphBox? track = null;
        if (bar)
        {
            var (from, wide) = beside ? (x, room) : (FamilySpace.Inset, width - (2 * FamilySpace.Inset));
            track = new GraphBox(from, y + FamilySpace.S1, wide, FamilyShape.Track);
            y += barTall;
        }

        for (var i = 0; i < shown.Count; i++, y += caption.LineHeight)
        {
            pieces.Add(new ItemPiece(ItemPieceAt.Fact, new GraphBox(x, y, room, caption.LineHeight), shown[i], caption, Align: align, Index: i));
        }

        return new ItemRowLay(pieces)
        {
            Lead = side <= 0 ? null : beside ? new GraphBox(FamilySpace.Inset, Whole((height - side) / 2), side, side) : new GraphBox(Whole((width - side) / 2), CellOver, side, side),
            Bar = track,
            TextStart = x,
        };
    }
}
