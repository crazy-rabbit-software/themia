using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.Readings.Tests;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.ScreenTimeApps.Tests;

/// <summary>[S-22660]..[S-22667] The screen-time apps' six styles.</summary>
public sealed class ScreenTimeAppsTests
{
    private static readonly ScreenTimeAppsFacts Week = ScreenTimeAppsFacts.Of(new SampleScreenTime(), ScreenTimePeriod.Week, null);

    private static double Ruler(string text, MeterStep step) => text.Length * 7;

    private static double All(string key) => 1;

    private static MeterFacts Card(ScreenTimeAppsStyle style, string? pointed = null, string? picked = null) => Week.Card(style, pointed, picked, Ruler);

    private static readonly ScreenTimeAppsStyle[] Graphs = [ScreenTimeAppsStyle.Bars, ScreenTimeAppsStyle.Columns, ScreenTimeAppsStyle.Split, ScreenTimeAppsStyle.Gauge, ScreenTimeAppsStyle.Areas];

    [Fact]
    public void S22661_the_title_bar_says_the_whole_time_and_the_apps_come_busiest_first()
    {
        Assert.Equal(ScreenTimeRules.Length(Week.Total), Card(ScreenTimeAppsStyle.Bars).Figure.Value);
        Assert.Equal(Week.Apps.OrderByDescending(a => a.Seconds).Select(a => a.Key), Week.Apps.Select(a => a.Key));
        Assert.Equal(Week.Total, Week.Apps.Sum(a => a.Seconds));
    }

    [Fact]
    public void S22662_as_many_rows_as_stand_whole_and_the_time_only_on_a_wide_card()
    {
        var wide = Week.Bars(276, 90, 60, All);
        Assert.Equal((3, 3, 3), (wide.OfType<MeterIcon>().Count(), wide.OfType<MeterFill>().Count(), wide.OfType<MeterName>().Count()));
        Assert.All(wide.OfType<MeterFill>(), bar => Assert.True(bar.Box.X + bar.Box.Width <= 276 - 60));
        Assert.Empty(Week.Bars(126, 90, 60, All).OfType<MeterName>());
    }

    [Theory]
    [InlineData(276, 10)]
    [InlineData(126, 4)]
    [InlineData(54, 2)]
    [InlineData(900, 10)]
    public void S22663_as_many_columns_as_have_room_each_over_its_icon(double width, int count)
    {
        var marks = Week.Columns(width, 90, All);
        Assert.Equal((count, count), (marks.OfType<MeterFill>().Count(), marks.OfType<MeterIcon>().Count()));
    }

    [Fact]
    public void S22664_a_split_bar_is_the_whole_time_the_rest_of_the_apps_one_quiet_part()
    {
        var parts = Week.Split(900, 90, All).OfType<MeterFill>().ToList();
        Assert.Equal((ScreenTimeAppsFacts.Parted + 1, ColourRole.Track), (parts.Count, parts[^1].Role));
        Assert.Equal((double)Week.Apps[0].Seconds / Week.Total, parts[0].Box.Width / 900, 0.02);
        Assert.Equal(900, parts[^1].Box.X + parts[^1].Box.Width);

        // No icon has room: the bar takes the whole height.
        Assert.All(Week.Split(40, 54, All).OfType<MeterFill>(), part => Assert.Equal(54, part.Box.Height));
    }

    [Fact]
    public void S22665_the_gauges_parts_follow_each_other_from_end_to_end()
    {
        var bands = Week.Gauge(276, 80, All).OfType<MeterBand>().ToList();
        Assert.Equal((0, 1), (bands[0].From, bands[^1].To));
        Assert.All(bands.Zip(bands.Skip(1)), pair => Assert.True(pair.First.From < pair.First.To && pair.First.To < pair.Second.From));
    }

