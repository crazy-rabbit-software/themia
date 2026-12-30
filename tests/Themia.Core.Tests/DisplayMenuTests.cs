using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-2314] [S-3543]..[S-3545] The edit bar's Display page as data: every display its own card (its name, its resolution
/// under it), opened Show Themia here first, then the view it shows, its scale and its view bar; then what every display
/// shares. Each line names its display and writes through the host.
/// </summary>
[Collection(GlobalLocaleCollection.Name)]
public sealed class DisplayMenuTests
{
    /// <summary>A host over two views and three displays (the first is this one), recording what was asked.</summary>
    private sealed class FakeHost : IDisplayMenuHost
    {
        public FakeHost()
        {
            foreach (var (id, name) in new[] { ("home", "Home"), ("work", "Work") })
            {
                var view = ViewState.Create(name);
                view.Id = id;
                State.Views.Add(view);
            }

            State.ActiveViewId = "home";
            State.MonitorViews["a"] = "home";
        }

        public AppState State { get; } = new() { Views = [] };

        public string DisplayId { get; set; } = "a";

        public IReadOnlyList<MenuDisplay> Displays { get; set; } = [Display("a", 0, primary: true), Display("b", 1920, primary: false), Display("c", 3840, primary: false)];

        public int Mutations { get; private set; }

        public List<bool> Relayouts { get; } = [];

        public List<string> Switched { get; } = [];

        public List<string> Scales { get; } = [];

        public void Mutate(Action<AppState> change, bool relayout = true)
        {
            change(State);
            Mutations++;
            Relayouts.Add(relayout);
        }

        public bool SetEnabled(string displayId, bool on)
        {
            Switched.Add($"{displayId}={on}");
            return true;
        }

        public void SetScale(string displayId, double scale) => Scales.Add(displayId + "=" + scale.ToString(System.Globalization.CultureInfo.InvariantCulture));

        public List<string> Shown { get; } = [];

        public void Show(string displayId, string viewId) => Shown.Add(displayId + ":" + viewId);

        public static MenuDisplay Display(string id, int x, bool primary)
            => new(id, "Screen " + id, "Screen " + id + " — 1920 × 1080", new DisplayInfo(id, true, new DeviceRect(x, 0, 1920, 1080), new DeviceRect(x, 0, 1920, 1040), primary));
    }

    private static SettingsSubmenu Card(FakeHost host, string id)
        => Assert.IsType<SettingsSubmenu>(DisplayMenu.Root(host).Single(l => l.Key == DisplayMenu.Keys.Display(id)));

    private static T In<T>(FakeHost host, string id, string key)
        where T : SettingsLine
        => Assert.IsType<T>(Card(host, id).Lines.Single(l => l.Key == key));

    /// <summary>A line of the list "Views on the bar" of the display's card.</summary>
    private static SettingsToggle OnBar(FakeHost host, string id, string view)
        => Assert.IsType<SettingsToggle>(In<SettingsSubmenu>(host, id, Bar(id) + "/views").Lines.Single(l => l.Key == Bar(id) + "/views/" + view));

    private static string Bar(string id) => DisplayMenu.Keys.ViewBar(id);

    [Fact]
    public void S2314_the_page_is_every_display_a_card_in_windows_order_then_every_displays_lines()
    {
        var host = new FakeHost();
        var keys = DisplayMenu.Root(host).Select(l => l.Key).ToArray();

        Assert.Equal(
            [DisplayMenu.Keys.Heading, DisplayMenu.Keys.Display("a"), DisplayMenu.Keys.Display("b"), DisplayMenu.Keys.Display("c"), DisplayMenu.Keys.All, DisplayMenu.Keys.NewDisplays],
            keys);
        Assert.All(DisplayMenu.Root(host).OfType<SettingsSubmenu>(), c => Assert.Equal(SettingsRowKind.Expander, SettingsRows.KindOf(c)));
        Assert.Equal([DisplayMenu.Keys.Heading, DisplayMenu.Keys.All], SettingsPages.Display(host).Sections.Select(s => s.Key));

        // The page open on another display lists them in the same order: none is moved first.
        host.DisplayId = "c";
        Assert.Equal(keys, DisplayMenu.Root(host).Select(l => l.Key));
    }

