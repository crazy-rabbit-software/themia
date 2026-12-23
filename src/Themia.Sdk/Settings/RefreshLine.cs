using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;

namespace Themia.Core.Settings;

/// <summary>
/// [S-20660] Refresh, on the page of every widget whose data has a shared cadence (owner, 2026-12-23, WR-161: "these settings
/// should go into the widgets but should be marked as global settings somewhere"): how often its source is asked, one stored
/// value for every widget of that source ([S-3780]), its steps the one row of intervals ([S-20662]).
/// </summary>
public static class RefreshLine
{
    /// <summary>The line's key among its page's lines.</summary>
    public const string Key = "refresh";

    /// <summary>The line over the stored cadences; <paramref name="set"/> stores the minutes picked, never the ones that hold.</summary>
    public static SettingsSteps Of(CadenceUse use, RefreshPreferences refresh, Action<int> set)
    {
        ArgumentNullException.ThrowIfNull(use);
        return SettingsSteps.Of(
            Key,
            Str.Common_Refresh.Text(),
            Glyphs.Refresh,
            [.. use.Choices.Select(minutes => (minutes, UpdateCadence.Every(minutes)))],
            use.Minutes(refresh),
            set) with
        {
            Shares = SharedSettings.RefreshKey(use.Row),
            ForAll = use.Row.Everyone.Text(),
        };
    }

    /// <summary>
    /// [S-20660] Put <paramref name="line"/> after a page's own <paramref name="lines"/>, in a card of its own: before the note
    /// that ends them (a source's credit), where there is one.
    /// </summary>
    public static void AddTo(IList<SettingsLine> lines, SettingsLine line)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(line);
        var at = lines.Count;
        while (at > 0 && lines[at - 1] is SettingsNote)
        {
            at--;
        }

        if (at == 0 || lines[at - 1] is not SettingsSeparator)
        {
            // No note of its own behind a divider ends the lines: a note among them belongs to the line before it.
            at = lines.Count;
        }

        if (at > 0 && lines[at - 1] is not SettingsSeparator)
        {
            lines.Insert(at++, SettingsLine.Separator);
        }

        lines.Insert(at++, line);
        if (at < lines.Count)
        {
            lines.Insert(at, SettingsLine.Separator);
        }
    }
}
