using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.RainNextHour.Tests;

/// <summary>[S-21200]..[S-21202] Rain in the next two hours: its title bar and its bars.</summary>
public sealed class RainNextHourTests
{
    private static readonly WidgetDescriptor Kind = new RainNextHourModule().Descriptor;

    /// <summary>Two hours from 10:30, read ten minutes into the first quarter.</summary>
    private static RainOutlook Sky(params double[] amounts)
    {
        var start = new DateTimeOffset(2026, 12, 23, 10, 30, 0, TimeSpan.Zero);
        RainStep[] steps = [.. amounts.Select((mm, i) => new RainStep(start.AddMinutes(15 * (i + 1)), mm))];
        return RainRules.Outlook(new RainNowcast(steps, []), start.AddMinutes(10));
    }

    private static readonly double[] Coming = [0, 0, 0.2, 0.5, 0.6, 0.6, 0.5, 0.2, 0, 0];
    private static readonly double[] Now = [0.7, 0.7, 0.6, 0.4, 0, 0, 0, 0];
    private static readonly double[] None = new double[8];
    private static readonly double[] On = [.. Enumerable.Repeat(0.7, 8)];

    private static (string, string?) Said(double[] amounts, Locale locale = Locale.En)
    {
        var figure = RainFacts.Of(locale, Sky(amounts)).Figure;
        return (figure.Value, figure.Least);
    }

    [Fact]
    public void S21200_it_has_one_look_a_title_bar_and_no_metric_s_choices()
    {
        var config = new RainNextHourConfig();
        Assert.IsNotAssignableFrom<IStyled>(config);
        Assert.IsNotAssignableFrom<IMetricStyle>(config);
        Assert.Equal([ChartType.Bars, ChartType.Area, ChartType.Line], ((IChartLooks)config).ChartTypes);
        config.Head.Title = "Out";
        Assert.Equal("Out", ((RainNextHourConfig)config.Clone()).Head.Title);
        Assert.Equal((300, 160), (Kind.Sizing(config).Natural.Width, Kind.Sizing(config).Natural.Height));
        Assert.Empty(Kind.Sizing(config).Problems());
        Assert.Equal("When rain starts or stops, in 15-minute steps", Kind.Describe(Locale.En));
    }

    [Theory]
    [InlineData("graphBehind")]
    [InlineData("graphBelow")]
    [InlineData("row")]
    [InlineData("thinRow")]
    [InlineData("tile")]
    public void S21200_a_saved_style_of_the_old_card_opens_as_the_one_look_its_place_kept(string style)
    {
        var json = $$"""{ "style": "{{style}}", "trend": "Arrow", "span": 120, "latitude": 47.4, "longitude": 8.5, "locationName": "Zurich" }""";
        var config = JsonSerializer.Deserialize(json, RainNextHourJsonContext.Default.RainNextHourConfig)!;
        Assert.Equal((47.4, 8.5, "Zurich"), (config.Latitude!.Value, config.Longitude!.Value, config.LocationName));
        Assert.Empty(config.Repair());
        var again = JsonNode.Parse(JsonSerializer.Serialize(config, RainNextHourJsonContext.Default.RainNextHourConfig))!.AsObject();
        Assert.All(new[] { "style", "trend", "span" }, name => Assert.False(again.ContainsKey(name), name));
    }

    [Fact]
    public void S21201_the_bar_says_when_it_starts_when_it_stops_or_that_nothing_comes()
    {
        Assert.Equal(("Starts in 15m", "15m"), Said(Coming));
        Assert.Equal(("Stops in 45m", "45m"), Said(Now));
        Assert.Equal(("Dry for 2h", "Dry"), Said(None));

        // No end in the window: none is promised.
        Assert.Equal(("2h or more", "2h"), Said(On));
    }

    [Fact]
    public void S21202_a_bar_a_quarter_on_a_scale_only_a_downpour_raises()
    {
        var drizzle = RainFacts.Bars(Sky(Coming));
        Assert.Equal((RainRules.WindowSteps, 0, RainFacts.Top), (drizzle.Bars.Count, drizzle.Low, drizzle.High));
        Assert.Equal([true, true, false, false, false, false, false, false], drizzle.Bars.Select(b => b.Quiet));
        Assert.Equal(4.0, RainFacts.Bars(Sky(4, 2, 0, 0, 0, 0, 0, 0)).High);
        Assert.All(RainFacts.Bars(Sky(None)).Bars, b => Assert.True(b.Quiet));
    }

    [Fact]
    public void S21201_every_box_keeps_its_parts_apart_and_one_form_however_long_it_rains()
        => MeterWalk.OneForm(_ => "#", RainFacts.Of(Locale.En, Sky(Now)), RainFacts.Of(Locale.En, Sky([.. Enumerable.Repeat(0.7, 7), 0])));
}