    [Fact]
    public void S20330_a_displays_head_is_its_name_its_resolution_and_this_display_at_its_end()
    {
        var host = new FakeHost();
        host.State.MonitorScales["b"] = 1.25;
        host.State.DisabledMonitors.Add("c");

        var a = Card(host, "a");
        Assert.Equal(("Screen a", Str.BarMenus_Display_This.Text()), (a.Text, a.Value));

        // Neither its scale nor its view: both stand in the card.
        var size = Str.Shell_Display_Size.Format(("width", "1,920"), ("height", "1,080"));
        Assert.Equal(size, a.Caption);
        Assert.Null(Card(host, "b").Value);
        Assert.Equal(size, Card(host, "b").Caption);
        Assert.Equal(size + " · " + Str.SettingsPages_Display_Off.Text(), Card(host, "c").Caption);
    }

    [Fact]
    public void S2314_no_line_acts_on_the_selected_display_every_line_names_its_display()
    {
        var host = new FakeHost();
        foreach (var card in DisplayMenu.Root(host).OfType<SettingsSubmenu>())
        {
            Assert.All(card.Lines.Where(l => l is not SettingsSeparator), l => Assert.StartsWith(card.Key + "/", l.Key, StringComparison.Ordinal));

            // [S-20332] One list opens in it, the views on its bar; it is no page of its own.
            Assert.False(Assert.Single(card.Lines.OfType<SettingsSubmenu>()).Page);
        }
    }

    [Fact]
    public void S19_each_display_ticks_the_view_it_shows_and_a_pick_shows_another_there()
    {
        var host = new FakeHost();
        host.State.MonitorViews["b"] = "work";
        var a = In<SettingsChoice>(host, "a", DisplayMenu.Keys.View("a"));
        var b = In<SettingsChoice>(host, "b", DisplayMenu.Keys.View("b"));

        Assert.Equal([true, false], a.Options.Select(o => o.Holds));
        Assert.Equal([false, true], b.Options.Select(o => o.Holds));

        a.Options[0].Pick();
        Assert.Empty(host.Shown);
        b.Options[0].Pick();
        a.Options[1].Pick();
        Assert.Equal(["b:home", "a:work"], host.Shown);
        Assert.Equal(0, host.Mutations);
    }

    [Fact]
    public void S3543_a_display_with_no_view_of_its_own_ticks_the_active_one_with_its_mark()
    {
        var host = new FakeHost();
        host.State.MonitorViews.Remove("a");
        host.State.Views[0].Icon = Themia.App.Shell.Glyphs.Mail;
        host.State.Views[0].Color = "#0099BC";

        var options = In<SettingsChoice>(host, "a", DisplayMenu.Keys.View("a")).Options;
        Assert.True(options[0].Holds);
        Assert.Equal((Themia.App.Shell.Glyphs.Mail, "#0099BC"), (options[0].Glyph, options[0].GlyphColour));
        Assert.Equal(Themia.App.Shell.Glyphs.View, options[1].Glyph);
    }

    [Fact]
    public void S850_each_displays_scale_is_its_own_50_to_200_in_fives_and_asks_the_host()
    {
        var host = new FakeHost();
        host.State.MonitorScales["a"] = 1.25;
        host.State.MonitorScales["b"] = 2;
        var a = In<SettingsSlider>(host, "a", DisplayMenu.Keys.Scale("a"));

        Assert.Equal((125d, 50d, 200d, 5d), (a.Value, a.Min, a.Max, a.Step));
        Assert.Equal(200d, In<SettingsSlider>(host, "b", DisplayMenu.Keys.Scale("b")).Value);
        Assert.Equal(LocaleFormat.Percent(Strings.Current, 125), a.Format(125));

        In<SettingsSlider>(host, "b", DisplayMenu.Keys.Scale("b")).Set(150);
        Assert.Equal(["b=1.5"], host.Scales);
        Assert.Equal(0, host.Mutations);
    }

