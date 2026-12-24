using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Cards;

/// <summary>[S-21007] What a level's card can say now.</summary>
public enum LevelState
{
    /// <summary>A level that can be dragged.</summary>
    Set,

    /// <summary>A level that is only read: a bar in the slider's place, no button.</summary>
    Fixed,

    /// <summary>Silenced: the word in the figure's place, the slider quiet at the level it goes back to.</summary>
    Muted,

    /// <summary>Not answered yet: the name, "--" and an empty bar.</summary>
    Pending,

    /// <summary>Nothing to set: the name and the reason, no slider.</summary>
    None,
}

/// <summary>[S-21007] One level in words: what <see cref="LevelCard"/> chooses from. Every text is translated already.</summary>
/// <param name="Name">What it is the level of ("Brightness", "Monitor").</param>
/// <param name="Short">The shorter name of a card too small for it ("Screen", "Sound").</param>
/// <param name="Percent">0..100.</param>
/// <param name="Figure">The level as it is written ("70 %").</param>
/// <param name="Widest">The widest figure ("100 %"): its room is held, so nothing moves as the level runs.</param>
public sealed record LevelSaid(string Name, string Short, LevelState State, double Percent, string Figure, string Widest)
{
    /// <summary>The line of context after the name (the output, the other screen); empty: none.</summary>
    public string Context { get; init; } = string.Empty;

    /// <summary>The context at its widest ("Back to 100%"): whether it stands is decided by this, never by the level of the moment.</summary>
    public string ContextWidest { get; init; } = string.Empty;

    /// <summary>Whether the context is a name, which may end in an ellipsis; a sentence stands whole or not at all.</summary>
    public bool ContextCuts { get; init; }

    /// <summary>The word in a muted level's figure's place.</summary>
    public string MutedWord { get; init; } = string.Empty;

    /// <summary>Whether a muted level can be dragged free; one whose changes are not allowed has a bar.</summary>
    public bool Drags { get; init; } = true;

    /// <summary>Whether it has a mute button.</summary>
    public bool Button { get; init; }

    /// <summary>Why there is nothing to set (<see cref="LevelState.None"/>): for one Caption line ("No screen"), for a stack under the name ("None"), under a name, and in a whole line.</summary>
    public (string Line, string Word, string Why, string Whole) Reason { get; init; }
}

/// <summary>[S-21007] A text of the card in its box.</summary>
public sealed record LevelText(GraphBox Box, FactValue Says, TypeStep Step, ColourRole Role, TextSide Across = TextSide.Start)
{
    /// <summary>Whether it takes a second line in its box.</summary>
    public bool Wraps { get; init; }
}

/// <summary>[S-21007] Along which edge of its box a text stands.</summary>
public enum TextSide
{
    Start,
    Centre,
    End,
}

/// <summary>[S-21007] One level as it is drawn; a part with an empty box is not.</summary>
/// <param name="Rail">The slider's or the bar's box.</param>
/// <param name="Drags">Whether the rail is a slider with a thumb.</param>
/// <param name="Button">The mute button.</param>
/// <param name="Glyph">The crossed speaker that stands for the word "Muted" where that has no room; with nothing to set the kind's own, quiet, where the reason has none.</param>
public sealed record LevelPart(LevelSaid Of, IReadOnlyList<LevelText> Texts, GraphBox Rail, bool Drags, GraphBox Button, GraphBox Glyph)
{
    /// <summary>The rail's colour: a silenced level is quiet.</summary>
    public ColourRole Role => Of.State == LevelState.Muted ? ColourRole.TextTertiary : ColourRole.Accent;

    /// <summary>The rail's level, 0..100.</summary>
    public double Percent => Of.State is LevelState.Pending or LevelState.None ? 0 : Of.Percent;
}

/// <summary>[S-21007] Rows of facts in the box they stand in, all of them whole; <paramref name="Key"/> is the kind's own name for them.</summary>
public sealed record LevelRows(int Key, GraphBox Box, IReadOnlyList<FactRow> Rows);

/// <summary>[S-21007] A level's whole card.</summary>
public sealed record LevelPlan(IReadOnlyList<LevelPart> Levels, IReadOnlyList<LevelText> Captions, IReadOnlyList<LevelRows> Rows);

/// <summary>How wide a text is on a step.</summary>
public delegate double TextWidth(string text, TypeStep step);

