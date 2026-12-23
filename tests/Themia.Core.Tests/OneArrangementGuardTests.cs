using System.Text.RegularExpressions;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20899] A view has one arrangement: nothing of the layouts per screen size it once had comes back beside it.</summary>
public sealed partial class OneArrangementGuardTests
{
    /// <summary>The types, members and strings that went (WR-159).</summary>
    [GeneratedRegex(@"\b(?:ViewLayout|LayoutPreviews?|LayoutFit|LayoutSeed|LayoutNames|LayoutCommands|LayoutSpread|LayoutsCheck|LayoutsRender|FirstLayout|ShownLayout|DeleteLayout|RemakeLayout|SettingsPages_Layouts\w*)\b|\bAppHost\.EditLayout\b|--(?:check|render) layouts\b")]
    private static partial Regex Gone();

    [Fact]
    public void S20899_nothing_of_the_layouts_per_screen_size_is_left_in_the_source()
    {
        var found = RepoFiles.CSharp(RepoFiles.Src)
            .SelectMany(file => Gone().Matches(File.ReadAllText(file)).Select(m => $"{Path.GetRelativePath(RepoFiles.Root, file)}: {m.Value}"))
            .Distinct()
            .ToList();

        Assert.True(found.Count == 0, $"a view has one arrangement, scaled to each screen ([S-20890], [S-20891]): {string.Join("; ", found)}");
    }

    [Fact]
    public void S20899_no_string_speaks_of_a_views_layouts()
    {
        var found = Directory.EnumerateFiles(RepoFiles.Src, "*.json", SearchOption.AllDirectories)
            .Where(f => Path.GetFileName(Path.GetDirectoryName(f)) == "Locales" && File.ReadAllText(f).Contains("\"settingsPages.layouts", StringComparison.Ordinal))
            .Select(f => Path.GetRelativePath(RepoFiles.Root, f))
            .ToList();

        Assert.Empty(found);
    }
}