    [Fact]
    public void S3544_each_displays_view_bar_is_in_its_card_and_writes_that_displays_bar()
    {
        var host = new FakeHost();
        var b = Bar("b");

        Assert.Equal(
            [b, b + "/type", b + "/labels", b + "/position", b + "/size", b + "/views"],
            Card(host, "b").Lines.SkipWhile(l => l.Key != b).Select(l => l.Key));
        Assert.Equal([b + "/views/all", b + "/views/-", b + "/views/home", b + "/views/work"], In<SettingsSubmenu>(host, "b", b + "/views").Lines.Select(l => l.Key));

        In<SettingsChoice>(host, "b", b + "/position").Options.Single(o => o.Key.EndsWith("/" + ViewBarAnchor.TopRight, StringComparison.Ordinal)).Pick();
        In<SettingsChoice>(host, "b", b + "/type").Options.Single(o => o.Key.EndsWith("/" + ViewBarType.Select, StringComparison.Ordinal)).Pick();
        In<SettingsChoice>(host, "b", b + "/size").Options.Single(o => o.Key.EndsWith("/" + ViewBarSize.Large, StringComparison.Ordinal)).Pick();
        In<SettingsChoice>(host, "b", b + "/labels").Options.Single(o => o.Key.EndsWith("/" + ViewBarLabels.TextOnly, StringComparison.Ordinal)).Pick();
        In<SettingsToggle>(host, "b", b).Set(false);

        var stored = ViewBarRules.For(host.State, "b");
        Assert.Equal((ViewBarAnchor.TopRight, ViewBarType.Select, ViewBarSize.Large, ViewBarLabels.TextOnly, true), (stored.Anchor, stored.Type, stored.Size, stored.Labels, stored.Hidden));
        Assert.False(host.State.ViewBars.ContainsKey("a"));
    }

    [Fact]
    public void S20331_show_themia_here_is_first_and_off_nothing_else_is_shown()
    {
        var host = new FakeHost();
        Assert.Equal(
            [DisplayMenu.Keys.On("a"), DisplayMenu.Keys.View("a"), DisplayMenu.Keys.Scale("a"), DisplayMenu.Keys.Icons("a"), Bar("a")],
            Card(host, "a").Lines.Where(l => !l.Inset && l is not SettingsSeparator).Select(l => l.Key));

        host.State.DisabledMonitors.Add("a");
        Assert.Equal([DisplayMenu.Keys.On("a")], Card(host, "a").Lines.Select(l => l.Key));
    }

    /// <summary>[S-22969] Three groups with a line between: whether Themia is here, the widgets' part, the view bar's.</summary>
    [Fact]
    public void S22969_a_displays_rows_stand_in_groups()
    {
        var groups = Card(new FakeHost(), "a").Lines.Aggregate(new List<List<string>> { new() }, (all, line) =>
        {
            if (line is SettingsSeparator)
            {
                all.Add([]);
            }
            else
            {
                all[^1].Add(line.Key);
            }

            return all;
        });

        Assert.Equal(3, groups.Count);
        Assert.Equal([DisplayMenu.Keys.On("a")], groups[0]);
        Assert.Equal([DisplayMenu.Keys.View("a"), DisplayMenu.Keys.Scale("a"), DisplayMenu.Keys.Icons("a")], groups[1]);
        Assert.Equal(DisplayMenu.Keys.ViewBar("a"), groups[2][0]);
    }

