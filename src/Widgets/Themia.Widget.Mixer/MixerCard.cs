using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.Mixer;

/// <summary>[S-21020] A mixer too small for its list: its texts, its apps' icons (the first of the heard, in their order) and its glyph: the mixer's own before or in place of the number, the speaker where none is heard.</summary>
public sealed record MixerSmallPlan(IReadOnlyList<LevelText> Texts, IReadOnlyList<GraphBox> Icons, GraphBox Glyph);

/// <summary>
/// [S-21020] The mixer's forms by its card's size: under 60 high or 100 wide it says how many apps play, with their icons where they fit;
/// from there the title bar stands over the list, under 100 high with the apps that are heard alone. Pure.
/// </summary>
public static class MixerCard
{
    /// <summary>The most icons before the count.</summary>
    private const int MostIcons = 3;

    /// <summary>Between two icons that stand alone in a tiny card.</summary>
    private const double IconGap = FamilyShape.Stroke;

    /// <summary>
    /// Whether a card is too small for a title bar and an app under it. The app's row may be cut by the card's foot as long as what is in it stands
    /// whole: only the bare room under its button goes, so a 60 high card at a scale of 1.05 (57) keeps its app.
    /// </summary>
    public static bool IsSmall(double width, double height)
        => height < CardForms.Of(HeadLayout.NaturalBand + CardForms.Middle(MixerLayout.Line, FamilyShape.SmallButton) + FamilyShape.SmallButton) || width < CardForms.Narrow;

    /// <summary>[S-21021] Whether the list keeps to the apps that are heard: a card too low for all of them says the question's answer first.</summary>
    public static bool OnlyHeard(double height) => height < CardForms.Of(100);

    /// <summary>[S-21021] Whether a list <paramref name="width"/> wide draws Compact lines whatever was chosen: the large icon leaves its slider too little. Not measured yet: no.</summary>
    public static bool OnlyLines(double width) => width > 0 && width < CardForms.Of(150);

    /// <summary>[S-21021] What the title bar of a card <paramref name="width"/> wide says at its end: how many apps play, in words where they stand beside the <paramref name="title"/>, from the width the line of a low card has them (<see cref="Small"/>), else the number alone; none: nothing.</summary>
    public static string Trail(double width, string title, int heard, TextWidth wide)
    {
        ArgumentNullException.ThrowIfNull(wide);
        var room = width - (2 * FamilySpace.Inset) - wide(title, FamilyType.BodyStrong) - FamilySpace.GlyphGap;
        return heard == 0 ? string.Empty : wide(Says(heard), FamilyType.Caption) <= room ? Says(heard) : LocaleFormat.Integer(heard);
    }

    /// <summary>"3 playing"; none: "No app is playing".</summary>
    public static string Says(int heard) => heard == 0 ? MixerStr.Mixer_NoneShort.Text() : MixerStr.Mixer_CountPlaying.Plural(heard);

    /// <summary>
    /// The small card with <paramref name="heard"/> apps heard, <paramref name="title"/> the mixer's name (its own, once renamed),
    /// <paramref name="pictures"/> whether an app shown has an icon. It draws a plate on every ground, so its words keep the inset on a transparent
    /// one too. A number never stands without what it counts: "playing" beside or under it, else the mixer's glyph before it.
    /// </summary>
    public static MixerSmallPlan Small(double width, double height, TextWidth wide, string title, int heard, bool pictures)
    {
        ArgumentNullException.ThrowIfNull(wide);
        if (Named(width, height, wide, title, heard, pictures) is { } named)
        {
            return named;
        }

        return heard == 0 ? None(width, height, wide) : Counted(width, height, wide, heard) ?? Marked(width, height, wide, heard, pictures);
    }

    private static LevelText Middle(double width, double y, string text, TypeStep step, ColourRole role)
        => new(new GraphBox(0, y, width, Math.Ceiling(step.LineHeight)), FactValue.Plain(text), step, role, TextSide.Centre);

    /// <summary>Whether <paramref name="lines"/> stand in <paramref name="height"/> with a centred form's inset over and under them, 4 at least.</summary>
    private static bool Holds(double height, double lines) => lines + (2 * Math.Max(FamilySpace.S1, FamilySpace.CentredInsetAt(height))) <= height;

