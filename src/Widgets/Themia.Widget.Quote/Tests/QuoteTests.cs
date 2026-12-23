using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.Quote.Tests;

/// <summary>
/// [S-1495] [S-21290] The quote: the original's bundled rotation, its one design, and its list through the real state file. Moved with the widget from Core's
/// DeskParityTests, WidgetKeyMapTests, ListStylesTests and DeskSketchConfigTests, unchanged in what
/// they assert.
/// </summary>
public sealed class QuoteTests
{
    private static readonly WidgetId Id = new("quote");

    [Fact]
    public void S1495_a_daily_unshuffled_rotation_shows_the_quote_the_original_showed_that_day()
    {
        // The original: QUOTES[localDayNumber % 16], localDayNumber = local days since 1970-01-01.
        var day = new DateTimeOffset(2026, 10, 4, 15, 0, 0, TimeSpan.FromHours(2));
        var localDayNumber = (long)(new DateTime(2026, 10, 4) - DateTime.UnixEpoch).TotalDays;

        var period = QuoteRotation.Period(day, QuoteCadence.Daily);
        var index = QuoteRotation.Select(QuoteRotation.Bundled.Count, period, seed: 0, shuffle: false);

        Assert.Equal(localDayNumber, period);
        Assert.Equal((int)(localDayNumber % 16), index);
        Assert.Equal(16, QuoteRotation.Bundled.Count);
        Assert.Equal("Steve Jobs", QuoteRotation.Bundled[5].Author);
        Assert.Equal("Sheryl Sandberg", QuoteRotation.Bundled[15].Author);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S1495_the_shuffle_button_always_lands_on_another_quote(bool shuffle)
    {
        for (var roll = 0; roll < 200; roll++)
        {
            const long period = 20_000;
            var step = QuoteRotation.RandomStep(16, period, seed: 7, shuffle, roll);

            Assert.NotEqual(
                QuoteRotation.Select(16, period, 7, shuffle),
                QuoteRotation.Select(16, period + step, 7, shuffle));
        }
    }

    [Fact]
    public void S1495_one_quote_has_nowhere_to_shuffle_to()
        => Assert.Equal(0, QuoteRotation.RandomStep(1, 5, 0, shuffle: false, roll: 3));

    [Theory]
    [InlineData("plain")]
    [InlineData("marks")]
    public void S21290_a_saved_quote_naming_either_old_style_loads_as_the_one_design_and_says_so(string style)
    {
        var widget = WidgetInstance.Create(Id, new FracRect(0.1, 0.1, 0.2, 0.2));
        widget.Id = "w";
        ((QuoteConfig)widget.Config).Shuffle = true;
        var view = ViewState.Create("v");
        view.Add(widget);
        var state = new AppState { Views = [view], ActiveViewId = view.Id };
        var root = JsonNode.Parse(JsonSerializer.Serialize(state, StateJson.AppState))!;
        root["views"]![0]!["widgets"]![0]!["config"]!.AsObject()["style"] = style;

        var read = StateDocument.Parse(root.ToJsonString());

        Assert.True(Assert.IsType<QuoteConfig>(read.State!.Views[0].Widgets[0].Config).Shuffle);
        Assert.Contains(read.Repairs, r => r.Contains("unknown config key 'style'", StringComparison.Ordinal) && r.Contains("'w'", StringComparison.Ordinal));
        Assert.False(WidgetStyles.Offers(Id));
    }

    [Fact]
    public async Task A_quote_list_survives_the_state_file_without_doubling()
    {
        var reloaded = await StateRoundTrip.Of(Id, new QuoteConfig());

        Assert.Equal(QuoteRotation.Bundled.Count, reloaded.Quotes.Count);
    }

    [Fact]
    public async Task The_users_own_quotes_and_rotation_come_back_as_they_were()
    {
        var config = new QuoteConfig
        {
            Cadence = QuoteCadence.Hourly,
            Shuffle = true,
            Seed = 42,
            HiddenParts = [Themia.Core.Model.QuotePart.Author, Themia.Core.Model.QuotePart.Next],
            Quotes = [new QuoteItem { Text = "Measure twice.", Author = "Anyone" }],
        };

        var reloaded = await StateRoundTrip.Of(Id, config);

        Assert.Equal(QuoteCadence.Hourly, reloaded.Cadence);
        Assert.True(reloaded.Shuffle);
        Assert.Equal([Themia.Core.Model.QuotePart.Author, Themia.Core.Model.QuotePart.Next], reloaded.HiddenParts);
        Assert.Equal(42, reloaded.Seed);
        Assert.False(Themia.Sdk.Parts.PartRules.Shows(reloaded, Themia.Core.Model.QuotePart.Author));
        var quote = Assert.Single(reloaded.EffectiveQuotes);
        Assert.Equal("Measure twice.", quote.Text);
    }

    [Fact]
    public void Duplicating_a_quote_widget_copies_its_list()
    {
        var original = new QuoteConfig { Quotes = [new QuoteItem { Text = "One", Author = "A" }] };

        var copy = Assert.IsType<QuoteConfig>(original.Clone());
        copy.Quotes.Add(new QuoteItem { Text = "Two", Author = "B" });

        Assert.Single(original.Quotes);
    }
}
