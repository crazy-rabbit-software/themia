using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Modules.Tests.Modules;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Widget.DesktopItem;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-1860]..[S-1862] Which widgets show the "Set up" button instead of their body: the ones that
/// cannot show anything until they are configured, and only while that is so.
/// </summary>
public class WidgetSetupTests
{
    private static readonly FeatureSet Everything = FeatureSet.Of(HostFeatures.Mail, HostFeatures.Calendar, HostFeatures.Contacts, HostFeatures.Tasks);

    /// <summary>Every kind whose default config needs setting up, with nothing signed in.</summary>
    private static readonly WidgetId[] NeedSetupByDefault =
    [
        new WidgetId("countdown"), new WidgetId("rss"), new WidgetId("stock"), new WidgetId("weatherNow"), new WidgetId("weatherForecast"), new WidgetId("airQuality"), new WidgetId("rainNextHour"),
        new WidgetId("airUv"), new WidgetId("airPm25"), new WidgetId("airPollen"), new WidgetId("airPm10"), new WidgetId("airOzone"), new WidgetId("airAlder"), new WidgetId("airBirch"), new WidgetId("airGrass"), new WidgetId("airMugwort"), new WidgetId("airOlive"), new WidgetId("airRagweed"),
        new WidgetId("weatherHighLow"), new WidgetId("weatherFeelsLike"), new WidgetId("weatherHumidity"), new WidgetId("weatherWind"), new WidgetId("weatherPrecipitation"), new WidgetId("weatherPressure"), new WidgetId("weatherUv"), new WidgetId("weatherCloudCover"), new WidgetId("weatherGusts"), new WidgetId("weatherSunrise"), new WidgetId("weatherSunset"),
        new WidgetId("weatherTemperature"), new WidgetId("airIndex"),
        new WidgetId("videoStream"), new WidgetId("gallery"), new WidgetId("desktopItem"), new WidgetId("fileQuery"),
        new WidgetId("email"), new WidgetId("calendar"), new WidgetId("meeting"), new WidgetId("meetings"),
        new WidgetId("calendarWeek"), new WidgetId("calendarStrip"), new WidgetId("calendarDay"), new WidgetId("calendarYear"), new WidgetId("calendarAgenda"), new WidgetId("contacts"), new WidgetId("contact"), new WidgetId("tasks"),
    ];

    [Fact]
    public void S1860_a_new_widget_asks_to_be_set_up_exactly_when_it_cannot_show_anything_yet()
    {
        foreach (var kind in ModuleCatalog.Widgets.Select(w => w.Id).ToArray())
        {
            var needed = WidgetSetup.Needed(WidgetConfig.CreateDefault(kind), FeatureSet.None);
            Assert.True(needed == NeedSetupByDefault.Contains(kind), $"{kind}: expected {NeedSetupByDefault.Contains(kind)}");
        }
    }

    [Fact]
    public void S1860_widgets_that_work_out_of_the_box_never_ask()
    {
        // Seeded quotes, a default place, a power button, the profile folder.
        foreach (var kind in new[] { new WidgetId("quote"), new WidgetId("sun"), new WidgetId("moon"), new WidgetId("power"), new WidgetId("folder"), new WidgetId("clock") })
        {
            Assert.False(WidgetSetup.Needed(WidgetConfig.CreateDefault(kind), FeatureSet.None), kind.ToString());
        }
    }

    [Fact]
    public void S1860_configuring_the_missing_piece_takes_the_button_away()
    {
        var countdown = new CountdownConfig();
        countdown.Retarget(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);
        Assert.False(WidgetSetup.Needed(countdown, FeatureSet.None));

        Assert.False(WidgetSetup.Needed(new RssConfig { Feeds = [new RssFeed { Url = "https://example.com/feed" }] }, FeatureSet.None));
        Assert.False(WidgetSetup.Needed(new StockConfig { Symbol = "MSFT" }, FeatureSet.None));
        Assert.False(WidgetSetup.Needed(new WeatherNowConfig { Latitude = 47.4, Longitude = 8.5 }, FeatureSet.None));
        Assert.False(WidgetSetup.Needed(new VideoStreamConfig { Url = "http://cam.local/stream" }, FeatureSet.None));
        Assert.False(WidgetSetup.Needed(new GalleryConfig { Path = @"C:\Pictures" }, FeatureSet.None));
        Assert.False(WidgetSetup.Needed(new GalleryConfig { Source = GallerySource.Bing }, FeatureSet.None));

        Assert.False(WidgetSetup.Needed(new DesktopItemConfig { Target = @"C:\Windows\notepad.exe" }, FeatureSet.None));
        var layout = new DesktopItemConfig();
        layout.MakeLayout();
        Assert.False(WidgetSetup.Needed(layout, FeatureSet.None));

        // A desktop item is the desktop's own: it never waits, whatever else its config lacks.
        Assert.False(WidgetSetup.Needed(new DesktopItemConfig { Item = "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}" }, FeatureSet.None));
    }

