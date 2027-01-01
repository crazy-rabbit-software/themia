using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Items;

namespace Themia.Widget.Fence;

/// <summary>
/// [S-24899] What a fence shows only, in words, at the end of its title bar (owner, 2027-01-01: "if a fence only allows items that match it should show
/// the filter on the topright"): its rules as their page names them. In a narrow bar the first of them and how many more there are.
/// </summary>
internal static class FenceFilter
{
    /// <summary>The longest part of a name rule the bar says.</summary>
    internal const int MostText = 20;

    /// <summary>The whole filter and its short form; both null for a fence that holds whatever is put in it, or that has no rule yet. Short is null where there is one rule.</summary>
    public static (ItemFact? Whole, ItemFact? Short) Words(FenceSource source, FenceRuleSet rules)
    {
        var parts = Parts(source, rules);
        return parts.Count switch
        {
            0 => (null, null),
            1 => (ItemFact.Of(parts[0]), null),
            _ => (ItemFact.Of(string.Join(", ", parts)), ItemFact.Of($"{parts[0]} +{parts.Count - 1}")),
        };
    }

    private static List<string> Parts(FenceSource source, FenceRuleSet rules)
    {
        if (source == FenceSource.Held)
        {
            return [];
        }

        // [S-24808] "All items" is about the desktop's: a search has no such rule.
        if (rules.Everything && source == FenceSource.Desktop)
        {
            return [FenceStr.Fence_Rules_Everything.Text()];
        }

        List<string> parts = [.. Enum.GetValues<FenceFileType>().Where(rules.Types.Contains).Select(FenceModule.TypeName), .. rules.Extensions];
        if (rules.NameContains is { Length: > 0 } text)
        {
            parts.Add($"\u201C{(text.Length > MostText ? text[..(MostText - 1)].TrimEnd() + "\u2026" : text)}\u201D");
        }

        return parts;
    }
}
