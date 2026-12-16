using System.Text.RegularExpressions;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-19611] A layout is never deleted by itself: a view's layouts lose one only by the user's Delete on the Views page
/// (<c>LayoutCommands.Delete</c>, the host's <c>DeleteLayout</c>), by an undo or a change taken back (the restore builds the
/// layouts whole) and by the file's read and its repairs. A source guard, as the dock's: what no rule can hold is somebody
/// adding a second way.
/// </summary>
public sealed partial class LayoutDeleteGuardTests
{
    private static string Relative(string file) => Path.GetRelativePath(RepoFiles.Root, file).Replace('\\', '/');

    /// <summary>The files of <c>src/</c> with a line of code (not a comment) matching <paramref name="pattern"/>.</summary>
    private static List<string> FilesWith(Regex pattern)
        => [.. RepoFiles.CSharp(RepoFiles.Src)
            .Where(f => File.ReadLines(f).Any(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal) && pattern.IsMatch(line)))
            .Select(Relative)
            .Order(StringComparer.Ordinal)];

    /// <summary>A call of <c>ViewState.RemoveLayout</c>, its definition left out.</summary>
    [GeneratedRegex(@"\.RemoveLayout\(")]
    private static partial Regex RemovesLayout();

    /// <summary>A call of the user's Delete of a layout.</summary>
    [GeneratedRegex(@"\bLayoutCommands\.Delete\(")]
    private static partial Regex DeletesLayout();

    /// <summary>A call of <c>ViewState.Arrange</c> (the layouts set whole), the desktop's sort of the same name and the definition left out.</summary>
    [GeneratedRegex(@"(?<!DesktopSort)\b(?:\w+\.)?Arrange\(\s*widgets\b")]
    private static partial Regex SetsLayoutsWhole();

    /// <summary>A view's own list of layouts changed in place.</summary>
    [GeneratedRegex(@"\b_layouts\.(?:Remove|RemoveAt|RemoveAll|Clear|RemoveRange)\(")]
    private static partial Regex TakesFromTheList();

    [Fact]
    public void S19611_a_layout_leaves_its_view_only_by_delete_the_undo_and_the_read()
    {
        // The user's Delete alone removes one layout.
        Assert.Equal(["src/Themia.Core/Model/LayoutCommands.cs"], FilesWith(RemovesLayout()));
        Assert.Equal(["src/Themia.App/Services/AppHost.Layouts.cs"], FilesWith(DeletesLayout()));

        // The layouts set whole: the undo (LayoutHistory), a change taken back (StateWriter's restore), the file's read, and a
        // duplicate, which builds a new view's.
        Assert.Equal(
            ["src/Themia.Core/Model/LayoutHistory.cs", "src/Themia.Core/Model/ViewOps.cs", "src/Themia.Core/Model/ViewState.Read.cs", "src/Themia.Core/Storage/StateWriter.cs"],
            FilesWith(SetsLayoutsWhole()));

        // Inside the view, only RemoveLayout and Arrange take from its list.
        Assert.Equal(["src/Themia.Core/Model/AppState.cs"], FilesWith(TakesFromTheList()));
        var view = File.ReadAllText(RepoFiles.At("src", "Themia.Core", "Model", "AppState.cs"));
        Assert.Equal(2, TakesFromTheList().Matches(view).Count);
    }
}
