using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Head;

/// <summary>
/// [S-22480] The title bar's phrase out of its parts ("1 late · 1 today"): one fact of runs, each part in its own role, so that only the part that
/// is wrong is coloured. It is one phrase: it stands whole or not at all (<see cref="HeadForms.Phrase"/>), never some of its parts.
/// </summary>
public static class HeadPhrase
{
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
