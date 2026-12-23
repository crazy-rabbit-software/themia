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

    /// <summary>The sentence, its line under it.</summary>
    Words,

    /// <summary>The sentence and its line after it, one text: a card the line would be too small in under it.</summary>
    WordsLine,

    /// <summary>The dial, its line under it.</summary>
    Dial,

    /// <summary>The dial and, beside it in the room a wide card leaves, the time in figures over its line.</summary>
    DialRow,

    /// <summary>The dial over the time in figures over its line: a tall card.</summary>
    DialStack,
}

/// <summary>[S-20763] A clock as it stands in a card: its shape, whether its figures are on flap cards, and which details it draws; <paramref name="Large"/>: its line under on a larger step.</summary>
public readonly record struct ClockForm(ClockShape Shape, bool Cards = false, bool Seconds = false, bool Meridiem = false, bool Under = false, bool Large = false)
{
    /// <summary>The step its line under is set on: the time's own, or, in a small card, a larger one that is read sooner (<see cref="Large"/>).</summary>
    public TypeStep UnderStep => Large ? FamilyType.Regular(Cards ? FamilyType.Big28 : FamilyType.Title) : FamilyType.Under(ClockFace.Step);

    /// <summary>Whether the time stands on several lines.</summary>
    public bool Stacked => Shape == ClockShape.Stack;

    public bool HasDial => Shape is ClockShape.Dial or ClockShape.DialRow or ClockShape.DialStack;

    public bool HasWords => Shape is ClockShape.Words or ClockShape.WordsLine;
}

/// <summary>[S-20763] What a clock has to draw: its style and the details its config and the region give it, <paramref name="Meridiem"/> the widest marker (empty: 24-hour time), <paramref name="Line"/> its line under as wide as it is at Body (0: none).</summary>
public readonly record struct ClockFigure(ClockStyle Style, bool Seconds, string Meridiem, double Line)
{
    /// <summary>The least of its line a form makes room for: its city alone, as wide as it is at Body.</summary>
    public double City { get; init; } = Line;

    /// <summary>The figures' width as the face draws them, a share of the family's widest advances: a form counts what it takes, so it is as large as it says.</summary>
    public double Drawn { get; init; } = 1;
}

/// <summary>[S-20763] The form a card holds, the scale it is drawn at (<paramref name="Held"/>: under what it would fill) and the insets it keeps.</summary>
public readonly record struct ClockFit(ClockForm Form, double Scale, double InsetX, double InsetY, bool Held = false);

/// <summary>
/// [S-20763] The clock's forms (WR-156, WR-157), over <see cref="FormGrowth"/>. The time is the one thing; its line (the city, the offset), the AM
/// or PM and the seconds join in that order, each where the figures are no smaller for it, so a world clock never says more of its
/// time than whose it is. Each stands on one line, stood up (the hours over the minutes) or, in a strip, with its line after it, whichever draws
/// the time larger. The flap cards, the sentence and the dial give way to the plain figures where they cannot be read. Measured on
/// the widest time ("88:88:88"), so nothing moves as it runs. Pure.
/// </summary>
public static class ClockForms
{
    /// <summary>The least dial its hands are read on: a smaller card shows the time in figures.</summary>
    public const double DialLeast = 28;

    /// <summary>From this side a dial is drawn as one, larger: its marks and hands grow with it.</summary>
    public const double DialWhole = 160;

    /// <summary>The sentence keeps its own card's lines while it is at least this share of the largest it could be.</summary>
    public const double WordsHold = 0.75;

    /// <summary>The most of its city a stack makes room for; a longer one is cut.</summary>
    public const double UnderMost = 120;

    /// <summary>The gap between the time and its line on a strip.</summary>
    public const double Beside = FamilySpace.S4;

    /// <summary>The seconds join on one line from this share of its own width (a third line of figures costs a square card less there), and stood up from this share of its own height.</summary>
    public const double SecondsAcross = 0.55, SecondsDown = 0.9;

    /// <summary>The flap cards take their line after them from this share of its width: a strip 20 tall draws them so, and a lower one would hold every larger card's to it.</summary>
    private const double CardsAcross = 0.3;

