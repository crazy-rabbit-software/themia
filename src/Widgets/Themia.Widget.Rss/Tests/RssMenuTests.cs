using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Rss.Tests;

/// <summary>[S-7510] The feed widget's options on its page ([S-3719]): the feeds as a list, the kit's switches.</summary>
public sealed class RssMenuTests
{
    private int _saves;

    private WidgetTextAsk? _asked;

    private WidgetMenuLines Build(RssConfig config)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        RssMenu.Lines(lines, config);
        return lines;
    }

    private static SettingsLine Line(IEnumerable<SettingsLine> lines, string text) => Assert.Single(lines, l => l.Text == text);

    private static string AddFeed => RssStr.WidgetsC_Rss_Settings_Add_Title.Text();

    private static RssConfig Two() => new() { Feeds = [new() { Url = "https://a.example/feed.xml" }, new() { Url = "https://b.example/rss" }] };

    [Fact]
    public void S7510_S20012_S20014_content_is_the_feeds_layout_the_density_and_the_three_fields()
    {
        var lines = Build(new RssConfig());

        // [S-20014] How many articles the list holds is the feeds' answer, no setting.
        Assert.Equal([RssStr.WidgetsC_Rss_Settings_Feeds.Text()], lines.Lines.Select(l => l.Text));

        // [S-3590] How often the feeds are asked is the settings': followed, no link row ([S-3749]).
        Assert.DoesNotContain(lines.Lines, l => l.LinkTo is not null);

        // [S-20012] No Rows line (WR-124); [S-19003] the three fields are its parts, in the Details card.
        Assert.Equal([Str.Kit_Density.Text(), Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details)], lines.StyleLines.Select(l => l.Text));
        Assert.Equal(
            [RssStr.WidgetsC_Rss_Settings_Source_Label.Text(), RssStr.WidgetsC_Rss_Settings_Preview_Label.Text(), RssStr.WidgetsC_Rss_Settings_Date_Label.Text()],
            lines.StyleLines[1].Children!.Select(l => l.Text));
    }

    [Fact]
    public void S7510_with_no_feed_the_list_says_so_and_offers_add()
    {
        var feeds = Build(new RssConfig()).Lines[0].Children!;

        Assert.True(feeds[0].Note);
        Assert.Equal(RssStr.WidgetsC_Rss_Settings_Empty.Text(), feeds[0].Text);
        Assert.Contains(feeds, f => f.Text == AddFeed);
    }

    [Fact]
    public void S7510_a_feed_is_its_address_without_the_scheme()
    {
        var feeds = Build(Two()).Lines[0].Children!;

        Assert.Equal(["a.example/feed.xml", "b.example/rss"], feeds.Where(f => f.Children is not null).Select(f => f.Text));
    }

    [Theory]
    [InlineData("not a url")]
    [InlineData("file:///C:/feed.xml")]
    [InlineData("ftp://a.example/feed")]
    public void S7510_add_refuses_what_the_feed_gate_refuses_and_says_why(string typed)
    {
        _asked = Typed.Ask(Line(Build(new RssConfig()).Lines[0].Children!, AddFeed));

        Assert.NotNull(_asked!.Refuse(typed));
    }

    [Fact]
    public void S7510_add_takes_a_web_address_trimmed_and_saves_once()
    {
        var config = new RssConfig();
        _asked = Typed.Ask(Line(Build(config).Lines[0].Children!, AddFeed));

        Assert.Null(_asked!.Refuse("https://a.example/feed.xml"));
        _asked.Done("  https://a.example/feed.xml ");

        Assert.Equal("https://a.example/feed.xml", Assert.Single(config.Feeds).Url);
        Assert.Equal(1, _saves);
    }

    [Fact]
    public void S20398_the_same_address_kept_twice_by_its_box_is_one_feed()
    {
        // A box keeps what it holds on Enter and once more as the drawing that follows takes the keyboard from it.
        var config = new RssConfig();
        var add = Assert.IsType<SettingsAsk>(Line(Build(config).Lines[0].Children!, AddFeed));
        Assert.Equal(string.Empty, add.Initial);

        add.Done("https://a.example/feed.xml");
        add.Done("https://a.example/feed.xml");

        Assert.Single(config.Feeds);
    }

    [Fact]
    public void S7510_at_twelve_feeds_add_is_greyed()
    {
        var config = new RssConfig { Feeds = [.. Enumerable.Range(0, RssConfig.MaxFeeds).Select(i => new RssFeed { Url = $"https://{i}.example/feed" })] };

        var add = Line(Build(config).Lines[0].Children!, AddFeed);
        Assert.True(add.Disabled);
        Assert.Equal(Str.SettingsPages_Why_ListFull.Text(), add.Why);
    }

    [Fact]
    public void S7510_a_feeds_address_is_checked_and_saves_only_a_change()
    {
        var config = Two();
        var feed = Build(config).Lines[0].Children![0];
        _asked = Typed.Ask(Line(feed.Children!, RssStr.WidgetsC_Rss_Menu_Address.Text()));

        Assert.Equal("https://a.example/feed.xml", _asked!.Initial);
        Assert.NotNull(_asked.Refuse("javascript:alert(1)"));

        _asked.Done("https://a.example/feed.xml");
        Assert.Equal(0, _saves);

        _asked.Done("https://c.example/atom");
        Assert.Equal("https://c.example/atom", config.Feeds[0].Url);
        Assert.Equal(1, _saves);
    }

    [Fact]
    public void S7510_a_field_switch_turns_it_off_and_saves()
    {
        var config = new RssConfig();
        Line(Build(config).StyleLines[1].Children!, RssStr.WidgetsC_Rss_Settings_Source_Label.Text()).Action!();

        Assert.False(Themia.Sdk.Parts.PartRules.Shows(config, Themia.Core.Model.RssPart.Source));
        Assert.Equal(1, _saves);
    }
}
