using Themia.Sdk.Bases.Head;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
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

        Assert.Equal(["b1", "a1", "b2", "a2", "a-undated", "b-undated"], merged.Entries.Select(e => e.Entry.Title));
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
        Assert.Equal(["0-0", "1-0", "2-0", "0-1"], merged.Entries.Take(4).Select(e => e.Entry.Title));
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
    public void S22096_each_headline_says_the_feed_it_came_from_not_the_site_it_leads_to()
    {
        var one = new FeedPart("https://a.example/f", new FeedDocument("World News", [Entry("x", Now, "https://elsewhere.example/x")]), FetchStatus.Ok, null);
        var two = new FeedPart("https://www.b.example/f", new FeedDocument(" ", [Entry("y", Now.AddHours(-1))]), FetchStatus.Ok, null);

        Assert.Equal(["World News", "b.example"], FeedAggregate.Merge([one, two]).Entries.Select(e => e.Feed));
        var item = RssSpec.Item(FeedAggregate.Merge([one]).Entries[0], 0);
        Assert.Equal(("World News", KitLeadKind.None), (item.Subtitle, item.Lead.Kind));
    }

    [Fact]
    public void S22095_regular_has_the_summary_over_the_feed_dense_the_feed_compact_the_headline_alone()
    {
        var item = RssSpec.Item(new MergedEntry(new FeedEntry("Harbour reopens", "https://a.example/x", Now, "Crews worked through the night."), "World News"), 0);
        var regular = RssSpec.Lines(item, ItemDensity.Regular, KitShow.All);
        Assert.Equal((true, true, ItemLeadKind.None), (regular.Sentence, regular.EndLast, regular.Lead));
        Assert.Equal(("Crews worked through the night.", "World News"), (regular.Second!.Left[0].Text, regular.Third!.Left[0].Text));
        var dense = RssSpec.Lines(item, ItemDensity.Dense, KitShow.All);
        Assert.Equal(("World News", true, null), (dense.Second!.Left[0].Text, dense.EndLast, dense.Third));
        Assert.Equal(new ItemLines(), RssSpec.Lines(item, ItemDensity.Compact, KitShow.All));

        // A part switched off is not said.
        var bare = RssSpec.Lines(item, ItemDensity.Regular, KitShow.When);
        Assert.Equal((null, null), (bare.Second, bare.Third));
    }

    [Fact]
    public void S22098_the_small_forms_say_todays_count_also_when_it_is_none_and_the_newest_headline()
    {
        KitItem[] items = [RssSpec.Item(new MergedEntry(Entry("Harbour reopens", Now.AddMinutes(-6)), "World News"), 0), RssSpec.Item(new MergedEntry(Entry("Rail plan", Now.AddDays(-2)), "World News"), 1)];
        var face = RssSpec.Face(Locale.En, items, Now, ItemDensity.Regular, KitShow.All);
        Assert.Equal(("1 today", "1", "today"), (face.Answer!.Said, face.Answer.Figure, face.Answer.Word));
        Assert.Equal(("Harbour reopens", "6m", "World News"), (face.First!.Name, face.First.End!.Text, face.First.Second!.Text));
        Assert.Null(RssSpec.Face(Locale.En, items, Now, ItemDensity.Compact, KitShow.All).First!.Second);
        Assert.Equal(("0 today", null), RssSpec.Face(Locale.En, [], Now, ItemDensity.Regular, KitShow.All) is var none ? (none.Answer!.Said, none.First) : default);
    }

    [Fact]
    public void S22097_the_phrase_counts_the_headlines_of_today_on_the_viewers_day()
    {
        KitItem At(DateTimeOffset? at) => RssSpec.Item(new MergedEntry(Entry("x", at), "A"), 0);
        Assert.Equal("2 today", RssSpec.Phrase(Locale.En, [At(Now), At(Now.AddHours(-14)), At(Now.AddHours(-16)), At(null)], Now));
        Assert.Null(RssSpec.Phrase(Locale.En, [At(Now.AddDays(-1))], Now));
        Assert.Null(RssSpec.Phrase(Locale.En, [], Now));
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
    public void S11403_a_new_feed_is_four_headlines_in_regular_in_one_column()
    {
        var config = new RssConfig();
        var narrow = Plan(config, 220);
        var wide = Plan(config, 430);

        Assert.Equal(narrow with { ColumnWidth = 0 }, wide with { ColumnWidth = 0 });
        Assert.Equal((1, 2), (wide.Columns, wide.Lines));
        Assert.True(wide.Subtitle && wide.When && wide.Preview);
        Assert.False(wide.Lead);
        Assert.Equal(new Themia.Sdk.SizeDip(300, HeadLayout.NaturalBand + (4 * 60)), new RssModule().Descriptor.Sizing(config).Natural);
        Assert.Equal((ItemDensity?)ItemDensity.Regular, wide.Density);
        Assert.Equal(60d, wide.RowHeight);
    }

    [Fact]
    public void S11403_S17330_compact_is_one_line()
    {
        var config = new RssConfig { Density = ItemDensity.Compact };
        var plan = Plan(config, 600);

        Assert.Equal((1, 30d, 1), (plan.Lines, plan.RowHeight, plan.Columns));
        Assert.True(plan.When);
        Assert.Equal(HeadLayout.NaturalBand + (4 * 30), new RssModule().Descriptor.Sizing(config).Natural.Height);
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
        // [S-17330] [S-17470] A headline keeps its row's height, its title standing centred.
        var config = new RssConfig { HiddenParts = [Themia.Core.Model.RssPart.Source, Themia.Core.Model.RssPart.Preview, Themia.Core.Model.RssPart.Date] };
        var plan = Plan(config, 400);

        Assert.False(plan.Lead || plan.Subtitle || plan.When || plan.Preview);
        Assert.Equal((2, 60d), (plan.Lines, plan.RowHeight));
    }

    [Fact]
    public void S20012_no_rows_are_stored_and_an_unknown_density_is_repaired_and_copied()
    {
        // [S-19929] The rows are the card's: none are in the file.
        IKitRows rows = new RssConfig();
        Assert.Equal(4, rows.Rows);
        Assert.DoesNotContain("\"rows\"", System.Text.Json.JsonSerializer.Serialize((RssConfig)rows, RssJsonContext.Default.RssConfig), StringComparison.Ordinal);

        var config = new RssConfig { Density = (Themia.Sdk.Items.ItemDensity)7 };
        Assert.Single(config.Repair());
        var copy = (RssConfig)new RssConfig { Density = Themia.Sdk.Items.ItemDensity.Compact }.Clone();
        Assert.Equal(ItemDensity.Regular, config.Density);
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
