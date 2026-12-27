using System.Text.RegularExpressions;
using Microsoft.UI.Xaml;
using Themia.Tests;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-24690] A type of WinUI that the code asks for (<c>is</c>, <c>as</c>, a case, a cast) and never makes is left out of the published build, where every such
/// question is then answered with no. So it is named in <c>KeptTypes</c>.
/// </summary>
public sealed partial class KeptTypesGuardTests
{
    /// <summary>The classes of WinUI, by name: objects of the interface, and how a window stands.</summary>
    private static readonly HashSet<string> Known =
        [.. typeof(FrameworkElement).Assembly.GetExportedTypes().Where(static t => t.IsClass && typeof(DependencyObject).IsAssignableFrom(t)).Select(static t => t.Name), "OverlappedPresenter"];

    /// <summary>Bases that every build makes something of (<c>CommandBarFlyout</c>: Themia's own bar menu is one).</summary>
    private static readonly HashSet<string> Always =
        ["DependencyObject", "UIElement", "FrameworkElement", "Control", "Panel", "Brush", "IconElement", "ImageSource", "Inline", "Geometry", "Transition", "CommandBarFlyout"];

    [GeneratedRegex(@"\b(?:is|not|as|case|or)\s+(?:Microsoft\.UI\.[\w.]+\.)?([A-Z]\w+)\b(?!\.)|\b\w+<([A-Z]\w+)>\(|\((?:Microsoft\.UI\.[\w.]+\.)?([A-Z]\w+)\)\s*[\w(@]|^\s*([A-Z]\w+)(?: \w+| \{.*\})?(?: when .*)?\s*=>", RegexOptions.Multiline)]
    private static partial Regex Asks();

    [GeneratedRegex(@"\bnew\s+(?:Microsoft\.UI\.[\w.]+\.)?(\w+)\s*[({]|\b(\w+)\s+\w+\s*=\s*new\s*\(")]
    private static partial Regex Makes();

    [GeneratedRegex(@"//[^\n]*")]
    private static partial Regex Comment();

    private static string Group(Match match) => match.Groups.Cast<Group>().Skip(1).First(static g => g.Success).Value;

    private static List<string> Asked(IReadOnlyCollection<string> sources)
    {
        var plain = sources.Select(static s => Comment().Replace(s, string.Empty)).ToList();
        var made = plain.SelectMany(static s => Makes().Matches(s)).Select(Group).ToHashSet();
        return [.. plain.SelectMany(static s => Asks().Matches(s)).Select(Group).Where(t => Known.Contains(t) && !Always.Contains(t) && !made.Contains(t)).Distinct().Order(StringComparer.Ordinal)];
    }

    [Fact]
    public void S24690_every_type_asked_for_and_never_made_is_kept()
    {
        var gallery = $"{Path.DirectorySeparatorChar}Gallery{Path.DirectorySeparatorChar}";
        var sources = RepoFiles.CSharp(RepoFiles.Src).Where(f => !f.Contains($"Shell{gallery}", StringComparison.Ordinal) && !f.EndsWith("KeptTypes.cs", StringComparison.Ordinal)).Select(File.ReadAllText).ToList();
        var kept = Regex.Matches(File.ReadAllText(Path.Combine(RepoFiles.SdkWinUI, "Shell", "KeptTypes.cs")), @"typeof\((\w+)\)").Select(static m => m.Groups[1].Value).ToHashSet();

        var missing = Asked(sources).Except(kept).ToList();
        Assert.True(missing.Count == 0, "asked for, never made and not in KeptTypes: " + string.Join(", ", missing));
    }

    [Theory]
    [InlineData("return source is Thumb;", true)]
    [InlineData("return source is ButtonBase or Thumb;", true)]
    [InlineData("var thumb = (Thumb)part;", true)]
    [InlineData("return move switch\n{\n    Thumb thumb => 1,\n};", true)]
    [InlineData("root.Under().OfType<Thumb>()", true)]
    [InlineData("var thumb = new Thumb(); return source is Thumb;", false)]
    [InlineData("// source is Thumb", false)]
    [InlineData("return kind is Part.Thumb;", false)]
    public void S24690_the_guard_sees_every_way_to_ask(string code, bool asked) => Assert.Equal(asked, Asked([code]).Contains("Thumb"));
}
