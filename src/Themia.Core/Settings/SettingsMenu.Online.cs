using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Sync;

namespace Themia.Core.Settings;

/// <summary>
/// [S-3530] Online updates ›: how often each kind of online source is asked ([S-3780]), for every
/// widget instead of one setting each: one line per cadence, the host's then any provider's own
/// ([S-6910]), a slider whose steps are its intervals ([S-20122]).
/// </summary>
public static partial class SettingsMenu
{
    /// <summary>[S-3530] The Online updates card and its lines.</summary>
    public static SettingsSubmenu OnlineUpdates(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        var refresh = host.State.Preferences.Refresh;
        var lines = new List<SettingsLine>();
        foreach (var row in UpdateCadence.Rows)
        {
            var key = Keys.Online + "/" + row.Id.Value;
            lines.Add(SettingsSteps.Of(
                key,
                row.Label.Text(),
                row.Glyph,
                [.. row.Choices.Select(minutes => (minutes, UpdateCadence.Every(minutes)))],
                UpdateCadence.Minutes(refresh, row),
                minutes => host.Mutate(state => UpdateCadence.Set(state.Preferences.Refresh, row, minutes), relayout: false)));
        }

        // [S-2373] The card says what it holds at its end, as Karpo's Online ("15 min", its §517 R4): the one interval every
        // kind of source is asked at, or Custom where they differ.
        var every = UpdateCadence.Rows.Select(row => UpdateCadence.Minutes(refresh, row)).Distinct().ToList();
        return new SettingsSubmenu(Keys.Online, Str.SettingsMenu_OnlineUpdates.Text(), Glyphs.Refresh, lines)
        {
            Value = every.Count == 1 ? UpdateCadence.Every(every[0]) : Str.SettingsPages_General_FormatsCustom.Text(),
        };
    }
}
