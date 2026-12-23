namespace Themia.Sdk.Cards;

/// <summary>
/// [S-21005] What a ruler lays out to learn how wide a text is drawn. A text block leaves the spaces at a line's end out of its width, a no-break
/// one too, while the next piece of a line stands after them: such a text is measured with a mark after its last space, and the mark's own width
/// taken off again. Pure.
/// </summary>
public static class RuledText
{
    /// <summary>The mark: a letter that kerns with no space.</summary>
    public const string Mark = "|";

    /// <summary>Whether <paramref name="text"/> ends in a space of any kind, which its block would not count.</summary>
    public static bool EndsOpen(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Length > 0 && char.IsWhiteSpace(text[^1]);
    }

    /// <summary>
    /// The width of <paramref name="text"/>, whole DIPs, every space in it counted; <paramref name="laid"/> lays a text out and tells its unrounded
    /// width without the spaces at its end.
    /// </summary>
    public static double Wide(string text, Func<string, double> laid)
    {
        ArgumentNullException.ThrowIfNull(laid);
        return Math.Ceiling(EndsOpen(text) ? laid(text + Mark) - laid(Mark) : laid(text));
    }
}