    /// <summary>The gap between a dial and its figures, a share of the dial, and the least figures' room worth taking: a readable time.</summary>
    private const double DialGap = 0.09, FiguresLeast = 26;

    /// <summary>A dial says its city below it from this height of content: there it is no smaller for it.</summary>
    private const double CityBelow = 166;

    /// <summary>And from this room beside it, under the hours over the minutes.</summary>
    private static readonly (double Width, double Height) CityBesideStack = (160, 80);

    /// <summary>The hours and the minutes and the line of <paramref name="figure"/>, as they stand with a dial.</summary>
    public static ClockFigure Plain(ClockFigure figure) => figure with { Style = ClockStyle.Digital, Seconds = false, Meridiem = string.Empty };

    /// <summary>A dial says its city beside it from this width of content: a strip as tall as the least dial is no smaller for it there.</summary>
    private static double CityBeside(ClockFigure figure)
    {
        var strip = Time(Plain(figure), new ClockForm(ClockShape.Line, Under: true));
        return strip.Width * DialLeast / strip.Height;
    }

    /// <summary>The flap cards show their split from this scale: under it the line runs through the figures.</summary>
    public const double SplitFrom = 0.5;

    /// <summary>The line's step on a strip, after the time; after the flap cards, whose figures are small for their height, the figures' own.</summary>
    public static TypeStep LineStep(bool cards) => cards ? FamilyType.Regular(ClockFace.Step) : FamilyType.Unit(ClockFace.Step);

    /// <summary>
    /// The form of <paramref name="figure"/> in a card, each axis less <paramref name="inset"/> at both ends; <paramref name="words"/>: its sentence
    /// is legible in it, in this form.
    /// </summary>
    public static ClockFit Fit(ClockFigure figure, double width, double height, Func<double, double> inset, ClockForm? words = null)
    {
        ArgumentNullException.ThrowIfNull(inset);
        var (x, y) = (inset(width), inset(height));
        if (words is { } sentence)
        {
            return new ClockFit(sentence, 1, x, y);
        }

        if (figure.Style == ClockStyle.Analog)
        {
            if (Dial(figure, width, height, inset) is { } dial)
            {
                return new ClockFit(dial.Form, dial.Side / ClockFace.DialSide, x, y);
            }

            // Its city from the strip on whose dial says it too.
            figure = figure with { Seconds = false, Meridiem = string.Empty, Line = FormGrowth.Within(width, inset) >= CityBeside(figure) ? figure.Line : 0 };
        }

        var forms = Of(figure);
        var grown = FormGrowth.Fit([.. forms.Select(f => Grow(figure, f))], width, height, inset);
        return new ClockFit(forms[grown.Index], grown.Size / ClockFace.Step.FontSize, x, y, grown.Held);
    }

