using System.IO.Enumeration;
using Themia.Core.Widgets;

namespace Themia.Core.Files;

/// <summary>[S-20260] Why a typed set of file patterns cannot be looked for.</summary>
public enum FilePatternProblem
{
    None = 0,

    /// <summary>Nothing was typed, or only separators.</summary>
    Empty = 1,

    /// <summary>A character no file name can hold (a path is no pattern: the folders are their own setting).</summary>
    InvalidCharacters = 2,

    /// <summary>More patterns than <see cref="FilePatterns.Most"/>.</summary>
    TooMany = 3,

    /// <summary>Longer than <see cref="FilePatterns.MaxLength"/>.</summary>
    TooLong = 4,
}

/// <summary>
/// [S-20260] The file names a query looks for, as a user types them: <c>*.pptx; *.potx; budget*</c>. Patterns are split at
/// <c>;</c>, matched on the file's name alone with Windows' wildcards (<c>*</c> any run, <c>?</c> one character, <c>*.*</c>
/// every file), case ignored. An extension typed alone (<c>.pptx</c>) is every file that ends in it. Pure; a typed text is a
/// trust boundary, so what cannot be a pattern is refused with its reason, never thrown and never corrected.
/// </summary>
public sealed class FilePatterns
{
    /// <summary>The most patterns one query holds.</summary>
    public const int Most = 20;

    /// <summary>The longest text taken.</summary>
    public const int MaxLength = 400;

    /// <summary>What a file name cannot hold, less the two wildcards.</summary>
    private static readonly char[] Invalid = ['<', '>', '"', '|', '/', '\\', ':'];

    private readonly string[] _expressions;

    private FilePatterns(IReadOnlyList<string> patterns)
    {
        Patterns = patterns;
        _expressions = [.. patterns.Select(FileSystemName.TranslateWin32Expression)];
    }

    /// <summary>The patterns, in the order typed, each once.</summary>
    public IReadOnlyList<string> Patterns { get; }

    /// <summary>The patterns of <paramref name="typed"/>, or why there are none.</summary>
    public static (FilePatterns? Patterns, FilePatternProblem Problem) Parse(string? typed)
    {
        var text = typed ?? string.Empty;
        if (text.Length > MaxLength)
        {
            return (null, FilePatternProblem.TooLong);
        }

        var patterns = new List<string>();
        foreach (var part in text.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (part.IndexOfAny(Invalid) >= 0 || part.Any(char.IsControl))
            {
                return (null, FilePatternProblem.InvalidCharacters);
            }

            var pattern = part[0] == '.' && part.Length > 1 && part.IndexOfAny(['*', '?']) < 0 ? "*" + part : part;
            if (!patterns.Contains(pattern, StringComparer.OrdinalIgnoreCase))
            {
                patterns.Add(pattern);
            }
        }

        return patterns.Count switch
        {
            0 => (null, FilePatternProblem.Empty),
            > Most => (null, FilePatternProblem.TooMany),
            _ => (new FilePatterns(patterns), FilePatternProblem.None),
        };
    }

