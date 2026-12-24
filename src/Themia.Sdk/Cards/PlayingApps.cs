using Themia.Core.Localization;
using Themia.Core.Widgets;

namespace Themia.Sdk.Cards;

/// <summary>
/// [S-21004] What is playing, in words: the apps that are heard (sounding and not muted, Windows' own sounds never), by name. "Microsoft Edge and
/// 2 more"; where that does not fit, without the publisher's leading word ("Edge and 2 more"); in a narrow card the count ("3 apps"). Pure.
/// </summary>
public static class PlayingApps
{
    /// <summary>The publisher's word a name can go without: Windows' own apps carry it, and the name after it is known by itself.</summary>
    private const string Publisher = "Microsoft ";

    /// <summary>The apps heard among <paramref name="sessions"/>, one a program, in the mixer's order ([S-443]); one with no name is left out.</summary>
    public static IReadOnlyList<MixerRow> Heard(IEnumerable<AudioSessionInfo> sessions) => Heard(MixerRules.Group(sessions, grouped: true));

    /// <summary>The ones heard among <paramref name="rows"/>, in their order; one that plays at 0 % after those that can be heard.</summary>
    public static IReadOnlyList<MixerRow> Heard(IReadOnlyList<MixerRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return [.. rows.Where(IsHeard).OrderBy(r => MixerRules.DisplayPercent(r) <= 0)];
    }

    /// <summary>Whether a mixer's row is an app that is heard now.</summary>
    public static bool IsHeard(MixerRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return row is { Active: true, Muted: false, IsSystem: false, Name.Length: > 0 };
    }

    /// <summary>A name without the publisher's leading word; one that is that word alone stays.</summary>
    public static string Short(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return name.StartsWith(Publisher, StringComparison.Ordinal) && name.Length > Publisher.Length ? name[Publisher.Length..] : name;
    }

    /// <summary>The ways to say <paramref name="heard"/>, the longest first (a <see cref="FactRow"/>'s values); in a <paramref name="narrow"/> card the count alone; none heard: none.</summary>
    public static IReadOnlyList<string> Says(IReadOnlyList<MixerRow> heard, bool narrow)
    {
        ArgumentNullException.ThrowIfNull(heard);
        if (heard.Count == 0)
        {
            return [];
        }

        var count = Str.Cards_Apps.Plural(heard.Count);
        if (narrow)
        {
            return [count];
        }

        string And(string name) => heard.Count == 1 ? name : Str.Cards_AndMore.Format(("name", name), ("count", heard.Count - 1));
        var (whole, brief) = (And(heard[0].Name), And(Short(heard[0].Name)));
        return whole == brief ? [whole, count] : [whole, brief, count];
    }
}
