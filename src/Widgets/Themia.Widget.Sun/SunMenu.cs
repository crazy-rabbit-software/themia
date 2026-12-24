using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Widget.Sun;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-3107] The Sun's options, all on its page ([S-3719]): Appearance ([S-3723]) and the title bar's lines, which the host adds,
/// then the shared place, a search ([S-3101], [S-3722]). It has no settings page and no Style choice ([S-21255]).
/// </summary>
internal static class SunMenu
{
    public static void Lines(WidgetMenuLines menu, SunConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        // The look, a divider, then the place.
        menu.Lines.Add(SettingsLine.Separator);
        menu.Lines.AddRange(SkyPlaceRows.Lines(menu, config));
    }
}
