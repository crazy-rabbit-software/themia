using Themia.App.Services;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.ScreenTime.Tests;

/// <summary>
/// [S-3356] The app list's options on its page, with the shared hidden apps
/// ([S-3323]) over a stand-in tracker: the sample month, its preferences kept here.
/// </summary>
public sealed class ScreenTimeAppsMenuTests
{
    private int _saves;

    /// <summary>The sample history with preferences of its own, counting what is handed to it.</summary>
    internal sealed class Tracker(ScreenTimePreferences preferences) : IScreenTimeSource
    {
        private readonly SampleScreenTime _sample = new();

        public int Sets { get; private set; }

        public LocalDay Today => _sample.Today;

        public ScreenTimePreferences Preferences { get; private set; } = preferences;

        public event Action? Changed
        {
            add { }
            remove { }
        }

        public ScreenTimeDay Day(string? date) => _sample.Day(date);

        public IReadOnlyList<ScreenTimeDay> Range(int days) => _sample.Range(days);

        public void SetPreferences(ScreenTimePreferences preferences)
        {
            Preferences = preferences;
            Sets++;
        }
    }

    private WidgetMenuLines Build(ScreenTimeConfig config, IScreenTimeSource? source)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        ScreenTimeMenu.Lines(lines, config, source);
        return lines;
    }

    private static SettingsLine Line(IEnumerable<SettingsLine> lines, string text) => Assert.Single(lines, l => l.Text == text);

    private static IEnumerable<SettingsLine> All(IEnumerable<SettingsLine> lines)
        => lines.SelectMany(l => l.Children is { } under ? [l, .. All(under)] : (IEnumerable<SettingsLine>)[l]);

    [Fact]
    public void S3356_the_first_level_is_appearance_the_list_its_figures_then_the_shared_lines()
    {
        var lines = Build(new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Week }, new Tracker(new ScreenTimePreferences()));

        Assert.Equal(
            [
                Str.Screentime_Cfg_Period.Text(),
                "|",
                Str.Kit_Rows.Text(),
                "|",
                Str.Screentime_Cfg_Hidden.Text(),
                "|",
                Str.WidgetsC_ScreenTime_Settings_Privacy.Text(),
            ],
            lines.Lines.Select(l => l.IsSeparator ? "|" : l.Text));

        // [S-19003] Its figures are its parts, in the Details card under the looks.
        Assert.Equal(Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details), lines.StyleLines[0].Text);
        Assert.Equal([ScreenTimeStr.Screentime_Metric_Average.Text(), ScreenTimeStr.Screentime_Metric_Percent.Text()], lines.StyleLines[0].Children!.Select(l => l.Text));
    }

    [Fact]
    public void S3356_a_day_has_no_average_and_no_tracker_says_so()
    {
        var lines = Build(new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Day }, null);

        Assert.DoesNotContain(All(lines.Lines.Concat(lines.StyleLines)), l => l.Text == ScreenTimeStr.Screentime_Metric_Average.Text());
        Assert.DoesNotContain(lines.Lines, l => l.Text == Str.Screentime_Cfg_Hidden.Text());
        Assert.True(Line(lines.Lines, Str.WidgetsC_ScreenTime_NotRecording.Text()).Note);
    }

    [Fact]
    public void S3356_the_period_sets_once_and_the_current_one_saves_nothing()
    {
        var config = new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Day };
        var period = Line(Build(config, null).Lines, Str.Screentime_Cfg_Period.Text());

        Line(period.Children!, Str.Screentime_Cfg_PeriodDay.Text()).Action!();
        Assert.Equal(0, _saves);

        Line(period.Children!, ScreenTimeRules.PeriodLabel(ScreenTimePeriod.Month)).Action!();
        Assert.Equal(ScreenTimePeriod.Month, config.Period);
        Assert.Equal(1, _saves);
    }

    [Fact]
    public void S11510_rows_are_offered_and_no_lines()
    {
        var config = new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Day, HiddenParts = [] };
        Assert.Equal("5 rows", Line(Build(config, null).Lines, Str.Kit_Rows.Text()).Value);
        Assert.DoesNotContain(Build(config, null).Lines, l => l.Text == Str.Kit_Lines.Text());
    }

    [Fact]
    public void S3356_the_figures_switch_and_save_once()
    {
        var config = new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Week, HiddenParts = [Themia.Core.Model.ScreenTimePart.Percent] };
        var lines = All(Build(config, null).StyleLines).ToList();

        Line(lines, ScreenTimeStr.Screentime_Metric_Average.Text()).Action!();
        Line(lines, ScreenTimeStr.Screentime_Metric_Percent.Text()).Action!();

        Assert.False(Themia.Sdk.Parts.PartRules.Shows(config, Themia.Core.Model.ScreenTimePart.Average));
        Assert.True(Themia.Sdk.Parts.PartRules.Shows(config, Themia.Core.Model.ScreenTimePart.Percent));
        Assert.Equal(2, _saves);
    }

    /// <summary>The hidden apps' one card: its ticked lines.</summary>
    private SettingsTicks Hidden(Tracker tracker)
        => Assert.IsType<SettingsTicks>(Line(Build(new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Day }, tracker).Lines, Str.Screentime_Cfg_Hidden.Text()));

    [Fact]
    public void S3356_the_hidden_apps_are_one_searchable_list_ticked_while_an_app_is_shown()
    {
        var hidden = Hidden(new Tracker(ScreenTimePreferences.From(["spotify", "zz-gone"])));

        Assert.Equal(SettingsRowKind.Lookup, SettingsRows.KindOf(hidden));
        Assert.Contains(hidden.Lines, l => l.Text == "Visual Studio Code" && l.On);
        Assert.Contains(hidden.Lines, l => l.Text == "Spotify" && !l.On);

        // A hidden app the history no longer knows stays to be shown again.
        Assert.Contains(hidden.Lines, l => l.Text == AppNames.Prettify("zz-gone") && !l.On);
        Assert.Equal(["Spotify"], hidden.Matching("spot").Select(l => l.Text));
        Assert.Equal("2", hidden.Value);
    }

    [Fact]
    public void S3356_a_tick_hides_an_app_or_shows_it_again_through_the_tracker()
    {
        var tracker = new Tracker(ScreenTimePreferences.From(["spotify"]));
        var hidden = Hidden(tracker);

        var spotify = Assert.Single(hidden.Lines, l => l.Text == "Spotify");
        spotify.Set(!spotify.On);
        Assert.Empty(tracker.Preferences.Hidden);

        var code = Assert.Single(Hidden(tracker).Lines, l => l.Text == "Visual Studio Code");
        code.Set(!code.On);
        Assert.Equal(["code"], tracker.Preferences.Hidden);
        Assert.Equal(2, tracker.Sets);
        Assert.Equal(2, _saves);
    }

    [Fact]
    public void S3356_no_limit_is_offered_anywhere()
    {
        // [S-457] retired (owner, 2026-12-11: "remove app limit functionality").
        foreach (var style in Enum.GetValues<ScreenTimeStyle>())
        {
            var lines = new WidgetMenuLines(() => { });
            new ScreenTimeModule().MenuLines(lines, new ScreenTimeConfig { Style = style });
            Assert.DoesNotContain(All(lines.Lines), l => l.Text.Contains("limit", StringComparison.OrdinalIgnoreCase));
        }
    }
}
