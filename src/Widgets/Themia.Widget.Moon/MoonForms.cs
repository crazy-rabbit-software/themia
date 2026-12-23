using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-20780] How the moon stands in its card.</summary>
public enum MoonForm
{
    /// <summary>The item a list draws: the kind's name over its line, the share at its end ([S-11120]).</summary>
    Row,

    /// <summary>The disc as tall as the card, its phase, the share and the next event beside it.</summary>
    Beside,

    /// <summary>The disc over the same lines.</summary>
    Stack,

    /// <summary>A strip: the disc, its phase and the share on one line.</summary>
    Line,

    /// <summary>The disc beside its phase over the share.</summary>
    NameBeside,

    /// <summary>The disc over its phase and the share.</summary>
    NameStack,

    /// <summary>The disc and the share.</summary>
    ShareLine,

    /// <summary>The disc over the share.</summary>
    ShareStack,

    /// <summary>The disc alone.</summary>
    Disc,
}

/// <summary>[S-20780] The widths of the moon's texts at their own steps, the language's widest: the phase, the share, the next event's name and its day.</summary>
public readonly record struct MoonWords(double Phase, double Share, double Next);

/// <summary>[S-20780] The form a card holds, its scale and the insets it keeps.</summary>
public readonly record struct MoonFit(MoonForm Form, double Scale, double InsetX, double InsetY)
{
    public bool Across => Form is MoonForm.Beside or MoonForm.NameBeside or MoonForm.Line or MoonForm.ShareLine;

    public bool Phase => Form is MoonForm.Beside or MoonForm.Stack or MoonForm.Line or MoonForm.NameBeside or MoonForm.NameStack;

    public bool Share => Form != MoonForm.Disc;

    public bool Next => Form is MoonForm.Beside or MoonForm.Stack;

    /// <summary>The disc's side at scale 1.</summary>
    public double Disc => MoonForms.DiscOf(Form);
}

/// <summary>
/// [S-20780] The moon's forms (WR-156, WR-157), over <see cref="FormFit"/>: the picture of its phase is the one thing, drawn as
/// large as its words leave it; the next full or new moon, the phase's name and the lit share are details, leaving in that
/// order. At its natural card it is the item it always was. Held to the language's widest phase and event. Pure.
/// </summary>
public static class MoonForms
{
    /// <summary>The disc over the lines, beside all of them, over the share alone, beside two of them, and on a line of text.</summary>
    public const double Tall = 96, Wide = 72, Over = 64, Half = 48, Small = 20;

    /// <summary>The least the item's line keeps before its share: the phase whole.</summary>
    public const double RowLeast = 220;

    public static TypeStep PhaseStep => FamilyType.BodyStrong;

    public static TypeStep ShareStep => FamilyType.Title;

    public static TypeStep NextStep => FamilyType.Caption;

    /// <summary>The gap after the disc across, and under it.</summary>
    public static double Gap(MoonForm form) => form is MoonForm.Beside ? FamilySpace.S4 : form is MoonForm.NameBeside ? FamilySpace.S3 : FamilySpace.S2;

    public static double DiscOf(MoonForm form) => form switch
    {
        MoonForm.Beside => Wide,
        MoonForm.NameBeside => Half,
        MoonForm.ShareStack => Over,
        MoonForm.Line or MoonForm.ShareLine => Small,
        _ => Tall,
    };

    /// <summary>The language's widest words.</summary>
    public static MoonWords Words(Locale locale)
    {
        var phase = Enum.GetValues<MoonPhaseName>().Max(n => HeroFit.Ems(MoonPhase.Label(locale, n)));
        var day = HeroFit.Ems(LocaleFormat.Date(locale, new DateOnly(2026, 9, 28), DateStyle.MonthDay));
        var next = Math.Max(day, new[] { MoonPhaseName.FullMoon, MoonPhaseName.NewMoon }.Max(n => HeroFit.Ems(MoonPhase.Label(locale, n))));
        return new MoonWords(phase * PhaseStep.FontSize, HeroFit.Ems(Formatting.Percent(locale, 1)) * ShareStep.FontSize, next * NextStep.FontSize);
    }

    public static MoonFit Fit(MoonWords words, double width, double height)
    {
        var forms = Enum.GetValues<MoonForm>();
        var needs = forms.Select(f => Need(words, f)).ToList();
        var chosen = FormFit.Fit(needs, width, height);
        var need = needs[chosen.Index];
        return new MoonFit(forms[chosen.Index], chosen.Scale, need.InsetAt(width), need.InsetAt(height));
    }

    /// <summary>What <paramref name="form"/> needs at its own size.</summary>
    public static FormNeed Need(MoonWords words, MoonForm form)
    {
        var disc = DiscOf(form);
        var lines = Math.Max(words.Phase, Math.Max(words.Share, words.Next));
        var named = Math.Max(words.Phase, words.Share);
        var all = PhaseStep.LineHeight + ShareStep.LineHeight + (2 * NextStep.LineHeight);
        return form switch
        {
            // The item's own room: its lead, its line and its share, on two lines of text.
            MoonForm.Row => new(4, RowLeast, 36, FamilyType.Caption.FontSize) { Reads = Small },
            MoonForm.Beside => new(4, disc + Gap(form) + lines, Math.Max(disc, all), NextStep.FontSize) { Reads = disc },
            MoonForm.Stack => new(4, Math.Max(disc, lines), disc + Gap(form) + all, NextStep.FontSize) { Reads = disc },
            MoonForm.Line => new(2, disc + Gap(form) + words.Phase + FamilySpace.S3 + words.Share, disc, PhaseStep.FontSize, disc) { Reads = disc },
            MoonForm.NameBeside => new(2, disc + Gap(form) + named, Math.Max(disc, PhaseStep.LineHeight + ShareStep.LineHeight), PhaseStep.FontSize) { Reads = disc },
            MoonForm.NameStack => new(2, Math.Max(disc, named), disc + Gap(form) + PhaseStep.LineHeight + ShareStep.LineHeight, PhaseStep.FontSize) { Reads = disc },
            MoonForm.ShareLine => new(1, disc + Gap(form) + words.Share, disc, ShareStep.FontSize, disc) { Reads = disc, Centred = true },
            MoonForm.ShareStack => new(1, Math.Max(disc, words.Share), disc + Gap(form) + ShareStep.LineHeight, ShareStep.FontSize) { Reads = disc, Centred = true },
            _ => new(0, disc, disc, 0, disc) { Centred = true },
        };
    }
}
