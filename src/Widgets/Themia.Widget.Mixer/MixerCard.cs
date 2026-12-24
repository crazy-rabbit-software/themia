using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.Mixer;

/// <summary>[S-21020] A mixer too small for its list: its texts, its apps' icons (the first of the heard, in their order) and the speaker of one that has none.</summary>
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

    /// <summary>Whether a card is too small for a title bar and an app under it.</summary>
    public static bool IsSmall(double width, double height) => height < CardForms.Head || width < CardForms.Narrow;

    /// <summary>[S-21021] Whether the list keeps to the apps that are heard: a card too low for all of them says the question's answer first.</summary>
    public static bool OnlyHeard(double height) => height < CardForms.Of(100);

    /// <summary>[S-21021] Whether a list <paramref name="width"/> wide draws Compact lines whatever was chosen: a name over a slider does not stand in it. Not measured yet: no.</summary>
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

    /// <summary>The small card with <paramref name="heard"/> apps heard, <paramref name="title"/> the mixer's name (its own, once renamed), <paramref name="pictures"/> whether an app shown has an icon: without one the count is said, never a row of one glyph; <paramref name="problem"/> why there is no sound to list (no device), said where it stands whole.</summary>
    public static MixerSmallPlan Small(double width, double height, TextWidth wide, bool bare, string title, int heard, bool pictures, string? problem = null)
    {
        ArgumentNullException.ThrowIfNull(wide);
        var (caption, strong) = (FamilyType.Caption, FamilyType.BodyStrong);
        var under = Math.Ceiling(caption.LineHeight);
        var icon = FamilyShape.Icon;
        LevelText Middle(double y, string text, TypeStep step, ColourRole role)
            => new(new GraphBox(0, y, width, Math.Ceiling(step.LineHeight)), FactValue.Plain(text), step, role, TextSide.Centre);

        // The reason stands from the width in which the line has it beside the name: said in a lower card it would be lost in a higher one.
        var why = problem is not null && (2 * CardForms.Side(bare)) + wide(title, strong) + FamilySpace.GlyphGap + wide(problem, caption) <= width;
        var words = heard > 0 ? Says(heard) : why ? problem! : MixerStr.Mixer_NoSound.Text();
        if (height >= CardForms.Head)
        {
            // The one centred stack: the count over its word, or the two words of none.
            var number = LocaleFormat.Integer(heard);
            var word = MixerStr.Mixer_PlayingWord.Text();
            if (heard > 0 && wide(word, caption) <= width)
            {
                var title20 = FamilyType.Title;
                var top = CardForms.Middle(height, Math.Ceiling(title20.LineHeight) + under);
                return new MixerSmallPlan([Middle(top, number, title20, ColourRole.TextPrimary), Middle(top + Math.Ceiling(title20.LineHeight), word, caption, ColourRole.TextSecondary)], [], default);
            }

            if (heard == 0 && words.Split(' ').All(w => wide(w, caption) <= width))
            {
                var lines = wide(words, caption) > width ? 2 : 1;
                var text = Middle(CardForms.Middle(height, lines * under), words, caption, ColourRole.TextSecondary);
                return new MixerSmallPlan([text with { Box = text.Box with { Height = lines * under }, Wraps = lines > 1 }], [], default);
            }
        }
        else if (height >= CardForms.Row)
        {
            var side = CardForms.Side(bare);
            var line = Math.Ceiling(strong.LineHeight);
            var name = wide(title, strong);

            // None: "No app is playing" where it stands beside the name, else the shorter words, so the name is not lost to it.
            var says = problem is not null || (heard == 0 && (2 * side) + name + FamilySpace.GlyphGap + wide(Says(0), caption) > width) ? words : Says(heard);
            var count = wide(says, caption);
            var middle = CardForms.Middle(height, line);
            if (width >= CardForms.Of(120) && (2 * side) + name + FamilySpace.GlyphGap + count <= width)
            {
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
        }

        if (width >= CardForms.Head && wide(words, caption) <= width)
        {
            return new MixerSmallPlan([Middle(CardForms.Middle(height, under), words, caption, heard == 0 ? ColourRole.TextSecondary : ColourRole.TextPrimary)], [], default);
        }

        if (heard > 0 && !pictures)
        {
            return new MixerSmallPlan([Middle(CardForms.Middle(height, under), LocaleFormat.Integer(heard), caption with { SemiBold = true }, ColourRole.TextPrimary)], [], default);
        }

        // Too small for words: the icons of the apps that are heard, or the speaker.
        var fit = Math.Min(heard, width >= (2 * icon) + IconGap ? 2 : 1);
        var from = CardForms.Middle(width, (Math.Max(1, fit) * (icon + IconGap)) - IconGap);
        var boxes = Enumerable.Range(0, Math.Max(1, fit)).Select(i => new GraphBox(from + (i * (icon + IconGap)), CardForms.Middle(height, icon), icon, icon)).ToList();
        return heard == 0 ? new MixerSmallPlan([], [], boxes[0]) : new MixerSmallPlan([], boxes, default);
    }
}
