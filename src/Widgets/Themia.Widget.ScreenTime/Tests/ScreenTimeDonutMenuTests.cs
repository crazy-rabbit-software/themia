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

/// <summary>[S-3345] The donut's options on its page: the period, then the shared limits ([S-3323]): the day's, never an app's.</summary>
public sealed class ScreenTimeDonutMenuTests
{
    private int _saves;

    /// <summary>The sample history with preferences of its own.</summary>
    private sealed class Tracker(ScreenTimePreferences preferences) : IScreenTimeSource
    {
        private readonly SampleScreenTime _sample = new();

        public LocalDay Today => _sample.Today;

        public ScreenTimePreferences Preferences { get; private set; } = preferences;

        public event Action? Changed
        {
            add { }
            remove { }
        }

        public ScreenTimeDay Day(string? date) => _sample.Day(date);

        public IReadOnlyList<ScreenTimeDay> Range(int days) => _sample.Range(days);

        public void SetPreferences(ScreenTimePreferences preferences) => Preferences = preferences;
    }

    private WidgetMenuLines Build(ScreenTimeConfig config, IScreenTimeSource? source)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        ScreenTimeDonutMenu.Lines(lines, config, source);
        return lines;
    }

    private static SettingsLine Line(IEnumerable<SettingsLine> lines, string text) => Assert.Single(lines, l => l.Text == text);

    [Fact]
    public void S3345_the_first_level_is_appearance_the_period_then_the_shared_lines()
    {
        var lines = Build(new ScreenTimeConfig { Style = ScreenTimeStyle.Donut, Period = ScreenTimePeriod.Day }, new Tracker(new ScreenTimePreferences()));

        Assert.Equal(
            [Str.Screentime_Cfg_Period.Text(), "|", Str.Screentime_Cfg_Hidden.Text(), "|", Str.WidgetsC_ScreenTime_Settings_Privacy.Text()],
            lines.Lines.Select(l => l.IsSeparator ? "|" : l.Text));
        Assert.Equal(3, Line(lines.Lines, Str.Screentime_Cfg_Period.Text()).Children!.Count);
    }
}
