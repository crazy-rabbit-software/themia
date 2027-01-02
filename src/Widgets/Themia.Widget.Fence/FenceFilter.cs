using Themia.Core.Model;
using Themia.Core.Widgets;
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

    /// <summary>How many rules the words beside a held icon name ([S-25128]).</summary>
    internal const int MostHinted = 3;

    /// <summary>The whole filter and its short form; both null for a fence that holds whatever is put in it, or that has no rule yet. Short is null where there is one rule.</summary>
    public static (ItemFact? Whole, ItemFact? Short) Words(FenceSource source, FenceRuleSet rules)
    {
        var parts = Parts(source, rules);
        return parts.Count switch
        {
            0 => (null, null),
            1 => (ItemFact.Of(parts[0]), null),
            _ => (ItemFact.Of(Together(source, rules, string.Join(", ", parts))), ItemFact.Of(Together(source, rules, $"{parts[0]} +{parts.Count - 1}"))),
        };
    }

    /// <summary>The rules of a fence of desktop items, the first <paramref name="most"/> and how many more there are.</summary>
    public static string Brief(FenceRuleSet rules, int most = MostHinted)
    {
        var parts = Parts(FenceSource.Desktop, rules);
        return Together(FenceSource.Desktop, rules, string.Join(", ", parts.Take(most)) + (parts.Count > most ? $" +{parts.Count - most}" : string.Empty));
    }

    /// <summary>[S-25004] "All of: …" where every rule has to match and there is more than one; a search has no such choice.</summary>
    private static string Together(FenceSource source, FenceRuleSet rules, string parts)
        => source == FenceSource.Desktop && rules is { Everything: false, Combine: FenceCombine.All } && FenceRules.Count(rules) > 1 ? FenceStr.Fence_Rules_AllOf.Format(("rules", parts)) : parts;

    /// <summary>[S-25008] One further rule in words: “Starts with “Rechnung””, "Larger than 10 MB", "Not: Date modified: Newer than 7 days"; null while it says nothing yet.</summary>
    public static string? Say(FenceRule rule)
    {
        if (!rule.IsSet)
        {
            return null;
        }

        var unlike = rule is { Not: true, Test: FenceRuleTest.Contains };
        var test = unlike ? FenceStr.Fence_Test_NotContains.Text() : FenceRuleLines.TestName(rule.Test);
        var says = rule.Kind switch
        {
            FenceRuleKind.Name => $"{test} {Quoted(rule.Text)}",
            FenceRuleKind.Target => $"{FenceRuleLines.KindName(rule.Kind)}: {test} {Quoted(rule.Text)}",
            FenceRuleKind.Size => $"{test} {Formatting.Bytes(rule.Amount)}",
            _ => $"{FenceRuleLines.KindName(rule.Kind)}: {test} {Themia.Sdk.WinUI.Kit.KitMenuLines.Days((int)rule.Amount)}",
        };
        return rule.Not && !unlike ? $"{FenceStr.Fence_Rule_Not.Text()}: {says}" : says;
    }

    private static string Quoted(string text) => $"\u201C{(text.Length > MostText ? text[..(MostText - 1)].TrimEnd() + "\u2026" : text)}\u201D";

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
            parts.Add(Quoted(text));
        }

        // [S-25000] The further rules are about the desktop's too.
        if (source == FenceSource.Desktop)
        {
            parts.AddRange(rules.More.Select(Say).OfType<string>());
        }

        return parts;
    }
}
