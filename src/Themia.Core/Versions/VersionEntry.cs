using Themia.Core.Localization;

namespace Themia.Core.Versions;

/// <summary>[S-20201] What a version note is about: the changelog's headings, a closed set in the order they are shown.</summary>
public enum VersionNoteKind
{
    Added = 0,
    Changed = 1,
    Fixed = 2,
    Removed = 3,
}

/// <summary>[S-20201] One version's notes of one kind, each a line of plain text; never empty.</summary>
public sealed record VersionNoteGroup(VersionNoteKind Kind, IReadOnlyList<string> Notes)
{
    /// <summary>[S-20204] The group's heading in the interface's language.</summary>
    public string Heading => Kind switch
    {
        VersionNoteKind.Added => Str.Versions_Added.Text(),
        VersionNoteKind.Changed => Str.Versions_Changed.Text(),
        VersionNoteKind.Fixed => Str.Versions_Fixed.Text(),
        VersionNoteKind.Removed => Str.Versions_Removed.Text(),
    };
}

/// <summary>
/// [S-20201] One version of the changelog: its number and date (both null for what is not released yet), the
/// sentence under its heading where it has one, and its notes by kind (none where the sentence says it all).
/// </summary>
public sealed record VersionEntry(Version? Number, DateOnly? Date, string? Title, IReadOnlyList<VersionNoteGroup> Groups)
{
    /// <summary>What changed since the newest version, not released yet.</summary>
    public bool IsUnreleased => Number is null;

    /// <summary>[S-20205] A version of the earlier Themia app (0.x), which this one replaced.</summary>
    public bool IsEarlierApp => Number is { Major: 0 };

    /// <summary>The same in every language, for a settings line's key: "1.0.1", "unreleased".</summary>
    public string Id => Number?.ToString(3) ?? "unreleased";

    /// <summary>[S-20204] What the entry is called: its number, or "Unreleased".</summary>
    public string Name => Number?.ToString(3) ?? Str.Versions_Unreleased.Text();

    /// <summary>[S-20204] Its date as the interface's language writes it ("December 7, 2026"); null for what is not released.</summary>
    public string? DateText => Date is { } date ? LocaleFormat.Date(date, DateStyle.Long) : null;
}
