using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-20055] The padding a kind's config says its content keeps, which a transparent widget has none of (WR-127).</summary>
public sealed class ContentInsetTests
{
    private static WidgetConfig Config(string kind, string? style = null)
    {
        var id = new WidgetId(kind);
        var config = ModuleCatalog.Of(id).CreateDefault();
        if (style is not null)
        {
            WidgetStyles.Set(config, WidgetStyles.For(id).Single(s => s.Name == style).Value);
        }

        return config;
    }

    [Theory]
    [InlineData("clock", "digital")]
    [InlineData("clock", "analog")]
    [InlineData("clock", "stacked")]
    [InlineData("clock", "flip")]
    [InlineData("clock", "word")]
    [InlineData("clock", "minimal")]
    [InlineData("clock", "tile")]
    [InlineData("date", "long")]
    [InlineData("date", "page")]
    [InlineData("date", "tile")]
    [InlineData("countdown", "gauge")]
    [InlineData("pomodoro", "gauge")]
    [InlineData("stopwatch", "gauge")]
    [InlineData("weatherHumidity", "gauge")]
    [InlineData("weatherHumidity", "tile")]
    [InlineData("volume", "tile")]
    public void S20055_a_face_a_gauge_and_a_tile_are_padded_all_round(string kind, string style)
        => Assert.Equal(ContentInset.Face, ContentInset.Of(Config(kind, style)));

    [Theory]
    [InlineData("clock", "row")]
    [InlineData("clock", "thin")]
    [InlineData("date", "row")]
    [InlineData("countdown", "row")]
    [InlineData("weatherHumidity", "thinRow")]
    [InlineData("weatherNow", null)]
    [InlineData("volume", "thin")]
    [InlineData("rss", null)]
    public void S20055_a_row_and_a_list_keep_their_sides_alone(string kind, string? style)
        => Assert.Equal(ContentInset.Rows, ContentInset.Of(Config(kind, style)));
}
