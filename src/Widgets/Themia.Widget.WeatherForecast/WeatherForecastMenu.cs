using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.WeatherForecast;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-2860] [S-16974] The forecast widget's options, all on its page ([S-3719]): Appearance ([S-3723]), the location's search
/// ([S-3722]) and the gap between days; on the Layout tab every list's lines under its List type ([S-20021]), then its
/// precipitation, a detail's card ([S-19016]). How many days is the card's ([S-14410]): no line sets it.
/// </summary>
internal static class WeatherForecastMenu
{
    public static void Lines(WidgetMenuLines menu, WeatherForecastConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        // [S-14410] How many days is the card's: what its box holds, never stored ([S-14502]).
        menu.Lines.Add(SettingsLine.Separator);
        menu.Lines.AddRange(WeatherPlaceRows.Lines(menu, config));

        // [S-20021] The Layout tab: every list's (root [S-19927]).
        var locale = Strings.Current;
        ListLayoutLines.Add(menu, config, ForecastItems.Parts, part => ForecastItems.PartName(part, locale));

        // [S-19016] Its precipitation is its detail, in the Details card under its looks (the grid offers none).
        Themia.Sdk.WinUI.Parts.PartLines.Add<ForecastDetail, ForecastDetails>(menu, config);

        // [S-16673] The gap between days; a table and the curve have none.
        if (config.Arrangement is { } style && ItemLayout.TakesGap(style))
        {
            menu.Lines.Add(SettingsLine.Separator);
            menu.Lines.Add(ItemMenuLines.Gap(menu, config.Gap, value => config.Gap = value));
        }
    }
}
