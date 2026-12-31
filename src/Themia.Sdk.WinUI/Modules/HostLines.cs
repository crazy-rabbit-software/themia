using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Sync;
using Themia.Sdk.WinUI.Items;

namespace Themia.Sdk.WinUI;

/// <summary>
/// The lines of a widget's page no module writes: they follow from what its config is and its descriptor says, the same on every
/// such kind, after the module's own.
/// </summary>
public static class HostLines
{
    /// <summary>Add what <paramref name="config"/> calls for to the lines its module built.</summary>
    public static void Add(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);

        // [S-20293] The head base's lines, on every kind that has a head.
        if (config is IHeaded headed)
        {
            ListLayoutLines.HeadTitle(menu, headed);
            ListLayoutLines.Head(menu, headed);
        }

        // [S-24372] The shared formats, on every kind that writes them.
        if (config is IShowsFormats { Formats: not WidgetFormats.None and var formats })
        {
            FormatLines.AddTo(menu.Lines, FormatLines.Of(formats, RegionFormat.Chosen, RegionFormat.Windows ?? RegionFormat.Language(Strings.Current), SettingsHost.SetFormat));
        }

        // [S-20660] Refresh, on every kind whose data has a shared cadence.
        if (CadenceUse.Of(config) is { } use)
        {
            RefreshLine.AddTo(menu.Lines, RefreshLine.Of(use, UpdateCadence.Current, minutes => SettingsHost.SetRefresh(use.Row, minutes)));
        }
    }
}
