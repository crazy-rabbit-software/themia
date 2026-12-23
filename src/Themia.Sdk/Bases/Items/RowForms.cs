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

    /// <summary>The lead, the name and the value of an item with controls or a button, without them: a card no button can be pressed in.</summary>
    Quiet,

    /// <summary>The same three, stood up.</summary>
    QuietStack,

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
    /// <summary>[S-20611] Whether it stands on a transparent card, which takes back the inset at its sides (the room over and under a row is its height).</summary>
    public bool Bare { get; init; }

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
    public double Between(int groups) => !Stacked || groups < 2 ? 0 : Math.Max(0, Form is RowForm.Column ? Spare : Spare - Need.Height) / (groups + 1);

    /// <summary>[S-20609] Whether its texts run over as many lines as they need, never cut.</summary>
    public bool Wraps { get; init; }

    /// <summary>
    /// [S-20609] The lines a line's name and second line may take: one each at the natural height; the height a taller card has left goes to
    /// the name first (two at most), then to its second line, so a text too long for the card is cut as late as it can be.
    /// </summary>
    public (int Title, int Subtitle) Lines
    {
        get
        {
            if (!Across || Wraps)
            {
                return (1, 1);
            }

            var title = Spare >= FamilyType.Body.LineHeight ? 2 : 1;
            var left = Spare - ((title - 1) * FamilyType.Body.LineHeight);
            return (title, 1 + (int)(left / FamilyType.Caption.LineHeight));
        }
    }

    /// <summary>[S-20612] Whether the card has room for its status mark.</summary>
    public bool Marked { get; init; }

    /// <summary>Whether its parts stand on the row's line, the value at its end.</summary>
    public bool Across => Form is RowForm.Full or RowForm.Name or RowForm.Brief or RowForm.Quiet;

    public bool Stacked => Form is RowForm.FullStack or RowForm.NameStack or RowForm.BriefStack or RowForm.QuietStack or RowForm.Column;

    public bool Title => Form is RowForm.Full or RowForm.FullStack or RowForm.Name or RowForm.NameStack or RowForm.Quiet or RowForm.QuietStack;

    /// <summary>The second line, the bar and the slider.</summary>
    public bool Extras => Form is RowForm.Full or RowForm.FullStack;

    /// <summary>The item's controls and its end button: they come back after its name.</summary>
    public bool Controls => Form < RowForm.Brief;

    /// <summary>The value's trend arrow: with the whole item only, so it never takes a name's room.</summary>
    public bool Arrow => Extras;

    public bool Lead => Form < RowForm.Bare || Form == RowForm.Mark;

    public bool Unit => Form is not (RowForm.Number or RowForm.Least);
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
        return marked.Need.Detail >= Math.Min(PairDetail, plain.Need.Detail) && (marked.Across || Corner(parts, marked, width, mark))
            ? marked with { Marked = true }
            : plain;
    }

    /// <summary>The icon and the value: what a card keeps beside its status mark.</summary>
    internal const int PairDetail = 6;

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
        => Plans.GetOrAdd((parts, mark), static key => new RowPlan(key.Parts, key.Mark)).Fit(width, height);

    /// <summary>The plans of the items drawn last: a card resized or drawn again asks for the same one.</summary>
    private static readonly PlanCache Plans = new();

    /// <summary>[S-20613] A card at least this much wider than tall stands an item's parts beside each other, any other under each other: the box says it, not the item's texts.</summary>
    public const double LineShape = 2;

    /// <summary>One way an item can stand: its form's room and the size at scale 1 of what it is about (0: none of it).</summary>
    internal readonly record struct Way(RowForm Form, FormNeed Need, bool Wraps, double Main)
    {
        public bool Line => new RowFit(Form, 1).Across;

        /// <summary>Its long text cut: never drawn over its natural size, where the whole text is.</summary>
        public bool Cuts => Need.Cut > 0 && Need.Cut < Need.Width;

        /// <summary>The size of what the item is about where its smallest text and glyph are just legible.</summary>
        public double Least => Main * Math.Max(Need.Text > 0 ? ScaleFloor.Text / Need.Text : 0, Need.Glyph > 0 ? ScaleFloor.Glyph / Need.Glyph : 0);
    }

    internal static List<Way> Ways(RowParts parts)
        => [.. Enum.GetValues<RowForm>().SelectMany(form => Needs(parts, form).Select(n => new Way(form, n.Need, n.Wraps, Main(parts, form))))];

    /// <summary>The size of what the item is about as <paramref name="form"/> draws it at scale 1; 0 where it draws none of it.</summary>
    private static double Main(RowParts parts, RowForm form)
        => form is RowForm.Mark or RowForm.Short || (!parts.Reading && (form is RowForm.Number or RowForm.Column || parts.Title <= 0)) ? 0
            : !parts.Reading ? FamilyType.Body.FontSize
            : new RowFit(form, 1).Stacked ? StackValue.FontSize : parts.EndText;

    /// <summary>What <paramref name="form"/> needs of <paramref name="parts"/>, its texts on one line each, with the least they can be cut to (<see cref="FormNeed.Cut"/>); null where the item has nothing to draw it with.</summary>
    public static FormNeed? Need(RowParts parts, RowForm form)
    {
        var one = parts with { Wrapped = [new RowWrap(double.PositiveInfinity, parts.Title, FamilyType.Body.LineHeight, parts.Subtitle, parts.Subtitle > 0 ? (parts.Thin ? FamilyType.Body : FamilyType.Caption).LineHeight : 0)] };
        return Needs(one, form).Select(n => (FormNeed?)n.Need).OrderByDescending(n => n!.Value.Cut > 0).FirstOrDefault();
    }

    /// <summary>The lead slot's side in <paramref name="form"/>.</summary>
    public static double LeadSide(RowParts parts, RowForm form) => form switch
    {
        RowForm.FullStack or RowForm.NameStack or RowForm.BriefStack or RowForm.QuietStack => StackLead,

        // [S-20608] No wider than the figure under it, so the width is the figure's.
        RowForm.Column => Math.Clamp(parts.ColumnWidth, LineLead, StackLead),
        RowForm.Name or RowForm.Brief or RowForm.Quiet => Math.Min(parts.Lead, LineLead),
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
                return parts.Lead > 0 && value ? [(Line(quiet, form, 6, named: false, extras: false), false)] : [];
            case RowForm.BriefStack:
                return parts.Lead > 0 && value ? [(Stack(quiet, form, 6, null, extras: false), false)] : [];
            case RowForm.Column:
                return parts.ColumnWidth > 0 ? [(Column(parts, value), false)] : [];
            case RowForm.Quiet:
                return named && gives && (value || parts.Lead > 0) ? Lines(quiet, form, 8, named: true, extras: false) : [];
            case RowForm.QuietStack:
                return named && gives && (value || parts.Lead > 0) ? Wrapped(quiet, form, 8, extras: false) : [];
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
        return new FormNeed(!value ? 2 : lead <= 0 ? 4 : 6, Math.Max(lead, parts.ColumnWidth), (lead > 0 ? lead + FamilySpace.S2 : 0) + parts.ColumnHeight, parts.ColumnUnit > 0 ? Math.Min(parts.ColumnUnit, StackValue.FontSize) : StackValue.FontSize, Glyph(parts with { Controls = 0 }, lead))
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
            Centred = true,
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