    [Fact]
    public void S20332_the_view_bars_rows_stand_a_step_in_under_its_switch_and_only_while_it_is_on()
    {
        var host = new FakeHost();
        var b = Bar("a");
        var lines = Card(host, "a").Lines;
        Assert.DoesNotContain(lines, l => l is SettingsHeading);
        Assert.All(lines.Where(l => l is not SettingsSeparator && l.Key.StartsWith(b + "/", StringComparison.Ordinal)), l => Assert.True(l.Inset, l.Key));
        Assert.All(In<SettingsSubmenu>(host, "a", b + "/views").Lines.OfType<SettingsToggle>().Skip(1), t => Assert.True(t.Marked));

        In<SettingsToggle>(host, "a", b).Set(false);

        lines = Card(host, "a").Lines;
        Assert.DoesNotContain(lines, l => l is not SettingsSeparator && l.Key.StartsWith(b + "/", StringComparison.Ordinal));
        Assert.False(In<SettingsToggle>(host, "a", b).On);
        In<SettingsToggle>(host, "a", b).Set(true);
        Assert.Contains(Card(host, "a").Lines, l => l.Key == b + "/type");
    }

    [Fact]
    public void S20332_views_on_the_bar_says_all_views_or_how_many_of_them()
    {
        var host = new FakeHost();
        var key = Bar("a") + "/views";
        Assert.Equal(Str.Shell_ViewBar_AllViews.Text(), In<SettingsSubmenu>(host, "a", key).Value);

        OnBar(host, "a", "work").Set(false);
        Assert.Equal(Str.Shell_ViewBar_SomeViews.Format(("count", "1"), ("total", "2")), In<SettingsSubmenu>(host, "a", key).Value);
    }

    [Fact]
    public void S20333_with_one_view_nothing_asks_which_view()
    {
        var host = new FakeHost();
        host.State.Views.RemoveAt(1);

        Assert.Equal(
            [DisplayMenu.Keys.On("a"), DisplayMenu.Keys.Scale("a"), DisplayMenu.Keys.Icons("a"), Bar("a"), Bar("a") + "/type", Bar("a") + "/labels", Bar("a") + "/position", Bar("a") + "/size"],
            Card(host, "a").Lines.Where(l => l is not SettingsSeparator).Select(l => l.Key));
        Assert.DoesNotContain(DisplayMenu.Root(host), l => l.Key == DisplayMenu.Keys.All || l.Key == DisplayMenu.Keys.NewDisplays);
    }

    [Fact]
    public void S13400_type_offers_every_style_in_order_and_picking_one_stores_it()
    {
        var host = new FakeHost();
        var type = In<SettingsChoice>(host, "b", Bar("b") + "/type");

        Assert.Equal(
            [ViewBarType.Inline, ViewBarType.Select, ViewBarType.Dots, ViewBarType.Arrows, ViewBarType.Cycle],
            type.Options.Select(o => Enum.Parse<ViewBarType>(o.Key[(o.Key.LastIndexOf('/') + 1)..])));
        Assert.Equal(Enum.GetValues<ViewBarType>().Length, type.Options.Count);

        type.Options.Single(o => o.Key.EndsWith("/" + ViewBarType.Cycle, StringComparison.Ordinal)).Pick();

        Assert.Equal(ViewBarType.Cycle, ViewBarRules.For(host.State, "b").Type);
    }

    [Fact]
    public void S13401_labels_are_not_shown_while_the_bar_is_dots()
    {
        var host = new FakeHost();
        Assert.Contains(Card(host, "b").Lines, l => l.Key == Bar("b") + "/labels");

        In<SettingsChoice>(host, "b", Bar("b") + "/type").Options.Single(o => o.Key.EndsWith("/" + ViewBarType.Dots, StringComparison.Ordinal)).Pick();

        Assert.DoesNotContain(Card(host, "b").Lines, l => l.Key == Bar("b") + "/labels");
        Assert.Contains(Card(host, "a").Lines, l => l.Key == Bar("a") + "/labels");
    }

