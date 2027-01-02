using Themia.App.Shell;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Desktop;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-2313] [S-2310] The edit bar's Views page as data: under "Your views" every view its own card (its mark, its name,
/// where it is shown and its widgets under it, Show on this display, Duplicate and Delete at its head's end, dragged into
/// order), opened its Name, Icon, Colour, Desktop icons and Layouts; then Add a view. No line acts on "the selected view". Every write goes
/// through the host.
/// </summary>
[Collection(GlobalLocaleCollection.Name)]
public sealed class ViewsMenuTests
{
    private const string Here = "display-here";

    private sealed class AnyConfig : WidgetConfig
    {
        public override WidgetConfig Clone() => new AnyConfig();
    }

    /// <summary>A host over three views of its own (Work shown here, Home on the other display), recording what was asked of it.</summary>
    private sealed class FakeHost : IViewsMenuHost
    {
        public FakeHost()
        {
            foreach (var (id, name) in new[] { ("home", "Home"), ("work", "Work"), ("evening", "Evening") })
            {
                var view = ViewState.Create(name);
                view.Id = id;
                State.Views.Add(view);
            }

            State.ActiveViewId = "home";
            State.MonitorViews[Here] = "work";
            State.MonitorViews["other"] = "home";
            State.Views[1].Icon = Glyphs.Mail;
            State.Views[1].Color = "#0099BC";
            State.Views[1].Add(new WidgetInstance { Id = "w", Config = new AnyConfig(), Rect = new FracRect(0.1, 0.1, 0.1, 0.1) });
        }

        public AppState State { get; } = new() { Views = [] };

        public string DisplayId => Here;

        public IReadOnlyList<MenuDisplay> Displays { get; } =
        [
            new(Here, "Screen here", "Screen here — 1920 × 1080", new DisplayInfo(Here, true, new DeviceRect(0, 0, 1920, 1080), new DeviceRect(0, 0, 1920, 1040), true)),
            new("other", "LG HDR WQHD", "LG HDR WQHD — 2560 × 1440", new DisplayInfo("other", true, new DeviceRect(1920, 0, 2560, 1440), new DeviceRect(1920, 0, 2560, 1400), false)),
        ];

        public int Mutations { get; private set; }

        public List<string> Log { get; } = [];

        public void Mutate(Action<AppState> change, bool relayout = true)
        {
            change(State);
            Mutations++;
        }

        public void Add() => Log.Add("add");

        public void Duplicate(string viewId) => Log.Add("duplicate " + viewId);

        public void Delete(string viewId) => Log.Add("delete " + viewId);

        public void Reorder(string viewId, string targetId) => Log.Add($"reorder {viewId} {targetId}");

        public void Show(string viewId) => Log.Add("show " + viewId);

        /// <summary>What the picker gives; null: cancelled.</summary>
        public string? Picked { get; set; }

        public HashSet<string> Gone { get; } = [];

        public void PickImage(Action<string> chosen)
        {
            if (Picked is { } path)
            {
                chosen(path);
            }
        }

        public bool ImageUnusable(string path) => Gone.Contains(path);
    }

    private static readonly string Work = ViewsMenu.Keys.View("work");

    private static SettingsSubmenu Card(FakeHost host, string id)
        => Assert.IsType<SettingsSubmenu>(ViewsMenu.Root(host).Single(l => l.Key == ViewsMenu.Keys.View(id)));

    private static T In<T>(FakeHost host, string id, string key)
        where T : SettingsLine
        => Assert.IsType<T>(Card(host, id).Lines.Single(l => l.Key == key));

    private static List<SettingsSubmenu> Cards(FakeHost host) => [.. ViewsMenu.Root(host).OfType<SettingsSubmenu>().Where(c => c.Card)];

