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

    /// <summary>The lead, the name and the value of an item with controls or a button, without them: a card no button can be pressed in.</summary>
    Quiet,

    /// <summary>The same three, stood up.</summary>
    QuietStack,

    /// <summary>The lead and the value of such an item.</summary>
    QuietBrief,

    /// <summary>What the item is about alone: its value, else its controls, else its name.</summary>
    Bare,

    /// <summary>The value's figure without its unit.</summary>
    Number,

    /// <summary>The lead alone, where not even the figure is legible: the card still says what it is.</summary>
    Mark,
}

/// <summary>[S-20604] What an item draws, as its row face measured it at scale 1. 0 is a part it does not draw.</summary>
public readonly record struct RowParts
{
    /// <summary>Whether it is the thin row (one line of text) or the row.</summary>
    public bool Thin { get; init; }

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

    /// <summary>The reading's figure without unit and arrow.</summary>
    public double Number { get; init; }

    /// <summary>The width of a bar in the end's block, under the value.</summary>
    public double Bar { get; init; }

    /// <summary>What a bar under the row adds to its height.</summary>
    public double Under { get; init; }

    public double Controls { get; init; }

    public double ControlsHeight { get; init; }

    /// <summary>The least travel of its slider.</summary>
    public double Slider { get; init; }

    /// <summary>What the trend arrow and its gap take of <see cref="End"/>.</summary>
    public double Arrow { get; init; }

    /// <summary>The height the row's parts have at its natural size.</summary>
    public double Line { get; init; }
}

/// <summary>[S-20604] The form of a lone row for a box: which parts show and at what scale.</summary>
public readonly record struct RowFit(RowForm Form, double Scale)
{
    /// <summary>The insets it keeps in its card, in the card's DIPs.</summary>
    public (double X, double Y) Inset { get; init; }

    /// <summary>Whether its parts stand on the row's line, the value at its end.</summary>
    public bool Across => Form is RowForm.Full or RowForm.Name or RowForm.Brief or RowForm.Quiet or RowForm.QuietBrief;

    public bool Stacked => Form is RowForm.FullStack or RowForm.NameStack or RowForm.BriefStack or RowForm.QuietStack;

    public bool Title => Form is RowForm.Full or RowForm.FullStack or RowForm.Name or RowForm.NameStack or RowForm.Quiet or RowForm.QuietStack;

    /// <summary>The second line, the bar and the slider.</summary>
    public bool Extras => Form is RowForm.Full or RowForm.FullStack;

    /// <summary>The item's controls, beside its value.</summary>
    public bool Controls => Form < RowForm.Quiet;

    /// <summary>The value's trend arrow: beside a name, never in place of one.</summary>
    public bool Arrow => Title && Form < RowForm.Quiet;

    public bool Lead => Form < RowForm.Bare || Form == RowForm.Mark;

    public bool Unit => Form != RowForm.Number;
}

/// <summary>
/// [S-20604] The forms of the row and the thin row drawn alone in a card (WR-156, WR-157), over <see cref="FormFit"/>: the whole
/// item; without its second line and bar; its icon and value; the value; the figure; the icon. Where the card is far from a
/// row's shape the parts stand under each other, the value at <see cref="FamilyType.Big28"/>. At the natural size it is the very
/// row a list draws, at scale 1. A list's rows never come here: their height is the list's. Pure.
/// </summary>
public static class RowForms
{
    /// <summary>A name is cut to no less than this before its form gives way: the start a reader knows it by (<see cref="ItemLayout.LineRoom"/>'s).</summary>
    public const double NameLeast = 96;

    /// <summary>The most of a name that holds a row's scale back, and a stack's: a longer one is cut.</summary>
    public const double NameMost = 192, NameStack = 144;

    /// <summary>The start of a text that is still worth its room: a name alone, a thin row's second text.</summary>
    public const double NameStart = 48;

    /// <summary>The lead slot's side in a stack, over the value.</summary>
    public const double StackLead = 44;

    /// <summary>The lead slot's side on a row's one line of text (<see cref="RowForm.Name"/>, <see cref="RowForm.Brief"/>).</summary>
    public const double LineLead = ItemLayout.DenseLead;

    /// <summary>A stack's reading: its type over the row's.</summary>
    public static TypeStep StackValue => FamilyType.Big28;

