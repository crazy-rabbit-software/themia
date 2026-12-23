using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Gauge;

/// <summary>[S-20720] How the gauge stands in its card, the richest first.</summary>
public enum GaugeForm
{
    /// <summary>The arc round its value and name, the controls at its foot: the gauge as it is.</summary>
    Full,

    /// <summary>A wide box: the arc, the value over the name beside it, the controls after them.</summary>
    Beside,

    /// <summary>A tall box: the arc, the value, the name and the controls under each other.</summary>
    Column,

    /// <summary>A flat strip: the name, the arc drawn out as a bar, the value on one line.</summary>
    Strip,

    /// <summary>The arc round its value alone.</summary>
    Ring,

    /// <summary>A narrow column: the arc drawn out as an upright bar, its value under it.</summary>
    Upright,

    /// <summary>The same bar over the value's figure, where the column is too narrow for its unit.</summary>
    UprightFigure,

    /// <summary>The value alone.</summary>
    Value,

    /// <summary>The value's figure without its unit.</summary>
    Figure,

    /// <summary>The kind's glyph, where not even the figure is legible.</summary>
    Mark,
}

/// <summary>[S-20720] What a gauge draws, for its forms: its widest (<paramref name="Spec"/>) and what its view measured.</summary>
/// <param name="Spec">Its widest value, whether it is named, its most controls.</param>
/// <param name="Name">The width of its name at Caption; 0 for none.</param>
/// <param name="Figure">Its figure as <see cref="GaugeForms.Figure"/> says it, at its widest; empty for none.</param>
/// <param name="Marked">Whether it has its kind's glyph.</param>
public readonly record struct GaugeParts(GaugeSpec Spec, double Name, string Figure, bool Marked)
{
    /// <summary>Its figure now, its digits at their widest ("8:88"): it stands where the widest ("88:88:88") cannot be read; null for none.</summary>
    public string? Now { get; init; }
}

/// <summary>[S-20720] The form of a gauge for a box: its scale and whether its controls are drawn.</summary>
public readonly record struct GaugeFit(GaugeForm Form, double Scale, bool Controls)
{
    /// <summary>The insets it keeps in its card, in the card's DIPs.</summary>
    public (double X, double Y) Inset { get; init; }

    /// <summary>Whether its figure is the one now (<see cref="GaugeParts.Now"/>), the widest too long to read here.</summary>
    public bool Now { get; init; }

    /// <summary>Whether the arc is drawn as an arc.</summary>
    public bool Arc => Form is GaugeForm.Full or GaugeForm.Beside or GaugeForm.Column or GaugeForm.Ring;

    /// <summary>Whether it is drawn out as a bar.</summary>
    public bool Bar => Form is GaugeForm.Strip || Up;

    /// <summary>Whether that bar stands upright.</summary>
    public bool Up => Form is GaugeForm.Upright or GaugeForm.UprightFigure;

    /// <summary>Whether the value is drawn as its figure alone.</summary>
    public bool Figure => Form is GaugeForm.UprightFigure or GaugeForm.Figure;

    public bool Named => Form is GaugeForm.Full or GaugeForm.Beside or GaugeForm.Column or GaugeForm.Strip;

    /// <summary>Whether the kind's glyph is drawn: in the arc its value left, or alone.</summary>
    public bool Marked => Form is GaugeForm.Beside or GaugeForm.Column or GaugeForm.Mark;
}

/// <summary>[S-20721] Where a form's parts stand in the card, in its DIPs over the form's scale. An empty box is a part it does not draw.</summary>
public readonly record struct GaugePlaces(DipRect Arc, DipRect Value, DipRect Name, DipRect Mark, DipRect Controls);

/// <summary>
/// [S-20720] The forms of the gauge (WR-156, WR-157), over <see cref="FormFit"/>. The arc is its look, so it stays while its
/// stroke and value can be read: with the value and the name inside it (the gauge as it is), or, where the box is far from its
/// shape, with them beside or under it. Under that the arc is drawn out as a bar in a strip or a narrow column, then the value
/// stands alone. The controls leave with their form where their glyph would be under 12. Pure.
/// </summary>
public static class GaugeForms
{
    /// <summary>The least length of a bar: shorter, it says nothing the value does not.</summary>
    public const double BarLeast = FamilyShape.IconHuge;

