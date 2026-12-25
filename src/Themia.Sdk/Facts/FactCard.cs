using System.Globalization;
using System.Text;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Facts;

/// <summary>[S-21960] What a one-fact kind is, for its card's own size: one of three.</summary>
public enum FactClass
{
    /// <summary>A reading that moves: natural 300 x 60.</summary>
    Live,

    /// <summary>Fixed for the day (a time, a date, a single pollen): 300 x 30.</summary>
    Moment,

    /// <summary>What nobody waits to see change (a count, a size, a maker): 300 x 30; never a picture or a graph.</summary>
    Constant,
}

/// <summary>[S-21961] A phrase and its shorter wordings, the longest first. It is said whole or not at all.</summary>
public sealed class FactWords
{
    public FactWords(params IReadOnlyList<string> ways) => Ways = [.. ways.Where(w => !string.IsNullOrEmpty(w))];

    public IReadOnlyList<string> Ways { get; }

    /// <summary>It keeps its first letter at the start of a line too ("of 931 GB", a unit).</summary>
    public bool AsIs { get; init; }

    /// <summary>
    /// [S-21976] The same phrase with the widest values it can have ("until Wednesday evening"), each in as many wordings, the longest first: the
    /// card gives the phrase their room and writes the present one. None: the phrase is as wide as it is.
    /// </summary>
    public IReadOnlyList<FactWords> Held { get; init; } = [];

    public static implicit operator FactWords(string words) => new(words);

    public override string ToString() => string.Join('|', Ways);
}

/// <summary>[S-21963] A figure's number and the unit set after it, with the space between them.</summary>
public readonly record struct FigurePart(string Number, string Unit = "");

/// <summary>[S-21963] One wording of a figure: its numbers, each with its unit ("2d 5h", "419 GB of 931 GB").</summary>
public sealed record FactFigure(params IReadOnlyList<FigurePart> Parts)
{
    /// <summary>Whether it says its limit itself ("of 931 GB"): the card then does not say it again.</summary>
    public bool Limited { get; init; }

    /// <summary>[S-21976] The figure with the widest values it can have ("888 MB/s"): the card gives it their room and writes the present one. None: it is as wide as it is.</summary>
    public IReadOnlyList<FactFigure> Held { get; init; } = [];

    public string Text => string.Concat(Parts.Select(p => p.Number + p.Unit));

    /// <summary>Two figures are one where they are written alike: the list of parts is compared by its parts.</summary>
    public bool Equals(FactFigure? other) => other is not null && Limited == other.Limited && Parts.SequenceEqual(other.Parts);

    public override int GetHashCode() => Text.GetHashCode(StringComparison.Ordinal);

    /// <summary>Whether it says <paramref name="words"/> itself, as whole words: "Fair 25" says "Fair".</summary>
    internal bool Says(string words) => Says(Text, words);

    /// <summary>Whether <paramref name="text"/> holds <paramref name="words"/> as whole words; no words are said by none.</summary>
    internal static bool Says(string text, string words)
    {
        if (words.Length == 0)
        {
            return false;
        }

        for (var at = text.IndexOf(words, StringComparison.CurrentCultureIgnoreCase); at >= 0; at = text.IndexOf(words, at + 1, StringComparison.CurrentCultureIgnoreCase))
        {
            var end = at + words.Length;
            if ((at == 0 || !char.IsLetterOrDigit(text[at - 1])) && (end >= text.Length || !char.IsLetterOrDigit(text[end])))
            {
                return true;
            }
        }

        return false;
    }

    public static FactFigure Of(string number, string unit = "") => new(new FigurePart(number, unit));

    /// <summary>[S-21963] A length of time, a clock time and a part of a whole, each as the app writes it everywhere.</summary>
    public static FactFigure Of(TimeSpan length) => Read(Formatting.Duration(Strings.Current, length));

    public static FactFigure Of(TimeOnly time) => Read(LocaleFormat.Time(Strings.Current, time));

    public static FactFigure Percent(double fraction) => Read(Formatting.Percent(Strings.Current, fraction));

    /// <summary>
    /// A formatted reading as a figure: every run of digits a number, the rest up to the next its unit ("4:38 PM", "3h 41m", "1,013 hPa").
    /// A text that starts with no digit ("Li-ion", "--") is all number.
    /// </summary>
    public static FactFigure Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var start = text.Length > 1 && text[0] is '-' or '−' or '+' ? 1 : 0;
        if (text.Length <= start || !char.IsDigit(text[start]))
        {
            return Of(text);
        }

        var parts = new List<FigurePart>();
        var (number, unit) = (new StringBuilder(), new StringBuilder());
        for (var i = 0; i < text.Length; i++)
        {
            var figure = i < start || char.IsDigit(text[i]) || (unit.Length == 0 && Inside(text, i));
            if (figure && unit.Length > 0)
            {
                parts.Add(new FigurePart(number.ToString(), unit.ToString()));
                number.Clear();
                unit.Clear();
            }

            (figure ? number : unit).Append(text[i]);
        }

        parts.Add(new FigurePart(number.ToString(), unit.ToString()));
        return new FactFigure(parts);
    }

    /// <summary>A mark numbers are written with, between two digits.</summary>
    private static bool Inside(string text, int at)
        => at > 0 && at < text.Length - 1 && char.IsDigit(text[at - 1]) && char.IsDigit(text[at + 1])
            && text[at] is '.' or ',' or ':' or '/' or '’' or '\'' or '٫' or '٬' or '\u00A0' or '\u202F';
}