    /// <summary>The form of <paramref name="parts"/> in a card of <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static RowFit Fit(RowParts parts, double width, double height)
    {
        var forms = new List<RowForm>(9);
        var needs = new List<FormNeed>(9);
        foreach (var form in Enum.GetValues<RowForm>())
        {
            if (Need(parts, form) is { } need)
            {
                forms.Add(form);
                needs.Add(need);
            }
        }

        var chosen = FormFit.Fit(needs, width, height);
        return chosen.Index < 0 ? new RowFit(RowForm.Full, 1)
            : new RowFit(forms[chosen.Index], chosen.Scale) { Inset = (needs[chosen.Index].InsetAt(width), needs[chosen.Index].InsetAt(height)) };
    }

    /// <summary>The lead slot's side in <paramref name="form"/>.</summary>
    public static double LeadSide(RowForm form, double slot) => form switch
    {
        RowForm.FullStack or RowForm.NameStack or RowForm.BriefStack or RowForm.QuietStack => StackLead,
        RowForm.Name or RowForm.Brief or RowForm.Quiet or RowForm.QuietBrief => Math.Min(slot, LineLead),
        _ => slot,
    };

    /// <summary>What <paramref name="form"/> needs of <paramref name="parts"/>; null where the item has nothing to draw it with, or it would say no more than the next.</summary>
    public static FormNeed? Need(RowParts parts, RowForm form)
    {
        var value = parts.End > 0 && !parts.Action;
        var pressed = parts.Controls > 0 || parts.Action;
        var quiet = parts with { Controls = 0, ControlsHeight = 0, End = value ? parts.End : 0, EndHeight = value ? parts.EndHeight : 0, Action = false };
        var named = parts.Title > 0;
        switch (form)
        {
            case RowForm.Full:
                return Line(parts, form, 7, named, extras: true);
            case RowForm.FullStack:
                return named && (value || pressed || parts.Lead > 0) ? Stack(parts, form, 7, named: true, extras: true) : null;
            case RowForm.Name:
                return named && (!parts.Thin || parts.Subtitle > 0 || parts.Slider > 0) ? Line(parts, form, 6, named: true, extras: false) : null;
            case RowForm.NameStack:
                return named && (value || pressed || parts.Lead > 0) && (parts.Subtitle > 0 || parts.Bar > 0 || parts.Under > 0 || parts.Slider > 0)
                    ? Stack(parts, form, 6, named: true, extras: false) : null;
            case RowForm.Brief:
                return parts.Lead > 0 && value ? Line(parts, form, 5, named: false, extras: false) : null;
            case RowForm.BriefStack:
                return parts.Lead > 0 && value ? Stack(parts, form, 5, named: false, extras: false) : null;
            case RowForm.Quiet:
                return named && pressed && (value || parts.Lead > 0) ? Line(quiet, form, 4, named: true, extras: false) : null;
            case RowForm.QuietStack:
                return named && pressed && (value || parts.Lead > 0) ? Stack(quiet, form, 4, named: true, extras: false) : null;
            case RowForm.QuietBrief:
                return parts.Lead > 0 && value && parts.Controls > 0 ? Line(quiet, form, 3, named: false, extras: false) : null;
            case RowForm.Bare:
                return value ? new FormNeed(2, parts.End - parts.Arrow, parts.EndHeight, parts.EndText) { Centred = true }
                    : parts.Controls > 0 ? new FormNeed(2, parts.Controls, parts.ControlsHeight, 0, parts.ControlsHeight / 2) { Centred = true }
                    : named ? new FormNeed(2, Math.Min(parts.Title, NameMost), FamilyType.Body.LineHeight, FamilyType.Body.FontSize) { Cut = Math.Min(parts.Title, NameStart), Centred = true }
                    : null;
            case RowForm.Number:
                return parts.Number > 0 ? new FormNeed(1, parts.Number, parts.EndHeight, parts.EndText) { Centred = true } : null;
            default:
                return parts.Lead > 0 ? new FormNeed(0, parts.Lead, parts.Lead, 0, parts.Glyph) { Centred = true } : null;
        }
    }