    /// <summary>The least length of the upright bar.</summary>
    public const double UprightLeast = 2 * BarLeast;

    /// <summary>The most of a name that holds the scale back, beside the arc and in a strip: a longer one is drawn smaller, then cut.</summary>
    public const double NameMost = 96, StripName = 144;

    /// <summary>The start of a name that is still worth its room in a strip.</summary>
    public const double NameStart = 72;

    /// <summary>
    /// How much larger the value must be drawn outside the arc before it leaves it (its share of <see cref="FormNeed.Reads"/>):
    /// the value stands in the arc unless the box is far from the arc's shape.
    /// </summary>
    public const double Outside = 0.75;

    /// <summary>The arc's stroke as a glyph of <see cref="ScaleFloor"/>: at its floor the stroke is 1.5 DIP.</summary>
    private const double StrokeReads = GaugeLayout.Stroke * 8;

    /// <summary>The arc beside or over its text: as tall as the value and the name.</summary>
    public static double SmallArc => Math.Ceiling((((GaugeLayout.Line + GaugeLayout.LineUnder - GaugeLayout.Stroke) / 0.75) + GaugeLayout.Stroke) / FamilySpace.S1) * FamilySpace.S1;

    /// <summary>The strip's and the upright bar's value.</summary>
    public static TypeStep LineValue => FamilyType.BodyStrong;

    /// <summary>The form of <paramref name="parts"/> in a card of <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static GaugeFit Fit(GaugeParts parts, double width, double height)
    {
        var forms = new List<(GaugeForm Form, bool Controls)>(13);
        var needs = new List<FormNeed>(13);
        foreach (var form in Enum.GetValues<GaugeForm>())
        {
            foreach (var controls in new[] { true, false })
            {
                if (Need(parts, form, controls) is { } need)
                {
                    forms.Add((form, controls));
                    needs.Add(need);
                }
            }
        }

        var chosen = FormFit.Fit(needs, width, height);
        var (taken, pressed) = forms[chosen.Index];
        if (taken == GaugeForm.Mark && parts.Now is { Length: > 0 } now)
        {
            return Fit(parts with { Figure = now, Now = null }, width, height) with { Now = true };
        }

        return new GaugeFit(taken, chosen.Scale > 0 ? chosen.Scale : 1, pressed) { Inset = (needs[chosen.Index].InsetAt(width), needs[chosen.Index].InsetAt(height)) };
    }

    /// <summary>What <paramref name="form"/> needs of <paramref name="parts"/>, with their controls or without; null where the gauge has nothing for it.</summary>
    public static FormNeed? Need(GaugeParts parts, GaugeForm form, bool controls = false)
    {
        var spec = parts.Spec;
        if (controls && spec.Controls == 0)
        {
            return null;
        }

        var held = spec with { Controls = controls ? spec.Controls : 0 };
        var pressed = ItemControls.Width(held.Controls);
        var glyph = controls ? FamilyShape.Icon : 0;
        var arc = controls ? 8 : 6;
        var named = spec.Title ? FamilyType.Caption.FontSize : FamilyType.Big28.FontSize;
        switch (form)
        {
            case GaugeForm.Full:
                var face = GaugeLayout.Face(held);
                return new FormNeed(arc, face.Width, face.Height, named, glyph) { Reads = FamilyType.Big28.FontSize, Centred = true };
            case GaugeForm.Beside:
                return Beside(parts, held, pressed, named, glyph, arc);
            case GaugeForm.Column:
                var tall = GaugeLayout.Height(ColumnArc(spec)) + GaugeLayout.Stack(spec) + (controls ? FamilySpace.S2 + ItemControls.Square : 0);
                return new FormNeed(arc, Math.Max(ColumnArc(spec), pressed), tall, named, glyph) { Reads = FamilyType.Big28.FontSize * Outside, Centred = true };
            case GaugeForm.Strip:
                return Strip(parts, held, pressed, glyph);
            case GaugeForm.Ring when !controls:
                return new FormNeed(3, RingArc(spec), GaugeLayout.Height(RingArc(spec)), FamilyType.Big28.FontSize, StrokeReads) { Centred = true };
            case GaugeForm.Upright when !controls:
                return new FormNeed(3, LineWidth(spec), UprightLeast + FamilySpace.S2 + LineValue.LineHeight, LineValue.FontSize) { Centred = true, Reads = LineValue.FontSize * Outside };
            case GaugeForm.UprightFigure when !controls && parts.Figure.Length > 0:
                return new FormNeed(2, FigureWidth(parts, LineValue), UprightLeast + FamilySpace.S2 + LineValue.LineHeight, LineValue.FontSize) { Centred = true, Reads = LineValue.FontSize * Outside };
            case GaugeForm.Value when !controls:
                return new FormNeed(2, ValueWidth(spec), GaugeLayout.Line, FamilyType.Big28.FontSize) { Centred = true };
            case GaugeForm.Figure when !controls && parts.Figure.Length > 0:
                return new FormNeed(1, FigureWidth(parts, FamilyType.Big28), GaugeLayout.Line, FamilyType.Big28.FontSize) { Centred = true };
            case GaugeForm.Mark when !controls && (parts.Marked || parts.Figure.Length == 0):
                return new FormNeed(0, FamilyShape.Icon, FamilyShape.Icon, 0, FamilyShape.Icon) { Centred = true };
            default:
                return null;
        }
    }

