using System.Globalization;
using System.Text.RegularExpressions;
using Themia.Core.Diagnostics;

namespace Themia.Core.Versions;

/// <summary>
/// [S-20200] The version notes: <c>CHANGELOG.md</c> at the repo's root, the one place they are written, built into
/// Core and read from there, never from the network. <see cref="Read"/> takes the file's one shape and refuses anything
/// else with the line it is on; the tests read the shipped file, so a mistake in it fails there and never reaches a user.
/// </summary>
public static partial class VersionNotes
{
    private const string Scope = "versions";
    private const string Resource = "version-notes/CHANGELOG.md";

    private static readonly Lazy<IReadOnlyList<VersionEntry>> Shipped = new(Load);

    /// <summary>
    /// [S-20200] Every version, newest first; what is not released yet before them where there is any. Read the first
    /// time it is asked for. Empty (and logged) if the build's file cannot be read.
    /// </summary>
    public static IReadOnlyList<VersionEntry> All => Shipped.Value;

    /// <summary>[S-20203] The entry of <see cref="All"/> that is the running build's own (<see cref="CurrentOf"/>).</summary>
    public static VersionEntry? Current(string build) => CurrentOf(All, build);

    /// <summary>
    /// [S-20203] Which of <paramref name="entries"/> is <paramref name="build"/>'s own ("1.0.1", "1.0.1+commit"). A build
    /// with unreleased notes holds those changes, so they are its own whatever its number says: a release has none left
    /// (the release's tests), and a commit behind the number tells nothing, a release's build carries one too. Without
    /// them it is the version of its number; null where the file has none.
    /// </summary>
    public static VersionEntry? CurrentOf(IReadOnlyList<VersionEntry> entries, string build)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(build);
        if (entries.FirstOrDefault(e => e.IsUnreleased) is { } unreleased)
        {
            return unreleased;
        }

