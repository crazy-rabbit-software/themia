using System.Text.Json.Serialization;

namespace Themia.Sdk;

/// <summary>[S-25000] What one of a fence's further rules looks at.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FenceRuleKind>))]
public enum FenceRuleKind
{
    /// <summary>The item's name, as the desktop shows it.</summary>
    Name,

    /// <summary>The path, program or address a shortcut points to.</summary>
    Target,

    /// <summary>A file's size; a folder and a shortcut have none.</summary>
    Size,

    /// <summary>The day it was made.</summary>
    Created,

    /// <summary>The day it was last changed.</summary>
    Changed,
}

/// <summary>[S-25000] How a rule compares: texts by the first four (a target by the first two), sizes and days by a pair each.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FenceRuleTest>))]
public enum FenceRuleTest
{
    Contains,
    StartsWith,
    EndsWith,
    Exactly,
    Larger,
    Smaller,
    Newer,
    Older,
}

/// <summary>[S-25004] How a fence's rules count together.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FenceCombine>))]
public enum FenceCombine
{
    /// <summary>One rule that matches is enough.</summary>
    Any,

    /// <summary>Every rule has to match; the chosen file types and extensions are one rule together.</summary>
    All,
}

/// <summary>[S-25000] One further rule of a fence. Stored in its config.</summary>
public sealed class FenceRule
{
    public FenceRuleKind Kind { get; set; }

    public FenceRuleTest Test { get; set; }

    /// <summary>What a name or a target is compared with; empty while nothing was typed, and then the rule does not count.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>A size in bytes, or a number of days.</summary>
    public long Amount { get; set; }

    /// <summary>It takes what it would not take otherwise.</summary>
    public bool Not { get; set; }

    /// <summary>Whether it says something yet.</summary>
    [JsonIgnore]
    public bool IsSet => Kind is not (FenceRuleKind.Name or FenceRuleKind.Target) || Text.Length > 0;

    public FenceRule Clone() => new() { Kind = Kind, Test = Test, Text = Text, Amount = Amount, Not = Not };
}

/// <summary>
/// [S-25001] What the rules ask of an item beyond its name and kind, as it was when the desktop was read. Null is not known (not read
/// yet, in the cloud alone, no access); <see cref="None"/> and an empty target: it has none.
/// </summary>
/// <param name="Size">A file's size in bytes.</param>
/// <param name="CreatedDays">How many calendar days ago it was made: 0 today.</param>
/// <param name="ChangedDays">How many calendar days ago it was last changed.</param>
/// <param name="Target">What a shortcut points to, as the shortcut file says it.</param>
public readonly record struct FenceFacts(long? Size, int? CreatedDays, int? ChangedDays, string? Target)
{
    public const int None = -1;
}

/// <summary>[S-25000]..[S-25004] The further rules as pure functions.</summary>
public static partial class FenceRules
{
    /// <summary>How many further rules a fence keeps.</summary>
    public const int MaxMore = 16;

    /// <summary>The longest stretch of days a rule asks for.</summary>
    public const int MaxDays = 3650;

    /// <summary>The largest size a rule asks for.</summary>
    public const long MaxSize = 1L << 50;

    private const long Megabyte = 1024 * 1024;

    /// <summary>The ways a rule of <paramref name="kind"/> compares, the usual one first.</summary>
    public static IReadOnlyList<FenceRuleTest> TestsOf(FenceRuleKind kind) => kind switch
    {
        FenceRuleKind.Name => [FenceRuleTest.Contains, FenceRuleTest.StartsWith, FenceRuleTest.EndsWith, FenceRuleTest.Exactly],
        FenceRuleKind.Target => [FenceRuleTest.Contains, FenceRuleTest.StartsWith],
        FenceRuleKind.Size => [FenceRuleTest.Larger, FenceRuleTest.Smaller],
        _ => [FenceRuleTest.Newer, FenceRuleTest.Older],
    };

    /// <summary>A new rule of <paramref name="kind"/>, as it stands before the user changes it.</summary>
    public static FenceRule New(FenceRuleKind kind) => new() { Kind = kind, Test = TestsOf(kind)[0], Amount = DefaultAmount(kind) };

    private static long DefaultAmount(FenceRuleKind kind) => kind switch
    {
        FenceRuleKind.Size => 10 * Megabyte,
        FenceRuleKind.Created or FenceRuleKind.Changed => 7,
        _ => 0,
    };

