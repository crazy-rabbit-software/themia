using System.Text.Json;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Storage;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-6070] [S-6074] A widget's page offers only the options that change what it shows
/// in its current style and state: one Core rule per config (<see cref="IShownSettings{TSetting}"/>),
/// pinned here per kind and style.
/// </summary>
public class SettingRulesTests
{
    [Theory]
    [InlineData(ClockStyle.Digital, new[] { ClockSetting.Offset })]
    [InlineData(ClockStyle.Analog, new[] { ClockSetting.Offset })]
    [InlineData(ClockStyle.Stacked, new[] { ClockSetting.Offset })]
    [InlineData(ClockStyle.Flip, new[] { ClockSetting.Offset })]
    [InlineData(ClockStyle.Word, new[] { ClockSetting.Offset })]
    [InlineData(ClockStyle.Minimal, new ClockSetting[0])]
    public void S6074_the_clock_offers_the_lines_its_style_draws(ClockStyle style, ClockSetting[] rows)
        => Assert.Equal(rows, new ClockConfig { Style = style }.ShownSettings);

    [Fact]
    public void S6074_a_clock_offers_seconds_exactly_where_it_can_draw_them()
    {
        foreach (var style in Enum.GetValues<ClockStyle>())
        {
            var clock = new ClockConfig { Style = style, HiddenParts = [] };
            Assert.Equal(clock.DrawsSeconds, ((Themia.Sdk.Parts.IHasParts<ClockPart>)clock).Offers(ClockPart.Seconds));
        }
    }

    [Fact]
    public void S6074_reshuffle_is_offered_with_the_shuffle_only_and_the_rotation_with_two_quotes()
    {
        Assert.Equal([QuoteSetting.Shuffle, QuoteSetting.Cadence], new QuoteConfig { Shuffle = false }.ShownSettings);
        Assert.Equal([QuoteSetting.Shuffle, QuoteSetting.Reshuffle, QuoteSetting.Cadence], new QuoteConfig { Shuffle = true }.ShownSettings);
        Assert.Empty(new QuoteConfig { Shuffle = true, Quotes = [new() { Text = "Only" }] }.ShownSettings);
    }

    public static TheoryData<GallerySource, GalleryStyle, bool, GallerySetting[]> GalleryRows => new()
    {
        { GallerySource.Folder, GalleryStyle.Slideshow, false, [GallerySetting.Folder, GallerySetting.Recursive, GallerySetting.SlideSeconds, GallerySetting.Fit, GallerySetting.Count, GallerySetting.Shuffle, GallerySetting.OpenFolder] },
        { GallerySource.Folder, GalleryStyle.Grid, false, [GallerySetting.Folder, GallerySetting.Recursive, GallerySetting.Fit, GallerySetting.Cells, GallerySetting.Count, GallerySetting.Shuffle, GallerySetting.OpenFolder] },
        { GallerySource.Folder, GalleryStyle.Scatter, false, [GallerySetting.Folder, GallerySetting.Recursive, GallerySetting.Count, GallerySetting.Shuffle, GallerySetting.OpenFolder] },
        { GallerySource.Folder, GalleryStyle.Mosaic, false, [GallerySetting.Folder, GallerySetting.Recursive, GallerySetting.Count, GallerySetting.Shuffle, GallerySetting.OpenFolder] },
        { GallerySource.File, GalleryStyle.Mosaic, false, [GallerySetting.File, GallerySetting.Fit, GallerySetting.Rotation, GallerySetting.Outline] },
        { GallerySource.File, GalleryStyle.Slideshow, true, [GallerySetting.File, GallerySetting.Rotation, GallerySetting.Outline, GallerySetting.OutlineColor, GallerySetting.OutlineWidth] },
        { GallerySource.Bing, GalleryStyle.Grid, true, [GallerySetting.Fit] },
    };

    [Theory]
    [MemberData(nameof(GalleryRows))]
    public void S6074_the_gallery_offers_what_its_source_layout_and_outline_use(GallerySource source, GalleryStyle style, bool outline, GallerySetting[] rows)
        => Assert.Equal(rows, new GalleryConfig { Source = source, Style = style, Outline = outline }.ShownSettings);

