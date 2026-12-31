using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Modules.Tests.Modules;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-11751] [S-11753] The page of several: a shared setting's lines are the very lines one holder's module builds (the
/// real weather and sun place lines here), over a scratch copy, and every write they make is set on every holder.
/// </summary>
public sealed class SharedRowLinesTests
{
    private static readonly WidgetId Weather = new("weatherNow");
    private static readonly WidgetId Sun = new("sun");
    private static readonly WidgetId Clock = new("clock");

    private static WidgetConfig Placed(WidgetId kind, string name, double latitude)
    {
        var config = WidgetConfig.CreateDefault(kind);
        var placed = (IPlaced)config;
        placed.UseDeviceLocation = false;
        placed.Latitude = latitude;
        placed.Longitude = 8.5;
        placed.PlaceName = name;
        return config;
    }

    private static WidgetMenuLines? Build(WidgetId kind, WidgetConfig config, Action save)
    {
        var menu = new WidgetMenuLines(save);
        ModuleRegistry.Widgets.Single(m => m.Descriptor.Id == kind).MenuLines(menu, config);
        return menu;
    }

    /// <summary>[S-20122] [S-20123] The sliders of the page of several: Mixed at no stop, and what one sets reaches every holder.</summary>
    [Fact]
    public void S20122_a_shared_slider_says_mixed_and_its_write_reaches_every_holder()
    {
        var email = new WidgetId("email");
        var rss = new WidgetId("rss");
        static WidgetMenuLines Sliders(WidgetId kind, WidgetConfig config, Action save)
        {
            var menu = new WidgetMenuLines(save);
            menu.Lines.Add(WidgetMenuLines.Shared(SharedSettings.ListDensity, menu.Steps(null, "Every", [(15, "15 min"), (30, "30 min")], 15, _ => { })));
            menu.Lines.Add(WidgetMenuLines.Shared(SharedSettings.ListDensity, menu.Slider(null, "Volume", 40, 0, 100, 5, n => n + " %", _ => { })));
            return menu;
        }

        var spread = new List<WidgetConfig>();
        var lines = SharedRowLines.Of(SharedSettings.ListDensity, true, [(email, WidgetConfig.CreateDefault(email)), (rss, WidgetConfig.CreateDefault(rss))], Sliders, spread.Add);

        var steps = Assert.IsType<Themia.Core.Settings.SettingsSteps>(lines[0]);
        Assert.Equal((-1, "Mixed"), (steps.At, steps.Value));
        steps.Stops[1].Pick();
        Assert.NotEmpty(spread);
        spread.Clear();

        // [S-20465] Its track stands at no widget's value, so the one the first holds is a pick too.
        var slider = Assert.IsType<Themia.Core.Settings.SettingsSlider>(lines[1]);
        Assert.Equal((null, "Mixed"), (slider.Held, slider.Shown));
        Assert.Null(MenuSlider.Of(slider).Value);
        Assert.True(MenuSlider.Of(slider).Commit(40));
        Assert.NotEmpty(spread);
    }

    /// <summary>[S-24883] A ping is asked no oftener than every five seconds: with one first, the page of several offered no faster pick, and showed one that held only for it.</summary>
    [Fact]
    public void S24883_one_value_for_all_is_offered_by_the_kind_that_offers_most_whatever_its_place()
    {
        var (ping, cpu) = (new WidgetId("ping"), new WidgetId("cpu"));
        var row = CadenceUse.Of(WidgetConfig.CreateDefault(cpu))!.Row;
        var setting = SharedSettings.All.Single(s => s.Key == SharedSettings.RefreshKey(row));
        int Offered(params WidgetId[] kinds) => ((SettingsChoice)SharedRowLines.Of(setting, false, [.. kinds.Select(k => (k, WidgetConfig.CreateDefault(k)))], Whole, _ => { })[0]).Options.Count;
        static WidgetMenuLines Whole(WidgetId kind, WidgetConfig config, Action save)
        {
            var menu = new WidgetMenuLines(save);
            menu.Lines.Add(WidgetMenuLines.Shared(SharedSettings.All.Single(s => s.Key == SharedSettings.RefreshKey(CadenceUse.Of(config)!.Row)), menu.Choice(null, "Refresh", [.. CadenceUse.Of(config)!.Choices.Select(n => (n, $"{n}"))], CadenceUse.Of(config)!.Choices[0], _ => { })));
            return menu;
        }

        Assert.True(Offered(ping) < Offered(cpu));
        Assert.Equal(Offered(cpu), Offered(ping, cpu));
        Assert.Equal(Offered(cpu), Offered(cpu, ping));
    }

    [Fact]
    public void S3590_S17330_a_density_has_one_line_alone_and_on_the_page_of_several_one_density_line()
    {
        // [S-19927] Mail's Density stands on its Layout tab, never among its other lines.
        var email = new WidgetId("email");
        var notifications = new WidgetId("notifications");
        var page = Build(email, WidgetConfig.CreateDefault(email), () => { })!;
        Assert.DoesNotContain(page.Lines, l => l.Shares == SharedSettings.ListDensity.Key);
        Assert.Single(page.StyleLines, l => l.Shares == SharedSettings.ListDensity.Key);

        // [S-19903] The page of several takes that one line, and what it sets reaches every holder.
        var spread = new List<WidgetConfig>();
        var lines = SharedRowLines.Of(SharedSettings.ListDensity, false, [(email, WidgetConfig.CreateDefault(email)), (notifications, WidgetConfig.CreateDefault(notifications))], Build, spread.Add);
        var line = Assert.IsType<Themia.Core.Settings.SettingsChoice>(Assert.Single(lines));
        Assert.Equal(SharedSettings.ListDensity.Key, line.Shares);
        line.Options.Single(o => o.Text == Str.Kit_DensityCompact.Text()).Pick();
        var mail = Assert.IsType<EmailConfig>(spread[^1]);
        Assert.Equal((Themia.Sdk.Items.ItemStyle.List, Themia.Sdk.Items.ItemDensity.Compact), (mail.Style, mail.Density));
        var other = (NotificationsConfig)WidgetConfig.CreateDefault(notifications);
        SharedSettings.ListDensity.Copy(mail, other);
        Assert.Equal((Themia.Sdk.Items.ItemStyle.List, Themia.Sdk.Items.ItemDensity.Compact), (other.Style, other.Density));

        // With a kit list among them its own Density line stands, as for every shared setting.
        var rss = new WidgetId("rss");
        var mixed = SharedRowLines.Of(SharedSettings.ListDensity, true, [(email, WidgetConfig.CreateDefault(email)), (rss, WidgetConfig.CreateDefault(rss))], Build, _ => { });
        Assert.Equal(SharedSettings.ListDensity.Key, Assert.Single(mixed).Shares);
    }

    [Fact]
    public void S11751_the_first_holder_builds_the_lines_and_a_kind_without_the_setting_is_passed_over()
    {
        var lines = SharedRowLines.Of(SharedSettings.Place, false, [(Clock, WidgetConfig.CreateDefault(Clock)), (Weather, Placed(Weather, "Zurich", 47.4))], Build, _ => { });

        Assert.NotEmpty(lines);
        Assert.All(lines, l => Assert.Equal(SharedSettings.Place.Key, l.Shares));
    }

    [Fact]
    public void S11751_a_write_on_the_scratch_copy_is_spread_to_every_holder_and_the_holders_are_not_touched()
    {
        var weather = Placed(Weather, "Zurich", 47.4);
        var sun = Placed(Sun, "Zurich", 47.4);
        var spread = new List<WidgetConfig>();

        var lines = SharedRowLines.Of(SharedSettings.Place, false, [(Weather, weather), (Sun, sun)], Build, spread.Add);

        // The place's line: its search, and Clear location under what it finds.
        var clear = lines.SelectMany(l => l.Search?.Fixed ?? []).First(c => c.Action is not null);
        clear.Action!();

        // The line's own save and the wiring after it both spread the one scratch copy (a pick of what it already holds
        // still makes the holders agree).
        Assert.NotEmpty(spread);
        var written = spread[0];
        Assert.All(spread, c => Assert.Same(written, c));
        Assert.NotSame(weather, written);
        Assert.False(((IPlaced)written).HasLocation);
        Assert.True(((IPlaced)weather).HasLocation);
        Assert.True(((IPlaced)sun).HasLocation);
    }

    /// <summary>The switch shows off while they differ, so one click turns it on for all: with the first widget on it, the click turned every one off and the switch stood as before.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S11751_a_mixed_switch_turns_on_for_every_holder_whichever_comes_first(bool first)
    {
        var (weather, sun) = (Placed(Weather, "Zurich", 47.4), Placed(Sun, "Zurich", 47.4));
        ((IPlaced)weather).UseDeviceLocation = first;
        ((IPlaced)sun).UseDeviceLocation = !first;
        var spread = new List<WidgetConfig>();

        var use = SharedRowLines.Of(SharedSettings.Place, true, [(Weather, weather), (Sun, sun)], Build, spread.Add).OfType<Themia.Core.Settings.SettingsToggle>().Single();
        Assert.False(use.On);
        use.Set(!use.On);

        Assert.NotEmpty(spread);
        Assert.All(spread, c => Assert.True(((IPlaced)c).UseDeviceLocation));
    }

    [Fact]
    public void S11751_while_the_holders_disagree_the_line_that_differs_says_mixed()
    {
        var agreed = SharedRowLines.Of(SharedSettings.Place, false, [(Weather, Placed(Weather, "Zurich", 47.4)), (Sun, Placed(Sun, "Zurich", 47.4))], Build, _ => { });
        var mixed = SharedRowLines.Of(SharedSettings.Place, true, [(Weather, Placed(Weather, "Zurich", 47.4)), (Sun, Placed(Sun, "Bern", 46.9))], Build, _ => { });

        Assert.Equal(agreed.Count, mixed.Count);
        Assert.Contains(mixed.Zip(agreed), pair => pair.First.Value != pair.Second.Value || pair.First.Search?.Value != pair.Second.Search?.Value);
    }
}
