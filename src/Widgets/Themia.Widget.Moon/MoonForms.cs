using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-20780] How the moon stands in its card.</summary>
public enum MoonForm
{
    /// <summary>The disc alone.</summary>
    Disc,

    /// <summary>The disc and the share after it.</summary>
    ShareLine,

    /// <summary>The disc over the share.</summary>
    ShareStack,

    /// <summary>A strip: the disc, its phase and the share on one line.</summary>
    Line,

    /// <summary>The disc beside its phase over the share.</summary>
    NameBeside,

    /// <summary>The same, the phase on two lines.</summary>
    NameWrapped,

    /// <summary>A small disc over its phase, on two lines, and the share.</summary>
    NameStack,

    /// <summary>A large disc over them.</summary>
    NameTall,

    /// <summary>The disc as tall as the card beside its phase, the share and the next event.</summary>
    Beside,

    /// <summary>The disc over the same lines.</summary>
    Stack,

    /// <summary>The item a list draws: the kind's name over its line, the share at its end ([S-11120]), in a card about as tall as a new one.</summary>
    Row,
}

/// <summary>[S-20780] The widths of the moon's texts for each DIP of their size, the language's widest: the phase, its longest word, the share, the next event with its day.</summary>
public readonly record struct MoonWords(double Phase, double Word, double Share, double Next);

/// <summary>[S-20780] What a form draws at scale 1: the disc's side, the gap after it, and the steps of its words (null: not said).</summary>
public sealed record MoonLook(int Says, double Disc, double Gap, bool Across = false, TypeStep? Phase = null, TypeStep? Share = null, TypeStep? Next = null, bool Wrapped = false);

/// <summary>[S-20780] The form a card holds, its scale and the insets it keeps.</summary>
public readonly record struct MoonFit(MoonForm Form, double Scale, double InsetX, double InsetY);

/// <summary>
/// [S-20780] The moon's forms (WR-156, WR-157), over <see cref="FormGrowth"/>: the picture of its phase is the one thing; the lit share, the
/// phase's name and the next full or new moon join it in that order and stay. A card about as tall as a new one and as wide is
/// the item it always was. Held to the language's widest phase and event. Pure.
/// </summary>
public static class MoonForms
{
    /// <summary>The height up to which a card as wide as a new one is a row: from there every word beside the disc is as large as the row's.</summary>
    public const double RowUnder = 96;

    /// <summary>The gap between a strip's words.</summary>
    public const double WordGap = FamilySpace.S3;

    public static MoonLook Of(MoonForm form) => form switch
    {
        MoonForm.ShareLine => new(1, 24, 2, Across: true, Share: FamilyType.BodyStrong),
        MoonForm.ShareStack => new(1, 31, 2, Share: FamilyType.BodyStrong),
        MoonForm.Line => new(2, 20, FamilySpace.S2, Across: true, FamilyType.BodyStrong, FamilyType.Body),
        MoonForm.NameBeside => new(2, 48, FamilySpace.S3, Across: true, FamilyType.BodyStrong, FamilyType.Title),
        MoonForm.NameWrapped => new(2, 56, FamilySpace.S3, Across: true, FamilyType.BodyStrong, FamilyType.Body, Wrapped: true),
        MoonForm.NameStack => new(2, 36, FamilySpace.S1, Phase: FamilyType.BodyStrong, Share: FamilyType.Body, Wrapped: true),
        MoonForm.NameTall => new(2, 64, FamilySpace.S2, Phase: FamilyType.BodyStrong, Share: FamilyType.Body, Wrapped: true),
        MoonForm.Beside => new(3, 84, FamilySpace.S4, Across: true, FamilyType.Title, FamilyType.Big28, FamilyType.Body),
        MoonForm.Stack => new(3, 96, FamilySpace.S2, Phase: FamilyType.Title, Share: FamilyType.Big28, Next: FamilyType.Body),
        _ => new(0, 20, 0),
    };