    [Theory]
    [InlineData(276, 80)]
    [InlineData(126, 90)]
    [InlineData(316, 206)]
    public void S22666_an_area_is_as_large_as_its_part_of_the_time_and_they_fill_the_field(double width, double height)
    {
        double[] values = [40, 20, 15, 10, 5, 10];
        var areas = ScreenTimeAppsAreas.Of(values, width, height, 0);
        Assert.Equal(width * height, areas.Sum(a => a.Width * a.Height), 1.0);
        Assert.All(areas.Zip(values), pair => Assert.Equal(pair.Second / 100, pair.First.Width * pair.First.Height / (width * height), 0.03));
        Assert.All(areas, a => Assert.True(Math.Max(a.Width / a.Height, a.Height / a.Width) < 5));
    }

    [Fact]
    public void S22667_the_list_is_icon_name_and_time_its_time_held_at_the_widest()
    {
        var items = ScreenTimeAppsItems.Of(Week);
        Assert.Equal(Week.Apps.Select(a => a.Name), items.Select(i => i.Title));
        Assert.All(items, i => Assert.Equal(Week.Longest, i.End!.Hold));
        Assert.Equal([ItemPart.Lead, ItemPart.Title, ItemPart.End], ScreenTimeAppsItems.Parts);
    }

    [Fact]
    public void S3353_the_apps_that_are_not_pointed_at_step_back_in_every_graph()
    {
        var key = Week.Apps[1].Key;
        foreach (var style in Graphs)
        {
            double[] Strengths(MeterFacts facts) => [.. ((MeterMarks)facts.Picture!).Lay(276, 90).Select(m => m switch { MeterFill f => f.Strength, MeterBand b => b.Strength, _ => 0 }).Where(s => s > 0)];
            var (rest, lit) = (Strengths(Card(style)), Strengths(Card(style, pointed: key)));
            Assert.Equal(rest[1], lit[1], 6);
            Assert.True(lit[0] < rest[0], $"{style}");
        }
    }

    [Fact]
    public void S22664_every_app_is_in_its_own_colour_in_every_graph_and_the_rest_grey()
    {
        var known = Week.Apps.Select((a, i) => (a.Key, Colour: $"#0000{i:X2}")).ToDictionary(p => p.Key, p => p.Colour);
        var facts = ScreenTimeAppsFacts.Of(new SampleScreenTime(), ScreenTimePeriod.Week, null, apps =>
        {
            Assert.Equal(Week.Apps.Select(a => a.Key), apps.Select(a => a.App));
            return known;
        });
        foreach (var style in Graphs)
        {
            var drawn = ((MeterMarks)facts.Card(style, null, null, Ruler).Picture!).Lay(276, 90)
                .Select(m => m switch { MeterFill f => (f.Colour, f.Role, f.Strength), MeterBand b => (b.Colour, b.Role, b.Strength), _ => (null, ColourRole.Clear, 0) }).Where(d => d.Strength > 0).ToList();
            Assert.All(drawn, d => Assert.Equal(1, d.Strength));
            var apps = drawn.Where(d => d.Colour is not null).Select(d => d.Colour!).ToList();
            Assert.Equal(facts.Apps.Take(apps.Count).Select(a => known[a.Key]), apps);
            Assert.All(drawn.Where(d => d.Colour is null), d => Assert.Equal(ColourRole.Track, d.Role));
        }
    }

    [Fact]
    public void S22660_every_style_stands_whole_at_every_size_and_every_part_says_its_app()
    {
        foreach (var style in Graphs)
        {
            PictureWalk.Every(Card(style), $"{style}");
            Assert.Contains(((MeterMarks)Card(style).Picture!).Lay(276, 90).OfType<MeterTarget>(), t => t.Key == Week.Apps[0].Key && t.Tip == Week.Apps[0].Tip);
        }
    }

    [Fact]
    public void S3350_nothing_recorded_says_why()
    {
        var off = ScreenTimeAppsFacts.Of(null, ScreenTimePeriod.Week, null);
        Assert.True(off.Card(ScreenTimeAppsStyle.Areas, null, null, Ruler) is { Bare: true, Contexts.Count: > 0, Picture: null });
    }
}
