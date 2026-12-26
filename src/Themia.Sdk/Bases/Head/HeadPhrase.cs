using System.Text.RegularExpressions;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Head;

/// <summary>
/// [S-22480] The title bar's phrase out of its parts ("1 late · 1 today"): one fact of runs, each part in its own role, so that only the part that
/// is wrong is coloured. [S-22485] In a narrower bar it says less, down to its figure alone (<see cref="Wordings"/>, <see cref="HeadForms.Say"/>).
/// </summary>
public static partial class HeadPhrase
{
    /// <summary>
    /// [S-22488] Given as the figure: the phrase has none, whatever numbers are in it ("Week 52" beside a title that is the date itself), as where a kind
    /// says nothing of it. It then leaves before the title gives anything up.
    /// </summary>
    public static ItemFact NoFigure { get; } = new(string.Empty);

    /// <summary>
    /// [S-22485] The wordings of <paramref name="phrase"/>, fullest first: the whole of it, its first part ("1 late"), its figure ("1") in its own
    /// role. The figure is only what the kind says it is (<paramref name="figure"/>: its count, <see cref="Count"/>, a length of time, a size with its
    /// unit): a number out of a date, a time or an age is no answer ("23" of "Rate of Dec 23"). <c>Figured</c>: the last is a figure, the answer that outlasts the title's letters in a bar without buttons.
    /// </summary>
    public static (IReadOnlyList<ItemFact> Words, bool Figured) Wordings(ItemFact? phrase, ItemFact? figure = null)
    {
        if (phrase is null or { IsEmpty: true })
        {
            return ([], false);
        }

        var words = new List<ItemFact> { phrase };
        var first = First(phrase);
        if (first.Text.Length < phrase.Text.Length)
        {
            words.Add(first);
        }

        if (figure is null or { IsEmpty: true })
        {
            return (words, false);
        }

        if (figure.Text != words[^1].Text)
        {
            words.Add(figure);
        }

        return (words, true);
    }

    /// <summary>The part before the first separator, whichever run holds it.</summary>
    private static ItemFact First(ItemFact phrase)
    {
        var runs = new List<ItemRun>();
        foreach (var run in phrase.Runs)
        {
            var at = run.Text.IndexOf(ReadingTexts.Separator, StringComparison.Ordinal);
            if (at < 0)
            {
                runs.Add(run);
                continue;
            }

            if (at > 0)
            {
                runs.Add(run with { Text = run.Text[..at] });
            }

            break;
        }

        return new ItemFact(runs);
    }

    /// <summary>
    /// [S-22485] The figure of a <paramref name="phrase"/> that counts ("3 unread", "1 late · 1 today"): the first number of its first part, in that
    /// part's role, a percent sign or a "+" with it; null where there is none. Only for a phrase that opens with its count: never a date's, a time's, an age's.
    /// </summary>
    public static ItemFact? Count(ItemFact? phrase)
    {
        if (phrase is null)
        {
            return null;
        }

        foreach (var run in First(phrase).Runs)
        {
            if (Number().Match(run.Text) is { Success: true } number)
            {
                return new ItemFact([run with { Text = number.Value }]);
            }
        }

        return null;
    }

    /// <summary>A number as a language writes it, its groups and decimals in it, a percent sign on either side, or the "+" of a count that stopped at its bound.</summary>
    [GeneratedRegex(@"%?\p{Nd}+(?:[.,'\u2019\u00A0\u202F\u066B\u066C]\p{Nd}+)*(?:[ \u00A0\u202F]?%|\+)?", RegexOptions.CultureInvariant)]
    private static partial Regex Number();

    /// <summary>
    /// [S-22491] The ground <paramref name="words"/> bring with them where a part of them warns and the card has none (<paramref name="ground"/>
    /// Transparent), as a coloured figure does ([S-20969]); null: they stand as they are, as quiet words always do.
    /// </summary>
    public static ColourRole? Plate(ItemFact? words, WidgetGround ground)
        => PlateOf(words?.Runs.Select(r => r.Role) ?? [], ground);

    /// <summary>[S-22495] The same of a rolled-up bar's overview, by the roles its words stand in.</summary>
    public static ColourRole? PlateOf(IEnumerable<ColourRole> roles, WidgetGround ground)
    {
        if (ground != WidgetGround.Transparent)
        {
            return null;
        }

        var said = roles.ToHashSet();
        return said.Contains(ColourRole.Critical) ? ColourRole.CriticalGround : said.Contains(ColourRole.Caution) ? ColourRole.CautionGround : null;
    }

    /// <summary>
    /// The <paramref name="parts"/> that say something, the family's separator between them in the quiet role whatever stands beside it; null
    /// where none does. A part that is nothing (0 late) is given as null.
    /// </summary>
    public static ItemFact? Of(params ReadOnlySpan<ItemFact?> parts)
    {
        var runs = new List<ItemRun>();
        foreach (var part in parts)
        {
            if (part is null or { IsEmpty: true })
            {
                continue;
            }

            if (runs.Count > 0)
            {
                runs.Add(new ItemRun(ReadingTexts.Separator));
            }

            runs.AddRange(part.Runs);
        }

        return runs.Count == 0 ? null : new ItemFact(runs);
    }
}
