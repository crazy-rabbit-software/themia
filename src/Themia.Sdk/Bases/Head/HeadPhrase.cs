using System.Text.RegularExpressions;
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
    /// [S-22488] Given as the figure: the phrase has none, whatever numbers are in it ("Week 52" beside a title that is the date itself). It then leaves
    /// before the title gives anything up.
    /// </summary>
    public static ItemFact NoFigure { get; } = new(string.Empty);

    /// <summary>
    /// [S-22485] The wordings of <paramref name="phrase"/>, fullest first: the whole of it, its first part ("1 late"), its figure ("1") in its own
    /// role. The figure is the first number of the first part, a percent sign with it, unless the kind says another (<paramref name="figure"/>: a
    /// length of time, a size with its unit) or that there is none (<see cref="NoFigure"/>). <c>Figured</c>: the last is a figure, the answer that outlasts the title's letters.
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

        var least = figure is null ? Figure(first) : figure.IsEmpty ? null : figure;
        if (least is not null && least.Text != words[^1].Text)
        {
            words.Add(least);
        }

        return (words, least is not null);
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

    private static ItemFact? Figure(ItemFact part)
    {
        foreach (var run in part.Runs)
        {
            if (Number().Match(run.Text) is { Success: true } number)
            {
                return new ItemFact([run with { Text = number.Value }]);
            }
        }

        return null;
    }

    /// <summary>A number as a language writes it, its groups and decimals in it, a percent sign on either side.</summary>
    [GeneratedRegex(@"%?\p{Nd}+(?:[.,'\u2019\u00A0\u202F]\p{Nd}+)*(?:[ \u00A0\u202F]?%)?", RegexOptions.CultureInvariant)]
    private static partial Regex Number();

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