    /// <summary>
    /// [S-20721] Where the parts of <paramref name="fit"/> stand in a card of <paramref name="width"/> by <paramref name="height"/>, in its
    /// DIPs over the scale: the block in the middle (across: where <paramref name="align"/> puts it), a bar as long as the room.
    /// </summary>
    public static GaugePlaces Place(GaugeParts parts, GaugeFit fit, double width, double height, ContentAlign align = ContentAlign.Center)
    {
        parts = parts with { Figure = fit.Now && parts.Now is { } now ? now : parts.Figure };
        var spec = parts.Spec with { Controls = fit.Controls ? parts.Spec.Controls : 0 };
        var room = new DipRect(fit.Inset.X / fit.Scale, fit.Inset.Y / fit.Scale, Math.Max(0, width - (2 * fit.Inset.X)) / fit.Scale, Math.Max(0, height - (2 * fit.Inset.Y)) / fit.Scale);
        var need = Need(parts, fit.Form, fit.Controls) ?? default;
        var column = Math.Max(ValueWidth(spec), Math.Min(parts.Name, NameMost));
        // Beside the arc a longer name takes the room the block leaves, whole where it can.
        var more = fit.Form == GaugeForm.Beside ? Math.Clamp(parts.Name - column, 0, Math.Max(0, room.Width - need.Width)) : 0;
        var wide = fit.Form == GaugeForm.Strip ? room.Width : need.Width + more;
        var tall = fit.Up ? room.Height : need.Height;
        var left = room.X + ((room.Width - wide) * (align switch { ContentAlign.Left => 0, ContentAlign.Right => 1, _ => 0.5 }));
        var top = room.Y + ((room.Height - tall) / 2);
        DipRect At(double x, double y, double w, double h) => new(left + x, top + y, Math.Max(0, w), Math.Max(0, h));
        DipRect Middle(double y, double w, double h) => At((wide - w) / 2, y, w, h);
        DipRect Inside(double x, double y, double arc) => At(x + ((arc - FamilyShape.IconLarge) / 2), y + ((arc - FamilyShape.IconLarge) / 2), FamilyShape.IconLarge, FamilyShape.IconLarge);
        var (line, under, square) = (GaugeLayout.Line, GaugeLayout.LineUnder, ItemControls.Square);
        var pressed = ItemControls.Width(spec.Controls);
        switch (fit.Form)
        {
            case GaugeForm.Full:
                var text = GaugeLayout.TextTop(spec);
                return new(At(0, 0, wide, GaugeLayout.Height(wide)), At(0, text, wide, line),
                    spec.Title ? Middle(text + line, GaugeLayout.LineWidth(spec), under) : default, default,
                    fit.Controls ? Middle(GaugeLayout.ControlsTop(spec), pressed, square) : default);
            case GaugeForm.Beside:
                var arc = SmallArc;
                var beside = arc + FamilySpace.S3;
                column += more;
                var stack = (tall - GaugeLayout.Stack(spec)) / 2;
                var ring = (tall - GaugeLayout.Height(arc)) / 2;
                return new(At(0, ring, arc, GaugeLayout.Height(arc)), At(beside, stack, column, line),
                    spec.Title ? At(beside, stack + line, column, under) : default, Inside(0, ring, arc),
                    fit.Controls ? At(wide - pressed, (tall - square) / 2, pressed, square) : default);
            case GaugeForm.Column:
                var over = ColumnArc(spec);
                var foot = GaugeLayout.Height(over);
                return new(Middle(0, over, foot), Middle(foot, over, line), spec.Title ? Middle(foot + line, over, under) : default,
                    Inside((wide - over) / 2, 0, over), fit.Controls ? Middle(tall - square, pressed, square) : default);
            case GaugeForm.Strip:
                var end = wide - (fit.Controls ? pressed + FamilySpace.S3 : 0);
                var value = LineWidth(spec);
                var rest = end - value - FamilySpace.S3;
                var name = Math.Min(OnLine(parts.Name), rest - BarLeast - FamilySpace.S3);
                var from = name > 0 ? name + FamilySpace.S3 : 0;
                return new(At(from, (tall - GaugeLayout.Stroke) / 2, rest - from, GaugeLayout.Stroke), At(end - value, (tall - LineValue.LineHeight) / 2, value, LineValue.LineHeight),
                    At(0, (tall - LineValue.LineHeight) / 2, name, LineValue.LineHeight), default, fit.Controls ? At(wide - pressed, (tall - square) / 2, pressed, square) : default);
            case GaugeForm.Upright or GaugeForm.UprightFigure:
                return new(Middle(0, GaugeLayout.Stroke, tall - LineValue.LineHeight - FamilySpace.S2), At(0, tall - LineValue.LineHeight, wide, LineValue.LineHeight), default, default, default);
            case GaugeForm.Ring:
                return new(At(0, 0, wide, tall), At(0, (wide - line) / 2, wide, line), default, default, default);
            case GaugeForm.Value or GaugeForm.Figure:
                return new(default, At(0, 0, wide, line), default, default, default);
            default:
                return new(default, default, default, At(0, 0, wide, tall), default);
        }
    }

