using Themia.App.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.Widget.Header;

/// <summary>
/// [S-9601] The Header widget mapped to the text base's record (<see cref="TextFace"/>, <see cref="TextShown"/>): no layout of
/// its own. Its face is the text base's with its own type ([S-14946]: the name in BodyStrong at the secondary level, a 16 glyph
/// and its 8, the caption the line under in Caption, tertiary), its own lead ([S-14947]: the config's icon, none without one),
/// its strip's band ([S-14948]: what the strip leaves round its line's size, 11 at 36) and its line kept at its own size
/// ([S-14949]: a title longer than the card cut with its ellipsis, never shrunk). Its card is a thin strip, as a card's header
/// was: the card's inset over it, one line of 20 (the family's header line), one Caption line more with a caption, and the
/// header's gap of 4 under it to the content of the mate it heads; any width from <see cref="Narrowest"/> to
/// <see cref="Widest"/>, the height its lines state (the relaxed range, [S-12411], lets it be stretched). Here too the text
/// rules of its config (one line, at most <see cref="MostText"/> characters; a glyph one Segoe Fluent character).
/// </summary>
public static class HeaderText
{
    /// <summary>[S-9600] The header as a text kind: its glyph the add page's, no lead of its own (the config's icon leads), opening nothing.</summary>
    public static TextKind Kind { get; } = new(
        "header",
        "header",
        Glyphs.Font,
        HeaderStr.Header_Label.Local(),
        HeaderStr.Header_Desc.Local(),
        ["title", "heading", "label", "caption", "group title"],
        () => new HeaderConfig())
    {
        Lead = false,
        Tone = TextTone.Secondary,
    };

    /// <summary>[S-9601] [S-14946] The family's header look as the text base's type: BodyStrong secondary, a 16 glyph, the caption in Caption, tertiary.</summary>
    public static TextType Type { get; } = new(FamilyType.BodyStrong, ColourRole.TextSecondary, FamilyShape.Icon, FamilyType.Caption, ColourRole.TextTertiary);

    /// <summary>The least width: the glyph and a short word.</summary>
    public const double Narrowest = 96;

    /// <summary>A new one's width: a group's.</summary>
    public const double NaturalWidth = 240;

    /// <summary>The widest: across a row of large widgets.</summary>
    public const double Widest = 960;

    /// <summary>The longest title or caption kept: a header is a line, never a paragraph.</summary>
    public const int MostText = 80;

    /// <summary>The strip's height: the inset, the line, a caption's line if any, the header's gap.</summary>
    public static double Height(bool caption)
        => FamilySpace.Inset + FamilySpace.HeaderLine + (caption ? FamilyType.Caption.LineHeight : 0) + FamilySpace.HeaderGap;

    /// <summary>
    /// [S-14307] [S-14948] The band over and under the line: what the natural strip (<see cref="Height"/>) leaves round a
    /// line's ink (its title's size, its capitals over a descender), so the line stands at its own size there (11).
    /// </summary>
    public static double Band => (Height(caption: false) - Type.Step.FontSize) / 2;

    /// <summary>
    /// [S-9601] The face for <paramref name="config"/>: one line on the header's type, led by its icon while it has one, its
    /// caption the line under while it has one, in the strip's band, kept at its own size.
    /// </summary>
    public static TextFace Face(HeaderConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return new TextFace(1, Lead: config.Glyph.Length > 0)
        {
            Type = Type,
            Glyph = config.Glyph,
            Under = config.HasCaption,
            Band = Band,
            Keeps = true,
        };
    }

    /// <summary>
    /// [S-9600] [S-9604] What the face shows: the title (empty: <paramref name="untitled"/>, so a new one is never a blank strip)
    /// with the place's city after it while it holds one ("Weather · Zürich"), the caption under it.
    /// </summary>
    public static TextShown Shown(HeaderConfig config, string untitled)
    {
        ArgumentNullException.ThrowIfNull(config);
        var title = string.IsNullOrWhiteSpace(config.Text) ? untitled : config.Text;
        if (config.PlaceLabel is { } place)
        {
            title = $"{title} · {place}";
        }

        return new TextShown(title) { Under = config.Caption };
    }

    /// <summary>[S-9601] The sizing: any width in range, the height its lines take; [S-17100] a taller card at most its line's shape at its width.</summary>
    public static WidgetSizing Sizing(HeaderConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var height = Height(config.HasCaption);
        return WidgetSizing.Range(new(Narrowest, height), new(NaturalWidth, height), new(Widest, height)).ScalesAsOne();
    }

    /// <summary>Text as stored: one line (breaks become spaces), trimmed, at most <see cref="MostText"/> characters.</summary>
    public static string Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var line = string.Join(' ', text.Split(['\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).Trim();
        return line.Length <= MostText ? line : line[..MostText].TrimEnd();
    }

    /// <summary>[S-9602] Whether <paramref name="glyph"/> is none or one Segoe Fluent glyph (one private-use character).</summary>
    public static bool IsGlyph(string? glyph)
        => string.IsNullOrEmpty(glyph) || (glyph.Length == 1 && glyph[0] is >= '' and <= '');
}
