using System.Text.RegularExpressions;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// A test named after a SPEC tag (<c>S512_…</c>) cites a live rule: one an area's file (<c>docs/spec</c>) or a module's SPEC.md
/// defines (<c>- **[S-512]**</c>). The tags cited that none defines are listed here, shrink only: re-home such a test under its
/// live tag (or drop the tag) and take it off the list.
/// </summary>
public sealed partial class SpecTagGuardTests
{
    /// <summary>Today's offenders, shrink only.</summary>
    private static readonly HashSet<int> Known = [102, 105, 220, 221, 222, 250, 251, 252, 253, 254, 303, 304, 305, 330, 331, 332, 333, 334, 335, 451, 499, 614, 659, 667, 704, 728, 836, 1068, 1173, 1401, 1402, 1403, 1404, 1405, 1406, 1407, 1408, 1409, 1411, 1706, 1708, 2260, 2449, 3543, 3718, 3736, 3821, 4800, 5555, 5560, 5561, 5562, 5563, 5570, 5580, 5581, 7031, 9918, 11931, 11941];

    [Fact]
    public void Test_names_cite_live_spec_tags()
    {
        var defined = Defined();
        var retired = RepoFiles.RetiredTags();
        var offending = TestMethods().Where(c => !defined.Contains(c.Tag)).ToList();
        var fresh = offending.Where(c => !Known.Contains(c.Tag)).Select(c => $"{c.Name} (S-{c.Tag}: {(retired.Contains(c.Tag) ? "retired" : "no SPEC defines it")})").Distinct().ToList();
        Assert.True(fresh.Count == 0, "a test cites a tag that is not a live rule: " + string.Join(", ", fresh));

        // Shrink only: a tag that no longer offends comes off the list.
        var stale = Known.Where(k => !offending.Any(c => c.Tag == k)).ToList();
        Assert.True(stale.Count == 0, "no longer cited by a test or live again; take it off Known: " + string.Join(", ", stale));
    }

    [Fact]
    public void No_rule_stands_under_a_retired_number()
    {
        var both = Defined().Where(RepoFiles.RetiredTags().Contains).Order().ToList();
        Assert.True(both.Count == 0, "docs/spec/RETIRED.md names tags that are rules: " + string.Join(", ", both));
    }

    private static HashSet<int> Defined()
        => [.. RepoFiles.Specs().SelectMany(File.ReadLines).Select(line => Definition().Match(line)).Where(m => m.Success)
            .Select(m => int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture))];

    private static IEnumerable<(string Name, int Tag)> TestMethods()
    {
        var files = RepoFiles.Sources("tests")
            .Concat(RepoFiles.Sources("src", "Widgets").Where(f => RepoFiles.Relative(f).Contains("/Tests/", StringComparison.Ordinal)));
        foreach (var file in files)
        {
            foreach (Match m in TestName().Matches(File.ReadAllText(file)))
            {
                yield return (m.Groups[1].Value, int.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture));
            }
        }
    }

    [GeneratedRegex(@"^\s*- \*\*\[S-(\d+)\]\*\*")]
    private static partial Regex Definition();

    [GeneratedRegex(@"\b(?:public|internal)\s+(?:async\s+)?(?:void|Task)\s+(S(\d+)_\w*)")]
    private static partial Regex TestName();
}