    /// <summary>The low card's line: the mixer's name and what plays; null where they do not stand beside each other.</summary>
    private static MixerSmallPlan? Named(double width, double height, TextWidth wide, string title, int heard, bool pictures)
    {
        if (height < CardForms.Row || !IsSmall(width, height) || width < CardForms.Narrow)
        {
            return null;
        }

        var (caption, strong, icon) = (FamilyType.Caption, FamilyType.BodyStrong, FamilyShape.Icon);
        var (name, under) = (wide(title, strong), Math.Ceiling(caption.LineHeight));

        // None: "No app is playing" where it stands beside the name, else the shorter words, and the sides give way before the name does.
        var says = heard == 0 && (2 * FamilySpace.Inset) + name + FamilySpace.GlyphGap + wide(Says(0), caption) > width ? MixerStr.Mixer_NoSound.Text() : Says(heard);
        var count = wide(says, caption);
        var side = Math.Min(FamilySpace.Inset, Math.Floor((width - name - FamilySpace.GlyphGap - count) / 2));
        if (side < (heard == 0 ? FamilySpace.S1 : FamilySpace.Inset))
        {
            return null;
        }

        var line = Math.Ceiling(strong.LineHeight);
        var middle = CardForms.Middle(height, line);
        var icons = new List<GraphBox>();
        var x = width - side - count - FamilySpace.GlyphGap;
        var many = pictures && width >= CardForms.Of(260) ? Math.Min(MostIcons, heard) : 0;
        many = Math.Min(many, (int)Math.Max(0, Math.Floor((x - side - name - FamilySpace.GlyphGap) / (icon + FamilySpace.S1))));
        for (var i = 0; i < many; i++)
        {
            icons.Add(new GraphBox(x - ((many - i) * (icon + FamilySpace.S1)) + FamilySpace.S1, CardForms.Middle(height, icon), icon, icon));
        }

        // The words stand on the name's line of letters: a Caption's are three higher in their box than a Body's.
        var drop = Math.Round((strong.LineHeight - caption.LineHeight) * 0.81);
        return new MixerSmallPlan(
            [
                new LevelText(new GraphBox(side, middle, name, line), FactValue.Plain(title), strong, ColourRole.TextPrimary),
                new LevelText(new GraphBox(width - side - count, middle + drop, count, under), FactValue.Plain(says), caption, ColourRole.TextSecondary, TextSide.End),
            ],
            icons,
            default);
    }

    /// <summary>No app is heard: "No sound" on one line or two, else the speaker.</summary>
    private static MixerSmallPlan None(double width, double height, TextWidth wide)
    {
        var (words, room) = (MixerStr.Mixer_NoSound.Text(), width - FamilySpace.S1);
        foreach (var step in new[] { FamilyType.Caption, AnswerType.Least with { SemiBold = false } })
        {
            var under = Math.Ceiling(step.LineHeight);
            var lines = wide(words, step) <= room ? 1 : height >= CardForms.Head && words.Split(' ').All(w => wide(w, step) <= room) ? 2 : 0;
            if (lines > 0)
            {
                var text = Middle(width, CardForms.Middle(height, lines * under), words, step, ColourRole.TextSecondary);
                return new MixerSmallPlan([text with { Box = text.Box with { Height = lines * under }, Wraps = lines > 1 }], [], default);
            }
        }

        return new MixerSmallPlan([], [], new GraphBox(CardForms.Middle(width, FamilyShape.Icon), CardForms.Middle(height, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon));
    }

    /// <summary>The number with its word: over it where the card is high enough, else before it on one line; at 12, else at 9. Null: neither fits.</summary>
    private static MixerSmallPlan? Counted(double width, double height, TextWidth wide, int heard)
    {
        var (caption, least, room) = (FamilyType.Caption, AnswerType.Least with { SemiBold = false }, width - FamilySpace.S1);
        var (number, word, words) = (LocaleFormat.Integer(heard), MixerStr.Mixer_PlayingWord.Text(), Says(heard));

        MixerSmallPlan? Over(TypeStep figure)
        {
            var step = wide(word, caption) <= room ? caption : least;
            var (tall, under) = (Math.Ceiling(figure.LineHeight), Math.Ceiling(step.LineHeight));
            if (wide(word, step) > room || wide(number, figure) > room || !Holds(height, tall + under))
            {
                return null;
            }

            var top = CardForms.Middle(height, tall + under);
            return new MixerSmallPlan([Middle(width, top, number, figure, ColourRole.TextPrimary), Middle(width, top + tall, word, step, ColourRole.TextSecondary)], [], default);
        }

        MixerSmallPlan? Beside(TypeStep step)
            => wide(words, step) <= room ? new MixerSmallPlan([Middle(width, CardForms.Middle(height, Math.Ceiling(step.LineHeight)), words, step, ColourRole.TextPrimary)], [], default) : null;

        return Over(FamilyType.Title) ?? Beside(caption) ?? Over(FamilyType.BodyStrong) ?? Over(caption with { SemiBold = true }) ?? Beside(least);
    }

    /// <summary>Too small for words: the icons of the apps that are heard; with none known the mixer's glyph, the number after it where both fit.</summary>
    private static MixerSmallPlan Marked(double width, double height, TextWidth wide, int heard, bool pictures)
    {
        var icon = FamilyShape.Icon;
        GraphBox Mark(double x) => new(x, CardForms.Middle(height, icon), icon, icon);
        if (pictures)
        {
            var fit = Math.Min(heard, width >= (2 * icon) + IconGap ? 2 : 1);
            var from = CardForms.Middle(width, (fit * (icon + IconGap)) - IconGap);
            return new MixerSmallPlan([], [.. Enumerable.Range(0, fit).Select(i => Mark(from + (i * (icon + IconGap))))], default);
        }

        var (step, number) = (FamilyType.Caption with { SemiBold = true }, LocaleFormat.Integer(heard));
        var said = wide(number, step);
        var all = icon + FamilySpace.S1 + said;
        if (all > width - FamilySpace.S1)
        {
            return new MixerSmallPlan([], [], Mark(CardForms.Middle(width, icon)));
        }

        var x = CardForms.Middle(width, all);
        var line = Math.Ceiling(step.LineHeight);
        return new MixerSmallPlan([new LevelText(new GraphBox(x + all - said, CardForms.Middle(height, line), said, line), FactValue.Plain(number), step, ColourRole.TextPrimary)], [], Mark(x));
    }
}