    /// <summary>The parts side by side: 8 after the lead, 12 before the end and before the controls.</summary>
    private static FormNeed Line(RowParts parts, RowForm form, int detail, bool named, bool extras)
    {
        var lead = parts.Lead > 0 ? LeadSide(form, parts.Lead) : 0;
        var subtitle = extras ? parts.Subtitle : 0;
        var name = !named ? 0 : parts.Thin && subtitle > 0 ? parts.Title + FamilySpace.S2 + subtitle : Math.Max(parts.Title, subtitle);
        // On the thin row's one line the name and the slider share the room (ItemSliders.Split): whole, the name's share holds it.
        var shared = parts.Thin && named;
        var slider = !extras || parts.Slider <= 0 ? 0 : parts.Slider + (shared ? ItemSliders.NameLeast + ItemSliders.Gap : 0);
        var whole = Math.Max(slider > 0 && shared ? (Math.Min(name, NameMost) + ItemSliders.Gap) / (1 - ItemSliders.Share) : Math.Min(name, NameMost), slider);
        // A thin row's second text follows the name on its line: a line with no room for its start is the next form's.
        var second = parts.Thin && subtitle > 0 && slider <= 0 ? FamilySpace.S2 + Math.Min(subtitle, NameStart) : 0;
        var cut = Math.Max(Math.Min(parts.Title, NameLeast) + second, slider);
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
            Reads = parts.End > 0 ? parts.EndText : FamilyType.Body.FontSize,
        };
    }

    /// <summary>The parts under each other: the lead, 8, the value (its bar and 4), the name, the subtitle, 12, the controls or the button.</summary>
    private static FormNeed Stack(RowParts parts, RowForm form, int detail, bool named, bool extras)
    {
        var lead = parts.Lead > 0 ? StackLead : 0;
        var grown = parts.Reading && parts.EndText > 0 ? StackValue.FontSize / parts.EndText : 1;
        var subtitle = named && extras ? parts.Subtitle : 0;
        var arrow = new RowFit(form, 1).Arrow ? parts.Arrow : 0;
        var end = ((parts.End - parts.Arrow) * grown) + arrow;
        var most = parts.Reading ? NameStack : NameMost;
        var name = named ? Math.Min(Math.Max(parts.Title, subtitle), most) : 0;
        var bar = extras ? parts.Bar : 0;
        var slider = extras ? parts.Slider : 0;
        var rest = Math.Max(Math.Max(lead, end), Math.Max(Math.Max(bar, slider), parts.Controls));
        var width = Math.Max(name, rest);

        var height = lead > 0 ? lead + FamilySpace.S2 : 0;
        height += parts.End > 0 ? parts.Reading ? StackValue.LineHeight : parts.EndHeight : 0;
        height += bar > 0 ? FamilySpace.S2 + FamilyShape.Track + FamilySpace.S1 : 0;
        height += named ? FamilyType.Body.LineHeight : 0;
        height += subtitle > 0 ? parts.Thin ? FamilyType.Body.LineHeight : FamilyType.Caption.LineHeight : 0;
        height += slider > 0 ? ItemSliders.Band : 0;
        height += extras && parts.Under > 0 ? FamilySpace.S2 + FamilyShape.Track : 0;
        height += parts.Action ? FamilySpace.S3 : 0;
        height += parts.Controls > 0 ? FamilySpace.S3 + parts.ControlsHeight : 0;

        var text = named ? (subtitle > 0 && !parts.Thin ? FamilyType.Caption.FontSize : FamilyType.Body.FontSize) : double.PositiveInfinity;
        text = Math.Min(text, parts.End > 0 ? parts.EndText * grown : double.PositiveInfinity);
        return new FormNeed(detail, width, height, double.IsFinite(text) ? text : 0, Glyph(parts, lead))
        {
            Centred = !named,

            // Without a reading the name is what the item is about: it is drawn at its size and cut, not shrunk to stay whole.
            Cut = named && !parts.Reading ? Math.Max(Math.Min(parts.Title, NameLeast), rest) : 0,
            Reads = parts.End > 0 ? parts.EndText * grown : FamilyType.Body.FontSize,
        };
    }

    /// <summary>
    /// The smallest glyph of a form: the lead's where its slot is drawn <paramref name="side"/> wide, and a control's, half its
    /// height: a button too small to read is too small to press.
    /// </summary>
    private static double Glyph(RowParts parts, double side)
    {
        var lead = parts.Lead > 0 && side > 0 ? parts.Glyph * side / parts.Lead : double.PositiveInfinity;
        var control = parts.Controls > 0 ? parts.ControlsHeight / 2 : double.PositiveInfinity;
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

    private static bool IsMark(char c) => c is '%' or '٪' or '°' || char.IsWhiteSpace(c);
}
