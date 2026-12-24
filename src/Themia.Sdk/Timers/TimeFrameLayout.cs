using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Timers;

/// <summary>
/// [S-21510] The one frame of the alarm, the countdown, the stopwatch, the pomodoro and the focus session: what stands where for a card
/// of any size. From 200 by 130 a panel under the lists' title bar (the figure, two facts beside or under it, the strip that shows the
/// whole span, rows of what comes after); smaller, a tile, a row, a line, the figure alone. Every size is a step of
/// <see cref="TimeSteps"/>, nothing is scaled, and what is left over stays empty at the foot. The five kinds fill it
/// (<see cref="TimeShown"/>) and lay nothing out themselves. Pure.
/// </summary>
public static class TimeFrameLayout
{
    /// <summary>The card a panel begins at.</summary>
    public const double PanelWidth = 200, PanelHeight = 130;

    /// <summary>The width a row has its buttons from.</summary>
    public const double ButtonsFrom = 260;

    /// <summary>A card from this wide with rows stands them in a column of their own; from <see cref="TimeSteps.HeroAlone"/> the first column is the wider one.</summary>
    public const double ColumnsFrom = 560;

    /// <summary>The first column, and in the widest cards.</summary>
    private const double Column = 264, WideColumn = 376;

    /// <summary>A column narrower than this (a card under 260) says less in a line.</summary>
    public const double NarrowColumn = ButtonsFrom - (2 * FamilySpace.Inset);

    /// <summary>The card a figure may take its longer form from.</summary>
    public const double LongFrom = TimeSteps.HeroWidth;

    /// <summary>A row of facts and the heading over them, at 100 % text.</summary>
    public const double RowHeight = 30, Heading = 20;

    /// <summary>
    /// [S-21513] How many of a title bar's <paramref name="count"/> glyph buttons stand on a card <paramref name="width"/> wide between its
    /// insets, beside a title that needs <paramref name="title"/>: all of them, else the first alone (the title is cut then, down to
    /// <see cref="TitleLeast"/>), else none.
    /// </summary>
    public static int BarButtons(double width, double title, int count)
    {
        static double With(int buttons, double name) => name + GlyphsWide(buttons);
        return count == 0 || With(count, title) <= width ? count : With(1, Math.Min(title, TitleLeast)) <= width ? 1 : 0;
    }

    /// <summary>
    /// The room <see cref="BarButtons"/> and <see cref="BarAside"/> share out on a card <paramref name="card"/> wide: between the bar's insets, less a
    /// chevron. <see cref="GlyphsWide"/> counts the last button's padding past the inset; where the bar runs edge to edge
    /// (<paramref name="apart"/>) nothing stands past the card, so that padding is the bar's own ([S-22487]).
    /// </summary>
    public static double BarRoom(double card, bool apart, bool chevron)
        => card - (2 * HeadLayout.SideInset(apart)) - (chevron ? FamilyShape.LineButton : apart ? HeadLayout.ButtonOverhang : 0);

    /// <summary>What <paramref name="buttons"/> glyph buttons take of a title bar's line, the gap before them with them.</summary>
    public static double GlyphsWide(int buttons) => buttons == 0 ? 0 : HeadLayout.PartGap + (buttons * FamilyShape.LineButton) - HeadLayout.ButtonOverhang;

    /// <summary>
    /// [S-21515] Whether the aside stands after the title: only where the whole title, it and the <paramref name="trail"/> (the bar's buttons with
    /// the gap before them) all fit. So it is the first to go, and no button comes or goes with a state's word.
    /// </summary>
    public static bool BarAside(double width, double title, double aside, double trail) => aside > 0 && title + aside + trail <= width;

    /// <summary>The least of a title that is worth the room a button could have.</summary>
    public const double TitleLeast = 40;

    /// <summary>A switch's box.</summary>
    public const double SwitchWidth = ControlsRules.SwitchWidth, SwitchHeight = 20;

    /// <summary>What a word button keeps either side of its word, in a line of 22 and at 28 high.</summary>
    private const double SmallPadding = FamilySpace.S2, Padding = FamilyShape.ButtonPadding;

    private const double Inset = FamilySpace.Inset;

    /// <summary>The height a tile's figure stands in.</summary>
    private const double TileBand = 36;

    /// <summary>The facts' most width beside the figure, and their one line's height.</summary>
    private const double FactsMost = 240, FactLine = 20;

    /// <summary>[S-21510] The room the title bar leaves the body before it stands: a card of 200 by 130 has it, a smaller one is a tile or a row without.</summary>
    public static HeadItem Body { get; } = new(PanelWidth, PanelHeight - HeadLayout.NaturalBand, Own: true);

    /// <summary>The card laid out, <paramref name="width"/> by <paramref name="height"/> the body's (the card's less a standing title bar).</summary>
    public static TimePlan Lay(TimeShown shown, double width, double height, TimeMeasures m)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(m);
        (width, height) = (Math.Floor(width), Math.Floor(height));
        var card = height + (m.Barred ? m.Band : 0);

