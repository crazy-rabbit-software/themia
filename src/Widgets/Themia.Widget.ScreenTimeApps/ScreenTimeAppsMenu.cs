using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Glyphs = Themia.App.Shell.Glyphs;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>
/// [S-3356] The app list's options, all on its page ([S-3719]): on the Content tab the period, then the hidden apps every
/// screen-time widget shares ([S-3323]); on the Layout tab how dense the items are ([S-21163]).
/// </summary>
internal static class ScreenTimeAppsMenu
{
    public static void Lines(WidgetMenuLines menu, ScreenTimeAppsConfig config, IScreenTimeSource? source)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        menu.Lines.Add(ScreenTimeMenuLines.Period(menu, config.Period, value => config.Period = value));
        ScreenTimeMenuLines.AddShared(menu, source);

        // The lists' line without Dense: an app has no second line that is worth 40.
        menu.StyleLines.Add(menu.Choice(
            Glyphs.Density,
            Str.Kit_Density.Text(),
            [((int)ItemDensity.Compact, Str.Kit_DensityCompact.Text()), ((int)ItemDensity.Regular, Str.Kit_DensityRegular.Text())],
            (int)(config.Density == ItemDensity.Regular ? ItemDensity.Regular : ItemDensity.Compact),
            v => config.Density = (ItemDensity)v == ItemDensity.Regular ? ItemDensity.Regular : ItemDensity.Compact));
    }
}