/// <summary>[S-21968] A fact's place on the one table of levels (<see cref="FactLevels"/>): its word, where the table has one, and the colour past a level.</summary>
public sealed record FactLevel(string? Word, ColourRole? Colour = null)
{
    /// <summary>A shorter word for the same level, where the table has one ("Risky").</summary>
    public string? Short { get; init; }

    /// <summary>[S-21976] The other words the same reading can get: they all have the widest one's room.</summary>
    public IReadOnlyList<FactWords> Held { get; init; } = [];

    /// <summary>The word in its wordings, the longest first; null: the level has a colour alone.</summary>
    public FactWords? Said => Word is { } word ? new FactWords(word, Short is { } brief && brief != word ? brief : string.Empty) { Held = Held } : null;
}

/// <summary>[S-21961] The phrases about time a card's context has, their values worded as everywhere in the app.</summary>
public static class FactSay
{
    /// <summary>"in 5h 56m".</summary>
    public static FactWords In(TimeSpan length) => Strings.Format(Strings.Current, Str.Facts_In, ("duration", Formatting.Duration(Strings.Current, length)));

    /// <summary>"until 6:45 PM".</summary>
    public static FactWords Until(TimeOnly time) => Strings.Format(Strings.Current, Str.Facts_Until, ("time", LocaleFormat.Time(Strings.Current, time)));
}

/// <summary>
/// [S-21960] [S-21961] What one of the 82 one-fact kinds gives the one card that draws them all: its names, its figure and
/// what it says of it, each in the wordings it has. It holds what the card and the pointer's words read and nothing else; which wording stands is
/// <see cref="Themia.Sdk.Readings.FactMeter"/>'s.
/// </summary>
public sealed record FactCard(IReadOnlyList<string> Names, IReadOnlyList<FactFigure> Figures)
{
    /// <summary>One or two words that name it where its names have no room, the longest first.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    /// <summary>The figure where the whole one has no room ("4.9 GHz", "5h"); null: it is cut like any other.</summary>
    public string? ShortFigure { get; init; }

    /// <summary>"of 931 GB": the one line where the figure stands without it.</summary>
    public FactWords? Limit { get; init; }

    /// <summary>The one reason under the figure; none: the level's word.</summary>
    public FactWords? Note { get; init; }

    /// <summary>[S-22958] The one line of the meters' card, where it is neither the level's word nor <see cref="Note"/>; null: it is one of them.</summary>
    public FactWords? Says { get; init; }

    public FactLevel? Level { get; init; }

    /// <summary>[S-22958] Where it stands on its scale, in the day or in the month; null: its graph, where it has one.</summary>
    public FactPicture? Picture { get; init; }

    /// <summary>How much of its whole it is, 0..1, for the styles of a share (a bar, a ring); null: it is none.</summary>
    public double? Share { get; init; }

    /// <summary>What else the pointer's words say, each whole; its first is the one line where nothing above is.</summary>
    public IReadOnlyList<FactWords> Context { get; init; } = [];

    /// <summary>[S-21964] The piece of the context that is the one line, where that is not the first; null: the first.</summary>
    public FactWords? Line { get; init; }

    public FactGraph? Graph { get; init; }

    /// <summary>[S-21977] Its hours are asked for and not here yet: the card keeps the graph's place.</summary>
    public bool AwaitsGraph { get; init; }

    /// <summary>[S-21969] Its reading comes over the network and can get old: the first line keeps the place of the mark that says so, on a new one too.</summary>
    public bool Ages { get; init; }

    /// <summary>[S-21969] Why there is no reading; not null: there is none, the figure is "--".</summary>
    public IReadOnlyList<FactWords>? Off { get; init; }

    /// <summary>[S-21969] The time an old reading was taken, for the pointer's words; null: it is a new one.</summary>
    public TimeOnly? Stale { get; init; }

    /// <summary><see cref="Stale"/> in words.</summary>
    internal string? From => Stale is { } at ? AnswerSay.From(Strings.Current, at) : null;

    /// <summary>What only the pointer's words say (the place of a sky's fact).</summary>
    public string? Where { get; init; }

    /// <summary>[S-21969] The card of a kind without a reading: "--" where the figure stands, <paramref name="reasons"/> its only context.</summary>
    public static FactCard Unread(IReadOnlyList<string> names, IReadOnlyList<string> tags, params IReadOnlyList<FactWords> reasons)
        => new(names, [FactFigure.Of(None)]) { Tags = tags, Off = reasons };

    /// <summary>What stands where a figure would.</summary>
    public const string None = "--";

    /// <summary>[S-21969] Everything the card would say, for the pointer: its name and figure, why or since when, then the context.</summary>
    public string Tooltip
    {
        get
        {
            var said = new List<string> { Names[0], Figures[0].Text };
            void Add(FactWords? words)
            {
                if (words is { Ways: [var whole, ..] } && !said.Contains(whole, StringComparer.CurrentCultureIgnoreCase))
                {
                    said.Add(whole);
                }
            }

            if (From is { } stale)
            {
                Add(stale);
            }

            Add(Off is null ? Note : null);
            if (Off is null && Level?.Said is { } word && !word.Ways.Any(Figures[0].Says))
            {
                Add(word);
            }

            foreach (var piece in Off ?? Context)
            {
                Add(piece);
            }

            if (Where is { } where)
            {
                Add(where);
            }

            return string.Join(" · ", said);
        }
    }

    internal static string Capital(string text)
        => text.Length > 0 && char.IsLower(text[0]) ? char.ToUpper(text[0], CultureInfo.CurrentCulture) + text[1..] : text;
}
