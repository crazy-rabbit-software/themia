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
}

/// <summary>[S-21007] One level in words: what <see cref="LevelCard"/> chooses from. Every text is translated already. Nothing to set is no level: the card says so with the message base.</summary>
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

    /// <summary>The word in a muted level's figure's place, said in every state: its room is held.</summary>
    public string MutedWord { get; init; } = string.Empty;

    /// <summary>Whether a muted level can be dragged free; one whose changes are not allowed has a bar.</summary>
    public bool Drags { get; init; } = true;

    /// <summary>Whether it has a mute button.</summary>
    public bool Button { get; init; }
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
/// <param name="Glyph">The crossed speaker that stands for the word "Muted" where that has no room.</param>
public sealed record LevelPart(LevelSaid Of, IReadOnlyList<LevelText> Texts, GraphBox Rail, bool Drags, GraphBox Button, GraphBox Glyph)
{
    /// <summary>The rail's colour: a silenced level is quiet.</summary>
    public ColourRole Role => Of.State == LevelState.Muted ? ColourRole.TextTertiary : ColourRole.Accent;

    /// <summary>The rail's level, 0..100.</summary>
    public double Percent => Of.State == LevelState.Pending ? 0 : Of.Percent;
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
/// figure; every other card starts with the same 60 high line, and what else a kind says stands under it or in the right half. The box alone picks
/// the form and the name's wording: each is measured with the widest figure and the muted word held, so neither the level of the moment nor its
/// state changes them. Pure.
/// </summary>
public static class LevelCard
{
    /// <summary>The least length a rail between two texts has; under it there is none.</summary>
    public const double LeastRail = 40;

    /// <summary>The least room a cut context is worth.</summary>
    private const double LeastContext = 48;

    /// <summary>What a text alone leaves free at the card's two edges together: one with less is written smaller.</summary>
    private const double Clear = FamilySpace.S1;

    /// <summary>A figure not known yet.</summary>
    public const string Unknown = "--";

    /// <summary>Where a line's text starts, its rail's middle, and the same of a block.</summary>
    private const double LineText = 10, LineRail = 41, BlockFigure = 32, BlockRail = 80;

    private static TypeStep CaptionStrong => FamilyType.Caption with { SemiBold = true };

    /// <summary>Where the part under a block starts, and a second level's line there: two higher, so its thumb ends whole at the next step of the card.</summary>
    public static double BlockFoot => CardForms.Of(100);

    /// <summary>Where a second level's line starts under a block.</summary>
    public static double BlockNext => BlockFoot - FamilyShape.Stroke;

    /// <summary>The room rows leave clear at the card's foot.</summary>
    public const double Foot = FamilySpace.S1;

    /// <summary>
    /// The shared table's form of a box, but the line over its slider stands wherever its own height does with an inset over and under it, so a
    /// 60 high card at a scale of 1.05 (57) keeps it.
    /// </summary>
    public static CardForm Shape(double width, double height)
        => CardForms.For(width, height < CardForms.Head && Holds(height, CardForms.Of(LineRail) + (ControlsRules.SliderThumb / 2) - CardForms.Of(LineText)) ? CardForms.Head : height, BlockReach.Level);

    /// <summary>Where the line starts: at the card's top, in one a little lower than the line higher by half of what is missing.</summary>
    public static double Top(double height) => Math.Min(0, Math.Floor((height - CardForms.Head) / 2));

    /// <summary>Whether <paramref name="lines"/> stand in <paramref name="height"/> with the inset of a centred form over and under them, 4 at least.</summary>
    private static bool Holds(double height, double lines) => lines + (2 * Math.Max(FamilySpace.S1, FamilySpace.CentredInsetAt(height))) <= height;

