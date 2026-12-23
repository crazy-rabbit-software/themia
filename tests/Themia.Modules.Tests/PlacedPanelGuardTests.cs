using System.Text.RegularExpressions;
using Themia.Tests;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-21005] A card whose parts a rule places (<c>PlacedPanel</c>) lays them again on a new size or when it is told of new data
/// (<c>Again()</c>). One that invalidates its measure itself lays nothing and stays as it was, silently: this makes that miss loud. It reads
/// every source under <c>src</c> for the classes that derive from the panel, directly or through another, and for the fields that hold one.
/// </summary>
public sealed partial class PlacedPanelGuardTests
{
    private const string Panel = "PlacedPanel";

    /// <summary>A class and the first type it derives from, its primary constructor passed over.</summary>
    [GeneratedRegex(@"\bclass\s+(\w+)(?:<[^>{]*>)?\s*(?:\((?:[^()]|\([^()]*\))*\))?\s*:\s*(?:\w+\.)*(\w+)")]
    private static partial Regex Derives();

    [GeneratedRegex(@"\bclass\s+(\w+)")]
    private static partial Regex Class();

    /// <summary>An invalidation and what it is called on; nothing: the class itself.</summary>
    [GeneratedRegex(@"(?:(\w+)\s*[?!]?\s*\.\s*)?\bInvalidate(?:Measure|Arrange)\s*\(\s*\)")]
    private static partial Regex Invalidates();

    /// <summary>Comments; a line in one breaks nothing.</summary>
    [GeneratedRegex(@"//[^\n]*|/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex Comments();

    /// <summary>Each call that would lay nothing, as "file:line".</summary>
    private static List<string> Offences(IReadOnlyDictionary<string, string> sources)
    {
        var code = sources.ToDictionary(s => s.Key, s => Comments().Replace(s.Value, m => new string('\n', m.Value.Count(c => c == '\n'))));
        var bases = code.Values.SelectMany(c => Derives().Matches(c)).Select(m => (Name: m.Groups[1].Value, Base: m.Groups[2].Value)).ToHashSet();
        var placed = new HashSet<string> { Panel };
        while (bases.Where(b => placed.Contains(b.Base) && !placed.Contains(b.Name)).Select(b => b.Name).ToList() is { Count: > 0 } more)
        {
            placed.UnionWith(more);
        }

        var held = new Regex($@"\b(?:{string.Join('|', placed)})\??\s+(\w+)\s*(?:[=;{{,)]|=>)|\b(?:var\s+)?(\w+)\s*=\s*new\s+(?:{string.Join('|', placed)})\b");
        var offences = new List<string>();
        foreach (var (file, text) in code.OrderBy(c => c.Key, StringComparer.Ordinal))
        {
            var names = Class().Matches(text).Select(m => m.Groups[1].Value).ToList();
            if (names.Contains(Panel))
            {
                continue;
            }

            var own = names.Exists(placed.Contains);
            var fields = held.Matches(text).SelectMany(m => new[] { m.Groups[1].Value, m.Groups[2].Value }).Where(n => n.Length > 0).ToHashSet();
            offences.AddRange(Invalidates().Matches(text)
                .Where(m => own || fields.Contains(m.Groups[1].Value))
                .Select(m => $"{file}:{text.AsSpan(0, m.Index).Count('\n') + 1}"));
        }

        return offences;
    }

    [Fact]
    public void S21005_a_placed_card_says_new_data_through_Again_and_never_invalidates_itself()
    {
        var root = RepoFiles.At("src");
        var sources = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(f => !Path.GetRelativePath(root, f).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(p => p is "bin" or "obj" or "Tests" or "Fixtures"))
            .ToDictionary(f => Path.GetRelativePath(RepoFiles.Root, f).Replace('\\', '/'), File.ReadAllText);
        Assert.Contains("src/Themia.Sdk.WinUI/Cards/PlacedPanel.cs", sources.Keys);

        var offences = Offences(sources);
        Assert.True(offences.Count == 0, "a PlacedPanel lays its parts on a new size or after Again() only; say a change through Again(): " + string.Join(", ", offences));
    }

    [Fact]
    public void S21005_the_guard_sees_a_card_a_card_through_a_base_its_other_part_and_one_held_in_a_field()
    {
        var found = Offences(new Dictionary<string, string>
        {
            ["Panel.cs"] = "public abstract partial class PlacedPanel : Panel { void Again() { InvalidateMeasure(); } }",
            ["Direct.cs"] = "sealed partial class Direct : PlacedPanel, IView\n{\n    void Show() => InvalidateMeasure();\n}",
            ["Base.cs"] = "abstract class Base(Func<int, int> rule) : Cards.PlacedPanel { }",
            ["Through.cs"] = "class Through : Base { void Show() { this.InvalidateArrange(); } }",
            ["Through.More.cs"] = "partial class Through { void Hide() { InvalidateMeasure(); } }",
            ["Holds.cs"] = "class Holds : Grid { private readonly Direct _face = new(); void Show() { _face.InvalidateMeasure(); _other.InvalidateMeasure(); } }",
            ["Fine.cs"] = "class Fine : PlacedPanel { /* never\n InvalidateMeasure() */ void Show() => Again(); // InvalidateMeasure()\n}",
            ["Another.cs"] = "class Another : Panel { void Show() => InvalidateMeasure(); }",
        });
        Assert.Equal(["Direct.cs:3", "Holds.cs:1", "Through.More.cs:1", "Through.cs:1"], found);
    }
}
