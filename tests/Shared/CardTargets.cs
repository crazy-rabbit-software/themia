namespace Themia.Tests;

/// <summary>
/// [S-2005] Where a widget module's own code names what a click on its card opens: the card's target, the contract a view
/// states it through, the launcher's call for it. A module whose card opens nothing (the account widgets, owner 2026-12-18,
/// WR-113) names none of them; its items open through the launcher's own calls for a message, an event or a person.
/// </summary>
internal static class CardTargets
{
    private static readonly string[] Words = ["CardOpen", "IWidgetOpens", "OpenCard"];

    /// <summary>The files of the module <paramref name="project"/> (its tests left out) that name one, as "File.cs: word".</summary>
    public static IReadOnlyList<string> NamedIn(string project)
    {
        var module = RepoFiles.WidgetModules().Single(m => Path.GetFileName(m) == project);
        return [.. RepoFiles.CSharp(module).SelectMany(f => Words.Where(File.ReadAllText(f).Contains).Select(word => $"{Path.GetFileName(f)}: {word}"))];
    }
}
