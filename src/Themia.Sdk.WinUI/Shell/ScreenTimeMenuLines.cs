using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-3321] [S-3323] The lines every screen-time widget's page ([S-3719]) has: the period, then the hidden apps every
/// screen-time widget shares, one set for the machine written through the tracker
/// (<see cref="IScreenTimeSource.SetPreferences"/>) rather than the config.
/// </summary>
public static class ScreenTimeMenuLines
{
    /// <summary>[S-3321] One day, or a rolling window that ends today.</summary>
    public static SettingsLine Period(WidgetMenuLines menu, ScreenTimePeriod period, Action<ScreenTimePeriod> set)
    {
        ArgumentNullException.ThrowIfNull(menu);
        return WidgetMenuLines.Shared(SharedSettings.ScreenTimePeriod, menu.Choice(Glyphs.Calendar, Str.Screentime_Cfg_Period.Text(),
            [
                (ScreenTimePeriod.Day, Str.Screentime_Cfg_PeriodDay.Text()),
                (ScreenTimePeriod.Week, ScreenTimeRules.PeriodLabel(ScreenTimePeriod.Week)),
                (ScreenTimePeriod.Month, ScreenTimeRules.PeriodLabel(ScreenTimePeriod.Month)),
            ],
            ScreenTimeRules.ClampPeriod(period), set));
    }

    /// <summary>
    /// [S-3323] The hidden apps on every screen-time widget's page: one set for the machine, changed from whichever widget's
    /// page is open, saved with the history by <paramref name="source"/> (none: the history is not recorded, and the lines
    /// say so). Under a divider, apart from the widget's own lines, and the privacy sentence under another.
    /// </summary>
    public static void AddShared(WidgetMenuLines menu, IScreenTimeSource? source)
    {
        ArgumentNullException.ThrowIfNull(menu);

        // The machine's lines stand apart from the widget's own: they change every screen-time widget.
        menu.Lines.Add(SettingsLine.Separator);
        if (source is null)
        {
            menu.Lines.Add(WidgetMenuLines.Note(Str.WidgetsC_ScreenTime_NotRecording.Text()));
        }
        else
        {
            menu.Lines.Add(HiddenApps(menu, source));
            menu.Lines.Add(SettingsLine.Separator);
        }

        menu.Lines.Add(WidgetMenuLines.Note(Str.WidgetsC_ScreenTime_Settings_Privacy.Text()));
    }

    /// <summary>
    /// [S-455] [S-2352] The hidden apps (owner, 2026-12-11: "hidden apps should just be a searchable list with a tick mark when
    /// the app is shown"): every app the history knows, by name (<see cref="ScreenTimeRules.ShownApps"/>), ticked while it is
    /// shown; a click hides it from every screen-time widget or shows it again; the box finds one by its name. At its end how
    /// many are hidden. Keys and names only: no durations, no dates.
    /// </summary>
    private static SettingsTicks HiddenApps(WidgetMenuLines menu, IScreenTimeSource source)
    {
        var hidden = source.Preferences.Hidden;
        var apps = ScreenTimeRules.ShownApps(ScreenTimeRules.Aggregate(source.Range(30), new HashSet<string>()), hidden);
        var lines = apps.Select(a => new SettingsToggle("app:" + a.App, a.Name, null, a.Shown, shown =>
        {
            Change(source, next =>
            {
                if (shown)
                {
                    next.Hidden.Remove(a.App);
                }
                else
                {
                    next.Hidden.Add(a.App);
                }
            });
            menu.Save();
        })).ToList();
        return new SettingsTicks(Str.Screentime_Cfg_Hidden.Text(), Str.Screentime_Cfg_Hidden.Text(), Glyphs.Hidden, Str.Menu_Filter.Text(), lines)
        {
            Value = hidden.Count > 0 ? LocaleFormat.Integer(hidden.Count) : null,

            // [S-20661] One set for the machine, whichever widget's page it is changed on.
            ForAll = Str.Screentime_Cfg_AllWidgets.Text(),
        };
    }

    /// <summary>
    /// [S-3322] One change to the shared preferences: made on a copy, cleaned as a file is read, and handed to the tracker
    /// whole. The page's save after it stores nothing new in the config; it is what builds the page again.
    /// </summary>
    private static void Change(IScreenTimeSource source, Action<ScreenTimePreferences> change)
    {
        var next = source.Preferences.Copy();
        change(next);
        source.SetPreferences(ScreenTimePreferences.From(next.Hidden));
    }
}