    [Fact]
    public void S1860_emptying_a_list_the_widget_came_with_asks_again()
    {
        Assert.True(WidgetSetup.Needed(new QuoteConfig { Quotes = [] }, FeatureSet.None));
        Assert.True(WidgetSetup.Needed(new QuoteConfig { Quotes = [new QuoteItem { Text = "  " }] }, FeatureSet.None));
    }

    [Fact]
    public void S1860_a_new_shortcut_asks_for_what_it_opens()
        => Assert.True(WidgetSetup.Needed(WidgetConfig.CreateDefault(new WidgetId("desktopItem")), FeatureSet.None));

    [Fact]
    public void S1860_set_up_but_wrong_keeps_the_widgets_own_sentence()
    {
        // These say what is wrong ("not a symbol", "not a feed") rather than asking to start.
        Assert.False(WidgetSetup.Needed(new StockConfig { Symbol = "not a symbol!" }, FeatureSet.None));
        Assert.False(WidgetSetup.Needed(new RssConfig { Feeds = [new RssFeed { Url = "not a url" }] }, FeatureSet.None));
        Assert.False(WidgetSetup.Needed(new GalleryConfig { Path = @"Z:\gone" }, FeatureSet.None));
    }

    [Theory]
    [InlineData("email", "mail")]
    [InlineData("calendar", "calendar")]
    [InlineData("contacts", "contacts")]
    [InlineData("tasks", "tasks")]
    public void S1861_an_account_widget_asks_until_an_account_offering_its_feature_is_signed_in(string kindId, string featureId)
    {
        var kind = new WidgetId(kindId);
        var feature = new FeatureId(featureId);
        var config = WidgetConfig.CreateDefault(kind);

        Assert.True(WidgetSetup.Needed(config, Everything.Without(feature)));
        Assert.False(WidgetSetup.Needed(config, feature));
    }

    [Fact]
    public void S1861_a_local_task_list_needs_no_account()
        => Assert.False(WidgetSetup.Needed(new TasksConfig { Source = TaskSource.Local }, FeatureSet.None));

    [Fact]
    public void S1861_features_are_the_union_of_the_signed_in_providers()
    {
        Assert.Equal(FeatureSet.None, WidgetSetup.Offered([]));
        Assert.Equal(FeatureSet.Of(HostFeatures.Mail, HostFeatures.Calendar, HostFeatures.Tasks), WidgetSetup.Offered([HostProviders.Imap, HostProviders.CalDav])); // [S-622]
        Assert.True(WidgetSetup.Offered([HostProviders.Microsoft]).Has(HostFeatures.Tasks));
        Assert.False(WidgetSetup.Offered([HostProviders.CardDav]).Has(HostFeatures.Tasks));
    }

    [Fact]
    public void S3565_a_category_switched_off_on_every_account_is_not_signed_in_and_set_up_goes_to_the_accounts()
    {
        var microsoft = new App.Services.Accounts.AccountInfo("ms-1", HostProviders.Microsoft, "alex@contoso.com", "Alex", null, null, null);
        var imap = new App.Services.Accounts.AccountInfo("imap:a@b", HostProviders.Imap, "a@b.example", "a@b.example", null, null, null);
        var offerable = WidgetSetup.Offered(ProviderCatalog.Offered.Select(p => p.Id));
        var calendar = WidgetConfig.CreateDefault(new WidgetId("calendar"));

        Assert.Equal(Everything, WidgetSetup.SignedIn([microsoft, imap]));
        var noCalendar = WidgetSetup.SignedIn([microsoft with { Off = HostFeatures.Calendar }, imap]);
        Assert.False(noCalendar.Has(HostFeatures.Calendar));
        Assert.True(WidgetSetup.Needed(calendar, noCalendar));
        Assert.Equal(SetupGoes.Accounts, WidgetSetup.Goes(calendar, noCalendar, offerable));

        // Mail stays signed in through the mail server while Microsoft's mail is off.
        Assert.True(WidgetSetup.SignedIn([microsoft with { Off = HostFeatures.Mail }, imap]).Has(HostFeatures.Mail));
    }

