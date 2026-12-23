using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-20763] How a clock's parts stand to each other.</summary>
public enum ClockShape
{
    /// <summary>The time on one line, its line under it.</summary>
    Row,

    /// <summary>The hours over the minutes (over the seconds), its line under them.</summary>
    Stack,

    /// <summary>Everything on one line, the city and the offset after the time: a strip.</summary>
    Line,

    /// <summary>The sentence.</summary>
    Words,

    /// <summary>The dial, its line under it.</summary>
    Dial,

    /// <summary>The dial and, beside it in the room a wide card leaves, the time in figures over its line.</summary>
    DialRow,

    /// <summary>The dial over the time in figures over its line: a tall card.</summary>
    DialStack,
}

/// <summary>[S-20763] A clock as it stands in a card: its shape, whether its figures are on flap cards, and which details it draws.</summary>
public readonly record struct ClockForm(ClockShape Shape, bool Cards = false, bool Seconds = false, bool Meridiem = false, bool Under = false)
{
    /// <summary>Whether the time stands on several lines.</summary>
    public bool Stacked => Shape == ClockShape.Stack;

    public bool HasDial => Shape is ClockShape.Dial or ClockShape.DialRow or ClockShape.DialStack;
}

/// <summary>[S-20763] What a clock has to draw: its style and the details its config and the region give it, <paramref name="Meridiem"/> the widest marker (empty: 24-hour time), <paramref name="Line"/> its line under as wide as it is at Body (0: none).</summary>
public readonly record struct ClockFigure(ClockStyle Style, bool Seconds, string Meridiem, double Line);

/// <summary>[S-20763] The form a card holds, the scale its fit was made at and the insets it keeps.</summary>
public readonly record struct ClockFit(ClockForm Form, double Scale, double InsetX, double InsetY);

/// <summary>
/// [S-20763] The clock's forms (WR-156, WR-157), over <see cref="FormFit"/>. The time is the one thing; the seconds, the AM or PM
/// and the line under (city, offset) are details that leave in that order. Each stands on one line, stood up (the hours over the
/// minutes) or, in a strip, with its line after it, whichever draws the time larger. The flap cards, the sentence and the dial
/// give way to the plain figures where they cannot be read. Measured on the widest time ("88:88:88"), so nothing moves as it
/// runs. Pure.
/// </summary>
public static class ClockForms
{
    /// <summary>The least dial its hands are read on: a smaller card shows the time in figures.</summary>
    public const double DialLeast = 28;

    /// <summary>From this side a dial is drawn as one, larger: its marks and hands grow with it.</summary>
    public const double DialWhole = 160;

    /// <summary>The stacked style keeps its stack until one line draws the time this much larger.</summary>
    public const double StackHold = 1.6;

    /// <summary>A strip's line after the time may not make the time smaller than this share of what it is alone.</summary>
    public const double LineHold = 0.8;

    /// <summary>The sentence keeps its own card's lines while it is at least this share of the largest it could be.</summary>
    public const double WordsHold = 0.75;

    /// <summary>The most of its line under a stack makes room for; a longer one is its city, then cut.</summary>
    public const double UnderMost = 120;

    /// <summary>The gap between a dial and the figures beside it, and between the time and its line on a strip.</summary>
    public const double Beside = FamilySpace.S4;

    /// <summary>The time's step beside a dial.</summary>
    public static TypeStep DialFigures => FamilyType.Big40;

    /// <summary>The line's step on a strip, after the time.</summary>
    public static TypeStep LineStep => FamilyType.Unit(ClockFace.Step);

    /// <summary>The form of <paramref name="figure"/> in a card; <paramref name="words"/>: its sentence is legible in it, with its line under or not.</summary>
    public static ClockFit Fit(ClockFigure figure, double width, double height, ClockForm? words = null, bool bare = false)
    {
        if (words is { } sentence)
        {
            return new ClockFit(sentence, 1, FamilySpace.InsetAt(width), FamilySpace.InsetAt(height));
        }

        // Of the card's shape alone, no inset in it: what a strip says does not come and go as it grows as one.
        double Drawn(ClockForm form) => Need(figure, form) is var need ? Math.Min(width / need.Width, height / need.Height) : 0;
        double Alone(ClockForm form) => Drawn(form with { Shape = ClockShape.Row, Under = false });
        var forms = Of(figure).Where(f => f.Shape != ClockShape.Line || Drawn(f) >= LineHold * Alone(f)).ToList();
        var needs = forms.Select(f => Need(figure, f).On(bare)).ToList();
        var chosen = FormFit.Fit(needs, width, height);
        var need = needs[chosen.Index];
        return new ClockFit(forms[chosen.Index], chosen.Scale, need.InsetAt(width), need.InsetAt(height));
    }

