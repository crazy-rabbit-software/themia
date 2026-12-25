using Themia.Core.Widgets;

namespace Themia.Widget.Header;

/// <summary>
/// [S-9600] [S-21300] What a header says and the rules of its texts (one line, at most <see cref="MostText"/> characters; a glyph
/// one Segoe Fluent character). Where it stands is <see cref="HeaderArrangement"/>'s.
/// </summary>
public static class HeaderText
{
    /// <summary>The longest title or caption kept: a header is a line, never a paragraph.</summary>
    public const int MostText = 80;

    /// <summary>[S-9600] [S-9604] What the header says: its title (empty: <paramref name="untitled"/>, quiet, so a new one is never a blank strip), its glyph, the place's city and its caption.</summary>
    public static HeaderWords Said(HeaderConfig config, string untitled)
    {
        ArgumentNullException.ThrowIfNull(config);
        var none = string.IsNullOrWhiteSpace(config.Text);
        return new HeaderWords(none ? untitled : config.Text, config.Glyph, config.PlaceLabel ?? string.Empty, config.Caption.Trim()) { Untitled = none };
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

    /// <summary>[S-23700] A title as typed over the one that stands: nothing, or <paramref name="untitled"/> (the quiet word it opened with) left as it is, is none.</summary>
    public static string Typed(string? typed, string untitled)
        => Clean(typed) is var clean && string.Equals(clean, untitled, StringComparison.Ordinal) ? string.Empty : clean;

    /// <summary>[S-9602] Whether <paramref name="glyph"/> is none or one Segoe Fluent glyph (one private-use character).</summary>
    public static bool IsGlyph(string? glyph)
        => string.IsNullOrEmpty(glyph) || (glyph.Length == 1 && glyph[0] is >= '\uE000' and <= '\uF8FF');
}
