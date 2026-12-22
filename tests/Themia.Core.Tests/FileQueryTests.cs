using Themia.Core.Files;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20260] [S-20261] A query of files as it is typed: its patterns, its folders, and which queries are one search.</summary>
public sealed class FileQueryTests
{
    private static FilePatterns Of(string typed)
    {
        var (patterns, problem) = FilePatterns.Parse(typed);
        Assert.Equal(FilePatternProblem.None, problem);
        return patterns!;
    }

    [Theory]
    [InlineData("*.pptx", "Plan.PPTX", true)]
    [InlineData("*.pptx", "Plan.pptx.bak", false)]
    [InlineData("*.pptx", "Plan.ppt", false)]
    [InlineData("*.pptx; *.potx", "Master.potx", true)]
    [InlineData("budget*", "Budget 2027.xlsx", true)]
    [InlineData("budget*", "Old budget.xlsx", false)]
    [InlineData("report-?.pdf", "report-7.pdf", true)]
    [InlineData("report-?.pdf", "report-17.pdf", false)]
    [InlineData("*.*", "README", true)]
    [InlineData("*", "README", true)]
    [InlineData("README", "readme", true)]
    [InlineData("README", "readme.md", false)]
    [InlineData(".pptx", "Plan.pptx", true)]
    [InlineData(".gitignore", ".gitignore", true)]
    public void S20260_a_pattern_matches_the_files_name_with_windows_wildcards_case_ignored(string typed, string name, bool found)
        => Assert.Equal(found, Of(typed).Matches(name));

    [Theory]
    [InlineData(null, FilePatternProblem.Empty)]
    [InlineData("  ; ;", FilePatternProblem.Empty)]
    [InlineData(@"C:\Work\*.pptx", FilePatternProblem.InvalidCharacters)]
    [InlineData("*.pptx|*.pdf", FilePatternProblem.InvalidCharacters)]
    [InlineData("a\u0001b", FilePatternProblem.InvalidCharacters)]
    public void S20260_what_cannot_be_a_pattern_is_refused_with_its_reason(string? typed, FilePatternProblem problem)
        => Assert.Equal((null, problem), FilePatterns.Parse(typed));

    [Fact]
    public void S20260_patterns_are_bounded_and_each_is_kept_once()
    {
        Assert.Equal(FilePatternProblem.TooMany, FilePatterns.Parse(string.Join(';', Enumerable.Range(0, FilePatterns.Most + 1).Select(i => $"*.{i}"))).Problem);
        Assert.Equal(FilePatternProblem.TooLong, FilePatterns.Parse(new string('a', FilePatterns.MaxLength + 1)).Problem);
        Assert.Equal("*.pptx; *.pdf", Of(" *.pptx ;*.PPTX;.pptx; *.pdf;").ToString());
    }

    [Fact]
    public void S20261_a_query_without_a_folder_or_a_pattern_is_none()
    {
        Assert.Null(FileQuery.Create([], "*.pptx", true, false));
        Assert.Null(FileQuery.Create([@"C:\Work"], " ", true, false));
        Assert.Null(FileQuery.Create(["Work", @"C:\W*rk", ""], "*.pptx", true, false));
        Assert.Null(FileQuery.Create(null, null, true, false));
    }

    [Fact]
    public void S20261_a_folder_within_another_is_looked_in_once_unless_the_folders_below_are_not()
    {
        string[] folders = [@"C:\Work", @"C:\Work\Decks", @"c:\work\", @"C:\Workshop"];
        Assert.Equal([@"C:\Work", @"C:\Workshop"], FileQuery.Create(folders, "*", true, false)!.Roots);
        Assert.Equal([@"C:\Work", @"C:\Work\Decks", @"C:\Workshop"], FileQuery.Create(folders, "*", false, false)!.Roots);
    }

    [Fact]
    public void S20261_queries_that_find_the_same_share_one_key_and_others_do_not()
    {
        var one = FileQuery.Create([@"C:\A", @"C:\B"], "*.pptx;*.pdf", true, false)!;
        Assert.Equal(one.Key, FileQuery.Create([@"c:\b\", @"C:\A"], "*.PDF; *.pptx", true, false)!.Key);
        Assert.NotEqual(one.Key, FileQuery.Create([@"C:\A", @"C:\B"], "*.pptx;*.pdf", false, false)!.Key);
        Assert.NotEqual(one.Key, FileQuery.Create([@"C:\A", @"C:\B"], "*.pptx;*.pdf", true, true)!.Key);
        Assert.NotEqual(one.Key, FileQuery.Create([@"C:\A"], "*.pptx;*.pdf", true, false)!.Key);
    }

    [Fact]
    public void S20261_environment_variables_name_the_users_own_folders()
        => Assert.Equal([@"C:\Users\Robin\Documents"], FileQuery.Create([@"%USERPROFILE%\Documents"], "*", true, false, s => s.Replace("%USERPROFILE%", @"C:\Users\Robin", StringComparison.Ordinal))!.Roots);
}