/// <summary>
/// [S-21007] The one design of a level (brightness, volume): its figure, its name and the mark that is dragged, in every box from 20 x 20 up. Under
/// 30 high one Caption line; under 60 one Body line; a narrow card a stack in its middle; from 100 high and under 260 wide a block led by the
/// figure; every other card starts with the same 60 high line, and what else a kind says stands under it or in the right half. Every "if it fits"
/// measures the translated text, so a longer language takes the next shorter form by itself. Pure.
/// </summary>
public static class LevelCard
{
    /// <summary>The least length a rail between two texts has; under it there is none.</summary>
    public const double LeastRail = 40;

    /// <summary>The least room a cut context is worth.</summary>
    private const double LeastContext = 48;

    /// <summary>What a figure alone leaves free at the card's two edges together: one with less is written in the least type.</summary>
    private const double Clear = FamilySpace.S1;

    /// <summary>A figure not known yet.</summary>
    public const string Unknown = "--";

    /// <summary>Where a line's text starts, its rail's middle, and the same of a block.</summary>
    private const double LineText = 10, LineRail = 41, BlockFigure = 32, BlockRail = 80;

    /// <summary>Where the part under a block starts, and a second level's line there: two higher, so its thumb ends whole at the next step of the card.</summary>
    public static double BlockFoot => CardForms.Of(100);

    /// <summary>Where a second level's line starts under a block.</summary>
    public static double BlockNext => BlockFoot - FamilyShape.Stroke;

    /// <summary>The room rows leave clear at the card's foot.</summary>
    public const double Foot = FamilySpace.S1;

    /// <summary>
    /// The form of a card for <paramref name="said"/>: the shared table's, but a card too narrow for the line's short name and its figure keeps the
    /// centred stack.
    /// </summary>
    public static CardForm Form(double width, double height, LevelSaid said, TextWidth wide, bool bare)
    {
        ArgumentNullException.ThrowIfNull(said);
        ArgumentNullException.ThrowIfNull(wide);
        var form = CardForms.For(width, height, BlockReach.Level);
        return form == CardForm.Head && width < (2 * CardForms.Side(bare)) + Least(said, FamilyType.Body, FamilyType.BodyStrong, FamilySpace.GlyphGap, wide) ? CardForm.Stack : form;
    }

    /// <summary>
    /// Whether rows may stand under the first level: not under the line of a card so narrow that it is a block a little higher, where the first of
    /// them would go again.
    /// </summary>
    public static bool HoldsRows(CardForm form, double width) => form switch
    {
        CardForm.Head => width >= CardForms.Of(BlockReach.Level.Under),
        CardForm.Block or CardForm.Halves => true,
        _ => false,
    };

    /// <summary>The first level of a card, in its form (<see cref="Form"/>); a halved card's is the line in <paramref name="width"/>, which the kind halves.</summary>
    public static LevelPart First(CardForm form, double width, double height, LevelSaid said, TextWidth wide, bool bare)
    {
        ArgumentNullException.ThrowIfNull(said);
        ArgumentNullException.ThrowIfNull(wide);
        if (said.State == LevelState.None)
        {
            return Nothing(form, width, height, said, wide, bare);
        }

        return form switch
        {
            CardForm.Strip => Strip(width, height, said, wide, bare).Part,
            CardForm.Line => Low(width, height, said, wide, bare),
            CardForm.Stack => Stack(width, height, said, wide),
            CardForm.Block => Block(width, said, wide, bare),
            _ => Line(0, 0, width, said, wide, bare),
        };
    }