    [Theory]
    [InlineData("email")]
    [InlineData("calendar")]
    [InlineData("meeting")]
    [InlineData("calendarWeek")]
    [InlineData("contacts")]
    [InlineData("tasks")]
    public void S1862_set_up_goes_to_the_accounts_page_when_an_account_is_all_a_widget_lacks(string kindId)
        => Assert.Equal(SetupGoes.Accounts, WidgetSetup.Goes(WidgetConfig.CreateDefault(new WidgetId(kindId)), FeatureSet.None, Everything));

    [Theory]
    [InlineData("countdown")]
    [InlineData("rss")]
    [InlineData("stock")]
    [InlineData("weatherNow")]
    [InlineData("weatherForecast")]
    [InlineData("airQuality")]
    [InlineData("rainNextHour")]
    [InlineData("videoStream")]
    [InlineData("gallery")]
    public void S1862_set_up_goes_to_the_menu_where_the_missing_piece_is_an_option(string kindId)
        => Assert.Equal(SetupGoes.Menu, WidgetSetup.Goes(WidgetConfig.CreateDefault(new WidgetId(kindId)), Everything, Everything));

    [Fact]
    public void S1862_set_up_goes_to_the_menu_when_more_than_an_account_is_missing()
    {
        // An account would not be enough: the widget lacks an option too, which its menu holds.
        Assert.Equal(SetupGoes.Menu, WidgetSetup.Goes(new QuoteConfig { Quotes = [] }, FeatureSet.None, Everything));
        Assert.Equal(SetupGoes.Menu, WidgetSetup.Goes(new DesktopItemConfig(), FeatureSet.None, Everything));
        Assert.Equal(SetupGoes.Menu, WidgetSetup.Goes(new RssConfig(), FeatureSet.None, Everything));
    }

    public static TheoryData<string> WaitingForAnOption() => ["countdown", "rss", "stock", "weatherNow", "weatherForecast", "airQuality", "rainNextHour", "videoStream", "gallery"];

    [Theory]
    [MemberData(nameof(WaitingForAnOption))]
    public void S1862_a_widget_waiting_for_an_option_names_the_one_menu_line_set_up_opens(string kindId)
        => Assert.Single(SetupLines(WidgetConfig.CreateDefault(new WidgetId(kindId))));

    [Fact]
    public void S1862_an_emptied_list_names_its_line_too()
    {
        // The quotes' list, Add… in it (an own desktop icon's Target: OwnIconMenuTests).
        Assert.NotNull(Assert.Single(SetupLines(new QuoteConfig { Quotes = [] })).Children);
    }

    [Fact]
    public void S1862_a_picture_widget_names_the_line_of_its_source()
    {
        Assert.Single(SetupLines(new GalleryConfig { Source = GallerySource.Folder }));
        Assert.Single(SetupLines(new GalleryConfig { Source = GallerySource.File }));
    }

    /// <summary>Every line of the widget's menu marked as where Set up opens it, at any depth.</summary>
    private static List<SettingsLine> SetupLines(WidgetConfig config)
    {
        var menu = new WidgetMenuLines(() => { });
        ModuleRegistry.Widgets.Single(m => m.Descriptor.Id == config.Kind).MenuLines(menu, config);

        var marked = new List<SettingsLine>();
        void Walk(IEnumerable<SettingsLine> lines)
        {
            foreach (var line in lines)
            {
                if (line.SetsUp)
                {
                    marked.Add(line);
                }

                Walk(line.Children ?? []);
            }
        }

        Walk(menu.Lines.Concat(menu.StyleLines));
        return marked;
    }

    [Fact]
    public void S1862_a_widget_that_waits_for_nothing_goes_to_its_menu()
        => Assert.Equal(SetupGoes.Menu, WidgetSetup.Goes(WidgetConfig.CreateDefault(new WidgetId("clock")), FeatureSet.None, Everything));
}