        // Larger text makes a card read as a smaller one, as the controls' cards do (CardForms).
        double G(double length) => m.Of(length);
        return width < 40 ? Alone(TimeForm.Dot, shown.Tiny, shown, width, height, m)
            : shown.Says is { } says && (m.Barred || (width >= G(100) && height >= G(30))) ? Sentence(shown, says, width, height, card, m)
            : m.Barred || (width >= PanelWidth && card >= PanelHeight) ? Panel(shown, width, height, card, m)
            : height < G(40) && width < G(80) ? Short(shown, width, height, m)
            : height < G(30) || (height < G(40) && width < G(100)) ? Line(shown, width, height, m)
            : width < G(100) ? Mini(shown, width, height, m)
            : height < G(50) ? Thin(shown, width, height, m) ?? (height < G(40) ? Line(shown, width, height, m) : Mini(shown, width, height, m))
            : height < G(90) ? Row(shown, width, height, m) ?? Mini(shown, width, height, m)
            : Tile(shown, width, height, m);
    }

    // ---- the smallest forms -----------------------------------------------------------------------------

    private static ColourRole FigureRole(TimeShown shown, TimeWord word) => word.Role ?? (shown.Dim ? ColourRole.TextSecondary : ColourRole.TextPrimary);

    /// <summary>One word or glyph in the middle; in the least card a word too wide goes under the smallest step, the one place a text does.</summary>
    private static TimePlan Alone(TimeForm form, TimeWord word, TimeShown shown, double width, double height, TimeMeasures m)
    {
        var role = FigureRole(shown, word);
        if (word.Glyph)
        {
            var side = FamilyShape.Icon;
            var glyph = new TimeText(word.Text, side, false, role, new GraphBox(Math.Round((width - side) / 2), Math.Round((height - side) / 2), side, side), TimeAlign.Middle, TimePart.Glyph) { Glyph = true };
            return new TimePlan(form) { Texts = [glyph] };
        }

        var size = FamilyType.CaptionSize;
        while (size > ScaleFloor.Text && m.Wide(word.Text, size, true) > width - 2)
        {
            size--;
        }

        var line = Math.Min(m.Line(FamilyType.CaptionSize), height);
        return new TimePlan(form) { Texts = [new TimeText(word.Text, size, true, role, new GraphBox(0, Math.Round((height - line) / 2), width, line), TimeAlign.Middle, TimePart.Figure)] };
    }

    private static TimePlan Short(TimeShown shown, double width, double height, TimeMeasures m)
        => Alone(TimeForm.Short, m.Wide(shown.Short.Text, FamilyType.CaptionSize, true) <= width - (2 * FamilySpace.LeastInset) ? shown.Short : shown.Tiny, shown, width, height, m);

    private static TimePlan Line(TimeShown shown, double width, double height, TimeMeasures m)
    {
        const double Side = 5;
        var side = m.Edgeless ? 0 : Side;
        var (subject, figure) = (shown.Line.Subject, shown.Line.Figure);
        var line = Math.Min(m.Line(FamilyType.CaptionSize), height);
        var y = Math.Round((height - line) / 2);
        var wide = m.Wide(figure.Text, FamilyType.CaptionSize, true);
        var room = width - (2 * side) - wide - FamilySpace.S1;

        // The finer figure of the short card where the whole name still stands beside it.
        var finer = m.Wide(shown.Short.Text, FamilyType.CaptionSize, true);
        if (!shown.Short.Glyph && !figure.Glyph && finer > wide && m.Wide(subject.Text, FamilyType.CaptionSize, false) + FamilySpace.S2 + finer <= width - (2 * side))
        {
            (figure, room, wide) = (shown.Short, room + wide - finer, finer);
        }

        // Then the longer word a card over a figure says, where it stands whole: a longer line never says less than a small card.
        if ((shown.Short.Glyph || finer <= wide) && shown.Mini.Subject is { Glyph: false, Text.Length: > 0 } longer && longer.Text != subject.Text
            && m.Wide(longer.Text, FamilyType.CaptionSize, false) is var need && need > m.Wide(subject.Text, FamilyType.CaptionSize, false) && need <= room - FamilySpace.S1)
        {
            subject = longer;
        }

        if (room < Least(subject.Text, FamilyType.CaptionSize, m))
        {
            return Short(shown, width, height, m);
        }

        return new TimePlan(TimeForm.Line)
        {
            Texts =
            [
                new TimeText(subject.Text, FamilyType.CaptionSize, false, subject.Role ?? ColourRole.TextSecondary, new GraphBox(side, y, room, line), TimeAlign.Start, TimePart.Name) { Cuts = true },
                new TimeText(figure.Text, FamilyType.CaptionSize, true, FigureRole(shown, figure), new GraphBox(width - side - wide, y, wide, line), TimeAlign.End, TimePart.Figure),
            ],
        };
    }

    /// <summary>
    /// The name a room gets: the form's own, else the longest of the kind's shorter wordings that stands whole. A name with none is the
    /// user's own, the one text that is cut.
    /// </summary>
    private static string Called(string name, TimeShown shown, double room, TimeMeasures m, double size = FamilyType.BodySize)
        => shown.ShortName is not { } brief ? name : Array.Find([name, brief, shown.Mini.Subject.Text, shown.Line.Subject.Text], w => w.Length > 0 && m.Wide(w, size, false) <= room) ?? name;

    /// <summary>The least of a name worth its place: five letters of it, a shorter one whole.</summary>
    private static double Least(string name, double size, TimeMeasures m)
        => name.Length <= 5 ? m.Wide(name, size, false) : Math.Min(m.Wide(name, size, false), m.Wide(name[..5] + "\u2026", size, false));

    private static TimePlan Mini(TimeShown shown, double width, double height, TimeMeasures m)
    {
        var (subject, figure) = (shown.Mini.Subject, shown.Mini.Figure);
        var (over, under) = (m.Line(FamilyType.CaptionSize), m.Line(FamilyType.BodySize));
        if (over + under > height)
        {
            return Line(shown, width, height, m);
        }

        // A stub of the name, or a figure that is cut, says less than the short card's figure alone; the line's shorter word goes before a cut one.
        const double Side = FamilySpace.S1;
        double Room(TimeWord word) => width - (2 * Side) - m.Wide(word.Text, FamilyType.CaptionSize, false);
        if (Room(subject) < 0 && shown.Line.Subject is { Glyph: false, Text.Length: > 0 } brief && Room(brief) >= 0)
        {
            subject = brief;
        }

        if (Least(subject.Text, FamilyType.CaptionSize, m) > width - (2 * Side) || m.Wide(figure.Text, FamilyType.CaptionSize, true) > width - (2 * FamilySpace.LeastInset))
        {
            return Short(shown, width, height, m);
        }

        var top = Math.Round((height - over - under) / 2);
        var size = m.Wide(figure.Text, FamilyType.BodySize, true) <= width - (2 * Side) ? FamilyType.BodySize : FamilyType.CaptionSize;
        return new TimePlan(TimeForm.Mini)
        {
            Texts =
            [
                new TimeText(subject.Text, FamilyType.CaptionSize, false, subject.Role ?? ColourRole.TextSecondary, new GraphBox(Side, top, width - (2 * Side), over), TimeAlign.Middle, TimePart.Name) { Cuts = true },
                new TimeText(figure.Text, size, true, FigureRole(shown, figure), new GraphBox(0, top + over, width, under), TimeAlign.Middle, TimePart.Figure),
            ],
        };
    }

    // ---- the rows ---------------------------------------------------------------------------------------

    private static IReadOnlyList<TimeRun> Widest(TimeShown shown, string figure, bool own) => TimeFigure.Runs(FigureTemplate.Of(own && shown.Widest is { Length: > 0 } widest ? widest : figure));

    private static ColourRole Role(TimeShown shown) => shown.Dim ? ColourRole.TextSecondary : ColourRole.TextPrimary;

    /// <summary>The first wording that fits whole in <paramref name="room"/>, else none.</summary>
    private static string? Says(IReadOnlyList<string> wordings, double room, TimeMeasures m, double glyph = 0)
        => wordings.FirstOrDefault(w => w.Length > 0 && m.Wide(w, FamilyType.CaptionSize, false) + glyph <= room);

    /// <summary>The context's line at <paramref name="x"/>, its caution glyph before it.</summary>
    private static IEnumerable<TimeText> Context(TimeShown shown, IReadOnlyList<string> wordings, double x, double y, double room, TimeMeasures m)
    {
        var glyph = shown.ContextWarning is null ? 0 : FamilyShape.Icon + FamilySpace.S1;
        if (Says(wordings, room, m, glyph) is not { } words)
        {
            yield break;
        }

        var line = m.Line(FamilyType.CaptionSize);
        if (shown.ContextWarning is { } warning)
        {
            yield return Warning(warning, x, y, line);
        }

        yield return new TimeText(words, FamilyType.CaptionSize, false, ColourRole.TextSecondary, new GraphBox(x + glyph, y, m.Wide(words, FamilyType.CaptionSize, false), line), TimeAlign.Start, TimePart.Context);
    }

    private static TimeText Warning(string glyph, double x, double y, double line)
        => new(glyph, FamilyShape.Icon, false, ColourRole.Caution, new GraphBox(x, y + Math.Round((line - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon), TimeAlign.Middle, TimePart.Glyph) { Glyph = true };

    /// <summary>The running line at the foot (<see cref="RunningLine"/>): one share as it is, several segments in its box.</summary>
    private static TimePlan Footed(TimePlan plan, TimeShown shown, double width, double height, TimeMeasures m)
    {
        var box = RunningLine.Box(width, height, m.Edgeless);

        // It belongs to what stands over it: bare room is under it, never between them. A card too low to hold the two apart has none.
        var over = plan.Texts.Select(t => t.Box).Concat(plan.Buttons.Select(b => b.Box)).Append(plan.Figure).Max(b => b.Y + b.Height);
        if (over + RunningLine.Height > box.Y)
        {
            return plan;
        }

        box = box with { Y = Math.Min(box.Y, over + Inset) };
        return shown.Foot switch
        {
            [] => plan,
            [var one] => plan with { Running = box, Share = one.Tone == TimeTone.Ahead ? 0 : Math.Clamp(one.Filled, 0, 1) },
            _ => plan with { Bars = [.. plan.Bars, .. TimeStripLayout.Bars(shown.Foot, box.X, box.Y, box.Width, box.Height, TimeStripLayout.FootGap, TimePart.Foot)] },
        };
    }

    /// <summary>What stands before the figure of a row, beside the buttons it has.</summary>
    private readonly record struct Lead(List<Sized> Buttons, double Size, double End, double Name, string Called, bool Whole, List<TimeText> Context)
    {
        /// <summary>The words beside the name: the larger figure never costs them their longer wording.</summary>
        public string? Says => Context.Count > 0 ? Context[^1].Text : null;

        /// <summary>It says what the same row says with no buttons in it: a button never costs the name a letter nor takes the words beside it.</summary>
        public bool Keeps(Lead bare) => Called == bare.Called && (Whole || !bare.Whole) && (Context.Count > 0 || bare.Context.Count == 0);
    }

    /// <summary>[S-21549] Every phase of the card in its widest words, what a look has to keep; a kind without phases has itself.</summary>
    private static List<TimeShown> Held(TimeShown shown) => shown.Phases?.Invoke() is { Count: > 0 } phases ? [.. phases.Select(p => p with { Phases = shown.Phases })] : [shown];

    /// <summary>The widest a fact gets in any phase; 0: no phase like this one has facts.</summary>
    private static double FactsWide(IEnumerable<TimeShown> held, bool longer, TimeMeasures m)
        => held.SelectMany(h => h.Facts).Select(f => FactWidth(longer ? f with { Value = f.LongValue ?? f.Value } : f, m)).DefaultIfEmpty(0).Max();

    /// <summary>Whether the strip of every phase stands whole in a room.</summary>
    private static bool StripStands(List<TimeShown> held, TimeRoom at, TimeMeasures m)
        => held.TrueForAll(h => h.Strip?.Invoke(at) is not { } strip || TimeStripLayout.Stands(strip, at.Width, m));

    /// <summary>One line: the name, what it means, the figure and the buttons at the end; null where the name has no room.</summary>
    private static TimePlan? Thin(TimeShown shown, double width, double height, TimeMeasures m)
    {
        var y = Math.Round((height - m.Line(FamilyType.BodySize)) / 2);
        return Leading(shown, width, line: true, m) is { } lead ? Rowed(TimeForm.Thin, shown, lead, y, Drop(FamilyType.BodySize, FamilyType.CaptionSize, m), width, height, m) : null;
    }

    /// <summary>Two lines, the figure and the buttons at the end; null where the name has no room.</summary>
    private static TimePlan? Row(TimeShown shown, double width, double height, TimeMeasures m)
    {
        if (Leading(shown, width, line: false, m) is not { } lead)
        {
            return null;
        }

        var first = m.Line(FamilyType.BodySize);
        var top = Math.Round((height - first - (lead.Context.Count > 0 ? m.Line(FamilyType.CaptionSize) : 0)) / 2);
        return Rowed(TimeForm.Row, shown, lead, top, first, width, height, m);
    }

    /// <summary>The row's parts: the buttons from <see cref="ButtonsFrom"/> on in the widest look, then the larger figure, that leave it all it says without them.</summary>
    private static Lead? Leading(TimeShown shown, double width, bool line, TimeMeasures m)
    {
        var phased = shown.Phases is not null;
        var held = Held(shown).Select(h => Stands(h, phased, width, line, m)).ToList();
        var own = Stands(shown, phased, width, line, m);
        if (own.Bare is null || own.Looks.Count == 0)
        {
            return own.Bare;
        }

        // The first look that keeps the words of every phase that has a name there: a break has its buttons where a focus has them.
        for (var i = 0; i < own.Looks.Count; i++)
        {
            if (own.Looks[i].Lead is { } look && held.TrueForAll(h => h.Bare is null || i >= h.Looks.Count || h.Looks[i].Keeps))
            {
                return look;
            }
        }

        // What must be answered stands wherever its name still does.
        return shown.Answers.Count == 0 ? own.Bare : own.Looks.Where(l => l.Lead is { Size: <= FamilyType.BodySize }).Select(l => l.Lead).FirstOrDefault() ?? own.Bare;
    }

    /// <summary>
    /// A row with no buttons, and the same in every look, the best first, each with whether it keeps what the bare one says. In a card with
    /// <paramref name="phased">phases</paramref> that is the name in full and a word of the phase, at any width: else a wider row lost its buttons again.
    /// </summary>
    private static (Lead? Bare, List<(Lead? Lead, bool Keeps)> Looks) Stands(TimeShown shown, bool phased, double width, bool line, TimeMeasures m)
    {
        var (called, wordings) = line ? (shown.LineName ?? shown.Name, shown.LineContext ?? shown.Context) : (shown.RowName ?? shown.Name, shown.RowContext ?? shown.Context);
        var side = m.Edgeless ? 0 : Inset;
        var figure = Widest(shown, shown.Figure, own: true);
        Lead? At(List<Sized> buttons, double size, bool bare = true)
        {
            var end = width - side - Wide(buttons) - (buttons.Count > 0 ? FamilySpace.S3 : 0);
            var room = end - m.Wide(figure, size) - (line ? FamilySpace.S2 : FamilySpace.S3) - side;
            var name = Called(called, shown, room, m);
            if (room < Least(name, FamilyType.BodySize, m))
            {
                return null;
            }

            // In one line the longer name waits until the words after the short one stand beside it too, in the same wording; a button never makes it wait in a card with phases.
            var lead = Named(name);
            return line && (bare || !phased) && shown.ShortName is { } brief && brief != name && Named(brief) is { Whole: true, Says: not null } shorter && shorter.Says != lead.Says ? shorter : lead;

            Lead Named(string words)
            {
                var wide = m.Wide(words, FamilyType.BodySize, false);
                var own = Math.Min(wide, room);
                var x = line ? side + own + FamilySpace.S2 : side;
                return new Lead(buttons, size, end, own, words, wide <= room, [.. Context(shown, wordings, x, 0, side + room - x, m)]);
            }
        }

        if (width < ButtonsFrom)
        {
            // No longer a wording than stands beside the buttons where they come in: a wider row never says less.
            if (shown.Actions.Count > 0 && shown.Answers.Count == 0
                && Leading(shown, ButtonsFrom, line, m) is { Buttons.Count: > 0, Context: [.., var said] })
            {
                wordings = [.. wordings.SkipWhile(w => w != said.Text)];
            }

            return (At([], FamilyType.BodySize), []);
        }

        if (At([], FamilyType.BodySize) is not { } bare)
        {
            return (null, []);
        }

        List<List<Sized>> sets = [.. Looks(shown, !line, m)];
        List<(Lead?, bool)> looks = [];
        foreach (var size in line ? [FamilyType.BodySize] : new[] { FamilyType.TitleSize, FamilyType.BodySize })
        {
            foreach (var set in sets)
            {
                var lead = At(set, size, bare: false);
                looks.Add((lead, lead is { } stood && (phased ? stood.Called == called && stood.Whole && (stood.Says is not null || wordings.Count == 0) : stood.Keeps(bare)) && (size <= FamilyType.BodySize || At(set, FamilyType.BodySize, bare: false) is not { } small || stood.Says == small.Says)));
            }
        }

        return (bare, looks);
    }

    /// <summary>A row's buttons, the widest look first: in words, the second answer as its glyph, then both in the small height.</summary>
    private static IEnumerable<List<Sized>> Looks(TimeShown shown, bool tall, TimeMeasures m)
    {
        foreach (var high in tall ? [true, false] : new[] { false })
        {
            yield return Buttons(shown, high, m);
            if (shown.Answers.Count > 1)
            {
                yield return [Word(shown.Answers[0], 0, true, high, m), .. shown.Answers.Skip(1).Select((_, i) => new Sized(i + 1, true, TimeButtonLook.Glyph, high ? FamilyShape.IconButton : FamilyShape.SmallButton, high ? FamilyShape.Button : FamilyShape.SmallButton))];
            }
        }
    }

    private static TimePlan Rowed(TimeForm form, TimeShown shown, Lead lead, double top, double under, double width, double height, TimeMeasures m)
    {
        var side = m.Edgeless ? 0 : Inset;
        var runs = TimeFigure.Runs(shown.Figure);
        var plan = new TimePlan(form)
        {
            Texts =
            [
                new TimeText(lead.Called, FamilyType.BodySize, false, ColourRole.TextPrimary, new GraphBox(side, top, lead.Name, m.Line(FamilyType.BodySize)), TimeAlign.Start, TimePart.Name) { Cuts = true },
                .. lead.Context.Select(t => t with { Box = t.Box with { Y = t.Box.Y + top + under } }),
            ],
            Buttons = [.. Stand(lead.Buttons, width - side - Wide(lead.Buttons), height / 2)],
        };
        return Footed(Figured(plan, runs, lead.Size, lead.End - m.Wide(runs, lead.Size), height / 2, m), shown, width, height, m);
    }

    /// <summary>The figure's digits centred on <paramref name="middle"/>, from <paramref name="x"/>.</summary>
    private static TimePlan Figured(TimePlan plan, IReadOnlyList<TimeRun> runs, double size, double x, double middle, TimeMeasures m)
    {
        var digits = TimeSteps.Height(size, m.TextScale);
        return plan with { Size = size, Runs = runs, Figure = new GraphBox(x, Math.Round(middle - (digits / 2)), m.Wide(runs, size), digits) };
    }

    /// <summary>How much lower a smaller step's line starts beside a larger one's on the same baseline.</summary>
    private static double Drop(double over, double under, TimeMeasures m) => Math.Round((m.Line(over) - m.Line(under)) * LineInk.FaceBaseline);

    // ---- the tile ---------------------------------------------------------------------------------------

    private static TimePlan Tile(TimeShown shown, double width, double height, TimeMeasures m)
    {
        const double FirstLine = FamilyShape.SmallButton, Band = TileBand;
        var side = m.Edgeless ? 0 : Inset;
        var across = width - (2 * side);
        var (body, small) = (m.Line(FamilyType.BodySize), m.Line(FamilyType.CaptionSize));
        var narrow = width < 160;
        var answers = shown.Answers.Count > 0;
        var toggle = !answers && narrow && shown.Actions is [{ On: not null }];

        // On the first line: every button (one in a narrow tile), a word as its glyph where it leaves the name no room. The answers
        // stand at the foot, the first over the whole width, the second its glyph on the first line; side by side where both fit.
        var beside = answers || toggle ? [] : Buttons(shown, tall: false, m).ToList();
        if (beside.Count > 1 && (narrow || Held(shown).Max(h => m.Wide(h.Name, FamilyType.BodySize, false)) + FamilySpace.S2 + Wide(beside) > across))
        {
            // The other buttons never cost the name a letter: they stand once its whole wording does beside them.
            beside = [beside[0]];
        }

        var called = shown.ShortName ?? shown.Name;
        if (beside.Exists(b => b.Look == TimeButtonLook.Word) && m.Wide(called, FamilyType.BodySize, false) + FamilySpace.S2 + Wide(beside) > across)
        {
            beside = [.. beside.Select(b => b with { Look = TimeButtonLook.Glyph, Width = FamilyShape.SmallButton })];
        }

        List<Sized> foot = [];
        if (answers)
        {
            foot = [.. shown.Answers.Select((a, i) => Word(a, i, true, tall: false, m))];
            if (foot.Count > 1 && Wide(foot) > across)
            {
                beside = [new Sized(1, true, TimeButtonLook.Glyph, FamilyShape.SmallButton)];
                foot = [foot[0] with { Width = across }];
            }
            else if (foot.Count == 1 && narrow)
            {
                foot = [foot[0] with { Width = across }];
            }
        }
        else if (toggle)
        {
            foot = [new Sized(0, false, TimeButtonLook.Switch, SwitchWidth, SwitchHeight)];
        }

        var last = foot.Count > 0 ? Math.Max(small, foot[0].Look == TimeButtonLook.Switch ? SwitchHeight : FamilyShape.SmallButton) : small;
        var first = foot.Count > 0 && beside.Count == 0 ? Math.Max(body, SwitchHeight) : Math.Max(body, FirstLine);
        var free = height - Inset - first - last - (shown.Foot.Count > 0 && !answers ? FamilySpace.S2 + RunningLine.Height : foot.Count > 0 ? FamilySpace.LeastInset : 0);
        var band = Math.Max(TimeSteps.Height(FamilyType.BodySize, m.TextScale), Math.Min(Band, free));
        var gap = foot.Count > 0 ? Math.Clamp(free - band, 0, FamilySpace.LeastInset) : 0;
        var y = Inset + first + band + gap;

        // What it says of the moment stands over the answers once the card is high enough for both.
        var over = answers && free - band >= small + gap;
        // The answers stand apart from those words by half of what the card has left, never at the foot's cost.
        y += over ? small + Math.Clamp(Math.Floor((free - band - gap - small) / 2), 0, FamilySpace.S2) : 0;

        var room = across - (beside.Count > 0 ? Wide(beside) + FamilySpace.S2 : 0);
        var name = Called(shown.Name, shown, room, m);
        var lettered = FamilyType.BodySize;
        if (shown.ShortName is not null && m.Wide(name, FamilyType.BodySize, false) > room)
        {
            // Beside the button no wording stands whole: the small step's does, before one is cut.
            lettered = FamilyType.CaptionSize;
            name = Called(shown.Name, shown, room, m, lettered);
        }

        var widest = Widest(shown, shown.Figure, own: true);
        var size = TimeSteps.Tile.FirstOrDefault(s => m.Wide(widest, s) <= across && TimeSteps.Height(s, m.TextScale) <= band, FamilyType.BodySize);
        var runs = TimeFigure.Runs(shown.Figure);
        var texts = new List<TimeText>
        {
            new(name, lettered, false, ColourRole.TextPrimary, new GraphBox(side, Inset + Math.Round((first - m.Line(lettered)) / 2), Math.Min(room, m.Wide(name, lettered, false)), m.Line(lettered)), TimeAlign.Start, TimePart.Name) { Cuts = true },
        };
        var beforeSwitch = across - (toggle ? SwitchWidth + FamilySpace.S2 : 0);
        if (over)
        {
            texts.AddRange(Context(shown, shown.Context, side, Inset + first + band, across, m));
        }
        else if (!answers && y + last <= height)
        {
            texts.AddRange(Context(shown, shown.Context, side, y + Math.Round((last - small) / 2), beforeSwitch, m));
        }

        var plan = new TimePlan(TimeForm.Tile)
        {
            Texts = texts,
            Buttons =
            [
                .. Stand(beside, width - side - Wide(beside), Inset + (first / 2)),
                .. Stand(foot, toggle ? width - side - SwitchWidth : side, y + (last / 2)),
            ],
        };
        if (Broad(shown, texts[0], plan.Buttons.Take(beside.Count), foot, over, size, first, width, height, m) is { } broad)
        {
            return broad;
        }

        if (answers && !over && Row(shown, width, height, m) is { Buttons.Count: > 0 } row)
        {
            // Too low for both under each other, wide enough for both side by side.
            return row;
        }

        var figured = Figured(plan, runs, size, side, Inset + first + (band / 2), m);
        return answers ? figured : Striped(figured, shown, y + last, width, height, m) ?? Footed(figured, shown, width, height, m);
    }

    /// <summary>
    /// [S-21519] A tile as wide as a panel leaves no half of itself empty: beside the figure stands what the panel of that width says first, the
    /// facts with the strip under them or after them, else the strip beside the tile's own words, each whole or not there. It says nothing that
    /// panel would not. Null: it is narrower, or nothing fits there.
    /// </summary>
    private static TimePlan? Broad(TimeShown shown, TimeText name, IEnumerable<TimeButton> beside, List<Sized> foot, bool over, double size, double first, double width, double height, TimeMeasures m)
    {
        if (width < PanelWidth)
        {
            return null;
        }

        // The panel the card grows into, with its title bar and with it hidden.
        TimePlan[] panels =
        [
            Panel(shown, width, PanelHeight - HeadLayout.NaturalBand, PanelHeight, m with { Barred = true, Band = HeadLayout.NaturalBand }),
            Panel(shown, width, PanelHeight, PanelHeight, m with { Barred = false, Band = 0 }),
        ];
        var held = Held(shown);
        var side = m.Edgeless ? 0 : Inset;
        var across = width - (2 * side);
        var top = Inset + first;
        var small = m.Line(FamilyType.CaptionSize);
        var need = m.Wide(Widest(shown, shown.Figure, own: true), size);
        var start = need + FamilySpace.S6;
        var band = Math.Max(TileBand, TimeSteps.Height(size, m.TextScale));
        var plan = new TimePlan(TimeForm.Tile) { Texts = [name], Buttons = [.. beside] };
        TimePlan Stood(TimePlan with, double high) => Figured(with, TimeFigure.Runs(shown.Figure), size, side, top + (high / 2), m);

        // The buttons that answer, under what stands beside the figure.
        TimePlan? Answered(TimePlan with, double high)
        {
            var last = Math.Max(small, FamilyShape.SmallButton);
            var free = height - top - high - last - (2 * FamilySpace.LeastInset);
            var y = top + high + FamilySpace.LeastInset + Math.Clamp(Math.Floor(free / 2), 0, FamilySpace.S2);
            return free < 0 ? null : Stood(with with { Buttons = [.. with.Buttons, .. Stand(foot, side, y + (last / 2))] }, high);
        }

        TimeStrip? Strip(double room) => foot.Count == 0 && room > 0 && panels.All(p => p.Stripped) && shown.Strip?.Invoke(new TimeRoom(room, width, PanelHeight, false)) is { } strip && StripStands(held, new TimeRoom(room, width, PanelHeight, false), m) ? strip : null;

        // In their shorter wording: the panel may have no room for the longer one beside its larger figure.
        var facts = shown.Facts;
        var line = Math.Max(FactLine, m.Line(FamilyType.BodySize));
        var tall = facts.Count * line;
        var high = Math.Max(band, tall);
        TimePlan? told = null;
        if (facts.Count > 0 && start + FactsWide(held, false, m) <= across && top + high <= height - FamilySpace.LeastInset && panels.All(p => p.Texts.Any(t => t.Part == TimePart.FactValue || (t.Part == TimePart.Context && Told(shown)))))
        {
            var wide = Math.Min(FactsMost, across - start);
            told = plan with { Texts = [name, .. Facts(facts, side + start, top + Math.Round((high - tall) / 2), wide, line, m)] };
            if (foot.Count > 0)
            {
                if (Answered(told, high) is { } answered)
                {
                    return answered;
                }

                told = null;
            }
            else if (Strip(across) is { } under && top + high + Inset + TimeStripLayout.Height(under, m.TextScale) <= height - FamilySpace.S1)
            {
                return Stood(Drawn(told, under, side, top + high + Inset, across, m), high);
            }
            else if (Strip(across - start - wide - FamilySpace.S6) is { } after)
            {
                var from = side + start + wide + FamilySpace.S6;
                return Stood(Drawn(told, after, from, top + Math.Round((high - TimeStripLayout.Height(after, m.TextScale)) / 2), width - side - from, m), high);
            }
        }

        if (foot.Count > 0)
        {
            // What it says of the moment stands beside the figure, as in the panel, where that costs it no word.
            var after = side + need + FamilySpace.S3;
            var words = Context(shown, shown.Context, after, top + Math.Round((band - small) / 2), width - side - after, m).ToList();
            return words.Count > 0 && (!over || words[^1].Text == shown.Context[0]) ? Answered(plan with { Texts = [name, .. words] }, band) : null;
        }

        var says = Context(shown, shown.Context, side, top + band, across, m).ToList();
        if ((told is null || held.TrueForAll(h => h.Facts.Count == 0 || Told(h))) && top + band + small <= height - FamilySpace.LeastInset)
        {
            var from = Math.Max(start, held.Select(h => Context(h, h.Context, 0, 0, across, m).Select(t => t.Box.X + t.Box.Width).DefaultIfEmpty(-FamilySpace.S6).Max()).Max() + FamilySpace.S6);
            if (Strip(across - from) is { } strip)
            {
                // Its labels stand on the line of the words, its segments right over them.
                return Stood(Drawn(plan with { Texts = [name, .. says] }, strip, side + from, top + band + small - TimeStripLayout.Height(strip, m.TextScale), across - from, m), band);
            }
        }

        return told is null ? null : Footed(Stood(told, high), shown, width, height, m);
    }

    /// <summary>The strip with its labels, or the sentence in its place, at a point.</summary>
    private static TimePlan Drawn(TimePlan plan, TimeStrip strip, double x, double y, double width, TimeMeasures m)
        => strip.Says is { } says
            ? plan with { Stripped = true, Texts = [.. plan.Texts, new TimeText(says, FamilyType.CaptionSize, false, ColourRole.TextSecondary, new GraphBox(x, y, m.Wide(says, FamilyType.CaptionSize, false), m.Line(FamilyType.CaptionSize)), TimeAlign.Start, TimePart.StripLabel)] }
            : plan with
            {
                Stripped = true,
                Texts = [.. plan.Texts, .. TimeStripLayout.Labels(strip, x, y + FamilyShape.Track + FamilySpace.S1, width, m)],
                Bars = [.. plan.Bars, .. TimeStripLayout.Bars(strip.Segments, x, y, width, FamilyShape.Track, TimeStripLayout.Gap, TimePart.Strip)],
            };

    /// <summary>
    /// A high tile draws the whole span as a panel does, in the place of the running line, and its last line under it: from the height at which
    /// a panel as high has them too, so none goes as the card widens. Null: it is lower, or the kind has none.
    /// </summary>
    private static TimePlan? Striped(TimePlan plan, TimeShown shown, double y, double width, double height, TimeMeasures m)
    {
        var side = m.Edgeless ? 0 : Inset;
        var across = width - (2 * side);
        var at = new TimeRoom(across, width, height, false);
        if (width < m.Of(150) || height < m.Of(Held(shown).TrueForAll(Told) ? 138 : 180) || shown.Strip?.Invoke(at) is not { } strip)
        {
            return null;
        }

        var room = height - FamilySpace.S2;
        var tall = TimeStripLayout.Height(strip, m.TextScale);
        y += Inset;
        if (y + tall > room + FamilySpace.S1 || (strip.Says is { } sentence && m.Wide(sentence, FamilyType.CaptionSize, false) > across))
        {
            return null;
        }

        List<TimeText> texts = [.. plan.Texts, .. strip.Says is { } says
            ? [new TimeText(says, FamilyType.CaptionSize, false, ColourRole.TextSecondary, new GraphBox(side, y, m.Wide(says, FamilyType.CaptionSize, false), tall), TimeAlign.Start, TimePart.StripLabel)]
            : TimeStripLayout.Labels(strip, side, y + FamilyShape.Track + FamilySpace.S1, across, m)];
        if (height >= m.Of(230) && shown.Tail?.Invoke(at) is { } ends)
        {
            texts.AddRange(Tail(ends, side, y + tall + Inset, across, room, m));
        }

        return plan with { Texts = texts, Bars = strip.Says is null ? [.. TimeStripLayout.Bars(strip.Segments, side, y, across, FamilyShape.Track, TimeStripLayout.Gap, TimePart.Strip)] : plan.Bars, Stripped = true };
    }

    /// <summary>Whether the longest of the context's wordings says every fact, so one line can stand for them all.</summary>
    private static bool Told(TimeShown shown)
        => shown.Context.Count > 0 && shown.Facts.All(f => shown.Context[0].Contains(f.Value, StringComparison.OrdinalIgnoreCase));

    // ---- a card that only says something -------------------------------------------------------------------

    /// <summary>
    /// The sentence whole, in as many lines as it needs, and the buttons the title bar does not hold: beside it in a row, under it where the
    /// card is higher. Where it has no room the buttons stand alone, and with none the smaller form's words.
    /// </summary>
    private static TimePlan Sentence(TimeShown shown, string says, double width, double height, double card, TimeMeasures m)
    {
        var side = m.Edgeless ? 0 : Inset;
        var across = width - (2 * side);
        var low = !m.Barred && height < m.Of(90);
        var form = !low ? (width >= PanelWidth && card >= PanelHeight ? TimeForm.Panel : TimeForm.Tile) : height < m.Of(50) ? TimeForm.Thin : TimeForm.Row;
        var buttons = m.Barred && shown.Name.Length > 0 ? [] : Buttons(shown, tall: height >= m.Of(50), m);
        var named = !m.Barred && shown.Name.Length > 0 && form != TimeForm.Thin;
        var size = named ? FamilyType.CaptionSize : FamilyType.BodySize;
        var (first, line) = (named ? m.Line(FamilyType.BodySize) : 0, m.Line(size));
        var wide = m.Wide(says, size, false);
        var tall = buttons.Count > 0 ? buttons.Max(b => b.Height) : 0;

        var room = low && buttons.Count > 0 ? across - Wide(buttons) - FamilySpace.S3 : across;
        var lines = Broken(says, size, room, m);
        var free = height - (low ? 2 * FamilySpace.LeastInset : Inset + FamilySpace.S2) - first - (low || buttons.Count == 0 ? 0 : Inset + tall);
        var fits = lines * line <= free;
        if (!fits && (buttons.Count == 0 || Wide(buttons) > across || tall > height))
        {
            return Mini(shown, width, height, m);
        }

        var block = first + (fits ? lines * line : 0);
        var top = low ? Math.Round((height - block) / 2) : Inset;
        List<TimeText> texts = [];
        if (named && (fits || !low))
        {
            var called = Called(shown.Name, shown, room, m);
            texts.Add(new TimeText(called, FamilyType.BodySize, false, ColourRole.TextPrimary, new GraphBox(side, top, Math.Min(room, m.Wide(called, FamilyType.BodySize, false)), first), TimeAlign.Start, TimePart.Name) { Cuts = true });
        }

        if (fits)
        {
            texts.Add(new TimeText(says, size, false, ColourRole.TextSecondary, new GraphBox(side, top + first, lines > 1 ? room : wide, lines * line), TimeAlign.Start, TimePart.Sentence) { Wraps = lines > 1 });
        }

        var middle = low ? height / 2 : Math.Min(top + block + (block > 0 ? Inset : 0) + (tall / 2), height - (tall / 2));
        return new TimePlan(form) { Texts = texts, Buttons = [.. Stand(buttons, low && texts.Count > 0 ? width - side - Wide(buttons) : side, middle)] };
    }

    /// <summary>How many lines <paramref name="says"/> breaks into at its spaces; one with a word wider than <paramref name="room"/> has none that hold it.</summary>
    private static double Broken(string says, double size, double room, TimeMeasures m)
    {
        var (lines, line) = (1, string.Empty);
        foreach (var word in says.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (m.Wide(word, size, false) > room)
            {
                return double.PositiveInfinity;
            }

            var longer = line.Length == 0 ? word : line + " " + word;
            if (m.Wide(longer, size, false) > room)
            {
                (lines, line) = (lines + 1, word);
            }
            else
            {
                line = longer;
            }
        }

        return lines;
    }

    // ---- the buttons ------------------------------------------------------------------------------------

    private readonly record struct Sized(int Index, bool Answer, TimeButtonLook Look, double Width, double Height = FamilyShape.SmallButton);

    /// <summary>The answers as words, else the buttons, in a row or a tile. <paramref name="tall"/>: words 28 high (a row of 60, the panel).</summary>
    private static List<Sized> Buttons(TimeShown shown, bool tall, TimeMeasures m)
        => shown.Answers.Count > 0
            ? [.. shown.Answers.Select((a, i) => Word(a, i, true, tall, m))]
            : [.. shown.Actions.Select((a, i) => a.On is not null ? new Sized(i, false, TimeButtonLook.Switch, SwitchWidth, SwitchHeight)
                // As wide as the widest word any phase has there ("Start", "End"): it stands where it stood when it is pressed.
                : a.Word is not null ? Word(a, i, false, tall, m) is var word && shown.Phases is null ? word : word with { Width = Held(shown).Select(h => i < h.Actions.Count && h.Actions[i].Word is not null ? Word(h.Actions[i], i, false, tall, m).Width : 0).Append(word.Width).Max() }
                : new Sized(i, false, TimeButtonLook.Glyph, FamilyShape.SmallButton))];

    private static Sized Word(TimeAction action, int index, bool answer, bool tall, TimeMeasures m, bool wordy = false)
    {
        var word = wordy && action.LongWord is { } longer ? longer : action.Word ?? action.Name;
        return new Sized(index, answer, wordy && action.LongWord is not null ? TimeButtonLook.LongWord : TimeButtonLook.Word, WordWidth(word, tall, m), tall ? FamilyShape.Button : FamilyShape.SmallButton);
    }

    /// <summary>[S-21513] A word button's width: its word, its padding and its stroke, either side.</summary>
    public static double WordWidth(string word, bool tall, TimeMeasures m)
    {
        ArgumentNullException.ThrowIfNull(m);
        return m.Wide(word, FamilyType.BodySize, false) + (2 * ((tall ? Padding : SmallPadding) + FamilyShape.Hairline));
    }

    private static double Gap(Sized button) => button.Look is TimeButtonLook.Word or TimeButtonLook.LongWord ? FamilySpace.S2 : FamilySpace.S1;

    private static double Wide(IReadOnlyList<Sized> buttons) => buttons.Sum(b => b.Width) + buttons.Skip(1).Sum(Gap);

    private static IEnumerable<TimeButton> Stand(IReadOnlyList<Sized> buttons, double x, double middle)
    {
        for (var i = 0; i < buttons.Count; i++)
        {
            var b = buttons[i];
            x += i > 0 ? Gap(b) : 0;
            yield return new TimeButton(b.Index, b.Answer, b.Look, new GraphBox(x, Math.Round(middle - (b.Height / 2)), b.Width, b.Height));
            x += b.Width;
        }
    }

    // ---- the panel --------------------------------------------------------------------------------------

    /// <summary>
    /// The panel that says most: what must be answered and the facts first, then a figure of 40 at best, then the strip and the rows, then
    /// the hero step, then two columns. So a larger card never loses its facts to a larger figure, nor its strip to the hero step.
    /// </summary>
    private static TimePlan Panel(TimeShown shown, double width, double height, double card, TimeMeasures m)
    {
        TimePlan? best = null;
        var held = Held(shown);

        // A table keeps every row a narrower card has: in one column with it the figure takes no larger step.
        var tabled = held.Exists(h => h.Rows?.Invoke(new TimeRoom(width, width, card, false)) is { Table: > 0 });
        foreach (var columns in width >= ColumnsFrom && shown.Rows is not null ? [true, false] : new[] { false })
        {
            foreach (var step in TimeSteps.Panel(width, card).Where(s => !tabled || columns || s <= FamilyType.BigCap))
            {
                if (Laid(shown, held, width, height, card, step, columns, m) is { } plan && (best is null || Weight(plan).CompareTo(Weight(best)) > 0))
                {
                    best = plan;
                }
            }
        }

        return best ?? Laid(shown, held, width, height, card, FamilyType.BodySize, false, m, force: true)!;
    }

    private static (int Said, double Size, int More, double Hero) Weight(TimePlan plan)
        => ((plan.Buttons.Any(b => b.Answer) ? 2 : 0) + (plan.Texts.Any(t => t.Part is TimePart.FactValue or TimePart.Context) ? 1 : 0),
            Math.Min(plan.Size, FamilyType.BigCap),
            (plan.Stripped ? 4 : 0) + (plan.Rows is not null ? 2 : 0) + (plan.Texts.Any(t => t.Part == TimePart.Tail) ? 1 : 0),
            plan.Size);

    private static TimePlan? Laid(TimeShown shown, List<TimeShown> held, double width, double height, double card, double step, bool columns, TimeMeasures m, bool force = false)
    {
        var side = m.Edgeless ? 0 : Inset;
        var hero = step > FamilyType.BigCap;
        var across = width - (2 * side);

        // With the title bar hidden the buttons stand at the end of the figure's own line (its column's), the facts between the two or under them.
        var own = m.Barred || shown.Answers.Count > 0 ? [] : Buttons(shown, tall: false, m);
        var figure = Widest(shown, shown.Figure, own: true);
        var need = m.Wide(figure, step);
        var buttoned = own.Count == 0 ? 0 : Wide(own) + FamilySpace.S3;
        var factsWide = shown.Facts.Count == 0 ? 0 : FactsWide(held, width >= LongFrom, m);

        // The first column is as wide as the figure with its facts beside it, where that leaves the rows a column that says all of theirs.
        var filled = need + FamilySpace.S6 + factsWide + buttoned;
        var column = !columns ? across : width >= TimeSteps.HeroAlone ? WideColumn : filled <= Math.Min(WideColumn, across - FamilySpace.S6 - NarrowColumn) ? Math.Max(Column, filled) : Math.Max(Column, Math.Min(need, WideColumn));
        var lane = column - buttoned;
        if (need > lane && !force)
        {
            return null;
        }

        IReadOnlyList<TimeFact> facts = width >= LongFrom ? [.. shown.Facts.Select(f => f with { Value = f.LongValue ?? f.Value })] : shown.Facts;
        var factLine = Math.Max(FactLine, m.Line(FamilyType.BodySize));
        var tall = facts.Count * factLine;
        var beside = facts.Count > 0 && column >= NarrowColumn && need + FamilySpace.S6 + factsWide <= lane;
        var under = facts.Count > 0 && !beside;
        var says = shown.Figure;

        // One unit more costs the facts their place beside the figure only where the card is high enough to hold them under it.
        if (shown.LongFigure is { } longer && width >= LongFrom && m.Wide(Widest(shown, longer, own: false), step) is var wanted && wanted <= lane
            && (facts.Count == 0 || (own.Count > 0 && !beside) || wanted + FamilySpace.S6 + factsWide <= lane || card >= TimeSteps.HeroHeight))
        {
            (says, need) = (longer, wanted);
            beside = beside && need + FamilySpace.S6 + factsWide <= lane;
            under = facts.Count > 0 && !beside;
        }

        var digits = TimeSteps.Height(step, m.TextScale);
        var top = hero ? FamilySpace.S4 + FamilySpace.S1 : Inset;
        var band = Math.Max(hero ? 48 : beside ? 40 : 28, Math.Max(digits, beside ? tall : 0));
        var room = height - FamilySpace.S2;
        var texts = new List<TimeText>();
        var bars = new List<TimeBar>();
        var buttons = new List<TimeButton>();
        var answers = Answers(shown, column, m);

        // The answers come before the facts: under a figure that leaves room for one of the two the facts go.
        if (under && answers.Count > 0 && top + band + Inset + tall + Inset + FamilyShape.Button > room + FamilySpace.S1)
        {
            (facts, under, band) = ([], false, Math.Max(hero ? 48 : 28, digits));
            var after = side + need + FamilySpace.S3;
            texts.AddRange(Context(shown, shown.Context, after, top + Math.Round((band - m.Line(FamilyType.CaptionSize)) / 2), side + column - after, m));
        }

        // A figure alone where even the facts have no room under it.
        if (under && top + band + Inset + tall > room)
        {
            if (step > FamilyType.TitleSize && !force)
            {
                return null;
            }

            (facts, under) = ([], false);
        }

        if (beside)
        {
            var wide = Math.Min(FactsMost, lane - need - FamilySpace.S6);
            texts.AddRange(Facts(facts, side + need + FamilySpace.S6, top + Math.Round((band - tall) / 2), wide, factLine, m));
        }
        else if (under)
        {
            texts.AddRange(Facts(facts, side, top + band + Inset, column, factLine, m));
        }

        var y = top + band + (under ? Inset + tall : 0);
        var at = new TimeRoom(column, width, card, columns);
        var stripped = false;
        var footed = false;
        (TimeStrip Strip, double X, double Width)? aside = null;
        var strips = shown.Strip?.Invoke(at);

        // The strip stands 12 under what is over it, 8 where the card ends before.
        var tallest = strips is null ? 0 : TimeStripLayout.Height(strips, m.TextScale);
        var gap = y + Inset + tallest <= room + FamilySpace.S1 ? Inset : FamilySpace.S2;

        // Too low for the strip under the facts: it stands after the figure, over them ([S-21519]).
        if (under && answers.Count == 0 && strips is { } third && y + gap + TimeStripLayout.Height(third, m.TextScale) > room + FamilySpace.S1
            && lane - need - FamilySpace.S6 is > 0 and var right && shown.Strip?.Invoke(at with { Width = right }) is { } trailing && StripStands(held, at with { Width = right }, m))
        {
            aside = (trailing, side + need + FamilySpace.S6, right);
            stripped = true;
        }

        // One line that says every fact leaves the strip its room sooner than the facts do.
        else if (under && answers.Count == 0 && strips is { } sooner && y + gap + TimeStripLayout.Height(sooner, m.TextScale) > room + FamilySpace.S1
            && held.TrueForAll(h => h.Facts.Count == 0 || (Told(h) && m.Wide(h.Context[0], FamilyType.CaptionSize, false) <= column))
            && top + band + Inset + m.Line(FamilyType.CaptionSize) is var foot && foot + Inset + TimeStripLayout.Height(sooner, m.TextScale) <= room + FamilySpace.S1)
        {
            texts.Clear();
            texts.AddRange(Context(shown, shown.Context, side, top + band + Inset, column, m));
            y = foot;
        }

        // The running line that stands in for the strip keeps clear of the facts; one that leaves it no room goes.
        else if (under && answers.Count == 0 && shown.Foot.Count > 0 && strips is { } later && y + gap + TimeStripLayout.Height(later, m.TextScale) > room + FamilySpace.S1)
        {
            var clear = RunningLine.Box(width, height, m.Edgeless).Y - FamilySpace.S2;
            var whole = (int)Math.Clamp(Math.Floor((clear - top - band - Inset) / factLine), 0, facts.Count);
            var one = top + band + Inset;
            var line = m.Line(FamilyType.CaptionSize);
            texts.Clear();
            if (whole < facts.Count && one + line <= clear && Context(shown, shown.Context, side, one, column, m).ToList() is { Count: > 0 } words)
            {
                // Not every fact has a line: one line says them all, as a tile's does.
                texts.AddRange(words);
                y = one + line;
            }
            else
            {
                texts.AddRange(Facts([.. facts.Take(whole)], side, one, column, factLine, m));
                y = top + band + (whole > 0 ? Inset + (whole * factLine) : 0);
            }
        }

        if (answers.Count > 0)
        {
            if (y + Inset + FamilyShape.Button <= room + FamilySpace.S1)
            {
                buttons.AddRange(Stand(answers, side, y + Inset + (FamilyShape.Button / 2)));
                y += Inset + FamilyShape.Button;
                stripped = true;
            }
        }
        else if (aside is not null)
        {
            // It stands already.
        }
        else if (strips is { } strip)
        {
            var needs = TimeStripLayout.Height(strip, m.TextScale);
            if (y + gap + needs <= room + FamilySpace.S1)
            {
                y += gap;
                if (strip.Says is { } sentence)
                {
                    var wide = m.Wide(sentence, FamilyType.CaptionSize, false);
                    if (wide <= column)
                    {
                        texts.Add(new TimeText(sentence, FamilyType.CaptionSize, false, ColourRole.TextSecondary, new GraphBox(side, y, wide, needs), TimeAlign.Start, TimePart.StripLabel));
                    }
                }
                else
                {
                    bars.AddRange(TimeStripLayout.Bars(strip.Segments, side, y, column, FamilyShape.Track, TimeStripLayout.Gap, TimePart.Strip));
                    texts.AddRange(TimeStripLayout.Labels(strip, side, y + FamilyShape.Track + FamilySpace.S1, column, m));
                }

                y += needs;
                stripped = true;
            }
            else
            {
                footed = true;
            }
        }
        else
        {
            // A kind whose rows say it all has no strip and misses none.
            stripped = shown.Rows is not null;
        }

        TimeRowsPlan? rows = null;
        TimeRows? said = null;
        if (shown.Rows is { } listed && answers.Count == 0 && !footed)
        {
            var x = columns ? side + column + FamilySpace.S6 : side;
            var start = columns ? Inset : y + (strips is null ? Inset : FamilySpace.S2);
            var wide = width - side - x;
            said = listed(at with { Width = wide });
            rows = Rows(said, x, start, wide, room - start, m);
        }

        if (shown.Tail is { } tail && stripped && aside is null && tail(at) is { } ends)
        {
            texts.AddRange(Tail(ends, side, y + Inset, column, room, m));
        }

        if (own.Count > 0)
        {
            buttons.AddRange(Stand(own, side + column - Wide(own), top + (FamilyShape.SmallButton / 2)));
        }

        if (rows is { Heading: true } headed && said?.Heading is { } heading)
        {
            texts.Add(new TimeText(heading, FamilyType.CaptionSize, false, ColourRole.TextSecondary, new GraphBox(headed.Box.X, headed.Box.Y, Math.Min(headed.Box.Width, m.Wide(heading, FamilyType.CaptionSize, false)), m.Line(FamilyType.CaptionSize)), TimeAlign.Start, TimePart.Heading));
        }

        var plan = new TimePlan(TimeForm.Panel) { Texts = texts, Bars = bars, Buttons = buttons, Rows = rows, Listed = rows is { Heading: true } && said?.Under is { } shorter ? said with { Facts = shorter } : said, Columns = columns, Stripped = stripped };
        if (aside is var (drawn, left, wideness))
        {
            plan = Drawn(plan, drawn, left, top + Math.Round((band - TimeStripLayout.Height(drawn, m.TextScale)) / 2), wideness, m);
        }

        var figured = Figured(plan, TimeFigure.Runs(says), step, side, top + (band / 2), m);
        return footed ? Footed(figured, shown, width, height, m) : figured;
    }

    /// <summary>The answers in the strip's place: in full, else shorter, else the second as its glyph.</summary>
    private static List<Sized> Answers(TimeShown shown, double width, TimeMeasures m)
    {
        if (shown.Answers.Count == 0)
        {
            return [];
        }

        foreach (var wordy in new[] { true, false })
        {
            List<Sized> words = [.. shown.Answers.Select((a, i) => Word(a, i, true, tall: true, m, wordy))];
            if (Wide(words) <= width)
            {
                return words;
            }
        }

        var first = Word(shown.Answers[0], 0, true, tall: true, m);
        var glyphs = shown.Answers.Skip(1).Select((_, i) => new Sized(i + 1, true, TimeButtonLook.Glyph, FamilyShape.IconButton, FamilyShape.Button)).ToList();
        return [first with { Width = Math.Min(first.Width, width - glyphs.Sum(g => g.Width + FamilySpace.S1)) }, .. glyphs];
    }

    private static double FactWidth(TimeFact fact, TimeMeasures m)
        => m.Wide(fact.Label, FamilyType.CaptionSize, false) + FamilySpace.ColumnGap + m.Wide(fact.Value, FamilyType.BodySize, false) + (fact.Warning is null ? 0 : FamilyShape.Icon + FamilySpace.S1);

    private static IEnumerable<TimeText> Facts(IReadOnlyList<TimeFact> facts, double x, double y, double width, double line, TimeMeasures m)
    {
        var (body, small) = (m.Line(FamilyType.BodySize), m.Line(FamilyType.CaptionSize));
        for (var i = 0; i < facts.Count; i++)
        {
            var top = y + (i * line) + Math.Round((line - body) / 2);
            var value = Math.Min(width, m.Wide(facts[i].Value, FamilyType.BodySize, false));
            var warned = facts[i].Warning is null ? 0 : FamilyShape.Icon + FamilySpace.S1;
            var room = width - value - warned - FamilySpace.S2;

            // A label that has no room beside its value leaves; it is never cut.
            var label = m.Wide(facts[i].Label, FamilyType.CaptionSize, false);
            if (label <= room)
            {
                yield return new TimeText(facts[i].Label, FamilyType.CaptionSize, false, ColourRole.TextSecondary, new GraphBox(x, top + Drop(FamilyType.BodySize, FamilyType.CaptionSize, m), label, small), TimeAlign.Start, TimePart.FactLabel);
            }

            if (facts[i].Warning is { } glyph)
            {
                yield return Warning(glyph, x + width - value - warned, top, body);
            }

            yield return new TimeText(facts[i].Value, FamilyType.BodySize, false, ColourRole.TextPrimary, new GraphBox(x + width - value, top, value, body), TimeAlign.End, TimePart.FactValue);
        }
    }

    /// <summary>Whole rows: facts from two rows' room on, a table from its heading and one; the heading where it is a table's, or once three rows fit under it.</summary>
    private static TimeRowsPlan? Rows(TimeRows? need, double x, double y, double width, double room, TimeMeasures m)
    {
        var (row, over) = (m.Of(RowHeight), m.Of(Heading));
        var all = need is null ? 0 : need.Table > 0 ? need.Table : need.Facts.Count;
        if (all == 0 || room < (need!.Table > 0 ? (need.Headed ? over : 0) + row : 2 * row))
        {
            return null;
        }

        var heading = need.Table > 0 ? need.Headed : (need.Heading is not null && room - over >= 3 * row);
        var count = Math.Min(all, (int)Math.Floor((room - (heading ? over : 0)) / row));
        return count < 1 ? null : new TimeRowsPlan(new GraphBox(x, y, width, (heading ? over : 0) + (count * row)), count, heading ? over : 0);
    }

    /// <summary>The last line: its two ends side by side, or one over the other in a narrow column; what does not fit whole is left out.</summary>
    private static IEnumerable<TimeText> Tail((string Start, string End) ends, double x, double y, double width, double room, TimeMeasures m)
    {
        var line = m.Line(FamilyType.CaptionSize);
        var (first, second) = (m.Wide(ends.Start, FamilyType.CaptionSize, false), m.Wide(ends.End, FamilyType.CaptionSize, false));
        var together = width >= NarrowColumn && first + FamilySpace.S3 + second <= width;
        if (y + (together ? line : 2 * line) > room)
        {
            yield break;
        }

        TimeText At(string text, double left, double top, double wide) => new(text, FamilyType.CaptionSize, false, ColourRole.TextSecondary, new GraphBox(left, top, wide, line), TimeAlign.Start, TimePart.Tail);
        if (first <= width && first > 0)
        {
            yield return At(ends.Start, x, y, first);
        }

        if (second <= width && second > 0)
        {
            yield return At(ends.End, together ? x + width - second : x, together ? y : y + line, second);
        }
    }
}