    /// <summary>
    /// The forms <paramref name="figure"/> can take, the time alone last. The seconds stand only beside the AM or PM of a time
    /// that has one: they are the first to leave.
    /// </summary>
    public static IReadOnlyList<ClockForm> Of(ClockFigure figure)
    {
        var forms = new List<ClockForm>();
        if (figure.Style == ClockStyle.Analog)
        {
            // The figures beside or under a dial only where they take nothing from it: first, so they win a tie.
            foreach (var under in figure.Line > 0 ? new[] { true, false } : [false])
            {
                forms.Add(new ClockForm(ClockShape.DialRow, Under: under));
                forms.Add(new ClockForm(ClockShape.DialStack, Under: under));
                forms.Add(new ClockForm(ClockShape.Dial, Under: under));
            }
        }

        if (figure.Style == ClockStyle.Flip)
        {
            Figures(cards: true);
        }

        if (figure.Style is ClockStyle.Analog or ClockStyle.Flip or ClockStyle.Word)
        {
            forms.Add(new ClockForm(ClockShape.Row));
            forms.Add(new ClockForm(ClockShape.Stack));
            return forms;
        }

        Figures(cards: false);
        return forms;

        void Figures(bool cards)
        {
            foreach (var under in figure.Line > 0 ? new[] { true, false } : [false])
            {
                foreach (var meridiem in figure.Meridiem.Length > 0 ? new[] { true, false } : [false])
                {
                    foreach (var seconds in figure.Seconds && (meridiem || figure.Meridiem.Length == 0) ? new[] { true, false } : [false])
                    {
                        forms.Add(new ClockForm(ClockShape.Row, cards, seconds, meridiem, under));
                        forms.Add(new ClockForm(ClockShape.Stack, cards, seconds, meridiem, under));
                        if (under)
                        {
                            forms.Add(new ClockForm(ClockShape.Line, cards, seconds, meridiem, under));
                        }
                    }
                }
            }
        }
    }

    /// <summary>What <paramref name="form"/> needs at the time's own step (68).</summary>
    public static FormNeed Need(ClockFigure figure, ClockForm form)
    {
        // Its own look before the plain figures; of the details the line under says the most, the seconds the least.
        var detail = (Plain(figure, form) ? 0 : 1) + (form.Seconds ? 1 : 0) + (form.Meridiem ? 2 : 0) + (form.Under ? 4 : 0);
        return form.HasDial ? Dial(form, figure.Line, detail) : Time(figure, form, detail);
    }

    /// <summary>Whether <paramref name="form"/> is the plain figures a style of its own look gives way to.</summary>
    private static bool Plain(ClockFigure figure, ClockForm form)
        => figure.Style is ClockStyle.Analog or ClockStyle.Flip or ClockStyle.Word && !form.Cards && !form.HasDial;

    private static FormNeed Time(ClockFigure figure, ClockForm form, int detail)
    {
        var step = ClockFace.Step;
        var unit = FamilyType.Unit(step);
        var under = FamilyType.Under(step);
        var parts = form.Seconds ? 3 : 2;
        double width, height;
        if (form.Cards)
        {
            var beside = form.Meridiem ? FamilySpace.S2 + (HeroFit.Ems(figure.Meridiem) * unit.FontSize) : 0;
            width = (form.Stacked ? FlipRules.CardWidth(step, ClockFace.Figures) : FlipRules.RowWidth(step, parts, ClockFace.Figures)) + beside;
            height = form.Stacked ? (parts * step.LineHeight) + ((parts - 1) * FlipRules.Gap) : step.LineHeight;
            height += form.Under && form.Shape != ClockShape.Line ? under.LineHeight - LineInk.Of(under).Under : 0;
        }
        else
        {
            var line = form.Stacked ? ClockFace.Solid(step) : step;
            var value = form.Stacked ? ClockFace.Figures : form.Seconds ? "88:88:88" : "88:88";
            width = ReadoutRules.Width(step, new ReadoutText(value, form.Meridiem ? " " + figure.Meridiem : string.Empty, OneReadout: true));
            height = ((form.Stacked ? parts : 1) * line.LineHeight) - LineInk.Of(line).Over;
            height += form.Under && form.Shape != ClockShape.Line ? under.LineHeight - LineInk.Of(under).Under : -LineInk.Of(line).Under;
        }

        width = form.Shape switch
        {
            ClockShape.Line => width + Beside + (figure.Line * LineStep.FontSize / under.FontSize),
            ClockShape.Stack when form.Under => Math.Max(width, Math.Min(figure.Line, UnderMost)),
            _ => width,
        };

        var text = Math.Min(form.Meridiem ? unit.FontSize : step.FontSize, form.Under ? form.Shape == ClockShape.Line ? LineStep.FontSize : under.FontSize : step.FontSize);
        var held = figure.Style == ClockStyle.Stacked && form.Stacked ? StackHold : 1;
        // A face its card holds less of than its config asks stands on the smaller inset; a whole one on the family's, as in its own card.
        var whole = !Plain(figure, form) && form.Seconds == figure.Seconds && form.Meridiem == (figure.Meridiem.Length > 0) && form.Under == (figure.Line > 0);
        return new FormNeed(detail, width, height, text) { Centred = !whole, Reads = step.FontSize * held };
    }

    private static FormNeed Dial(ClockForm form, double line, int detail)
    {
        const double side = ClockFace.DialSide;
        var step = DialFigures;
        var under = FamilyType.Under(step);
        var figures = HeroFit.Ems("88:88") * step.FontSize;
        var tall = step.LineHeight - LineInk.Of(step).Over + (form.Under ? under.LineHeight - LineInk.Of(under).Under : -LineInk.Of(step).Under);
        var wide = Math.Max(figures, form.Under ? Math.Min(line, UnderMost) : 0);
        var (width, height) = form.Shape switch
        {
            ClockShape.DialRow => (side + Beside + wide, side),
            ClockShape.DialStack => (side, side + FamilySpace.S3 + tall),
            _ => (side, side + (form.Under ? ClockFace.DialGap + FamilyType.Body.LineHeight : 0)),
        };

        var text = form.Under ? under.FontSize : form.Shape == ClockShape.Dial ? 0 : step.FontSize;
        return new FormNeed(detail, width, height, text, ScaleFloor.Glyph * side / DialLeast) { Centred = true, Reads = side };
    }
}
