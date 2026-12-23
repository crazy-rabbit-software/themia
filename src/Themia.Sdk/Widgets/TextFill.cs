namespace Themia.Core.Widgets;

/// <summary>[S-20760] How a wrapping text is set to fill a room: the width its lines are set at, at the text's own size, and the scale it is drawn at then.</summary>
public readonly record struct TextSet(double Width, double Scale);

/// <summary>
/// [S-20760] The one rule for words that wrap to their box (a person's own text, a title, a quote, the word clock's sentence;
/// WR-156..WR-158): set at the width at which the whole text, drawn as one block, is largest in the room. A text set wider takes
/// fewer lines, so its shape goes from a column to a line and one width suits the room best. Pure: the caller measures.
/// </summary>
public static class TextFill
{
    /// <summary>The widths tried: each halves what is left between a column and a line.</summary>
    private const int Steps = 12;

    /// <summary>The share of the largest size at which a text keeps the lines it was given (<c>held</c>): its own card's.</summary>
    public const double Hold = 0.8;

    /// <summary>
    /// The set for a room of <paramref name="width"/> by <paramref name="height"/>. <paramref name="least"/> is the longest
    /// word's width (a narrower set would break it), <paramref name="whole"/> the text's on one line, <paramref name="at"/> the
    /// block's own width and its ink's height with its lines set at a width, all at the text's own size. <paramref name="held"/>:
    /// the width its own card sets it at (0: none), kept while the text is at least <paramref name="hold"/> of the largest there,
    /// so the card it comes in is drawn as it always was and the lines stay from one size to the next.
    /// </summary>
    public static TextSet Fit(double width, double height, double least, double whole, Func<double, (double Width, double Height)> at, double held = 0, double hold = Hold)
    {
        ArgumentNullException.ThrowIfNull(at);
        if (!(width > 0) || !(height > 0) || !double.IsFinite(width) || !double.IsFinite(height))
        {
            return new TextSet(whole, 1);
        }

        var best = new TextSet(whole, 0);
        bool Tall(double set)
        {
            var (wide, tall) = at(set);
            var across = wide > 0 ? width / wide : double.PositiveInfinity;
            var down = tall > 0 ? height / tall : double.PositiveInfinity;
            var scale = Math.Min(across, down);
            if (double.IsFinite(scale) && scale > best.Scale)
            {
                best = new TextSet(set, scale);
            }

            return down < across;
        }

        if (held > 0)
        {
            _ = Tall(held);
        }

        var given = best;

        // On one line it fills the height, or its longest word fills the width: nothing between is larger.
        var (low, high) = (Math.Min(least, whole), whole);
        if (Tall(high) || !Tall(low))
        {
            return Chosen();
        }

        for (var i = 0; i < Steps && high - low > 0.5; i++)
        {
            var middle = (low + high) / 2;
            (low, high) = Tall(middle) ? (middle, high) : (low, middle);
        }

        return Chosen();

        TextSet Chosen() => given.Scale > 0 && given.Scale >= hold * best.Scale ? given : best.Scale > 0 ? best : new TextSet(whole, 1);
    }

    /// <summary>The pieces of <paramref name="text"/> a line never breaks inside: its words, and each character of a script written without spaces (Chinese, Japanese, Thai).</summary>
    public static IEnumerable<string> Words(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        foreach (var word in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var from = 0;
            for (var i = 0; i < word.Length; i++)
            {
                if (!Breaks(word[i]))
                {
                    continue;
                }

                if (i > from)
                {
                    yield return word[from..i];
                }

                yield return word[i].ToString();
                from = i + 1;
            }

            if (from < word.Length)
            {
                yield return word[from..];
            }
        }
    }

    private static bool Breaks(char c) => c is >= '\u0E00' and <= '\u0EFF' or >= '\u1000' and <= '\u109F' or >= '\u2E80' and <= '\u9FFF';
}
