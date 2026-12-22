using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Rss.Tests;

/// <summary>[S-1302] [S-1305] [S-1306] The feed widget's own rules: merging several feeds, its config, its kit spec and keys.</summary>
public sealed class RssTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 4, 15, 0, 0, TimeSpan.FromHours(2));

    // ---- [S-1302] several feeds --------------------------------------------------------------

    private static FeedEntry Entry(string title, DateTimeOffset? at, string link = "https://a.example/x")
        => new(title, link, at, string.Empty);

    [Fact]
    public void S1302_FeedsMergeNewestFirst_UndatedLast()
    {
        var a = new FeedDocument("A", [Entry("a1", Now.AddHours(-1)), Entry("a-undated", null), Entry("a2", Now.AddHours(-5))]);
        var b = new FeedDocument("B", [Entry("b1", Now.AddMinutes(-10)), Entry("b-undated", null), Entry("b2", Now.AddHours(-3))]);

        var merged = FeedAggregate.Merge(
            [new FeedPart("https://a.example/f", a, FetchStatus.Ok, null), new FeedPart("https://b.example/f", b, FetchStatus.Ok, null)]);

        Assert.Equal(["b1", "a1", "b2", "a2", "a-undated", "b-undated"], merged.Entries.Select(e => e.Title));
    }

    [Fact]
    public void S20014_the_list_holds_every_item_of_every_feed()
    {
        // Classic issue #81, 50 items asked and 20 shown: no number stands between the feeds and the list any more.
        FeedPart[] parts = [.. Enumerable.Range(0, 3).Select(f => new FeedPart(
            $"https://{f}.example/f",
            new FeedDocument($"F{f}", [.. Enumerable.Range(0, FeedParser.MaxEntries).Select(i => Entry($"{f}-{i}", Now.AddMinutes(-(i * 3) - f)))]),
            FetchStatus.Ok,
            null))];

        var merged = FeedAggregate.Merge(parts);

        Assert.Equal(3 * FeedParser.MaxEntries, merged.Entries.Count);
        Assert.Equal(["0-0", "1-0", "2-0", "0-1"], merged.Entries.Take(4).Select(e => e.Title));
    }

    [Fact]
    public void S20014_a_feed_is_asked_for_by_its_address_alone()
    {
        var one = new InterestsBuilder(new RefreshPreferences(), TemperatureUnit.Celsius);
        new RssConfig { Feeds = [new RssFeed { Url = "https://a.example/feed" }] }.AddInterests(one);

        Assert.Equal(new FeedInterest("https://a.example/feed", one.FeedInterval), Assert.Single(one.Of<FeedInterest>()));
        Assert.DoesNotContain("maxItems", System.Text.Json.JsonSerializer.Serialize(new RssConfig(), RssJsonContext.Default.RssConfig), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void S1302_APartialFailureIsNamedAfterItsFeed()
    {
        var a = new FeedDocument("Tech News", [Entry("a1", Now)]);

        FeedPart[] parts =
        [
            new FeedPart("https://a.example/f", a, FetchStatus.Ok, null),
            new FeedPart("https://www.broken.example/rss", null, FetchStatus.BadResponse, "HTTP 403 Forbidden"),
        ];
        var merged = FeedAggregate.Merge(parts);

        Assert.Single(merged.Entries);
        Assert.Equal(["broken.example: HTTP 403 Forbidden"], KitScreens.Decide(Locale.En, null, [], FeedAggregate.Outcomes(parts), merged.Entries.Count, "none").HeaderProblems);
    }

    [Fact]
    public void S1302_TitleIsTheSingleFeedsOwn_OrTheNamesJoined()
    {
        var one = new FeedPart("https://a.example/f", new FeedDocument("World News", [Entry("x", Now)]), FetchStatus.Ok, null);
        var two = new FeedPart("https://www.b.example/f", null, FetchStatus.Loading, null);

        Assert.Equal("World News", FeedAggregate.Title([one]));
        Assert.Equal("World News, b.example", FeedAggregate.Title([one, two]));
        Assert.Equal(string.Empty, FeedAggregate.Title([]));
    }

    [Fact]
    public void S1302_RepeatedAndBlankAddressesAreFolded_RefusedOnesAreNotFetched()
    {
        var config = new RssConfig
        {
            Feeds =
            [
                new RssFeed { Url = "https://a.example/feed" },
                new RssFeed { Url = " " },
                new RssFeed { Url = "https://a.example/feed" },
                new RssFeed { Url = "javascript:alert(1)" },
                new RssFeed { Url = "https://b.example/feed" },
            ],
        };

        Assert.Equal(3, config.ResolvedFeeds.Count);
        Assert.Equal(["https://a.example/feed", "https://b.example/feed"], config.FeedUrls);
    }

    [Fact]
    public void S1302_AHandEditedListIsRepairedToTheCap()
    {
        var config = new RssConfig { Feeds = [.. Enumerable.Range(0, 20).Select(i => new RssFeed { Url = $"https://f{i}.example/" })] };

        var repairs = config.Repair();

        Assert.Equal(RssConfig.MaxFeeds, config.Feeds.Count);
        Assert.NotEmpty(repairs);
    }

    [Theory]
    [InlineData(-86400 * 8, "Sep 26")]
    [InlineData(-86400 * 400, "Aug 30, 2025")]
    public void S1302_ItemAgeIsRelativeForAWeek_ThenADate(int seconds, string expected)
        => Assert.Equal(expected, KitText.Age(Locale.En, Now.AddSeconds(seconds), Now));

    [Fact]
    public void S1302_ItemAgeUnderAWeekIsTheSharedFreshnessAndDatesAreTheLanguages()
    {
        Assert.Equal(FetchState.Freshness(Locale.En, Now.AddSeconds(-300), Now), KitText.Age(Locale.En, Now.AddSeconds(-300), Now));
        Assert.Equal("26. Sept.", KitText.Age(Locale.De, Now.AddDays(-8), Now));
        Assert.Equal("30.08.2025", KitText.Age(Locale.De, Now.AddDays(-400), Now));
    }


    // ---- [S-1305] the ladder -----------------------------------------------------------------

    // The size tiers as content slots (the card less a 36 header).
    private static KitPlan Plan(RssConfig config, double width)
        => KitPlanner.Plan(new WidgetArea(width, 400), RssSpec.Spec, ((IKitConfig)config).Choices);

    [Fact]
    public void S11403_a_new_feed_is_five_headlines_of_two_lines_in_one_column_short_of_two_columns_least()
    {
        var config = new RssConfig();
        var narrow = Plan(config, 220);
        var wide = Plan(config, 430);

        Assert.Equal(narrow with { ColumnWidth = 0 }, wide with { ColumnWidth = 0 });
        Assert.Equal((1, 2), (wide.Columns, wide.Lines));
        Assert.True(wide.Lead && wide.Subtitle && wide.When);
        Assert.False(wide.Preview);
        Assert.Equal(new Themia.Sdk.SizeDip(300, 5 * 40), new RssModule().Descriptor.Sizing(config).Natural);
        Assert.Equal((Themia.Sdk.Items.ItemDensity?)Themia.Sdk.Items.ItemDensity.Dense, wide.Density);
        Assert.Equal(40d, wide.RowHeight);
    }

    [Fact]
    public void S11403_S17330_compact_is_one_line_the_site_after_the_headline()
    {
        var config = new RssConfig { Density = Themia.Sdk.Items.ItemDensity.Compact };
        var plan = Plan(config, 600);
        var sizing = new RssModule().Descriptor.Sizing(config);

        Assert.Equal((1, 30d), (plan.Lines, plan.RowHeight));
        Assert.True(plan.Subtitle && plan.Lead && plan.When);
        Assert.False(plan.Preview);
        Assert.Equal(5 * 30, sizing.Natural.Height);
        Assert.Equal(1, plan.Columns);

        // [S-17330] The summary is off by default; on, Regular holds it on its second line (after the site, or alone), Compact
        // has no room for it: never a third line.
        Assert.False(Plan(new RssConfig(), 400).Preview);
        Assert.True(Plan(new RssConfig { HiddenParts = [] }, 400) is { Preview: true, Subtitle: true, Lines: 2 });
        Assert.True(Plan(new RssConfig { HiddenParts = [Themia.Core.Model.RssPart.Source] }, 400) is { Preview: true, Lines: 2 });
        Assert.False(Plan(new RssConfig { Density = Themia.Sdk.Items.ItemDensity.Compact, HiddenParts = [] }, 400).Preview);
        Assert.Equal((220, 300, Themia.Sdk.SizeStretch.Ceiling), (sizing.Min.Width, sizing.Natural.Width, sizing.Max.Width)); // [S-14502] a new one one column's; relaxed, [S-12411]
    }

    [Fact]
    public void S11403_S17943_a_feed_is_one_column_at_every_width()
    {
        // WR-18: the headlines never flow into a second column as the card widens (they would move on a resize).
        var config = new RssConfig();
        Assert.Equal(1, Plan(config, 900).Columns);
        Assert.Equal(1, Plan(config, 600).Columns);
        Assert.Equal(1, Plan(config, 440).Columns);
        Assert.Equal(1, Plan(config, 300).Columns);
        Assert.Equal(1, Plan(new RssConfig { Density = Themia.Sdk.Items.ItemDensity.Compact }, 600).Columns);
    }

    [Fact]
    public void S11403_switched_off_fields_take_their_lines_with_them()
    {
        // [S-17330] [S-17470] A Dense headline keeps its row's height, its title standing centred.
        var config = new RssConfig { HiddenParts = [Themia.Core.Model.RssPart.Source, Themia.Core.Model.RssPart.Preview, Themia.Core.Model.RssPart.Date] };
        var plan = Plan(config, 400);

        Assert.False(plan.Lead || plan.Subtitle || plan.When || plan.Preview);
        Assert.Equal((2, 40d), (plan.Lines, plan.RowHeight));
    }

    [Fact]
    public void S20012_no_rows_are_stored_and_an_unknown_density_is_repaired_and_copied()
    {
        // [S-19929] The rows are the card's: writing them changes nothing, and none are in the file.
        IKitRows rows = new RssConfig();
        rows.Rows = 12;
        Assert.Equal((5, false), (rows.Rows, rows.OffersRows));
        Assert.DoesNotContain("\"rows\"", System.Text.Json.JsonSerializer.Serialize((RssConfig)rows, RssJsonContext.Default.RssConfig), StringComparison.Ordinal);

        var config = new RssConfig { Density = (Themia.Sdk.Items.ItemDensity)7 };
        Assert.Single(config.Repair());
        var copy = (RssConfig)new RssConfig { Density = Themia.Sdk.Items.ItemDensity.Compact }.Clone();
        Assert.Equal(Themia.Sdk.Items.ItemDensity.Dense, config.Density);
        Assert.Equal(Themia.Sdk.Items.ItemDensity.Compact, copy.Density);
    }

    /// <summary>[S-1306] With nothing focused, every movement key but End lands on the newest headline, as every kit list ([S-7020]); it was the last one for Up and Left.</summary>
    [Theory]
    [InlineData(WidgetKey.Up, 0)]
    [InlineData(WidgetKey.Left, 0)]
    [InlineData(WidgetKey.Down, 0)]
    [InlineData(WidgetKey.End, 9)]
    public void S1306_up_with_no_headline_focused_lands_on_the_first(WidgetKey key, int lands)
        => Assert.Equal(new KitKeyResult(KitKeyCommand.Focus, lands), KitKeys.Decide(key, -1, 10));
}