    [Fact]
    public void S6074_extended_hours_are_offered_exactly_where_they_are_asked_for()
    {
        foreach (var market in Enum.GetValues<QuoteMarket>())
        {
            foreach (var range in Enum.GetValues<QuoteRange>())
            {
                var stocks = new StockConfig { Market = market, Range = range, ShowExtendedHours = true };
                Assert.Equal(stocks.WantsPrePost, stocks.OffersExtendedHours);
            }
        }
    }

    [Fact]
    public void S6074_due_dates_and_importance_are_an_accounts()
    {
        var account = new TasksConfig { Source = TaskSource.Account, HiddenParts = [] };
        Assert.Equal([TasksSetting.DueFilter, TasksSetting.ImportantOnly], account.ShownSettings);
        Assert.True(((Themia.Sdk.Parts.IHasParts<TasksPart>)account).Offers(TasksPart.DueDate));

        var local = new TasksConfig { Source = TaskSource.Local, HiddenParts = [] };
        Assert.Empty(local.ShownSettings);
        Assert.False(((Themia.Sdk.Parts.IHasParts<TasksPart>)local).Offers(TasksPart.DueDate));
    }

    [Fact]
    public void S6074_habits_offer_the_minutes_under_the_custom_period_and_the_run_on_the_dots()
    {
        Assert.Equal([HabitsSetting.Interval, HabitsSetting.RunWords, HabitsSetting.Lines],
            new HabitTrackerConfig { Period = HabitPeriod.Custom, Style = HabitTrackerStyle.Dots }.ShownSettings);
        Assert.Equal([HabitsSetting.Interval], new HabitTrackerConfig { Period = HabitPeriod.Custom, Style = HabitTrackerStyle.Checklist }.ShownSettings);
        Assert.Equal([HabitsSetting.PerHabit], new HabitTrackerConfig { Period = HabitPeriod.Daily, Style = HabitTrackerStyle.Heatmap }.ShownSettings);
    }

    [Fact]
    public void S6074_a_volume_is_offered_while_a_sound_is_chosen()
    {
        Assert.Empty(new PomodoroConfig { Sound = AlarmSound.Off }.ShownSettings);
        Assert.Equal([SoundSetting.Volume], new PomodoroConfig { Sound = AlarmSound.Chime }.ShownSettings);
        Assert.Empty(new AlarmConfig { Sound = AlarmSound.Off }.ShownSettings);
        Assert.Equal([SoundSetting.Volume], new AlarmConfig { Sound = AlarmSound.Bell }.ShownSettings);
    }

    [Fact]
    public void S6074_the_screen_time_list_offers_its_figures_on_its_own_face_and_the_average_over_a_window_alone()
    {
        // [S-7401] The figures are the app list's own kind's (WR-85); Screen time's reading has none.
        Assert.DoesNotContain(typeof(ScreenTimeConfig).GetInterfaces(), i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(Themia.Sdk.Parts.IHasParts<>));
        Assert.True(((Themia.Sdk.Parts.IHasParts<Themia.Widget.ScreenTimeApps.ScreenTimeAppsPart>)new Themia.Widget.ScreenTimeApps.ScreenTimeAppsConfig { Period = ScreenTimePeriod.Day }).Offers(Themia.Widget.ScreenTimeApps.ScreenTimeAppsPart.Percent));
        Assert.False(((Themia.Sdk.Parts.IHasParts<Themia.Widget.ScreenTimeApps.ScreenTimeAppsPart>)new Themia.Widget.ScreenTimeApps.ScreenTimeAppsConfig { Period = ScreenTimePeriod.Day }).Offers(Themia.Widget.ScreenTimeApps.ScreenTimeAppsPart.Average));
        Assert.True(((Themia.Sdk.Parts.IHasParts<Themia.Widget.ScreenTimeApps.ScreenTimeAppsPart>)new Themia.Widget.ScreenTimeApps.ScreenTimeAppsConfig { Period = ScreenTimePeriod.Week }).Offers(Themia.Widget.ScreenTimeApps.ScreenTimeAppsPart.Average));
    }

    [Fact]
    public void S6070_the_rule_is_never_written_to_the_file()
    {
        foreach (var kind in ModuleCatalog.Widgets.Select(w => w.Id).ToArray())
        {
            var json = JsonSerializer.Serialize(WidgetConfig.CreateDefault(kind), StateJson.WidgetConfig);
            Assert.DoesNotContain("shownSettings", json, StringComparison.OrdinalIgnoreCase);
        }
    }
}
