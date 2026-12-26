using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;

namespace Themia.Core.Settings;

/// <summary>
/// [S-24372] The regional formats' lines, on the page of every widget that writes them (owner, 2026-12-26: "the format settings,
/// move them into the individual widgets that use the setting and mark them as global, like the refresh settings"): one stored
/// value for every widget ([S-3770]), each offering what Windows says first ([S-3771]).
/// </summary>
public static class FormatLines
{
    /// <summary>The lines' keys among their page's.</summary>
    public const string Clock = "timeFormat", WeekStart = "weekStart", Temperature = "temperatureUnit";

    /// <summary>
    /// A line for each of <paramref name="formats"/> over the stored choices; <paramref name="set"/> stores the one picked,
    /// never the one that holds.
    /// </summary>
    public static IReadOnlyList<SettingsChoice> Of(WidgetFormats formats, RegionPreferences region, RegionValues windows, Action<Action<RegionPreferences>> set)
    {
        ArgumentNullException.ThrowIfNull(region);
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(set);

        var lines = new List<SettingsChoice>();
        if (formats.HasFlag(WidgetFormats.Clock))
        {
            lines.Add(Line(WidgetFormats.Clock, Clock, Str.LanguageRegion_Clock, Glyphs.TimeFormat, region.Clock,
                [(ClockHours.System, Hours(windows.Use24Hour)), (ClockHours.Twelve, Hours(false)), (ClockHours.TwentyFour, Hours(true))],
                (r, v) => r.Clock = v, set));
        }

        if (formats.HasFlag(WidgetFormats.WeekStart))
        {
            lines.Add(Line(WidgetFormats.WeekStart, WeekStart, Str.Calendar_WeekStart_Label, Glyphs.WeekStart, region.WeekStart,
                [(FirstWeekday.System, Day(windows.WeekStart)), (FirstWeekday.Monday, Day(WeekStartDay.Monday)), (FirstWeekday.Sunday, Day(WeekStartDay.Sunday)), (FirstWeekday.Saturday, Day(WeekStartDay.Saturday))],
                (r, v) => r.WeekStart = v, set));
        }

        if (formats.HasFlag(WidgetFormats.Temperature))
        {
            lines.Add(Line(WidgetFormats.Temperature, Temperature, Str.Weather_UnitLabel, Glyphs.Thermometer, region.Temperature,
                [(TemperatureScale.System, windows.Temperature == TemperatureUnit.Fahrenheit ? "°F" : "°C"), (TemperatureScale.Celsius, Scale(TemperatureUnit.Celsius)), (TemperatureScale.Fahrenheit, Scale(TemperatureUnit.Fahrenheit))],
                (r, v) => r.Temperature = v, set));
        }

        return lines;
    }

    /// <summary>[S-24372] Put <paramref name="formats"/> after a page's own <paramref name="lines"/>, in a card of their own.</summary>
    public static void AddTo(IList<SettingsLine> lines, IReadOnlyList<SettingsChoice> formats)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(formats);
        if (lines is [.., not SettingsSeparator])
        {
            lines.Add(SettingsLine.Separator);
        }

        foreach (var line in formats)
        {
            lines.Add(line);
        }
    }

    /// <summary>[S-3771] [S-2372] "Windows (…)", naming what Windows gives now: the one wording of what follows Windows.</summary>
    public static string FollowWindows(string value) => Str.LanguageRegion_FollowWindows.Format(("value", value));

    /// <summary>The line of one format: its first option follows Windows, and says in both places what that comes to.</summary>
    private static SettingsChoice Line<T>(WidgetFormats format, string key, Str text, string glyph, T current, IReadOnlyList<(T Value, string Text)> options, Action<RegionPreferences, T> store, Action<Action<RegionPreferences>> set)
        where T : struct, Enum
    {
        var radios = options.Select(o =>
        {
            var holds = EqualityComparer<T>.Default.Equals(o.Value, current);
            return new SettingsRadio(key + "/" + o.Value, EqualityComparer<T>.Default.Equals(o.Value, default) ? FollowWindows(o.Text) : o.Text, holds, () =>
            {
                if (!holds)
                {
                    set(region => store(region, o.Value));
                }
            });
        }).ToList();
        return new SettingsChoice(key, text.Text(), glyph, radios)
        {
            Value = radios.Find(r => r.Holds)?.Text,
            Shares = SharedSettings.FormatKey(format),
            ForAll = Str.WidgetPrefs_Formats_AllWidgets.Text(),
        };
    }

    private static string Hours(bool use24) => use24 ? Str.LanguageRegion_Clock24.Format(("hours", 24)) : Str.LanguageRegion_Clock12.Format(("hours", 12));

    private static string Day(WeekStartDay day) => day switch
    {
        WeekStartDay.Sunday => Str.Calendar_WeekStart_Sunday.Text(),
        WeekStartDay.Saturday => Str.Calendar_WeekStart_Saturday.Text(),
        _ => Str.Calendar_WeekStart_Monday.Text(),
    };

    private static string Scale(TemperatureUnit unit) => unit == TemperatureUnit.Fahrenheit
        ? $"{Str.WidgetsC_Weather_Settings_Fahrenheit.Text()} (°F)"
        : $"{Str.WidgetsC_Weather_Settings_Celsius.Text()} (°C)";
}
