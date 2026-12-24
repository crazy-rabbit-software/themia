using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;

namespace Themia.Sdk.Facts;

/// <summary>
/// [S-22240] A part of a whole in bytes as a one-fact card says it, so the figure, its short form, its limit, the rest and a partner row
/// never disagree. Beside its whole the part is in the whole's unit ("2.2 of 8 GB"), a small one with two decimals ("0.04 of 1.8 TB"), so
/// the pair's form never follows its digits; alone it has its own ("38 GB"). Pure.
/// </summary>
public static class FactBytes
{
    private const double Step = 1024;

    /// <summary>From here a part has one decimal in the whole's unit ("1.0"); under it two.</summary>
    private const double Tenths = 0.95;

    /// <summary>Stands for the part while a language's sentence is taken apart round it.</summary>
    private const string Mark = "\u0001";

    /// <summary>"2.2 of 8 GB", the part the number; then "2.2 GB", for a card that says the limit elsewhere or not at all.</summary>
    public static IReadOnlyList<FactFigure> Figures(Locale locale, double part, double whole)
    {
        var said = Part(locale, part, whole);
        var sentence = Strings.Format(locale, Str.Readings_Of, ("used", Mark), ("total", Whole(locale, whole)));
        return [Figure(sentence.Replace(Mark, said, StringComparison.Ordinal), sentence.IndexOf(Mark, StringComparison.Ordinal), said) with { Limited = true }, Figure(Amount(locale, part, whole))];
    }

    /// <summary>"2.2 of 8 GB", "0.04 of 1.8 TB".</summary>
    public static string Of(Locale locale, double part, double whole)
        => Strings.Format(locale, Str.Readings_Of, ("used", Part(locale, part, whole)), ("total", Whole(locale, whole)));

    /// <summary>"2.2 GB", "38 GB": the part alone, in its own unit; nothing at all in the whole's ("0 GB").</summary>
    public static string Amount(Locale locale, double part, double whole)
    {
        if (part > 0)
        {
            return Formatting.Bytes(locale, part);
        }

        var total = Whole(locale, whole);
        var (from, to) = Digits(total);
        return total[..from] + Part(locale, 0, whole) + total[to..];
    }

    /// <summary>[S-22246] The part of <paramref name="whole"/> that is the widest alone: three digits in the unit under the whole's ("888 MB" of 8 GB).</summary>
    public static ulong WidestAlone(double whole) => (ulong)(Unit(whole) / Step * 888);

    /// <summary>"of 8 GB".</summary>
    public static FactWords Limit(Locale locale, double whole)
        => new(Strings.Format(locale, Str.Readings_Of, ("used", string.Empty), ("total", Whole(locale, whole))).Trim()) { AsIs = true };

    /// <summary>The partner row "GPU memory, 2.2 of 8 GB".</summary>
    public static FactLine Line(Locale locale, string name, double part, double whole, params IReadOnlyList<string> shorter)
        => new(new FactRow(name, FactValue.Of(Of(locale, part, whole), Part(locale, part, whole))) { Shorter = shorter });

    /// <summary>The bytes in one of the unit <paramref name="whole"/> is said in.</summary>
    private static double Unit(double whole)
    {
        var unit = 1.0;
        while (whole / unit >= Step)
        {
            unit *= Step;
        }

        return unit;
    }

    /// <summary>The part before "of", in the whole's unit: "2.2", "0.87".</summary>
    private static string Part(Locale locale, double part, double whole)
        => part > 0 && part / Unit(whole) is < Tenths and var small && Unit(whole) > 1
            ? LocaleFormat.Number(locale, small, small < 0.005 ? 1 : 2)
            : Formatting.BytesOf(locale, part, whole).Part;

    private static string Whole(Locale locale, double whole) => Formatting.BytesOf(locale, 0, whole).Whole;

    private static FactFigure Figure(string text) => Figure(text, 0, text);

    /// <summary><paramref name="text"/> with the digits of <paramref name="said"/>, which stands at <paramref name="at"/>, as its number: wherever the language has them.</summary>
    private static FactFigure Figure(string text, int at, string said)
    {
        var (from, to) = Digits(said);
        (from, to) = (at + from, at + to);
        return from > 0
            ? new FactFigure(new FigurePart(string.Empty, text[..from]), new FigurePart(text[from..to], text[to..]))
            : FactFigure.Of(text[from..to], text[to..]);
    }

    /// <summary>From the first digit to the last, of any script.</summary>
    private static (int From, int To) Digits(string text)
    {
        var (from, to) = (0, text.Length);
        while (from < to && !char.IsDigit(text[from]))
        {
            from++;
        }

        while (to > from && !char.IsDigit(text[to - 1]))
        {
            to--;
        }

        return (from, to);
    }
}