    /// <summary>
    /// [S-20722] The type size of a name <paramref name="whole"/> wide at <paramref name="step"/> in a <paramref name="room"/>: smaller
    /// where that shows more of it, never under <paramref name="least"/> DIP as drawn at <paramref name="scale"/>. In the arc
    /// (<see cref="GaugeForm.Full"/>) that least is its own size, so a gauge at its natural size is as it always was.
    /// </summary>
    public static double NameSize(TypeStep step, double whole, double room, double scale, double least)
        => whole <= room || whole <= 0 || scale <= 0 ? step.FontSize : Math.Clamp(step.FontSize * room / whole, Math.Min(step.FontSize, least / scale), step.FontSize);

    /// <summary>
    /// [S-20723] Whether the glyph a fill leads its value with has room before the widest value inside the arc, 4 off it: a wider value
    /// (a drive's "888 GB") stands alone, its glyph would cross the arc.
    /// </summary>
    public static bool Leads(GaugeSpec spec)
    {
        var inner = (GaugeLayout.Natural(spec) / 2) - GaugeLayout.Stroke - GaugeLayout.Room;
        var cap = FamilyType.Big28.FontSize / 2;
        var over = (GaugeLayout.Stack(spec) / 2) - ((GaugeLayout.Line - FamilyType.Big28.FontSize) / 2) - (FamilyType.Big28.FontSize - cap) / 2;
        return FamilyType.Big28.FontSize + FamilySpace.GlyphGap + ValueWidth(spec) <= 2 * Math.Sqrt(Math.Max(0, (inner * inner) - (over * over)));
    }