    [Fact]
    public void S3718_picking_the_option_that_holds_changes_nothing()
    {
        var host = new FakeHost();
        In<SettingsChoice>(host, "a", Bar("a") + "/position").Options.Single(o => o.Holds).Pick();

        Assert.Equal(0, host.Mutations);
    }

    [Fact]
    public void S3544_views_on_the_bar_switch_views_off_but_never_the_last_and_all_brings_every_view_back()
    {
        var host = new FakeHost();
        OnBar(host, "a", "work").Set(false);
        Assert.Equal(["home"], ViewBarRules.VisibleViews(host.State.Views, ViewBarRules.For(host.State, "a")).Select(v => v.Id));
        Assert.False(OnBar(host, "a", "all").On);

        // [S-908] The last view on the bar stays on.
        OnBar(host, "a", "home").Set(false);
        Assert.Equal(["home"], ViewBarRules.VisibleViews(host.State.Views, ViewBarRules.For(host.State, "a")).Select(v => v.Id));

        OnBar(host, "a", "all").Set(true);
        Assert.True(OnBar(host, "a", "all").On);
    }

    [Fact]
    public void S3545_new_displays_show_the_last_view_shown_or_a_view_stored_without_a_relayout()
    {
        var host = new FakeHost();
        var choice = Assert.IsType<SettingsChoice>(DisplayMenu.Root(host).Single(l => l.Key == DisplayMenu.Keys.NewDisplays));

        Assert.Equal(["newDisplays/last", "newDisplays/home", "newDisplays/work"], choice.Options.Select(o => o.Key));
        Assert.Equal(Str.Shell_Settings_General_NewDisplayLastView.Text(), choice.Value);

        choice.Options[2].Pick();
        Assert.Equal("work", host.State.DefaultViewForNewDisplays);
        Assert.Equal([false], host.Relayouts);
    }

    [Fact]
    public void S845_show_themia_here_is_each_displays_and_a_switched_off_one_can_come_back()
    {
        var host = new FakeHost();
        host.State.DisabledMonitors.Add("c");

        Assert.Equal([true, true, false], new[] { "a", "b", "c" }.Select(id => In<SettingsToggle>(host, id, DisplayMenu.Keys.On(id)).On));
        Assert.All(new[] { "a", "b", "c" }, id => Assert.False(In<SettingsToggle>(host, id, DisplayMenu.Keys.On(id)).Disabled));

        In<SettingsToggle>(host, "c", DisplayMenu.Keys.On("c")).Set(true);
        In<SettingsToggle>(host, "b", DisplayMenu.Keys.On("b")).Set(false);
        Assert.Equal(["c=True", "b=False"], host.Switched);
    }

    [Fact]
    public void S845_the_last_display_on_is_greyed_with_why()
    {
        var host = new FakeHost();
        host.State.DisabledMonitors.AddRange(["b", "c"]);

        var last = In<SettingsToggle>(host, "a", DisplayMenu.Keys.On("a"));
        Assert.Equal((true, Str.Shell_Display_ShowLast.Text()), (last.Disabled, last.Why));
        Assert.Null(In<SettingsToggle>(host, "b", DisplayMenu.Keys.On("b")).Why);
    }

    [Fact]
    public void S24803_a_displays_card_switches_all_of_the_desktops_icons_on_it_and_on_no_other()
    {
        var host = new FakeHost();
        Assert.True(In<SettingsToggle>(host, "b", DisplayMenu.Keys.Icons("b")).On);

        In<SettingsToggle>(host, "b", DisplayMenu.Keys.Icons("b")).Set(false);

        Assert.False(In<SettingsToggle>(host, "b", DisplayMenu.Keys.Icons("b")).On);
        Assert.True(In<SettingsToggle>(host, "a", DisplayMenu.Keys.Icons("a")).On);
        Assert.Equal(["b"], host.State.DisplaysWithoutIcons);
    }
}
