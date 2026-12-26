using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Versions;

namespace Themia.Core.Settings;

/// <summary>
/// [S-20314] [S-20683] [S-24375] Versions, a card of the About tab folded until opened (owner, 2026-12-26: "move the versions over to
/// about as well, hide them behind an expand panel"; WR-164: "all versions should be expandable / collapsable, even the current
/// one, it should just be a list of bullet points with the newest updates"): every version of <see cref="VersionNotes"/>, newest first.
/// </summary>
public static partial class SettingsMenu
{
    /// <summary>[S-20314] The Versions card: the shipped notes, seen from the running build.</summary>
    public static SettingsSubmenu Versions(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        return new SettingsSubmenu(Keys.Versions, Str.SettingsPages_General_Versions.Text(), Glyphs.History, VersionLines(VersionNotes.All, host.About.Version)) { Card = true, Inline = true };
    }

    /// <summary>[S-20683] How many of a version's points its card shows before the rest folds away.</summary>
    public const int VersionPoints = 8;

    /// <summary>
    /// [S-20314] Every version a row that opens in place, newest first, what is not released yet before them. The one of
    /// <paramref name="build"/>'s number says "This version" before its date.
    /// </summary>
    public static IReadOnlyList<SettingsLine> VersionLines(IReadOnlyList<VersionEntry> entries, string build)
    {
        ArgumentNullException.ThrowIfNull(entries);

        // [S-20203] says Unreleased is a snapshot's own entry; here it stands under its own name, so the number's is the one marked.
        var own = VersionNotes.CurrentOf([.. entries.Where(e => !e.IsUnreleased)], build);
        return [.. entries.Select(entry =>
        {
            string?[] said = [entry == own ? Str.Versions_ThisVersion.Text() : null, entry.DateText];
            return new SettingsSubmenu(VersionKey(entry), entry.Name, null, Points(entry))
            {
                Card = true,
                Inline = true,
                Value = said.Any(s => s is not null) ? string.Join(" · ", said.OfType<string>()) : null,
            };
        })];
    }

    private static string VersionKey(VersionEntry entry) => Keys.Versions + "/" + entry.Id;

    /// <summary>
    /// [S-20683] A version as bullet points and nothing else: its sentence, then its notes in the changelog's order of kinds, no
    /// kind named; past <see cref="VersionPoints"/> of them "and 23 more", which unfolds the rest where it stands.
    /// </summary>
    private static List<SettingsLine> Points(VersionEntry entry)
    {
        var key = VersionKey(entry);
        string?[] title = [entry.Title];
        var points = title.OfType<string>().Concat(entry.Groups.SelectMany(g => g.Notes))
            .Select((text, i) => (SettingsLine)new SettingsNote(key + "/" + i, text) { Bullet = true })
            .ToList();
        return points.Count <= VersionPoints
            ? points
            : [.. points.Take(VersionPoints), new SettingsSubmenu(key + "/more", Str.Shell_About_AndMore.Plural(points.Count - VersionPoints), null, points[VersionPoints..]) { Inline = true }];
    }
}
