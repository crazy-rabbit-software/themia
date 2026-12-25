using System.Runtime.CompilerServices;

namespace Themia.Tests;

/// <summary>
/// Where the source-scanning tests find the repository's files: one locator for both test projects,
/// so a rule that reads source (a view's alignment, a page's rows, the confirmation flyout) reads
/// every place that code may live, the app, the SDK's UI parts and every widget module, and keeps
/// reading them when code moves between those places.
/// </summary>
internal static class RepoFiles
{
    /// <summary>The repository root: found from this source file, not the test binaries, which may build outside the repository.</summary>
    public static string Root { get; } = FindRoot();

    /// <summary><c>src/</c>.</summary>
    public static string Src => Path.Combine(Root, "src");

    /// <summary>A path under the root.</summary>
    public static string At(params string[] parts) => Path.Combine([Root, .. parts]);

    /// <summary>The app's widget views and their parts (<c>src/Themia.App/Widgets</c>).</summary>
    public static string AppWidgets => At("src", "Themia.App", "Widgets");

    /// <summary>The SDK's UI parts (<c>src/Themia.Sdk.WinUI</c>).</summary>
    public static string SdkWinUI => At("src", "Themia.Sdk.WinUI");

    /// <summary>Every widget module project folder (<c>src/Widgets/Themia.Widget.*</c>).</summary>
    public static IEnumerable<string> WidgetModules()
        => Directory.EnumerateDirectories(At("src", "Widgets"), "Themia.Widget.*")
            .Where(d => File.Exists(Path.Combine(d, Path.GetFileName(d) + ".csproj")));

    /// <summary>Every file that holds rules: the areas' (<c>docs/spec</c>, its list of retired numbers aside) and each module's own.</summary>
    public static IEnumerable<string> Specs()
        => Directory.EnumerateFiles(At("docs", "spec"), "*.md").Where(f => f != RetiredTagsFile)
            .Concat(Directory.EnumerateFiles(Src, "SPEC.md", new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 2 }));

    private static string RetiredTagsFile => At("docs", "spec", "RETIRED.md");

    /// <summary>The numbers of the rules that no longer hold (<c>docs/spec/RETIRED.md</c>): "7, 10-12" in its fenced block.</summary>
    public static IReadOnlySet<int> RetiredTags()
    {
        var tags = new HashSet<int>();
        foreach (var run in File.ReadAllText(RetiredTagsFile).Split("```")[1].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var ends = run.Split('-').Select(n => int.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            tags.UnionWith(Enumerable.Range(ends[0], ends[^1] - ends[0] + 1));
        }

        return tags;
    }

    /// <summary>The C# sources under <paramref name="folder"/>, build output and a module's own <c>Tests/</c> left out.</summary>
    public static IEnumerable<string> CSharp(string folder)
        => Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(f =>
            {
                var relative = Path.GetRelativePath(folder, f).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                return !relative.Any(p => p is "bin" or "obj" or "Tests");
            });

    /// <summary>Every C# source under <paramref name="folder"/> (a path under the root), tests included, build output left out.</summary>
    public static IEnumerable<string> Sources(params string[] folder)
    {
        var root = At(folder);
        return Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(f => !Path.GetRelativePath(root, f).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(p => p is "bin" or "obj" or "artifacts"));
    }

    /// <summary><paramref name="file"/>'s path from the root, with forward slashes: how an allow-list names a file.</summary>
    public static string Relative(string file) => Path.GetRelativePath(Root, file).Replace('\\', '/');

    /// <summary>
    /// [S-7069] An allow-list by path, checked both ways: every offender must be on it, and every entry must still
    /// exist and still offend (shrink only). Returns what is wrong, empty when nothing is.
    /// </summary>
    public static IReadOnlyList<string> AllowList(IEnumerable<string> offenders, IReadOnlyCollection<string> allowed)
    {
        var found = offenders.Select(Relative).ToHashSet(StringComparer.Ordinal);
        return [
            .. found.Where(f => !allowed.Contains(f)).Order(StringComparer.Ordinal).Select(f => $"{f}: not allowed"),
            .. allowed.Where(a => !found.Contains(a)).Order(StringComparer.Ordinal).Select(a => $"{a}: allowed, but gone or no longer offending (take it off)"),
        ];
    }

    /// <summary>
    /// Every source a widget view may be built from: the app's widgets, the SDK's widget parts
    /// (<c>src/Themia.Sdk.WinUI/Widgets</c>), the kit's
    /// UI parts (<c>src/Themia.Sdk.WinUI/Kit</c>) and every widget module (views, their parts and
    /// their menu lines; previews included).
    /// </summary>
    public static IEnumerable<string> ViewSources()
        => CSharp(AppWidgets)
            .Concat(CSharp(Path.Combine(SdkWinUI, "Widgets")))
            .Concat(CSharp(SdkKit))
            .Concat(WidgetModules().SelectMany(CSharp));

    /// <summary>The kit's UI parts (<c>src/Themia.Sdk.WinUI/Kit</c>).</summary>
    public static string SdkKit => Path.Combine(SdkWinUI, "Kit");

    /// <summary>The one source file named <paramref name="fileName"/> under <c>src/</c>, wherever it lives now.</summary>
    public static string Source(string fileName)
    {
        var found = CSharp(Src).Where(f => string.Equals(Path.GetFileName(f), fileName, StringComparison.Ordinal)).ToList();
        return found.Count == 1
            ? found[0]
            : throw new FileNotFoundException($"{found.Count} files named {fileName} under src/ (expected one)", fileName);
    }

    private static string FindRoot([CallerFilePath] string here = "")
    {
        for (var dir = new FileInfo(here).Directory; dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Themia.slnx")) && Directory.Exists(Path.Combine(dir.FullName, "src")))
            {
                return dir.FullName;
            }
        }

        throw new DirectoryNotFoundException("repository root (Themia.slnx beside src/) not found above this test's source");
    }
}
