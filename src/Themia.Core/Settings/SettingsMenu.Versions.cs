using Themia.Core.Localization;
using Themia.Core.Versions;

namespace Themia.Core.Settings;

/// <summary>
/// [S-20314] Versions, a tab of the General page (owner, 2026-12-22, WR-131: "there should also be a versions tab which has
/// all the version notes and changelog"): every version of <see cref="VersionNotes"/>, newest first.
/// </summary>
public static partial class SettingsMenu
{
    /// <summary>[S-20314] The Versions tab's lines: the shipped notes, seen from the running build.</summary>
    public static SettingsSubmenu Versions(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        return new SettingsSubmenu(Keys.Versions, Str.SettingsPages_General_Versions.Text(), null, VersionLines(VersionNotes.All, host.About.Version));
    }

    /// <summary>
    /// [S-20314] What is not released yet, a section standing open under its name; then <paramref name="build"/>'s own
    /// version, open too, marked "This version"; then every other version a closed card that opens in place, the 0.x ones
    /// under "The earlier Themia app".
    /// </summary>
    public static IReadOnlyList<SettingsLine> VersionLines(IReadOnlyList<VersionEntry> entries, string build)
    {
        ArgumentNullException.ThrowIfNull(entries);

        // [S-20203] says Unreleased is a snapshot's own entry; here it stands under its own name, so the number's is the one marked.
        var released = entries.Where(e => !e.IsUnreleased).ToList();
        var own = VersionNotes.CurrentOf(released, build);
        var lines = new List<SettingsLine>();
        foreach (var open in entries.Where(e => e.IsUnreleased || e == own))
        {
            string?[] said = [open.Name, open == own ? Str.Versions_ThisVersion.Text() : null, open.DateText];
            lines.Add(new SettingsSubmenu(VersionKey(open), string.Join(" · ", said.OfType<string>()), null, NoteLines(open)));
        }

        var earlier = false;
        foreach (var entry in released.Where(e => e != own))
        {
            if (entry.IsEarlierApp && !earlier)
            {
                earlier = true;
                lines.Add(new SettingsHeading(Keys.Versions + "/earlier", Str.Versions_EarlierApp.Text()));
            }

            lines.Add(new SettingsSubmenu(VersionKey(entry), entry.Name, null, NoteLines(entry)) { Card = true, Value = entry.DateText });
        }

        return lines;
    }

    private static string VersionKey(VersionEntry entry) => Keys.Versions + "/" + entry.Id;

    /// <summary>[S-20314] A version's sentence, then its notes under the heading of their kind, each a line of plain words.</summary>
    private static List<SettingsLine> NoteLines(VersionEntry entry)
    {
        var key = VersionKey(entry);
        var lines = new List<SettingsLine>();
        if (entry.Title is { } title)
        {
            lines.Add(new SettingsNote(key + "/title", title));
        }

        foreach (var group in entry.Groups)
        {
            var at = key + "/" + group.Kind.ToString().ToLowerInvariant();
            lines.Add(new SettingsHeading(at, group.Heading));
            lines.AddRange(group.Notes.Select((note, i) => new SettingsNote(at + "/" + i, note)));
        }

        return lines;
    }
}
