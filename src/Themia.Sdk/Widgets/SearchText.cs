using System.Globalization;
using System.Text;

namespace Themia.Core.Widgets;

/// <summary>[S-941] What is typed in a search and what it is held against, made alike: the widgets', the icons', the fonts' and the currencies'.</summary>
public static class SearchText
{
    /// <summary>
    /// [S-941] Lower case, diacritics stripped and ß folded, so "Wetter" and "wetter", "Größe" and
    /// "grosse" compare equal.
    /// </summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var lower = text.ToLowerInvariant();
        var builder = new StringBuilder(lower.Length);

        foreach (var c in lower)
        {
            // Already-decomposed input carries its accents as separate marks: drop them.
            var category = CharUnicodeInfo.GetUnicodeCategory(c);
            if (category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark)
            {
                continue;
            }

            if (c is >= 'À' and <= 'ſ' && Folds.TryGetValue(c, out var plain))
            {
                builder.Append(plain);
                continue;
            }

            builder.Append(c);
        }

        return builder.ToString().Trim();
    }

    /// <summary>
    /// Accented Latin letters and their plain spelling. A table rather than
    /// <see cref="string.Normalize(NormalizationForm)"/>: the app runs with invariant globalization,
    /// where decomposing a precomposed "ü" is a no-op, so the accent would never come off. Latin-1 and
    /// Latin Extended-A cover the nine languages the app is being translated into.
    /// </summary>
    private static readonly Dictionary<char, string> Folds = BuildFolds();

    private static Dictionary<char, string> BuildFolds()
    {
        (string Accented, string Plain)[] groups =
        [
            ("àáâãäåāăą", "a"), ("çćĉċč", "c"), ("ďđð", "d"), ("èéêëēĕėęě", "e"), ("ĝğġģ", "g"),
            ("ĥħ", "h"), ("ìíîïĩīĭįıİ", "i"), ("ĵ", "j"), ("ķĸ", "k"), ("ĺļľŀł", "l"), ("ñńņňŉŋ", "n"),
            ("òóôõöøōŏő", "o"), ("ŕŗř", "r"), ("śŝşšſ", "s"), ("ţťŧ", "t"), ("ùúûüũūŭůűų", "u"),
            ("ŵ", "w"), ("ýÿŷ", "y"), ("źżž", "z"), ("ß", "ss"), ("æ", "ae"), ("œ", "oe"), ("þ", "th"),
            ("ĳ", "ij"),
        ];

        var folds = new Dictionary<char, string>();
        foreach (var (accented, plain) in groups)
        {
            foreach (var c in accented)
            {
                folds[c] = plain;
            }
        }

        return folds;
    }

    /// <summary>[S-941] The words of <paramref name="text"/>, normalised: anything that is not a letter or a digit is between two.</summary>
    public static IReadOnlyList<string> Words(string? text)
    {
        var words = new List<string>();
        var word = new StringBuilder();
        foreach (var c in Normalize(text))
        {
            if (IsWordChar(c))
            {
                word.Append(c);
            }
            else if (word.Length > 0)
            {
                words.Add(word.ToString());
                word.Clear();
            }
        }

        if (word.Length > 0)
        {
            words.Add(word.ToString());
        }

        return words;
    }

    private static bool IsWordChar(char c) => CharUnicodeInfo.GetUnicodeCategory(c) switch
    {
        UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter
            or UnicodeCategory.ModifierLetter or UnicodeCategory.OtherLetter
            or UnicodeCategory.DecimalDigitNumber or UnicodeCategory.LetterNumber or UnicodeCategory.OtherNumber => true,
        _ => false,
    };
}