    /// <summary>The 60 high line at <paramref name="x"/>, <paramref name="y"/>: name, context, figure and button over the rail.</summary>
    public static LevelPart Line(double x, double y, double width, LevelSaid said, TextWidth wide, bool bare)
    {
        ArgumentNullException.ThrowIfNull(said);
        ArgumentNullException.ThrowIfNull(wide);
        var side = CardForms.Side(bare);
        var (left, right) = (x + side, x + width - side);
        var (body, strong) = (FamilyType.Body, FamilyType.BodyStrong);
        var (top, line) = (y + CardForms.Of(LineText), Math.Ceiling(body.LineHeight));
        GraphBox button = default;
        var beside = Held(said, strong, wide) + FamilySpace.GlyphGap;

        // The button never shortens a name that is whole without it.
        if (Presses(said) && right - left >= wide(Named(said, right - left - beside, body, wide), body) + beside + FamilySpace.ColumnGap + FamilyShape.SmallButton)
        {
            button = Square(right, top, line);
            right = button.X - FamilySpace.ColumnGap;
        }

        var glyph = said.State == LevelState.Muted && right - left < wide(said.Short, body) + FamilySpace.GlyphGap + wide(said.MutedWord, strong);
        var held = glyph ? FamilyShape.Icon : Held(said, strong, wide);
        var name = Named(said, right - left - held - FamilySpace.GlyphGap, body, wide);
        var texts = new List<LevelText>();
        var named = Math.Min(wide(name, body), Math.Max(0, right - left - held - FamilySpace.GlyphGap));
        texts.Add(new LevelText(new GraphBox(left, top, named, line), FactValue.Plain(name), body, ColourRole.TextPrimary));
        if (!glyph)
        {
            texts.Add(Figure(new GraphBox(right - held, top, held, line), said, strong, TextSide.End));
        }

        var from = left + named + FamilySpace.GlyphGap;
        Context(texts, said, new GraphBox(from, top + Baseline(body) - Baseline(FamilyType.Caption), right - held - FamilySpace.GlyphGap - from, Math.Ceiling(FamilyType.Caption.LineHeight)), wide, TextSide.Start);
        return new LevelPart(
            said,
            texts,
            Rail(said, x + side, y + CardForms.Of(LineRail), width - (2 * side)),
            Drags(said),
            button,
            glyph ? new GraphBox(right - held, top + CardForms.Middle(line, held), held, held) : default);
    }

    /// <summary>How far under a line's top its letters stand.</summary>
    private static double Baseline(TypeStep step) => Math.Round(step.LineHeight * 0.81);

    private static bool Presses(LevelSaid said) => said.Button && Drags(said);

    private static bool Drags(LevelSaid said) => said.State == LevelState.Set || (said.State == LevelState.Muted && said.Drags);

    /// <summary>What stands in the figure's place, in words.</summary>
    private static FactValue Says(LevelSaid said) => said.State switch
    {
        LevelState.Pending => FactValue.Plain(Unknown),
        LevelState.Muted => FactValue.Plain(said.MutedWord),
        _ => FactValue.Figure(said.Figure),
    };

    /// <summary>The figure without its unit.</summary>
    private static string Bare(LevelSaid said) => said.State == LevelState.Pending ? Unknown : FactValue.Figure(said.Figure).Pieces[0].Text;

    private static ColourRole FigureRole(LevelSaid said) => said.State switch
    {
        LevelState.Pending => ColourRole.TextTertiary,
        LevelState.Muted => ColourRole.TextSecondary,
        _ => ColourRole.TextPrimary,
    };

    private static LevelText Figure(GraphBox box, LevelSaid said, TypeStep step, TextSide across) => new(box, Says(said), step, FigureRole(said), across);

    /// <summary>The room held for the figure.</summary>
    private static double Held(LevelSaid said, TypeStep step, TextWidth wide)
        => said.State == LevelState.Muted ? wide(said.MutedWord, step) : Math.Max(wide(said.Widest, step), wide(said.Figure, step));

    /// <summary>What the short name and the figure take beside each other.</summary>
    private static double Least(LevelSaid said, TypeStep name, TypeStep figure, double gap, TextWidth wide) => wide(said.Short, name) + gap + wide(said.Widest, figure);

    /// <summary>The whole name where it fits <paramref name="room"/>, else the short one.</summary>
    private static string Named(LevelSaid said, double room, TypeStep step, TextWidth wide) => wide(said.Name, step) <= room ? said.Name : said.Short;

    private static GraphBox Rail(LevelSaid said, double x, double middle, double width)
    {
        var high = Drags(said) ? ControlsRules.SliderThumb : FamilyShape.Track;
        return new GraphBox(x, middle - (high / 2), Math.Max(0, width), high);
    }

    private static GraphBox Square(double right, double top, double line)
        => new(right - FamilyShape.SmallButton, top + CardForms.Middle(line, FamilyShape.SmallButton), FamilyShape.SmallButton, FamilyShape.SmallButton);

    private static void Context(List<LevelText> texts, LevelSaid said, GraphBox room, TextWidth wide, TextSide across)
    {
        if (said.Context.Length == 0)
        {
            return;
        }

        var whole = Math.Max(wide(said.Context, FamilyType.Caption), wide(said.ContextWidest, FamilyType.Caption));
        if (whole <= room.Width || (said.ContextCuts && room.Width >= LeastContext))
        {
            texts.Add(new LevelText(room, FactValue.Plain(said.Context), FamilyType.Caption, ColourRole.TextSecondary, across));
        }
    }

