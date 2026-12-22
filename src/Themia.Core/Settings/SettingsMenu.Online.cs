using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Sync;

namespace Themia.Core.Settings;

/// <summary>
/// [S-3530] Updates, a tab of the General page: how often each kind of online source is asked ([S-3780]), for every
/// widget instead of one setting each: one line per cadence, the host's then any provider's own
/// ([S-6910]), a slider whose steps are its intervals ([S-20122]).
/// </summary>
public static partial class SettingsMenu
{
    /// <summary>[S-3530] The Updates tab's lines.</summary>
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

        return new SettingsSubmenu(Keys.Online, Str.SettingsPages_General_Updates.Text(), null, lines);
    }
}