    /// <summary>The language's widest words; <paramref name="ems"/>: a text's width as it is drawn, for each DIP of its size (else the family's widest advances).</summary>
    public static MoonWords Words(Locale locale, Func<string, double>? ems = null)
    {
        ems ??= HeroFit.Ems;
        var names = Enum.GetValues<MoonPhaseName>().Select(n => MoonPhase.Label(locale, n)).ToList();
        var day = LocaleFormat.Date(locale, new DateOnly(2026, 9, 28), DateStyle.MonthDay);
        return new MoonWords(
            names.Max(ems),
            names.SelectMany(TextFill.Words).Max(ems),
            ems(Share(locale, 1)),
            new[] { MoonPhaseName.FullMoon, MoonPhaseName.NewMoon }.Max(n => ems($"{MoonPhase.Label(locale, n)} \u00B7 {day}")));
    }

    /// <summary>The lit share, spelled as the item spells it.</summary>
    public static string Share(Locale locale, double lit)
    {
        var end = ItemEnd.Percent(locale, lit);
        return $"{end.Value}{end.Unit}";
    }

    /// <summary>The form for a card; <paramref name="natural"/>: a new one's.</summary>
    public static MoonFit Fit(MoonWords words, double width, double height, (double Width, double Height) natural, Func<double, double> inset)
    {
        ArgumentNullException.ThrowIfNull(inset);
        var (x, y) = (inset(width), inset(height));
        if (width >= natural.Width - Cell && height >= natural.Height - Cell && height < RowUnder)
        {
            return new MoonFit(MoonForm.Row, 1, x, y);
        }

        var forms = Enum.GetValues<MoonForm>().Where(f => f != MoonForm.Row).ToArray();
        var grown = FormGrowth.Fit([.. forms.Select(f => Grow(words, f))], width, height, inset);
        return new MoonFit(forms[grown.Index], grown.Size / Of(forms[grown.Index]).Disc, x, y);
    }

    /// <summary>A grid cell: a card this much under a new one is still the row.</summary>
    private const double Cell = 10;

    private static GrowForm Grow(MoonWords words, MoonForm form)
    {
        // A strip joins where its words have their own size: a card a little taller has the larger disc beside two lines there.
        var look = Of(form);
        return GrowForm.Of(look.Says, Need(words, form), look.Disc, across: form == MoonForm.Line ? 1 : 0);
    }

    /// <summary>The width the phase is set at in a form that wraps it.</summary>
    public static double Set(MoonWords words, MoonLook look) => Math.Ceiling(words.Word * (look?.Phase?.FontSize ?? 0)) + 1;

    /// <summary>What <paramref name="form"/> needs at its own size.</summary>
    public static FormNeed Need(MoonWords words, MoonForm form)
    {
        var look = Of(form);
        var phase = look.Phase is { } p ? (Width: look.Wrapped ? Set(words, look) : words.Phase * p.FontSize, Height: p.LineHeight * (look.Wrapped ? 2 : 1)) : default;
        var share = look.Share is { } s ? (Width: words.Share * s.FontSize, Height: s.LineHeight) : default;
        var next = look.Next is { } n ? (Width: words.Next * n.FontSize, Height: n.LineHeight) : default;
        double[] sizes = [.. new[] { look.Phase, look.Share, look.Next }.OfType<TypeStep>().Select(t => t.FontSize)];
        var text = sizes.Length > 0 ? sizes.Min() : 0;
        if (form is MoonForm.Line or MoonForm.ShareLine)
        {
            return new FormNeed(look.Says, look.Disc + look.Gap + phase.Width + (phase.Width > 0 ? WordGap : 0) + share.Width, look.Disc, text, look.Disc);
        }

        var wide = Math.Max(phase.Width, Math.Max(share.Width, next.Width));
        var last = look.Next ?? look.Share;
        var tall = phase.Height + share.Height + next.Height - (last is { } foot ? LineInk.Of(foot).Under : 0);
        return look.Across
            ? new FormNeed(look.Says, look.Disc + look.Gap + wide, Math.Max(look.Disc, tall), text, look.Disc)
            : new FormNeed(look.Says, Math.Max(look.Disc, wide), look.Disc + look.Gap + tall, text, look.Disc);
    }
}
