using System.Globalization;
using System.Text.RegularExpressions;

namespace Themia.Core.Tests;

/// <summary>[S-20201] What a version note is about: the changelog's headings, a closed set in the order they stand in.</summary>
public enum VersionNoteKind
{
    Added = 0,
    Changed = 1,
    Fixed = 2,
    Removed = 3,
}

/// <summary>[S-20201] One version's notes of one kind, each a line of plain text; never empty.</summary>
public sealed record VersionNoteGroup(VersionNoteKind Kind, IReadOnlyList<string> Notes);

/// <summary>
/// [S-20201] One version of the changelog: its number and date (both null for what is not released yet), the
/// sentence under its heading where it has one, and its notes by kind (none where the sentence says it all).
/// </summary>
public sealed record VersionEntry(Version? Number, DateOnly? Date, string? Title, IReadOnlyList<VersionNoteGroup> Groups)
{
    /// <summary>What changed since the newest version, not released yet.</summary>
    public bool IsUnreleased => Number is null;

    /// <summary>"1.0.1", "unreleased".</summary>
    public string Id => Number?.ToString(3) ?? "unreleased";
}

/// <summary>
/// [S-20202] Reads <c>CHANGELOG.md</c>, which the website's changelog and the Store's notes are taken from, in its one shape and
/// refuses anything else with the line it is on, so a mistake in it fails the tests and never reaches a reader.
/// </summary>
public static partial class ChangelogFile
{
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

    /// <summary>What Markdown would draw and the website and the Store, which show a note's text as it stands, would not.</summary>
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