        var number = build.Split('+', '-')[0];
        return entries.FirstOrDefault(e => e.Id == number);
    }

    /// <summary>
    /// [S-20202] A changelog's text read: a <c># </c> title and an introduction, then the versions, each
    /// <c>## [1.2.3] - 2026-12-31</c> (<c>## [Unreleased]</c> once, first), one sentence if it has one, and its notes as
    /// <c>- </c> lines under <c>### Added</c>, <c>Changed</c>, <c>Fixed</c> or <c>Removed</c>. An unreleased heading with
    /// nothing under it is no entry.
    /// </summary>
    /// <exception cref="FormatException">The text has another shape; the message names the line.</exception>
    public static IReadOnlyList<VersionEntry> Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var entries = new List<VersionEntry>();
        Draft? draft = null;
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var (line, at) = (lines[i].TrimEnd(), i + 1);
            if (i == 0 && !line.StartsWith("# ", StringComparison.Ordinal))
            {
                throw Bad(at, "the file starts with its title, '# Changelog'");
            }

            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                Finish(draft, entries);
                draft = Heading(line, at, entries.Count == 0 && draft is null);
            }
            else if (draft is null || line.Length == 0)
            {
                // The introduction, and the empty lines between the parts.
            }
            else if (line.StartsWith("### ", StringComparison.Ordinal))
            {
                draft.Open(line[4..], at);
            }
            else
            {
                draft.Add(line, at);
            }
        }

        Finish(draft, entries);
        return entries.Any(e => !e.IsUnreleased) ? entries : throw Bad(lines.Length, "the file has no version");
    }

    private static IReadOnlyList<VersionEntry> Load()
    {
        try
        {
            using var stream = typeof(VersionNotes).Assembly.GetManifestResourceStream(Resource)
                ?? throw new FormatException("the build holds no changelog");
            using var reader = new StreamReader(stream);
            return Read(reader.ReadToEnd());
        }
        catch (FormatException ex)
        {
            Log.Error(Scope, "the version notes cannot be read; none are shown", ex);
            return [];
        }
    }

    private static Draft Heading(string line, int at, bool first)
    {
        if (line == "## [Unreleased]")
        {
            return first ? new Draft(null, null, at) : throw Bad(at, "Unreleased stands once, before every version");
        }

        if (VersionHeading().Match(line) is not { Success: true } match
            || !Version.TryParse(match.Groups[1].Value, out var number)
            || !DateOnly.TryParseExact(match.Groups[2].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            throw Bad(at, "a version's heading is '## [1.2.3] - 2026-12-31' or '## [Unreleased]'");
        }

        return new Draft(number, date, at);
    }

    private static void Finish(Draft? draft, List<VersionEntry> entries)
    {
        if (draft?.Entry() is not { } entry)
        {
            return;
        }

        if (entries.LastOrDefault() is { Number: { } newer } above && (entry.Number >= newer || entry.Date > above.Date))
        {
            throw Bad(draft.Line, $"{entry.Id} stands under {above.Id}: the newest version comes first, each once");
        }

        entries.Add(entry);
    }

    private static FormatException Bad(int line, string why) => new($"CHANGELOG.md, line {line}: {why}");

    [GeneratedRegex(@"^## \[((?:0|[1-9][0-9]*)(?:\.(?:0|[1-9][0-9]*)){2})\] - ([0-9]{4}-[0-9]{2}-[0-9]{2})$")]
    private static partial Regex VersionHeading();

    /// <summary>What Markdown would draw and the app, which shows a note's text as it stands, would not.</summary>
    [GeneratedRegex(@"\*\*|__|`|\]\(|<[a-zA-Z/!]")]
    private static partial Regex Markup();

    /// <summary>A version while its lines are read.</summary>
    private sealed class Draft(Version? number, DateOnly? date, int line)
    {
        private readonly Dictionary<VersionNoteKind, List<string>> _groups = [];
        private string? _title;
        private List<string>? _open;
        private int _openedAt;

        /// <summary>The line its heading is on.</summary>
        public int Line => line;

        public void Open(string heading, int at)
        {
            CheckOpen();
            VersionNoteKind? named = heading switch
            {
                "Added" => VersionNoteKind.Added,
                "Changed" => VersionNoteKind.Changed,
                "Fixed" => VersionNoteKind.Fixed,
                "Removed" => VersionNoteKind.Removed,
                _ => null,
            };
            if (named is not { } kind)
            {
                throw Bad(at, $"'{heading}' is not Added, Changed, Fixed or Removed");
            }

            (_open, _openedAt) = ([], at);
            if (!_groups.TryAdd(kind, _open))
            {
                throw Bad(at, $"'{heading}' stands twice in one version");
            }
        }

        public void Add(string text, int at)
        {
            if (Markup().IsMatch(text))
            {
                throw Bad(at, "a note is plain text: no bold, code, links or tags");
            }

            if (_open is null)
            {
                _title = _title is null && !text.StartsWith('-') && !text.StartsWith('#') && !char.IsWhiteSpace(text[0])
                    ? text
                    : throw Bad(at, "one sentence at most stands before a version's first '### ' heading");
            }
            else if (text.StartsWith("- ", StringComparison.Ordinal) && !char.IsWhiteSpace(text[2]))
            {
                _open.Add(text[2..]);
            }
            else if (_open.Count > 0 && text.StartsWith("  ", StringComparison.Ordinal) && !text.TrimStart().StartsWith("- ", StringComparison.Ordinal))
            {
                // A long note may go on, indented, on the next line.
                _open[^1] += " " + text.Trim();
            }
            else
            {
                throw Bad(at, "a note is one line that starts with '- '");
            }
        }

        /// <summary>The version as read; null for an unreleased heading with nothing under it.</summary>
        public VersionEntry? Entry()
        {
            CheckOpen();
            if (_title is null && _groups.Count == 0)
            {
                return number is null ? null : throw Bad(line, "the version says nothing: a sentence or a note");
            }

            return new VersionEntry(number, date, _title, [.. _groups.OrderBy(g => g.Key).Select(g => new VersionNoteGroup(g.Key, g.Value))]);
        }

        private void CheckOpen()
        {
            if (_open is { Count: 0 })
            {
                throw Bad(_openedAt, "the heading has no notes under it");
            }
        }
    }
}