    /// <summary>[S-20765] The dial's form and side in a card; null: under its least the time stands in figures.</summary>
    private static (ClockForm Form, double Side)? Dial(ClockFigure figure, double width, double height, Func<double, double> inset)
    {
        var forms = new List<ClockForm> { new(ClockShape.Dial) };
        var grow = new List<GrowForm> { new(0, Math.Min) { Opens = (DialLeast, DialLeast), Least = DialLeast } };
        if (figure.Line > 0)
        {
            // Its city under a square dial, or with the figures in the room beside one or below it, which the dial gives them.
            var side = ClockFace.DialSide;
            var rooms = Rooms(figure);
            Room(ClockShape.DialRow, (w, h) => Largest(rooms.Where(r => h >= r.Height).Select(r => Math.Min(h, Beyond(w, r.Width)))), (CityBeside(figure), DialLeast));
            Room(ClockShape.DialRow, grow[^1].Size, CityBesideStack);

            // A strip is no line for a dial to stand on.
            var below = rooms.Where(r => r.Height > r.Width / 4).ToList();
            Room(ClockShape.DialStack, (w, h) => Largest(below.Where(r => w >= r.Width).Select(r => Math.Min(w, Beyond(h, r.Height)))), (below.Min(r => r.Width), CityBelow));
            forms.Add(new(ClockShape.Dial, Under: true));
            grow.Add(GrowForm.Of(1, new FormNeed(0, side, side + ClockFace.DialGap + FamilyType.Body.LineHeight, FamilyType.Body.FontSize), side));
        }

        var grown = FormGrowth.Fit(grow, width, height, inset);
        if (grown.Size < DialLeast - LayoutMath.Tolerance)
        {
            return null;
        }

        var form = forms[grown.Index];
        if (!form.Under)
        {
            // The room a card far from square leaves says the time in figures, taking nothing from the dial.
            var (across, down) = DialRoom(grown.Size, FormGrowth.Within(width, inset), FormGrowth.Within(height, inset), ClockShape.DialRow);
            var (under, below) = DialRoom(grown.Size, FormGrowth.Within(width, inset), FormGrowth.Within(height, inset), ClockShape.DialStack);
            form = across >= FiguresLeast && down >= FiguresLeast / 2 ? form with { Shape = ClockShape.DialRow }
                : under >= FiguresLeast && below >= FiguresLeast / 2 ? form with { Shape = ClockShape.DialStack } : form;
        }

        return (form, grown.Size);

        void Room(ClockShape shape, Func<double, double, double> size, (double Width, double Height) opens)
        {
            forms.Add(new(shape, Under: true));
            grow.Add(new GrowForm(1, size) { Opens = opens, Least = DialLeast });
        }

        static double Largest(IEnumerable<double> sides) => sides.DefaultIfEmpty(0).Max();

        // What figures that need a room leave a dial of a length; those of a dial over its own size grow with it.
        static double Beyond(double length, double room)
        {
            var dial = Math.Max(0, (length - room) / (1 + DialGap));
            return dial <= ClockFace.DialSide ? dial : length / (1 + DialGap + (room / ClockFace.DialSide));
        }
    }

    /// <summary>The least rooms figures with their line under or after them are legible in.</summary>
    private static List<(double Width, double Height)> Rooms(ClockFigure of)
    {
        var figure = Plain(of);
        return [.. Of(figure).Where(f => f.Under).Select(f => Time(figure, f)).Select(n => (n.Width * ScaleFloor.Text / n.Text, n.Height * ScaleFloor.Text / n.Text))];
    }

    /// <summary>[S-20765] The room a dial <paramref name="side"/> wide leaves its figures in a content room, beside it or below.</summary>
    public static (double Width, double Height) DialRoom(double side, double width, double height, ClockShape shape)
        => shape == ClockShape.DialRow ? (Math.Max(0, width - (side * (1 + DialGap))), height) : (width, Math.Max(0, height - (side * (1 + DialGap))));

    /// <summary>
    /// The forms <paramref name="figure"/> can take, the least said first. A level says all the one before it does: the line first, then the AM or PM,
    /// then the seconds.
    /// </summary>
    public static IReadOnlyList<ClockForm> Of(ClockFigure figure)
    {
        var forms = new List<ClockForm>();
        foreach (var form in Levels(figure))
        {
            // Of two that draw the time as large the first is taken: the style's own look.
            var shapes = figure.Style == ClockStyle.Stacked ? new[] { ClockShape.Stack, ClockShape.Row } : [ClockShape.Row, ClockShape.Stack];
            forms.AddRange(shapes.Select(shape => form with { Shape = shape }));
            if (form.Under)
            {
                forms.AddRange(shapes.Select(shape => form with { Shape = shape, Large = true }));
            }

            if (form.Under || (form.Cards && form.Meridiem))
            {
                forms.Add(form with { Shape = ClockShape.Line });
            }
        }

        return forms;
    }