    [Fact]
    public void S2313_the_page_is_your_views_each_a_card_then_add_a_view()
    {
        var lines = ViewsMenu.Root(new FakeHost());

        Assert.Equal(
            [ViewsMenu.Keys.Heading, ViewsMenu.Keys.View("home"), Work, ViewsMenu.Keys.View("evening"), "-", ViewsMenu.Keys.Add],
            lines.Select(l => l is SettingsSeparator ? "-" : l.Key));
        Assert.Equal(Str.SettingsPages_Views_Yours.Text(), Assert.IsType<SettingsHeading>(lines[0]).Text);
        Assert.All(Cards(new FakeHost()), c => Assert.Equal(SettingsRowKind.Expander, SettingsRows.KindOf(c)));
        Assert.All(Cards(new FakeHost()), c => Assert.True(c.Card));

        var page = SettingsPages.Views(new FakeHost());
        Assert.Equal([ViewsMenu.Keys.Heading], page.Sections.Select(s => s.Key));
    }

    [Fact]
    public void S2313_no_line_acts_on_the_selected_view_every_line_is_one_views()
    {
        var host = new FakeHost();
        var loose = ViewsMenu.Root(host).Where(l => l is not SettingsSubmenu { Card: true } and not SettingsHeading and not SettingsSeparator).ToList();

        // Only the truly global line stands outside a card.
        Assert.Equal([ViewsMenu.Keys.Add], loose.Select(l => l.Key));
        foreach (var card in Cards(host))
        {
            Assert.All(card.Lines.Where(l => l is not SettingsSeparator), l => Assert.StartsWith(card.Key + "/", l.Key, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void S2313_a_views_head_is_its_mark_its_name_where_it_is_shown_and_its_widgets()
    {
        var host = new FakeHost();
        var work = Card(host, "work");

        Assert.Equal(("Work", Glyphs.Mail, "#0099BC"), (work.Text, work.Glyph, work.GlyphColour));
        Assert.Equal(Str.SettingsPages_Views_ShownOn.Format(("displays", Str.BarMenus_Display_This.Text().ToLowerInvariant())) + " · " + Str.Shell_Views_WidgetCount.Plural(1), work.Caption);
        Assert.Equal(Str.SettingsPages_Views_ShownOn.Format(("displays", "LG HDR WQHD")) + " · " + Str.Shell_Views_WidgetCount.Plural(0), Card(host, "home").Caption);
        Assert.StartsWith(Str.SettingsPages_Views_NotShown.Text(), Card(host, "evening").Caption, StringComparison.Ordinal);

        // A display Themia is off on shows nothing.
        host.State.DisabledMonitors.Add("other");
        Assert.StartsWith(Str.SettingsPages_Views_NotShown.Text(), Card(host, "home").Caption, StringComparison.Ordinal);
    }

    [Fact]
    public void S2313_opened_a_view_holds_name_icon_colour_and_its_desktop_icons_and_its_picture()
    {
        var host = new FakeHost();
        string[] own = [ViewsMenu.Keys.Name("work"), ViewsMenu.Keys.Icon("work"), ViewsMenu.Keys.Colour("work"),
            ViewsMenu.Keys.IconSize("work"), ViewsMenu.Keys.IconLayout("work"), ViewsMenu.Keys.IconGrid("work"), ViewsMenu.Keys.Image("work")];

        // [S-20899] No layouts: a view has one arrangement and nothing here names a screen size.
        Assert.Equal(own, Card(host, "work").Lines.Select(l => l.Key));

        // [S-20335] No lone icon in the column its neighbours leave empty: the head shows the chosen one.
        Assert.Null(In<SettingsIcon>(host, "work", ViewsMenu.Keys.Icon("work")).Glyph);
    }

    [Fact]
    public void S1707_name_holds_the_name_and_stores_it_trimmed()
    {
        var host = new FakeHost();
        var rename = In<SettingsAsk>(host, "work", ViewsMenu.Keys.Name("work"));

        Assert.Equal("Work", rename.Initial);
        rename.Done("  Office  ");

        Assert.Equal("Office", host.State.FindView("work")!.Name);
        Assert.Equal(1, host.Mutations);
    }

    [Fact]
    public void S903_the_icon_line_offers_the_initials_as_its_default_and_stores_a_glyph_or_none()
    {
        var host = new FakeHost();
        var icon = In<SettingsIcon>(host, "work", ViewsMenu.Keys.Icon("work"));

        Assert.Equal(Glyphs.Mail, icon.Current);
        Assert.Equal("WO", icon.DefaultText);

        icon.Set(Glyphs.Home);
        Assert.Equal(Glyphs.Home, host.State.FindView("work")!.Icon);

        In<SettingsIcon>(host, "work", ViewsMenu.Keys.Icon("work")).Set(null);
        Assert.Null(host.State.FindView("work")!.Icon);
        Assert.Equal(Glyphs.View, Card(host, "work").Glyph);
    }

    [Fact]
    public void S3810_the_colour_line_stores_rrggbb_and_its_default_clears_it()
    {
        var host = new FakeHost();
        var colour = In<SettingsColour>(host, "work", ViewsMenu.Keys.Colour("work"));

        Assert.Equal("#0099BC", colour.Current);
        colour.Set("#e74856");
        Assert.Equal("#E74856", host.State.FindView("work")!.Color);

        // [S-3812] The page follows: the view's card and its icon wear the new colour.
        Assert.Equal("#E74856", Card(host, "work").GlyphColour);
        Assert.Equal("#E74856", In<SettingsIcon>(host, "work", ViewsMenu.Keys.Icon("work")).GlyphColour);

        In<SettingsColour>(host, "work", ViewsMenu.Keys.Colour("work")).Set(string.Empty);
        Assert.Null(host.State.FindView("work")!.Color);
    }

    [Fact]
    public void S20334_show_on_this_display_is_the_heads_first_tool_greyed_where_it_is_shown()
    {
        var host = new FakeHost();

        var work = Card(host, "work").Tools[0];
        Assert.Equal((ViewsMenu.Keys.Show("work"), true, Str.SettingsPages_Views_ShownHereNow.Text()), (work.Key, work.Disabled, work.Name));
        var home = Card(host, "home").Tools[0];
        Assert.Equal((false, Str.SettingsPages_Views_ShowHere.Text()), (home.Disabled, home.Name));
        home.Run!();

        Assert.Equal(["show home"], host.Log);
        Assert.Equal(0, host.Mutations);
    }

    [Fact]
    public void S2313_duplicate_and_delete_are_the_heads_icon_buttons_delete_asked_first()
    {
        var host = new FakeHost();
        var tools = Card(host, "work").Tools;

        Assert.Equal([Glyphs.Display, Glyphs.Duplicate, Glyphs.Delete], tools.Select(t => t.Glyph));
        Assert.Equal([SettingsToolKey.None, SettingsToolKey.None, SettingsToolKey.Delete], tools.Select(t => t.Shortcut));

        tools[1].Run!();
        Assert.Equal(["duplicate work"], host.Log);

        // [S-2351] Delete asks in place in the view's card: the tool carries its question and runs nothing of its own.
        Assert.Null(tools[2].Run);
        var asked = Assert.IsType<SettingsConfirm>(tools[2].Confirm);
        Assert.True(asked.Danger);
        Assert.Contains("Work", asked.Question, StringComparison.Ordinal);
        Assert.Equal(["duplicate work"], host.Log);

        asked.Done();
        Assert.Equal(["duplicate work", "delete work"], host.Log);
    }

    [Fact]
    public void S12_the_last_view_cannot_be_deleted()
    {
        var host = new FakeHost();
        host.State.Views.RemoveAll(v => v.Id != "work");

        Assert.True(Card(host, "work").Tools[2].Disabled);
    }

    [Fact]
    public void S24390_add_a_view_is_one_button_that_asks_the_host()
    {
        var host = new FakeHost();
        var add = Assert.IsType<SettingsCommand>(ViewsMenu.Root(host).Single(l => l.Key == ViewsMenu.Keys.Add));

        Assert.Equal((Str.SettingsPages_Views_Add.Text(), null, null), (add.Text, add.Value, add.Caption));
        add.Run();

        Assert.Equal(["add"], host.Log);
    }

    [Fact]
    public void S3732_every_views_card_is_one_ordered_list_and_a_drop_moves_by_id()
    {
        // Regression: each line carried a move of its own, so the engine saw three lists of one and
        // a dragged view had nowhere to go.
        var host = new FakeHost();
        var cards = Cards(host);

        Assert.All(cards, l => Assert.NotNull(l.Order));
        Assert.Equal([0, 1, 2], cards.Select(l => l.Order!.Index));
        Assert.All(cards, l => Assert.Equal(3, l.Order!.Count));
        Assert.Single(cards.Select(l => l.Order!.Move).Distinct());

        cards[0].Order!.Move(0, 2);
        cards[0].Order!.Move(1, 1);
        Assert.Equal(["reorder home evening"], host.Log);
    }

    [Fact]
    public void S3802_a_move_past_either_end_moves_nothing()
    {
        var host = new FakeHost();
        var order = Cards(host)[0].Order!;

        order.Move(0, -1);
        order.Move(2, 3);
        Assert.Empty(host.Log);
    }

    [Fact]
    public void S2313_keys_hold_the_ids_so_a_rename_or_a_language_switch_keeps_the_shape()
    {
        var host = new FakeHost();
        string[] Keys() => [.. ViewsMenu.Root(host).Select(l => l.Key), .. Cards(host).SelectMany(c => c.Lines.Select(l => l.Key))];
        var before = Keys();

        host.State.FindView("work")!.Name = "Office";
        try
        {
            Strings.SetLocale(Locale.De);
            Assert.Equal(before, Keys());
        }
        finally
        {
            Strings.SetLocale(Locale.En);
        }
    }

    [Fact]
    public void S1706_the_view_a_display_shows_is_its_assignment_else_the_active_one()
    {
        var host = new FakeHost();
        Assert.Equal("work", ViewsMenu.ShownOn(host.State, Here));

        host.State.MonitorViews.Remove(Here);
        Assert.Equal("home", ViewsMenu.ShownOn(host.State, Here));
    }

    [Fact]
    public void S24430_a_views_card_sets_the_size_and_the_layout_of_its_own_desktop_icons()
    {
        // Owner, 2026-12-26: "the desktop icon style/size/etc should be scoped per view and not global".
        var host = new FakeHost();
        In<SettingsChoice>(host, "work", ViewsMenu.Keys.IconSize("work")).Options.Single(o => o.Key.EndsWith("/large", StringComparison.Ordinal)).Pick();
        In<SettingsChoice>(host, "work", ViewsMenu.Keys.IconLayout("work")).Options.Single(o => o.Key.EndsWith("/icononly", StringComparison.Ordinal)).Pick();

        Assert.Equal(new DesktopLook(DesktopIconSize.Large, DesktopIconLayout.IconOnly), host.State.FindView("work")!.IconLook);
        Assert.Equal(DesktopLook.Default, host.State.FindView("home")!.IconLook);
        Assert.Equal(2, host.Mutations);
        Assert.EndsWith("/large", In<SettingsChoice>(host, "work", ViewsMenu.Keys.IconSize("work")).Options.Single(o => o.Holds).Key, StringComparison.Ordinal);

        // A copy of the view looks as the view does.
        Assert.Equal(host.State.FindView("work")!.IconLook, ViewOps.Duplicate(host.State, "work")!.IconLook);
    }

    [Fact]
    public void S25100_a_views_card_switches_its_icon_grid_and_has_the_space_only_while_it_is_on()
    {
        var host = new FakeHost();
        bool Space() => Card(host, "work").Lines.Any(l => l.Key == ViewsMenu.Keys.IconSpacing("work"));
        Assert.False(In<SettingsToggle>(host, "work", ViewsMenu.Keys.IconGrid("work")).On);
        Assert.False(Space());

        In<SettingsToggle>(host, "work", ViewsMenu.Keys.IconGrid("work")).Set(true);
        Assert.True(Space());
        In<SettingsChoice>(host, "work", ViewsMenu.Keys.IconSpacing("work")).Options.Single(o => o.Key.EndsWith("/wide", StringComparison.Ordinal)).Pick();
        Assert.Equal(new IconGrid(true, IconSpacing.Wide), host.State.FindView("work")!.IconGrid);
        Assert.Equal(default, host.State.FindView("home")!.IconGrid);
        Assert.Equal(2, host.Mutations);
        Assert.Equal(host.State.FindView("work")!.IconGrid, ViewOps.Duplicate(host.State, "work")!.IconGrid);

        In<SettingsToggle>(host, "work", ViewsMenu.Keys.IconGrid("work")).Set(false);
        Assert.False(Space());
    }

    [Fact]
    public void S24433_a_views_card_chooses_and_removes_the_picture_the_view_stands_on()
    {
        // Owner, 2026-12-26: "for every view you should be able to optionally set a background image".
        var host = new FakeHost();
        var key = ViewsMenu.Keys.Image("work");
        SettingsItem Line() => In<SettingsItem>(host, "work", key);
        void Press(string command) => Line().Tools.Single(t => t.Key == key + command).Run!();

        Assert.Equal((null, null, 1), (Line().Value, Line().PictureFile, Line().Tools.Count));
        Press("/choose"); // cancelled
        Assert.Equal(0, host.Mutations);

        host.Picked = @"C:\Pictures\Sea.jpg";
        Press("/choose");
        Assert.Equal(host.Picked, host.State.FindView("work")!.BackgroundImage);
        Assert.Null(host.State.FindView("home")!.BackgroundImage);
        Assert.Equal(("Sea.jpg", host.Picked, null), (Line().Value, Line().PictureFile, Line().Caption));

        // A copy of the view stands on it too.
        Assert.Equal(host.Picked, ViewOps.Duplicate(host.State, "work")!.BackgroundImage);

        Press("/remove");
        Assert.Null(host.State.FindView("work")!.BackgroundImage);
    }

    [Fact]
    public void S24434_a_picture_that_cannot_be_shown_is_kept_and_said_in_its_row()
    {
        var host = new FakeHost();
        var view = host.State.FindView("work")!;
        view.BackgroundImage = @"D:\Gone.jpg";
        _ = host.Gone.Add(view.BackgroundImage);

        var line = In<SettingsItem>(host, "work", ViewsMenu.Keys.Image("work"));
        Assert.Equal((Str.Shell_Fill_ImageUnusable.Text(), "Gone.jpg", null), (line.Caption, line.Value, line.PictureFile));
        Assert.Equal(2, line.Tools.Count);

        // [S-2310] The view's card still opens in place.
        Assert.Equal(SettingsRowKind.Expander, SettingsRows.KindOf(ViewsMenu.Root(host).OfType<SettingsSubmenu>().First()));
    }

    [Fact]
    public void S24433_a_views_picture_keeps_the_widgets_own_rule_for_a_path()
    {
        var host = new FakeHost();
        var view = host.State.FindView("work")!;
        Assert.True(ViewOps.SetBackgroundImage(host.State, "work", @" C:\Pictures\Sea.jpg "));
        Assert.Equal(@"C:\Pictures\Sea.jpg", view.BackgroundImage);
        Assert.False(ViewOps.SetBackgroundImage(host.State, "work", @"C:\Windows\notepad.exe"));
        Assert.False(ViewOps.SetBackgroundImage(host.State, "work", "Sea.jpg"));
        Assert.Equal(@"C:\Pictures\Sea.jpg", view.BackgroundImage);

        // A file edited by hand: repaired loudly, a good path kept whether the file is there or not.
        Assert.Empty(Themia.Core.Desktop.DesktopViews.Repair(view));
        view.BackgroundImage = "file:///Sea.jpg";
        Assert.Single(Themia.Core.Desktop.DesktopViews.Repair(view));
        Assert.Null(view.BackgroundImage);
    }
}