    /// <summary>One Caption line; <c>Named</c> whether the name stands in it.</summary>
    private static (LevelPart Part, bool Named) Strip(double width, double height, LevelSaid said, TextWidth wide, bool bare)
    {
        var caption = FamilyType.Caption;
        var strong = caption with { SemiBold = true };
        var line = Math.Ceiling(caption.LineHeight);
        var top = CardForms.Middle(height, line);
        var muted = said.State == LevelState.Muted;
        GraphBox Across(double x, double wide) => new(x, top, wide, line);
        LevelPart Of(GraphBox rail, GraphBox glyph, params IReadOnlyList<LevelText> texts) => new(said, texts, rail, false, default, glyph);

        var side = bare ? 0 : width < CardForms.Narrow ? FamilySpace.S1 : FamilyShape.PillPadding;
        var room = width - (2 * side);
        if (muted && width < CardForms.Narrow)
        {
            // The crossed speaker says it, with the word where there is room, else alone: the level it goes back to is said where a sentence stands.
            var word = width >= CardForms.Head && FamilyShape.Icon + FamilySpace.S1 + wide(said.MutedWord, caption) <= room ? said.MutedWord : string.Empty;
            var text = wide(word, caption);
            var all = FamilyShape.Icon + (text > 0 ? FamilySpace.S1 + text : 0);
            var x = CardForms.Middle(width, all);
            var glyph = new GraphBox(x, CardForms.Middle(height, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon);
            return (text > 0
                ? Of(default, glyph, new LevelText(Across(x + all - text, text), FactValue.Plain(word), caption, ColourRole.TextSecondary))
                : Of(default, glyph), false);
        }

        var figure = muted ? caption : strong;
        if (width >= CardForms.Head)
        {
            foreach (var (name, says) in new[] { (said.Name, Says(said)), (said.Short, Says(said)), (said.Short, FactValue.Plain(muted ? said.MutedWord : Bare(said))) })
            {
                var (named, value) = (wide(name, caption), wide(says.Text, figure));
                if (named + FamilySpace.S1 + value > room)
                {
                    continue;
                }

                var held = Math.Min(Math.Max(value, Held(said, figure, wide)), room - named - FamilySpace.S1);
                var rail = room - named - held - (2 * FamilySpace.ColumnGap);
                return (Of(
                    rail >= LeastRail && LowRail(width, said, wide, bare) >= LeastRail ? new GraphBox(side + named + FamilySpace.ColumnGap, CardForms.Middle(height, FamilyShape.Track), rail, FamilyShape.Track) : default,
                    default,
                    new LevelText(Across(side, named), FactValue.Plain(name), caption, ColourRole.TextPrimary),
                    new LevelText(Across(width - side - held, held), says, figure, FigureRole(said), TextSide.End)), true);
            }
        }

        var whole = width >= CardForms.Of(LeastRail) && wide(Says(said).Text, strong) <= width - Clear ? Says(said) : FactValue.Plain(Bare(said));
        var step = wide(whole.Text, strong) <= width - Clear ? strong : AnswerType.Least;
        var tall = Math.Ceiling(step.LineHeight);
        return (Of(default, default, new LevelText(new GraphBox(0, CardForms.Middle(height, tall), width, tall), whole, step, FigureRole(said), TextSide.Centre)), false);
    }

    /// <summary>One Body line, centred on the height; where a name does not fit it, the Caption line that still says one, else the figure alone.</summary>
    private static LevelPart Low(double width, double height, LevelSaid said, TextWidth wide, bool bare)
    {
        var side = CardForms.Side(bare);
        var (body, strong) = (FamilyType.Body, FamilyType.BodyStrong);
        var line = Math.Ceiling(body.LineHeight);
        var top = CardForms.Middle(height, line);
        var held = Held(said, strong, wide);
        var room = width - (2 * side);
        if (wide(said.Short, body) + FamilySpace.ColumnGap + held > room)
        {
            var strip = Strip(width, height, said, wide, bare);
            if (strip.Named || said.State == LevelState.Muted || wide(Bare(said), strong) > width - Clear)
            {
                return strip.Part;
            }

            var says = wide(Says(said).Text, strong) <= width - Clear ? Says(said) : FactValue.Plain(Bare(said));
            return new LevelPart(said, [new LevelText(new GraphBox(0, top, width, line), says, strong, FigureRole(said), TextSide.Centre)], default, false, default, default);
        }

        // The rail first, then the button beside it: a wider line only adds.
        var right = width - side;
        GraphBox button = default;
        if (Presses(said) && LowRail(width - FamilyShape.SmallButton - FamilySpace.ColumnGap, said, wide, bare) >= LeastRail)
        {
            button = Square(right, top, line);
            right = button.X - FamilySpace.ColumnGap;
        }

        var name = Named(said, right - side - held - FamilySpace.ColumnGap, body, wide);
        var named = Math.Min(wide(name, body), right - side - held - FamilySpace.ColumnGap);
        var from = side + named + FamilySpace.ColumnGap;
        var rail = right - held - FamilySpace.ColumnGap - from;
        return new LevelPart(
            said,
            [
                new LevelText(new GraphBox(side, top, named, line), FactValue.Plain(name), body, ColourRole.TextPrimary),
                Figure(new GraphBox(right - held, top, held, line), said, strong, TextSide.End),
            ],
            rail >= LeastRail ? Rail(said, from, Math.Round(height / 2), rail) : default,
            Drags(said),
            button,
            default);
    }

    /// <summary>
    /// What a Body line <paramref name="width"/> wide leaves for its rail between the name and the figure: the Caption line has one only where this
    /// has, so a higher card never loses it.
    /// </summary>
    private static double LowRail(double width, LevelSaid said, TextWidth wide, bool bare)
    {
        var room = width - (2 * CardForms.Side(bare)) - Held(said, FamilyType.BodyStrong, wide);
        return room - wide(Named(said, room - FamilySpace.ColumnGap, FamilyType.Body, wide), FamilyType.Body) - (2 * FamilySpace.ColumnGap);
    }

    /// <summary>The one centred form: the name over the figure over a bar; too narrow for a name, the figure alone.</summary>
    private static LevelPart Stack(double width, double height, LevelSaid said, TextWidth wide)
    {
        var (caption, strong) = (FamilyType.Caption, FamilyType.BodyStrong);
        if (wide(said.Short, caption) > width)
        {
            return Strip(width, height, said, wide, bare: false).Part;
        }

        var (under, line) = (Math.Ceiling(caption.LineHeight), Math.Ceiling(strong.LineHeight));
        var top = CardForms.Middle(height, under + line + FamilySpace.S1 + FamilyShape.Track);
        var name = wide(said.Name, caption) <= width - FamilyShape.PillPadding ? said.Name : said.Short;
        return new LevelPart(
            said,
            [
                new LevelText(new GraphBox(0, top, width, under), FactValue.Plain(name), caption, ColourRole.TextSecondary, TextSide.Centre),
                Figure(new GraphBox(0, top + under, width, line), said, strong, TextSide.Centre),
            ],
            new GraphBox(FamilySpace.Inset, top + under + line + FamilySpace.S1, width - (2 * FamilySpace.Inset), FamilyShape.Track),
            false,
            default,
            default);
    }

    /// <summary>The block: the figure leads.</summary>
    private static LevelPart Block(double width, LevelSaid said, TextWidth wide, bool bare)
    {
        var side = CardForms.Side(bare);
        var body = FamilyType.Body;
        var line = Math.Ceiling(body.LineHeight);
        var room = width - (2 * side);
        var button = Presses(said) ? Square(width - side, FamilySpace.Inset, line) : default;
        var named = room - (button.Width > 0 ? button.Width + FamilySpace.GlyphGap : 0);

        // The word is a Title; a figure is the block's own size unless its widest does not stand in the card.
        var step = said.State == LevelState.Muted || Held(said, FamilyType.Big28, wide) > room ? FamilyType.Title : FamilyType.Big28;
        var (figure, held) = (CardForms.Of(BlockFigure) + Baseline(FamilyType.Big28) - Baseline(step), Math.Min(room, Held(said, step, wide)));
        var texts = new List<LevelText>
        {
            new(new GraphBox(side, FamilySpace.Inset, named, line), FactValue.Plain(Named(said, named, body, wide)), body, ColourRole.TextPrimary),
            Figure(new GraphBox(side, figure, held, Math.Ceiling(step.LineHeight)), said, step, TextSide.Start),
        };
        var from = side + held + FamilySpace.ColumnGap;
        Context(texts, said, new GraphBox(from, CardForms.Of(BlockFigure) + Baseline(FamilyType.Big28) - Baseline(FamilyType.Caption), width - side - from, Math.Ceiling(FamilyType.Caption.LineHeight)), wide, TextSide.End);

        return new LevelPart(said, texts, Rail(said, side, CardForms.Of(BlockRail), room), Drags(said), button, default);
    }

    /// <summary>Nothing to set: the name and the reason, and no slider that does nothing.</summary>
    private static LevelPart Nothing(CardForm form, double width, double height, LevelSaid said, TextWidth wide, bool bare)
    {
        var (body, caption) = (FamilyType.Body, FamilyType.Caption);
        var (line, under) = (Math.Ceiling(body.LineHeight), Math.Ceiling(caption.LineHeight));
        var side = CardForms.Side(bare);
        var room = width - (2 * side);
        LevelPart Of(params IReadOnlyList<LevelText> texts) => new(said, texts, default, false, default, default);
        LevelPart Alone() => new(said, [], default, false, default, new GraphBox(CardForms.Middle(width, FamilyShape.Icon), CardForms.Middle(height, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon));
        LevelText Quiet(GraphBox box, string text, TextSide across = TextSide.Start) => new(box, FactValue.Plain(text), caption, ColourRole.TextSecondary, across);
        LevelText Name(GraphBox box) => new(box, FactValue.Plain(said.Name), body, ColourRole.TextTertiary);

        switch (form)
        {
            case CardForm.Line when wide(said.Name, body) + FamilySpace.ColumnGap + wide(said.Reason.Why, caption) <= room:
                var why = wide(said.Reason.Why, caption);
                var top = CardForms.Middle(height, line);
                return Of(Name(new GraphBox(side, top, wide(said.Name, body), line)), Quiet(new GraphBox(width - side - why, top + Baseline(body) - Baseline(caption), why, under), said.Reason.Why, TextSide.End));
            case CardForm.Strip or CardForm.Line when width >= CardForms.Narrow && wide(said.Name, caption) + FamilySpace.ColumnGap + wide(said.Reason.Why, caption) <= width - (bare ? 0 : 2 * FamilyShape.PillPadding):
                var (edge, reason) = (bare ? 0 : FamilyShape.PillPadding, wide(said.Reason.Why, caption));
                var level = CardForms.Middle(height, under);
                return Of(Name(new GraphBox(edge, level, wide(said.Name, caption), under)) with { Step = caption }, Quiet(new GraphBox(width - edge - reason, level, reason, under), said.Reason.Why, TextSide.End));
            case CardForm.Strip or CardForm.Line:
                return wide(said.Reason.Line, caption) <= width - (bare ? 0 : FamilyShape.PillPadding)
                    ? Of(Quiet(new GraphBox(0, CardForms.Middle(height, under), width, under), said.Reason.Line, TextSide.Centre))
                    : Alone();
            case CardForm.Stack when wide(said.Short, caption) > width || wide(said.Reason.Word, body) > width:
                return Alone();
            case CardForm.Stack:
                var from = CardForms.Middle(height, under + line);
                return Of(
                    Quiet(new GraphBox(0, from, width, under), wide(said.Name, caption) <= width - FamilyShape.PillPadding ? said.Name : said.Short, TextSide.Centre) with { Role = ColourRole.TextTertiary },
                    new LevelText(new GraphBox(0, from + under, width, line), FactValue.Plain(said.Reason.Word), body, ColourRole.TextSecondary, TextSide.Centre));
        }

        if (width >= CardForms.Of(160))
        {
            var stands = TopLine.Of(width, 0, 0, context: true, bare: bare);
            return Of(Name(stands.Name), Quiet(stands.Context, wide(said.Reason.Whole, caption) <= stands.Context.Width ? said.Reason.Whole : said.Reason.Why));
        }

        var start = CardForms.Middle(CardForms.Head, line + under);
        var two = wide(said.Reason.Why, caption) > room && height >= start + line + (2 * under) + FamilySpace.S1;
        return Of(Name(new GraphBox(side, start, room, line)), Quiet(new GraphBox(side, start + line, room, two ? 2 * under : under), two || wide(said.Reason.Why, caption) <= room ? said.Reason.Why : said.Reason.Line) with { Wraps = two });
    }
}
