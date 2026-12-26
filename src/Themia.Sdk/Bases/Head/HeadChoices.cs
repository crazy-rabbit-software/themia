using Themia.Core.Localization;
using Themia.Core.Notes;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Head;

/// <summary>[S-24560] What a line of a title bar's picker is.</summary>
public enum HeadChoiceKind
{
    /// <summary>A thing the widget can show (a note, a task list, a drawing): a click shows it.</summary>
    Choice,

    /// <summary>Whose the choices under it are (an account's name): said, never clicked.</summary>
    Heading,

    /// <summary>A sentence in a group's place ("Loading lists…"): said, never clicked.</summary>
    Note,

    /// <summary>A line between two groups.</summary>
    Divider,

    /// <summary>What makes a new one (New note, New list, New drawing).</summary>
    Make,
}

/// <summary>[S-24560] A line of a title bar's picker.</summary>
/// <param name="Shown">The widget shows it now: checked, several at once where it shows several.</param>
/// <param name="Detail">A few words at its end (when a note was written).</param>
/// <param name="Run">What a click does; null for a line that is only said.</param>
/// <param name="Group">The group it belongs to, whose name finds it too; null for none.</param>
public sealed record HeadChoice(HeadChoiceKind Kind, string Text, bool Shown = false, string? Detail = null, Action? Run = null, string? Group = null)
{
    /// <summary>A line between two groups.</summary>
    public static HeadChoice Divider { get; } = new(HeadChoiceKind.Divider, string.Empty);
}

/// <summary>
/// [S-24560] The title bar's picker, pure: the chevron of the notes, the tasks and the scratchpad opens one menu of what the
/// widget can show. A long one starts with a search box, and what stays while its words are typed is decided here.
/// </summary>
public static class HeadChoices
{
    /// <summary>[S-24561] From this many choices on, the menu has a search box: fewer are seen at a glance.</summary>
    public const int SearchFrom = 12;

    /// <summary>
    /// [S-1364] [S-20236] [S-24565] The picker of what is kept on this PC, the notes or the scratchpad's drawings: each by its title (a blank one by
    /// <paramref name="untitled"/>), the one shown checked, with when it was last written as every list says an age, then
    /// <paramref name="makeNew"/>.
    /// </summary>
    public static IReadOnlyList<HeadChoice> Documents(IReadOnlyList<NoteMeta> kept, string? shownId, string untitled, string makeNew, Action<string> pick, Action make, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(kept);
        ArgumentNullException.ThrowIfNull(pick);
        return
        [
            .. kept.Select(one => new HeadChoice(
                HeadChoiceKind.Choice,
                string.IsNullOrWhiteSpace(one.Title) ? untitled : one.Title,
                string.Equals(one.Id, shownId, StringComparison.Ordinal),
                NoteMeta.Written(one.UpdatedAt) is { } written ? KitText.Compact(Strings.Current, written, now) : null,
                () => pick(one.Id))),
            .. kept.Count > 0 ? [HeadChoice.Divider] : (HeadChoice[])[],
            new HeadChoice(HeadChoiceKind.Make, makeNew, Run: make),
        ];
    }

    /// <summary>[S-24561] Whether the menu of <paramref name="lines"/> has a search box.</summary>
    public static bool Searches(IReadOnlyList<HeadChoice> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        return lines.Count(l => l.Kind == HeadChoiceKind.Choice) >= SearchFrom;
    }

    /// <summary>
    /// [S-24561] Which of <paramref name="lines"/> stand while <paramref name="query"/> is typed, line for line: a choice whose
    /// name or group holds every word, the headings of those, the way to make a new one always, and a divider between two that
    /// stand. An empty query keeps every line.
    /// </summary>
    public static IReadOnlyList<bool> Kept(IReadOnlyList<HeadChoice> lines, string? query)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (string.IsNullOrWhiteSpace(query))
        {
            return [.. lines.Select(static _ => true)];
        }

        var found = lines.Select(l => l.Kind == HeadChoiceKind.Choice && HeadSearch.Matches(query, l.Text, l.Group)).ToArray();
        var groups = lines.Where((_, i) => found[i]).Select(l => l.Group).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var kept = new bool[lines.Count];
        var (pending, any) = (-1, false);
        for (var i = 0; i < lines.Count; i++)
        {
            if (lines[i].Kind == HeadChoiceKind.Divider)
            {
                pending = any ? i : pending;
                continue;
            }

            kept[i] = lines[i].Kind switch
            {
                HeadChoiceKind.Choice => found[i],
                HeadChoiceKind.Heading => groups.Contains(lines[i].Group ?? lines[i].Text),
                HeadChoiceKind.Make => true,
                _ => false,
            };
            if (kept[i])
            {
                if (pending >= 0)
                {
                    kept[pending] = true;
                    pending = -1;
                }

                any = true;
            }
        }

        return kept;
    }

    /// <summary>[S-24561] What Enter in the search box picks: the first choice still standing; -1 where none is.</summary>
    public static int First(IReadOnlyList<HeadChoice> lines, string? query)
    {
        var kept = Kept(lines, query);
        for (var i = 0; i < lines.Count; i++)
        {
            if (kept[i] && lines[i].Kind == HeadChoiceKind.Choice)
            {
                return i;
            }
        }

        return -1;
    }
}