    /// <summary>[S-25001] Whether <paramref name="rules"/> ask for more than an item's name and kind.</summary>
    public static bool AskFacts(FenceRuleSet? rules) => rules is { Everything: false } && rules.More.Exists(r => r.IsSet && r.Kind != FenceRuleKind.Name);

    /// <summary>[S-25003] Whether <paramref name="rules"/> ask how old an item is, so that a new day may change what they take.</summary>
    public static bool AskDays(FenceRuleSet? rules) => rules is { Everything: false } && rules.More.Exists(r => r.Kind is FenceRuleKind.Created or FenceRuleKind.Changed);

    /// <summary>How many rules count: the chosen types and extensions as one, the name's text, and each further one that says something.</summary>
    public static int Count(FenceRuleSet rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        return (rules.Types.Count + rules.Extensions.Count > 0 ? 1 : 0) + (rules.NameContains.Length > 0 ? 1 : 0) + rules.More.Count(r => r.IsSet);
    }

    /// <summary>
    /// [S-25003] How many calendar days of <paramref name="zone"/> lie between <paramref name="utc"/> and <paramref name="nowUtc"/>: 0
    /// today, and for a moment still to come (the clock was set back).
    /// </summary>
    public static int DaysAgo(DateTime utc, DateTime nowUtc, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        DateOnly Day(DateTime moment) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(moment, DateTimeKind.Utc), zone));
        return Math.Max(0, Day(nowUtc).DayNumber - Day(utc).DayNumber);
    }

    /// <summary>What <paramref name="rule"/> says of <paramref name="item"/>; null where what it asks is not known.</summary>
    private static bool? Judge(FenceRule rule, DesktopItem item)
    {
        bool? says = rule.Kind switch
        {
            FenceRuleKind.Name => Compares(rule.Test, item.Name, rule.Text),
            FenceRuleKind.Target => item.Facts?.Target is { } target ? target.Length > 0 && Compares(rule.Test, target, rule.Text) : null,
            FenceRuleKind.Size => item.Facts?.Size is { } size ? size >= 0 && (rule.Test == FenceRuleTest.Smaller ? size < rule.Amount : size > rule.Amount) : null,
            _ => (rule.Kind == FenceRuleKind.Created ? item.Facts?.CreatedDays : item.Facts?.ChangedDays) is { } days
                ? days >= 0 && (rule.Test == FenceRuleTest.Older ? days >= rule.Amount : days < rule.Amount) : null,
        };
        return rule.Not ? !says : says;
    }

    /// <summary>Two texts compared, case aside. A letter written as one sign or as two (é) is the same letter.</summary>
    private static bool Compares(FenceRuleTest test, string text, string with)
    {
        (text, with) = (Composed(text), Composed(with));
        return test switch
        {
            FenceRuleTest.StartsWith => text.StartsWith(with, StringComparison.OrdinalIgnoreCase),
            FenceRuleTest.EndsWith => text.EndsWith(with, StringComparison.OrdinalIgnoreCase),
            FenceRuleTest.Exactly => text.Equals(with, StringComparison.OrdinalIgnoreCase),
            _ => text.Contains(with, StringComparison.OrdinalIgnoreCase),
        };
    }

    /// <summary>
    /// Letters followed by their accent's own sign, as a Mac writes file names, made the one letter they are on a keyboard. A table, as
    /// <see cref="Themia.Core.Widgets.SearchText"/>'s: the app runs with invariant globalization, where <see cref="string.Normalize()"/> leaves them.
    /// </summary>
    private static string Composed(string text)
    {
        if (text.AsSpan().IndexOfAnyInRange('\u0300', '\u036F') < 0)
        {
            return text;
        }

        var whole = new System.Text.StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (whole.Length > 0 && Accents.TryGetValue(c, out var letters) && letters.Plain.IndexOf(whole[^1], StringComparison.Ordinal) is var at and >= 0)
            {
                whole[^1] = letters.Accented[at];
            }
            else
            {
                whole.Append(c);
            }
        }

        return whole.ToString();
    }

    /// <summary>By an accent's sign: the letters it stands on, and each with it.</summary>
    private static readonly Dictionary<char, (string Plain, string Accented)> Accents = new()
    {
        ['\u0300'] = ("AEIOUaeiou", "ÀÈÌÒÙàèìòù"),
        ['\u0301'] = ("AEIOUYaeiouyCcLlNnRrSsZz", "ÁÉÍÓÚÝáéíóúýĆćĹĺŃńŔŕŚśŹź"),
        ['\u0302'] = ("AEIOUaeiouCcGgHhJjSsWwYy", "ÂÊÎÔÛâêîôûĈĉĜĝĤĥĴĵŜŝŴŵŶŷ"),
        ['\u0303'] = ("ANOanoIiUu", "ÃÑÕãñõĨĩŨũ"),
        ['\u0304'] = ("AaEeIiOoUu", "ĀāĒēĪīŌōŪū"),
        ['\u0306'] = ("AaEeGgIiOoUuИи", "ĂăĔĕĞğĬĭŎŏŬŭЙй"),
        ['\u0307'] = ("CcEeGgIZz", "ĊċĖėĠġİŻż"),
        ['\u0308'] = ("AEIOUaeiouyYЕеІі", "ÄËÏÖÜäëïöüÿŸЁёЇї"),
        ['\u030A'] = ("AaUu", "ÅåŮů"),
        ['\u030B'] = ("OoUu", "ŐőŰű"),
        ['\u030C'] = ("CcDdEeLlNnRrSsTtZz", "ČčĎďĚěĽľŇňŘřŠšŤťŽž"),
        ['\u0327'] = ("CcGgKkLlNnRrSsTt", "ÇçĢģĶķĻļŅņŖŗŞşŢţ"),
        ['\u0328'] = ("AaEeIiUu", "ĄąĘęĮįŲų"),
    };

    /// <summary>[S-15666] Everything of <paramref name="rules"/> that decides what they take, as one text.</summary>
    public static string Stamp(FenceRuleSet? rules)
        => rules is null ? string.Empty : string.Join('\u001f',
        [
            string.Join(',', rules.Types), string.Join(',', rules.Extensions), rules.NameContains, rules.Everything.ToString(), rules.Combine.ToString(),
            rules.Place.ToString(System.Globalization.CultureInfo.InvariantCulture),
            .. rules.More.Select(r => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{r.Kind}|{r.Test}|{r.Amount}|{r.Not}|{r.Text}")),
        ]);

    /// <summary>[S-25000] The further rules made whole: one that is no rule goes, a comparison of another kind is the usual one, texts are cleaned, amounts held to what can be chosen.</summary>
    private static void RepairMore(FenceRuleSet rules, List<string> repairs)
    {
        if (!Enum.IsDefined(rules.Combine))
        {
            rules.Combine = FenceCombine.Any;
            repairs.Add("a fence's rules counted together in an unknown way; any of them");
        }

        if (rules.Place < 0)
        {
            rules.Place = 0;
            repairs.Add("a fence had a negative place among the fences; the last");
        }

        rules.More ??= [];
        var kept = rules.More.Where(r => r is not null && Enum.IsDefined(r.Kind)).Take(MaxMore).ToList();
        if (kept.Count != rules.More.Count)
        {
            repairs.Add($"{rules.More.Count - kept.Count} of a fence's further rules were unknown or too many; dropped");
            rules.More = kept;
        }

        foreach (var rule in kept)
        {
            var was = (rule.Test, rule.Text, rule.Amount);
            if (!TestsOf(rule.Kind).Contains(rule.Test))
            {
                rule.Test = TestsOf(rule.Kind)[0];
            }

            rule.Text = CleanText(rule.Text);
            rule.Amount = rule.Kind switch
            {
                FenceRuleKind.Name or FenceRuleKind.Target => 0,
                FenceRuleKind.Size => Math.Clamp(rule.Amount, 1, MaxSize),
                _ => Math.Clamp(rule.Amount, 1, MaxDays),
            };
            if (was != (rule.Test, rule.Text, rule.Amount))
            {
                repairs.Add("one of a fence's further rules was made whole");
            }
        }
    }

    /// <summary>A rule's text as it is kept: no control character, trimmed, at most <see cref="MaxText"/>.</summary>
    public static string CleanText(string? typed)
    {
        var text = new string([.. (typed ?? string.Empty).Where(c => !char.IsControl(c))]).Trim();
        return text.Length > MaxText ? text[..MaxText].TrimEnd() : text;
    }
}