    /// <summary>Whether a file called <paramref name="name"/> is one of them.</summary>
    public bool Matches(ReadOnlySpan<char> name)
    {
        foreach (var expression in _expressions)
        {
            if (FileSystemName.MatchesWin32Expression(expression, name, ignoreCase: true))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The patterns as one text, as they would be typed.</summary>
    public override string ToString() => string.Join("; ", Patterns);
}

/// <summary>
/// [S-20261] A query of files: where to look, for which names, whether in the folders below too, and whether hidden files
/// count. Built only from checked parts (<see cref="Create"/>), so what reaches the disk is always a full path and a legal
/// pattern. Two queries that would find the same share one search (<see cref="Key"/>).
/// </summary>
public sealed class FileQuery
{
    /// <summary>The most folders one query looks in.</summary>
    public const int MostRoots = 12;

    private FileQuery(IReadOnlyList<string> roots, FilePatterns patterns, bool subfolders, bool hidden)
    {
        Roots = roots;
        Patterns = patterns;
        Subfolders = subfolders;
        Hidden = hidden;
        Key = string.Join('|',
        [
            subfolders ? "deep" : "flat",
            hidden ? "all" : "plain",
            .. roots.Select(FileDrops.Normalize).Order(StringComparer.Ordinal),
            "?",
            .. patterns.Patterns.Select(p => p.ToLowerInvariant()).Order(StringComparer.Ordinal),
        ]);
    }

    /// <summary>The folders looked in, full paths, none within another where the folders below are looked in too.</summary>
    public IReadOnlyList<string> Roots { get; }

    public FilePatterns Patterns { get; }

    /// <summary>Whether the folders below the roots are looked in.</summary>
    public bool Subfolders { get; }

    /// <summary>Whether hidden files are found and hidden folders looked in.</summary>
    public bool Hidden { get; }

    /// <summary>Equal for two queries that find the same, whatever the order they were typed in.</summary>
    public string Key { get; }

    /// <summary>
    /// The query, or null while it lacks a folder or a pattern. A folder that is no full path is left out; environment
    /// variables are filled by <paramref name="expand"/> (as the Folder's path, [S-11608]).
    /// </summary>
    public static FileQuery? Create(IEnumerable<string>? folders, string? patterns, bool subfolders, bool hidden, Func<string, string>? expand = null)
    {
        if (FilePatterns.Parse(patterns).Patterns is not { } parsed)
        {
            return null;
        }

        var valid = new List<string>();
        foreach (var folder in (folders ?? []).Take(MostRoots))
        {
            if (FolderPath.Resolve(folder, string.Empty, expand) is { IsValid: true, Path: var path } && !valid.Any(v => FileDrops.SamePath(v, path)))
            {
                valid.Add(path);
            }
        }

        // A folder within another is found with it: looked in twice, each of its files would stand twice.
        IReadOnlyList<string> roots = subfolders
            ? [.. valid.Where(path => !valid.Any(other => !FileDrops.SamePath(other, path) && FileDrops.IsWithin(path, other)))]
            : valid;
        return roots.Count == 0 ? null : new FileQuery(roots, parsed, subfolders, hidden);
    }
}

/// <summary>[S-20262] What one search found, and how much of the query it could cover.</summary>
/// <param name="Files">The files, in the order found; the widget sorts them.</param>
/// <param name="FoldersRead">How many folders were read.</param>
/// <param name="Unreadable">How many folders Windows refused or that failed.</param>
/// <param name="Missing">The query's own folders that were not there.</param>
/// <param name="Capped">A bound was hit: there are more folders or files than were looked at (<see cref="FileQueryLimits"/>).</param>
public sealed record FileQueryResult(IReadOnlyList<FolderEntry> Files, int FoldersRead, int Unreadable, IReadOnlyList<string> Missing, bool Capped);

/// <summary>[S-24243] How far a search that is running has come: no share of the whole, which nobody knows before it ends.</summary>
/// <param name="Files">The files found so far, in the order found.</param>
/// <param name="FoldersRead">How many folders were read so far.</param>
public sealed record FileQuerySoFar(IReadOnlyList<FolderEntry> Files, int FoldersRead);

/// <summary>[S-20262] The bounds of one search: a query over a whole drive ends, and says it is not whole.</summary>
/// <param name="Folders">The most folders read.</param>
/// <param name="Files">The most files held.</param>
public readonly record struct FileQueryLimits(int Folders, int Files)
{
    public static FileQueryLimits Default { get; } = new(20_000, 5_000);
}

/// <summary>
/// [S-20264] A query being answered (<c>IFolders.Find</c>): what was found last, kept up to date until it is disposed. Widgets
/// asking for the same share one search. UI thread.
/// </summary>
public interface IFileQuery : IDisposable
{
    /// <summary>What the last search found; null before the first one ended.</summary>
    FileQueryResult? Current { get; }

    /// <summary>[S-24243] What the first search has found until now, while it runs; null once it ended, and while <see cref="Current"/> stands.</summary>
    FileQuerySoFar? SoFar { get; }

    /// <summary>The whole query is being searched. A look at what changed alone is not said.</summary>
    bool Busy { get; }

    /// <summary>The last search failed as a whole, which a folder that could not be read is not (<see cref="FileQueryResult.Unreadable"/>).</summary>
    bool Failed { get; }

    /// <summary>Search again now, as the user asks: once more after a search that is running.</summary>
    void Refresh();

    /// <summary>The widget's own cadence: searches again where something is known to have changed, or cannot be known.</summary>
    void Tick();
}