    /// <summary>
    /// The form of a card for <paramref name="said"/>: the box's (<see cref="Shape"/>), but one whose line or block has no room for the whole name
    /// keeps the centred stack, which has, and a low card says the name over the figure where they do not stand beside each other.
    /// </summary>
    public static CardForm Form(double width, double height, LevelSaid said, TextWidth wide, bool bare)
    {
        ArgumentNullException.ThrowIfNull(said);
        ArgumentNullException.ThrowIfNull(wide);
        var shape = Shape(width, height);
        var room = width - (2 * CardForms.Side(bare));
        return shape switch
        {
            CardForm.Head when Whole(said, room - Held(said, FamilyType.BodyStrong, wide) - FamilySpace.GlyphGap, wide) is null => CardForm.Stack,
            CardForm.Block when Whole(said, room, wide) is null => CardForm.Stack,
            CardForm.Line when !InBody(width, said, wide, bare) && !Strip(width, height, said, wide, bare).Whole && Stacked(width, height, said, wide) is not null => CardForm.Stack,
            _ => shape,
        };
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
        return form switch
        {
            CardForm.Strip => Strip(width, height, said, wide, bare).Part ?? Alone(width, height, said, wide),
            CardForm.Line => Low(width, height, said, wide, bare),
            CardForm.Stack => Stack(width, height, said, wide),
            CardForm.Block => Block(width, said, wide, bare),
            _ => Line(0, Top(height), width, said, wide, bare),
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
        var room = right - left - Held(said, strong, wide) - FamilySpace.GlyphGap;
        var (name, step) = Whole(said, room, wide) is { } whole ? (said.Name, whole) : (said.Short, body);
        var named = Math.Min(wide(name, step), Math.Max(0, room));

        // The button never costs the name or the word a step.
        GraphBox button = default;
        if (Presses(said) && right - left >= named + FamilySpace.GlyphGap + Full(said, strong, wide) + FamilySpace.ColumnGap + FamilyShape.SmallButton)
        {
            button = Square(right, top, line);
            right = button.X - FamilySpace.ColumnGap;
        }

        var from = left + named + FamilySpace.GlyphGap;
        var held = Math.Min(Full(said, strong, wide), right - from);
        var texts = new List<LevelText> { new(OnLine(left, named, top, body, step), FactValue.Plain(name), step, ColourRole.TextPrimary) };
        var glyph = Say(texts, said, strong, right - held, held, top, TextSide.End, wide);
        var value = said.State == LevelState.Muted ? wide(said.MutedWord, texts[^1].Step) : 0;
        var end = right - (glyph.Width > 0 ? glyph.Width : Math.Max(value, wide(said.Widest, strong)));
        Context(texts, said, OnLine(from, end - FamilySpace.GlyphGap - from, top, body, FamilyType.Caption), wide, TextSide.Start);
        return new LevelPart(said, texts, Rail(said, x + side, y + CardForms.Of(LineRail), width - (2 * side)), Drags(said), button, glyph);
    }

    /// <summary>How far under a line's top its letters stand.</summary>
    private static double Baseline(TypeStep step) => Math.Round(step.LineHeight * 0.81);

    /// <summary>The box of a text on <paramref name="step"/> whose letters stand on the line of one on <paramref name="line"/> at <paramref name="top"/>.</summary>
    private static GraphBox OnLine(double x, double width, double top, TypeStep line, TypeStep step) => new(x, top + Baseline(line) - Baseline(step), width, Math.Ceiling(step.LineHeight));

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

    /// <summary>
    /// Write what stands in the figure's place, <paramref name="width"/> wide on the line at <paramref name="top"/>: the figure, or the muted word on
    /// the largest step it is whole on. Where it is on none, the box of the crossed speaker that stands for it.
    /// </summary>
    private static GraphBox Say(List<LevelText> texts, LevelSaid said, TypeStep step, double x, double width, double top, TextSide across, TextWidth wide)
    {
        if (said.State != LevelState.Muted)
        {
            texts.Add(new LevelText(OnLine(x, width, top, step, step), Says(said), step, FigureRole(said), across));
            return default;
        }

        if (Word(said, step, width - (across == TextSide.Centre ? Clear : 0), wide) is { } word)
        {
            texts.Add(new LevelText(OnLine(x, width, top, step, word), Says(said), word, FigureRole(said), across));
            return default;
        }

        var left = across switch { TextSide.Centre => x + CardForms.Middle(width, FamilyShape.Icon), TextSide.End => x + width - FamilyShape.Icon, _ => x };
        return new GraphBox(left, top + CardForms.Middle(Math.Ceiling(step.LineHeight), FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon);
    }

    /// <summary>The largest step from <paramref name="most"/> down to 9 on which the muted word stands whole in <paramref name="room"/>; none: null.</summary>
    private static TypeStep? Word(LevelSaid said, TypeStep most, double room, TextWidth wide)
    {
        foreach (var step in new[] { most, FamilyType.BodyStrong, FamilyType.Caption, AnswerType.Least })
        {
            if (step.FontSize <= most.FontSize && wide(said.MutedWord, step) <= room)
            {
                return step;
            }
        }

        return null;
    }

    /// <summary>The room that decides a form and a name: the widest figure's, and the muted word's on its least step.</summary>
    private static double Held(LevelSaid said, TypeStep step, TextWidth wide) => Math.Max(wide(said.Widest, step), wide(said.MutedWord, AnswerType.Least));

    /// <summary>The room in which the figure and the muted word both stand on <paramref name="step"/>.</summary>
    private static double Full(LevelSaid said, TypeStep step, TextWidth wide) => Math.Max(wide(said.Widest, step), wide(said.MutedWord, step));

    /// <summary>The step the whole name stands on in <paramref name="room"/>, Body or Caption: its type gives way before its wording does. Null: neither.</summary>
    private static TypeStep? Whole(LevelSaid said, double room, TextWidth wide)
        => wide(said.Name, FamilyType.Body) <= room ? FamilyType.Body : wide(said.Name, FamilyType.Caption) <= room ? FamilyType.Caption : null;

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

    /// <summary>One Caption line, the name (<c>Whole</c>: not the short one) and the figure, with a bar between them; null where neither name fits. Its sides give way before the name does.</summary>
    private static (LevelPart? Part, bool Whole) Strip(double width, double height, LevelSaid said, TextWidth wide, bool bare)
    {
        var (caption, strong) = (FamilyType.Caption, CaptionStrong);
        var top = CardForms.Middle(height, Math.Ceiling(caption.LineHeight));
        var (held, full) = (Held(said, strong, wide), Full(said, strong, wide));
        foreach (var name in new[] { said.Name, said.Short })
        {
            var named = wide(name, caption);
            var spare = Math.Floor((width - named - FamilySpace.S1 - held) / 2);
            if (spare < (bare ? 0 : FamilySpace.S1))
            {
                continue;
            }

            var side = bare ? 0 : Math.Min(FamilyShape.PillPadding, spare);
            var room = width - (2 * side) - named;
            var rail = room - full - (2 * FamilySpace.ColumnGap);
            var place = Math.Min(full, room - FamilySpace.S1);
            var texts = new List<LevelText> { new(OnLine(side, named, top, caption, caption), FactValue.Plain(name), caption, ColourRole.TextPrimary) };
            var glyph = Say(texts, said, strong, width - side - place, place, top, TextSide.End, wide);
            var bar = name == said.Name && rail >= LeastRail && LowRail(width, said, wide, bare) >= LeastRail
                ? new GraphBox(side + named + FamilySpace.ColumnGap, CardForms.Middle(height, FamilyShape.Track), rail, FamilyShape.Track)
                : default;
            return (new LevelPart(said, texts, bar, false, default, glyph), name == said.Name);
        }

        return (null, false);
    }

    /// <summary>What stands in the figure's place, alone in the card's middle: with its unit where the widest has room for it, else without.</summary>
    private static LevelPart Alone(double width, double height, LevelSaid said, TextWidth wide)
    {
        var room = width - Clear;
        TypeStep[] steps = height >= CardForms.Row ? [FamilyType.BodyStrong, CaptionStrong] : [CaptionStrong];
        if (said.State == LevelState.Muted)
        {
            var texts = new List<LevelText>();
            var glyph = Say(texts, said, steps[0], 0, width, CardForms.Middle(height, Math.Ceiling(steps[0].LineHeight)), TextSide.Centre, wide);
            return new LevelPart(said, texts, default, false, default, glyph);
        }

        LevelPart Of(FactValue says, TypeStep step)
        {
            var line = Math.Ceiling(step.LineHeight);
            return new LevelPart(said, [new LevelText(new GraphBox(0, CardForms.Middle(height, line), width, line), says, step, FigureRole(said), TextSide.Centre)], default, false, default, default);
        }

        foreach (var step in steps)
        {
            if (wide(said.Widest, step) <= room)
            {
                return Of(Says(said), step);
            }
        }

        foreach (var step in steps)
        {
            if (wide(Bare(said), step) <= room)
            {
                return Of(FactValue.Plain(Bare(said)), step);
            }
        }

        return Of(FactValue.Plain(Bare(said)), AnswerType.Least);
    }

    /// <summary>Whether one Body line holds the whole name and the figure.</summary>
    private static bool InBody(double width, LevelSaid said, TextWidth wide, bool bare)
        => wide(said.Name, FamilyType.Body) + FamilySpace.ColumnGap + Full(said, FamilyType.BodyStrong, wide) <= width - (2 * CardForms.Side(bare));

    /// <summary>One Body line, centred on the height; where the whole name does not fit it, the Caption line that says it, then the short one in Body, else the figure alone.</summary>
    private static LevelPart Low(double width, double height, LevelSaid said, TextWidth wide, bool bare)
    {
        var side = CardForms.Side(bare);
        var (body, strong) = (FamilyType.Body, FamilyType.BodyStrong);
        var line = Math.Ceiling(body.LineHeight);
        var top = CardForms.Middle(height, line);
        var held = Full(said, strong, wide);
        var whole = InBody(width, said, wide, bare);
        if (!whole)
        {
            var strip = Strip(width, height, said, wide, bare);
            if (strip.Whole || wide(said.Short, body) + FamilySpace.ColumnGap + held > width - (2 * side))
            {
                return strip.Part ?? Alone(width, height, said, wide);
            }
        }

        // The rail first, then the button beside it: a wider line only adds.
        var right = width - side;
        GraphBox button = default;
        if (Presses(said) && LowRail(width - FamilyShape.SmallButton - FamilySpace.ColumnGap, said, wide, bare) >= LeastRail)
        {
            button = Square(right, top, line);
            right = button.X - FamilySpace.ColumnGap;
        }

        var name = whole ? said.Name : said.Short;
        var named = wide(name, body);
        var from = side + named + FamilySpace.ColumnGap;
        var rail = whole ? right - held - FamilySpace.ColumnGap - from : 0;
        var texts = new List<LevelText> { new(OnLine(side, named, top, body, body), FactValue.Plain(name), body, ColourRole.TextPrimary) };
        var glyph = Say(texts, said, strong, right - held, held, top, TextSide.End, wide);
        return new LevelPart(said, texts, rail >= LeastRail ? Rail(said, from, Math.Round(height / 2), rail) : default, Drags(said), button, glyph);
    }

    /// <summary>
    /// What a Body line <paramref name="width"/> wide leaves for its rail between the whole name and the figure: the Caption line has one only where
    /// this has, so a higher card never loses it.
    /// </summary>
    private static double LowRail(double width, LevelSaid said, TextWidth wide, bool bare)
        => width - (2 * CardForms.Side(bare)) - Full(said, FamilyType.BodyStrong, wide) - wide(said.Name, FamilyType.Body) - (2 * FamilySpace.ColumnGap);

    /// <summary>
    /// How a card of this size says the name over the figure: the name's wording and step, the figure's step, and whether a bar stands under them,
    /// each by the lines' own heights. Null: no name stands over the figure.
    /// </summary>
    private static (string Name, TypeStep Named, TypeStep Figure, bool Bar)? Stacked(double width, double height, LevelSaid said, TextWidth wide)
    {
        var (caption, strong) = (FamilyType.Caption, FamilyType.BodyStrong);
        var room = width - Clear;
        var (under, line) = (Math.Ceiling(caption.LineHeight), Math.Ceiling(strong.LineHeight));
        if (wide(said.Widest, CaptionStrong) > room || !Holds(height, 2 * under))
        {
            return null;
        }

        var figure = Holds(height, under + line) && wide(said.Widest, strong) <= room ? strong : CaptionStrong;
        var bar = Holds(height, under + line + FamilySpace.S1 + FamilyShape.Track);
        return wide(said.Name, caption) <= width - FamilyShape.PillPadding ? (said.Name, caption, figure, bar)
            : wide(said.Short, caption) <= room ? (said.Short, caption, figure, bar)
            : wide(said.Short, AnswerType.Least) <= room ? (said.Short, AnswerType.Least with { SemiBold = false }, figure, bar)
            : null;
    }

    /// <summary>The one centred form: the name over the figure over a bar; too narrow for a name, the figure alone.</summary>
    private static LevelPart Stack(double width, double height, LevelSaid said, TextWidth wide)
    {
        if (Stacked(width, height, said, wide) is not var (name, named, figure, bar))
        {
            return Alone(width, height, said, wide);
        }

        var (under, line) = (Math.Ceiling(FamilyType.Caption.LineHeight), Math.Ceiling(figure.LineHeight));
        var top = CardForms.Middle(height, under + line + (bar ? FamilySpace.S1 + FamilyShape.Track : 0));
        var texts = new List<LevelText> { new(OnLine(0, width, top, FamilyType.Caption, named), FactValue.Plain(name), named, ColourRole.TextSecondary, TextSide.Centre) };
        var glyph = Say(texts, said, figure, 0, width, top + under, TextSide.Centre, wide);
        return new LevelPart(
            said,
            texts,
            bar ? new GraphBox(FamilySpace.Inset, top + under + line + FamilySpace.S1, width - (2 * FamilySpace.Inset), FamilyShape.Track) : default,
            false,
            default,
            glyph);
    }

    /// <summary>The block: the figure leads.</summary>
    private static LevelPart Block(double width, LevelSaid said, TextWidth wide, bool bare)
    {
        var side = CardForms.Side(bare);
        var body = FamilyType.Body;
        var line = Math.Ceiling(body.LineHeight);
        var room = width - (2 * side);

        // The button stands where the whole name still does beside it.
        var beside = Presses(said) ? Whole(said, room - FamilyShape.SmallButton - FamilySpace.GlyphGap, wide) : null;
        var button = beside is null ? default : Square(width - side, FamilySpace.Inset, line);
        var step = beside ?? Whole(said, room, wide) ?? body;
        var named = Math.Min(room, wide(said.Name, step));

        // The word is a Title; a figure is the block's own size unless its widest does not stand in the card.
        var figure = said.State == LevelState.Muted || wide(said.Widest, FamilyType.Big28) > room ? FamilyType.Title : FamilyType.Big28;
        var held = Math.Min(room, said.State == LevelState.Muted ? wide(said.MutedWord, figure) : wide(said.Widest, figure));
        var base28 = CardForms.Of(BlockFigure) + Baseline(FamilyType.Big28);
        var texts = new List<LevelText> { new(OnLine(side, named, FamilySpace.Inset, body, step), FactValue.Plain(said.Name), step, ColourRole.TextPrimary) };
        var glyph = Say(texts, said, figure, side, held, base28 - Baseline(figure), TextSide.Start, wide);
        var from = side + held + FamilySpace.ColumnGap;
        Context(texts, said, new GraphBox(from, base28 - Baseline(FamilyType.Caption), width - side - from, Math.Ceiling(FamilyType.Caption.LineHeight)), wide, TextSide.End);

        return new LevelPart(said, texts, Rail(said, side, CardForms.Of(BlockRail), room), Drags(said), button, glyph);
    }
}