    private static List<ClockForm> Levels(ClockFigure figure)
    {
        var least = new ClockForm(ClockShape.Row);
        var levels = new List<ClockForm> { least };
        void Next(ClockForm form) => levels.Add(least = form);
        if (figure.Style == ClockStyle.Flip)
        {
            Next(least with { Cards = true });
        }

        if (figure.Line > 0)
        {
            Next(least with { Under = true });
        }

        if (figure.Style is ClockStyle.Analog or ClockStyle.Word)
        {
            return levels;
        }

        if (figure.Meridiem.Length > 0)
        {
            Next(least with { Meridiem = true });
        }

        if (figure.Seconds)
        {
            Next(least with { Seconds = true });
        }

        return levels;
    }

    /// <summary>[S-20767] What <paramref name="form"/> says as a level, how large it draws the figures, and the room its last part joins in.</summary>
    private static GrowForm Grow(ClockFigure figure, ClockForm form)
    {
        var need = Need(figure, form);
        var one = !form.Stacked;
        var (across, down) = form.Seconds ? (one ? SecondsAcross : 0, one ? 0 : SecondsDown)
            : form.Meridiem && !one && !form.Under ? (double.PositiveInfinity, 0) : form.Cards && form.Shape == ClockShape.Line ? (CardsAcross, 0) : (0.0, 0.0);
        return GrowForm.Of(need.Detail, need, ClockFace.Step.FontSize, across, down);
    }

    /// <summary>What <paramref name="form"/> needs at the time's own step (68).</summary>
    public static FormNeed Need(ClockFigure figure, ClockForm form)
        => Time(figure, form) with { Detail = (form.Cards ? 1 : 0) + (form.Seconds ? 1 : 0) + (form.Meridiem ? 1 : 0) + (form.Under ? 1 : 0) };

    /// <summary>What a strip's flap cards leave of <paramref name="width"/> for the line after them.</summary>
    public static double LineRoom(ClockFigure figure, ClockForm form, double width) => width - Time(figure, form with { Under = false }).Width - Beside;

    private static FormNeed Time(ClockFigure figure, ClockForm form)
    {
        var step = ClockFace.Step;
        var strip = form.Shape == ClockShape.Line;
        var unit = form.Cards && strip ? LineStep(cards: true) : FamilyType.Unit(step);
        var under = form.UnderStep;
        var said = figure.Line * under.FontSize / FamilyType.Under(step).FontSize;
        var city = figure.City * under.FontSize / FamilyType.Under(step).FontSize;
        var parts = form.Seconds ? 3 : 2;
        double width, height;
        if (form.Cards)
        {
            var beside = form.Meridiem ? FamilySpace.S2 + (HeroFit.Ems(figure.Meridiem) * unit.FontSize) : 0;
            width = (form.Stacked ? FlipRules.CardWidth(step, ClockFace.Figures) : FlipRules.RowWidth(step, parts, ClockFace.Figures)) + beside;
            height = form.Stacked ? (parts * step.LineHeight) + ((parts - 1) * FlipRules.Gap) : step.LineHeight;
            height += form.Under && !strip ? under.LineHeight - LineInk.Of(under).Under : 0;
        }
        else
        {
            var line = form.Stacked ? ClockFace.Solid(step) : step;
            var value = form.Stacked ? ClockFace.Figures : form.Seconds ? "88:88:88" : "88:88";
            width = ReadoutRules.Width(step, new ReadoutText(value, form.Meridiem ? " " + figure.Meridiem : string.Empty, OneReadout: true)) * figure.Drawn;
            height = ((form.Stacked ? parts : 1) * line.LineHeight) - LineInk.Of(line).Over;
            height += form.Under && !strip ? under.LineHeight - LineInk.Of(under).Under : -LineInk.Of(line).Under;
        }

        width = form.Shape switch
        {
            ClockShape.Line when form.Under => width + Beside + ((form.Cards ? city : said) * LineStep(form.Cards).FontSize / under.FontSize),
            ClockShape.Stack when form.Under => Math.Max(width, Math.Min(city, UnderMost)),
            _ => width,
        };

        var text = Math.Min(form.Meridiem ? unit.FontSize : step.FontSize, form.Under ? strip ? LineStep(form.Cards).FontSize : under.FontSize : step.FontSize);
        return new FormNeed(0, width, height, text) { Reads = step.FontSize };
    }
}