    /// <summary>
    /// [S-20724] A value's figure alone: as a row says it (<see cref="RowForms.Number"/>), and of a span of several units
    /// ("3d 5h") its first, which carries the rest.
    /// </summary>
    public static string Figure(string? value)
    {
        var figure = RowForms.Number(value);
        var space = figure.IndexOfAny([' ', '\u00a0', '\u202f']);
        return space > 0 && char.IsDigit(figure[0]) ? figure[..space] : figure;
    }

    /// <summary>
    /// [S-20720] <paramref name="spec"/> with room for <paramref name="value"/> (a value now, its digits at their widest): a session set
    /// longer than its kind's widest ("8:88:88" on "88:88") takes the form it fits, never a cut one.
    /// </summary>
    public static GaugeSpec Holding(GaugeSpec spec, string value)
    {
        var wider = spec with { Worst = spec.Worst with { Value = value } };
        return ValueWidth(wider) > ValueWidth(spec) ? wider : spec;
    }

    /// <summary>The widest value at 28, without a glyph before it.</summary>
    public static double ValueWidth(GaugeSpec spec) => GaugeLayout.ValueWidth(spec with { Worst = spec.Worst with { Lead = false } });

    /// <summary>The widest value on a strip's line.</summary>
    private static double LineWidth(GaugeSpec spec) => Math.Ceiling(ReadoutRules.Width(LineValue, spec.Drawn with { Lead = false })) + 1;

    private static double FigureWidth(GaugeParts parts, TypeStep step) => Math.Ceiling(ReadoutRules.Width(step, new ReadoutText(parts.Figure)));

    /// <summary>The arc over its text: as wide as its value at least.</summary>
    private static double ColumnArc(GaugeSpec spec) => Math.Max(SmallArc, ValueWidth(spec));

    /// <summary>The arc round the value alone.</summary>
    private static double RingArc(GaugeSpec spec) => GaugeLayout.Diameters(spec with { Title = false, Controls = 0, Worst = spec.Worst with { Lead = false } }).Least;

    /// <summary>A name's width at Caption as the strip draws it, at Body.</summary>
    private static double OnLine(double name) => name > 0 ? Math.Ceiling(name * FamilyType.Body.FontSize / FamilyType.Caption.FontSize) + 1 : 0;

    private static FormNeed Beside(GaugeParts parts, GaugeSpec spec, double pressed, double text, double glyph, int detail)
    {
        var column = Math.Max(ValueWidth(spec), Math.Min(parts.Name, NameMost));
        var width = SmallArc + FamilySpace.S3 + column + (pressed > 0 ? FamilySpace.S3 + pressed : 0);
        return new FormNeed(detail, width, Math.Max(GaugeLayout.Height(SmallArc), GaugeLayout.Stack(spec)), text, glyph) { Reads = FamilyType.Big28.FontSize * Outside, Centred = true };
    }

    /// <summary>
    /// The strip: its bar at least as long as keeps it legible only in a box as wide as the arc with its text beside it takes, so a
    /// box that grows taller goes from the strip to that, never to less.
    /// </summary>
    private static FormNeed Strip(GaugeParts parts, GaugeSpec spec, double pressed, double glyph)
    {
        var name = OnLine(parts.Name);
        var start = Math.Min(name, NameStart);
        var rest = (name > 0 ? FamilySpace.S3 : 0) + FamilySpace.S3 + LineWidth(spec) + (pressed > 0 ? FamilySpace.S3 + pressed : 0);
        var need = new FormNeed(pressed > 0 ? 7 : 5, 0, Math.Max(LineValue.LineHeight, pressed > 0 ? ItemControls.Square : 0), LineValue.FontSize, glyph);
        var text = spec.Title ? FamilyType.Caption.FontSize : FamilyType.Big28.FontSize;
        var beside = Beside(parts, spec, pressed, text, glyph, 0);
        var bar = Math.Max(BarLeast, (beside.Width * Least(beside) / Least(need)) - start - rest);
        return need with { Width = Math.Min(name, StripName) + bar + rest, Cut = start + bar + rest };
    }

    /// <summary>The least scale <paramref name="need"/> is legible at.</summary>
    private static double Least(FormNeed need) => Math.Max(need.Text > 0 ? ScaleFloor.Text / need.Text : 0, need.Glyph > 0 ? ScaleFloor.Glyph / need.Glyph : 0);
}
