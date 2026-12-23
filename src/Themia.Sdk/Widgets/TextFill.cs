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
    /// <summary>The sizes tried: each halves what is left between a line's and a column's.</summary>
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
        if (Tall(whole) || !Tall(Math.Min(least, whole)))
        {
            return Chosen();
        }

        // The larger it is drawn the narrower its lines are set and the more of them there are: one largest size holds the height.
        var beside = at(whole).Width - whole;
        var (low, high) = (width / (whole + beside), width / (Math.Min(least, whole) + beside));
        for (var i = 0; i < Steps; i++)
        {
            var middle = Math.Sqrt(low * high);
            var set = Math.Max(least, (width / middle) - beside);
            (low, high) = at(set).Height * middle <= height ? (middle, high) : (low, middle);
        }

        _ = Tall(Math.Max(least, (width / low) - beside));
        return Chosen();

        TextSet Chosen() => given.Scale > 0 && given.Scale >= hold * best.Scale ? given : best.Scale > 0 ? best : new TextSet(whole, 1);
    }

    /// <summary>The pieces of <paramref name="text"/> a line never breaks inside: its words (a hyphenated one's parts, each with its hyphen), and each character of a script written without spaces (Chinese, Japanese, Thai).</summary>
    public static IEnumerable<string> Words(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        foreach (var word in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var from = 0;
            for (var i = 0; i < word.Length; i++)
            {
                if (word[i] == '-' && i > from && i < word.Length - 1)
                {
                    yield return word[from..(i + 1)];
                    from = i + 1;
                    continue;
                }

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

    /// <summary>The first word of <paramref name="text"/>, with the ellipsis a cut puts after it where there are more.</summary>
    public static string First(string text)
    {
        var words = Words(text).Take(2).ToList();
        return words.Count == 0 ? string.Empty : words.Count == 1 ? words[0] : words[0] + Ellipsis;
    }

    /// <summary><paramref name="text"/> up to its first word <paramref name="fits"/> refuses, ending in the ellipsis; whole where it takes all; empty where it refuses the first.</summary>
    public static string Held(string text, Func<string, bool> fits)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(fits);
        var from = 0;
        foreach (var word in Words(text))
        {
            var at = text.IndexOf(word, from, StringComparison.Ordinal);
            if (!fits(word))
            {
                return at == 0 || text[..at].Trim().Length == 0 ? string.Empty : text[..at].TrimEnd().TrimEnd(',', ';', ':', '-') + Ellipsis;
            }

            from = at + word.Length;
        }

        return text;
    }

    /// <summary>As many whole words of <paramref name="text"/> as the lines take (<paramref name="fits"/>) with the ellipsis after them, ending in one that stands on a line with it (<paramref name="stands"/>); empty where the first does not.</summary>
    public static string Cut(string text, Func<string, bool> fits, Func<string, bool> stands)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(fits);
        ArgumentNullException.ThrowIfNull(stands);
        var ends = new List<(int End, string Word)>();
        var from = 0;
        foreach (var word in Words(text))
        {
            from = text.IndexOf(word, from, StringComparison.Ordinal) + word.Length;
            ends.Add((from, word));
        }

        static string Ended(string words) => words.TrimEnd(',', ';', ':', '-', '.', '\u2026') + Ellipsis;
        string At(int words) => Ended(text[..ends[words - 1].End]);
        var (low, high) = (0, ends.Count);
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            (low, high) = fits(At(middle)) ? (middle, high) : (low, middle - 1);
        }

        while (low > 0 && !stands(Ended(ends[low - 1].Word)))
        {
            low--;
        }

        return low == 0 ? string.Empty : At(low);
    }

    private const string Ellipsis = "\u2026";

    private static bool Breaks(char c) => c is >= '\u0E00' and <= '\u0EFF' or >= '\u1000' and <= '\u109F' or >= '\u2E80' and <= '\u9FFF';
}
