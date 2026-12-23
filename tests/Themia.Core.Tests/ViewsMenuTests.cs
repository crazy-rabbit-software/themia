using Themia.App.Shell;
using Themia.Core.Geometry;
using Themia.Core.Localization;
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

        public IReadOnlyList<DesktopItem> DesktopItems { get; set; } = [];

        public void SetDesktopIcons(string viewId, ViewDesktopIcons value) => Log.Add($"icons {viewId} {value}");

        public void ShowDesktopItem(string viewId, string key, bool shown) => Log.Add($"{(shown ? "show" : "hide")} {key} on {viewId}");

        /// <summary>[S-19611] The grid each display shows its view's layout of; a display missing here has none known.</summary>
        public Dictionary<string, GridSpace> Grids { get; } = [];

        public GridSpace? Grid(string displayId) => Grids.TryGetValue(displayId, out var grid) ? grid : null;

        public void DeleteLayout(string viewId, GridSpace grid) => Log.Add($"delete layout {viewId} {grid.Cols}x{grid.Rows}");

        public void RemakeLayout(string viewId, GridSpace grid, GridSpace from) => Log.Add($"remake {viewId} {grid.Cols}x{grid.Rows} from {from.Cols}x{from.Rows}");
    }

    private static readonly string Work = ViewsMenu.Keys.View("work");

    private static SettingsSubmenu Card(FakeHost host, string id)
        => Assert.IsType<SettingsSubmenu>(ViewsMenu.Root(host).Single(l => l.Key == ViewsMenu.Keys.View(id)));

    private static T In<T>(FakeHost host, string id, string key)
        where T : SettingsLine
        => Assert.IsType<T>(Card(host, id).Lines.Single(l => l.Key == key));

    private static List<SettingsSubmenu> Cards(FakeHost host) => [.. ViewsMenu.Root(host).OfType<SettingsSubmenu>()];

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
        var loose = ViewsMenu.Root(host).Where(l => l is not SettingsSubmenu and not SettingsHeading and not SettingsSeparator).ToList();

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
    public void S2313_opened_a_view_holds_name_icon_colour_desktop_icons_and_its_layouts()
    {
        var host = new FakeHost();
        string[] own = [ViewsMenu.Keys.Name("work"), ViewsMenu.Keys.Icon("work"), ViewsMenu.Keys.Colour("work"), ViewsMenu.Keys.DesktopIcons("work")];

        // [S-20336] Work is still a design: it has no layout, so no section for them.
        Assert.Equal(own, Card(host, "work").Lines.Select(l => l.Key));

        Layouts(host, wide: false);
        Assert.Equal([.. own, ViewsMenu.Keys.Layouts("work")], Card(host, "work").Lines.Select(l => l.Key));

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
    public void S1065_add_a_view_asks_the_host()
    {
        var host = new FakeHost();

        Assert.IsType<SettingsCommand>(ViewsMenu.Root(host).Single(l => l.Key == ViewsMenu.Keys.Add)).Run();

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
    public void S5529_a_views_card_chooses_its_desktop_icons_all_chosen_or_none()
    {
        var host = new FakeHost();
        var choice = In<SettingsChoice>(host, "work", ViewsMenu.Keys.DesktopIcons("work"));

        Assert.Equal(Str.Desktop_ViewIcons_Label.Text(), choice.Text);
        Assert.Equal([Str.Desktop_ViewIcons_All.Text(), Str.Desktop_ViewIcons_Chosen.Text(), Str.Desktop_ViewIcons_None.Text()], choice.Options.Select(o => o.Text));
        Assert.Equal(Str.Desktop_ViewIcons_All.Text(), choice.Value);

        choice.Options[2].Pick();
        Assert.Equal(["icons work None"], host.Log);

        // While All (or None) there is no list.
        Assert.DoesNotContain(Card(host, "work").Lines, l => l.Key == ViewsMenu.Keys.ChosenIcons("work"));
    }

    [Fact]
    public void S5529_a_chosen_view_lists_the_desktops_items_to_tick_a_step_in_under_the_choice()
    {
        const string Desk = @"C:\Users\a\Desktop\";
        var host = new FakeHost
        {
            DesktopItems =
            [
                new(Desk + "z.txt", "z.txt", DesktopItemKind.File),
                new(Desk + "Projects", "Projects", DesktopItemKind.Folder),
                new("::{20D04FE0-3AEA-1069-A2D8-08002B30309D}", "This PC", DesktopItemKind.ShellItem),
            ],
        };
        var work = host.State.FindView("work")!;
        work.DesktopIcons = ViewDesktopIcons.Chosen;
        work.Add(new WidgetInstance { Id = "z", Config = new DeskIconFake { Item = Desk + "z.txt" }, Rect = new FracRect(0, 0, 0.1, 0.1) });

        var list = In<SettingsTicks>(host, "work", ViewsMenu.Keys.ChosenIcons("work"));

        Assert.True(list.Inset);
        Assert.Equal(Str.Desktop_ViewIcons_Count.Format(("shown", "1"), ("all", "3")), list.Value);
        var ticks = list.Lines;
        Assert.Equal(["This PC", "Projects", "z.txt"], ticks.Select(t => t.Text));
        Assert.Equal([false, false, true], ticks.Select(t => t.On));
        Assert.Equal(ViewsMenu.Keys.ChosenIcon("work", Desk + "Projects"), ticks[1].Key);

        ticks[1].Set(true);
        ticks[2].Set(false);
        Assert.Equal([$"show {Desk}Projects on work", $"hide {Desk}z.txt on work"], host.Log);

        // Nothing on the desktop: one note says so.
        host.DesktopItems = [];
        Assert.True(In<SettingsNote>(host, "work", ViewsMenu.Keys.ChosenIcons("work")).Inset);
    }

    // ---- [S-19611] a view's layouts ------------------------------------------------------------------

    private static readonly GridSpace Full = new(192, 108);

    private static readonly GridSpace Wide = new(256, 144);

    private static readonly GridSpace Laptop = new(136, 76);

    /// <summary>Work bound to 1920 × 1080 (its widget w there), and with <paramref name="wide"/> a second layout of 2560 × 1440 saved after it.</summary>
    private static ViewState Layouts(FakeHost host, bool wide)
    {
        var work = host.State.FindView("work")!;
        work.FirstLayout.Bind(Full);
        if (wide)
        {
            var big = new Arrangement(work);
            big.Bind(Wide);
            big.Place(new WidgetInstance(work.Find("w")!) { Rect = new FracRect(0.5, 0.5, 0.1, 0.1) });
            work.AddLayout(big);
        }

        Assert.Empty(work.CheckInvariants());
        return work;
    }

    private static IReadOnlyList<SettingsLine> LayoutLines(FakeHost host) => In<SettingsSubmenu>(host, "work", ViewsMenu.Keys.Layouts("work")).Lines;

    [Fact]
    public void S19611_a_layouts_name_is_its_size_in_dips_and_a_design_has_none()
    {
        Assert.Equal(
            Str.SettingsPages_Layouts_Size.Format(("width", LocaleFormat.Integer(2560)), ("height", LocaleFormat.Integer(1440))),
            LayoutNames.Of(Wide));
        Assert.Equal("2,560 × 1,440", LayoutNames.Of(Wide));
        Assert.Equal("1,360 × 760", LayoutNames.Of(Laptop));

        var view = ViewState.Create("Fresh");
        Assert.Null(LayoutNames.Of(view.FirstLayout));
        view.FirstLayout.Bind(Full);
        Assert.Equal("1,920 × 1,080", LayoutNames.Of(view.FirstLayout));
    }

    [Fact]
    public void S19611_the_bar_says_the_layout_a_display_shows_or_the_one_its_preview_is_made_from()
    {
        var host = new FakeHost();
        var work = Layouts(host, wide: true);

        var own = LayoutNames.Status(work, Wide)!;
        Assert.Equal(("2,560 × 1,440", Str.SettingsPages_Layouts_OwnTip.Text(), false), (own.Text, own.Tip, own.Preview));

        // A laptop's size: the preview is made from the nearest saved layout, 1920 × 1080 (the same shape, the closest size).
        var preview = LayoutNames.Status(work, Laptop)!;
        Assert.True(preview.Preview);
        Assert.Equal(Str.SettingsPages_Layouts_PreviewFrom.Format(("size", "1,920 × 1,080")), preview.Text);
        Assert.Equal(Str.SettingsPages_Layouts_PreviewTip.Format(("size", "1,920 × 1,080")), preview.Tip);
        Assert.Equal("Preview from 1,920 × 1,080", preview.Text);

        // A design names nothing until its first display binds it.
        Assert.Null(LayoutNames.Status(host.State.FindView("home")!, Wide));
    }

    [Fact]
    public void S20336_layouts_is_a_section_of_the_card_with_its_one_layout_or_how_many_at_its_end()
    {
        var host = new FakeHost();
        Layouts(host, wide: false);
        var one = In<SettingsSubmenu>(host, "work", ViewsMenu.Keys.Layouts("work"));
        Assert.Equal((Str.SettingsPages_Layouts_Heading.Text(), "1,920 × 1,080", SettingsRowKind.Expander), (one.Text, one.Value, SettingsRows.KindOf(one)));

        host = new FakeHost();
        Layouts(host, wide: true);
        Assert.Equal("2", In<SettingsSubmenu>(host, "work", ViewsMenu.Keys.Layouts("work")).Value);
    }

    [Fact]
    public void S19611_one_layout_is_a_row_naming_the_displays_showing_it_with_no_delete_and_no_remake()
    {
        var host = new FakeHost();
        Layouts(host, wide: false);
        host.Grids[Here] = Full;

        var row = Assert.IsType<SettingsItem>(Assert.Single(LayoutLines(host)));
        Assert.Equal((ViewsMenu.Keys.Layout("work", Full), "1,920 × 1,080"), (row.Key, row.Text));
        Assert.Equal(Str.SettingsPages_Views_ShownOn.Format(("displays", "Screen here at 1,920\u00a0×\u00a01,080")), row.Caption);
        Assert.Empty(row.Tools);

        // No connected display of its size: it says so.
        host.Grids[Here] = Wide;
        Assert.Equal(Str.SettingsPages_Layouts_NoDisplay.Text(), Assert.IsType<SettingsItem>(LayoutLines(host)[0]).Caption);
    }

    [Fact]
    public void S19611_two_layouts_each_a_row_with_delete_asked_first_and_remake_from_the_other()
    {
        var host = new FakeHost();
        Layouts(host, wide: true);
        host.Grids[Here] = Full;
        host.Grids["other"] = Wide;
        host.State.MonitorViews["other"] = "work";

        var lines = LayoutLines(host);

        // In the view's order (the order they were saved in): each its row, then its Remake from.
        Assert.Equal(
            [ViewsMenu.Keys.Layout("work", Full), ViewsMenu.Keys.Remake("work", Full, Wide), ViewsMenu.Keys.Layout("work", Wide), ViewsMenu.Keys.Remake("work", Wide, Full)],
            lines.Select(l => l.Key));
        var full = Assert.IsType<SettingsItem>(lines[0]);
        var wide = Assert.IsType<SettingsItem>(lines[2]);
        Assert.Equal(Str.SettingsPages_Views_ShownOn.Format(("displays", "LG HDR WQHD at 2,560\u00a0×\u00a01,440")), wide.Caption);

        // Delete, asked first in place in the card ([S-2351]): only the answer deletes.
        var delete = Assert.Single(full.Tools);
        Assert.Equal((Glyphs.Delete, Str.SettingsPages_Layouts_Delete.Text(), SettingsToolKey.Delete), (delete.Glyph, delete.Name, delete.Shortcut));
        Assert.Null(delete.Run);
        Assert.Equal(Str.SettingsPages_Layouts_DeleteQuestion.Format(("size", "1,920 × 1,080")), delete.Confirm!.Question);
        Assert.True(delete.Confirm.Danger);
        delete.Confirm.Done();

        // [S-20336] Remake from: a command for each of the other saved layouts, a step in under the one it remakes.
        var remake = Assert.IsType<SettingsCommand>(lines[3]);
        Assert.Equal((Str.SettingsPages_Layouts_RemakeFrom.Format(("size", "1,920 × 1,080")), true), (remake.Text, remake.Inset));
        remake.Run();

        Assert.Equal(["delete layout work 192x108", "remake work 256x144 from 192x108"], host.Log);
        Assert.Equal(0, host.Mutations);
    }

    [Fact]
    public void S19611_a_display_showing_a_preview_is_a_row_without_commands_after_the_layouts()
    {
        var host = new FakeHost();
        Layouts(host, wide: true);
        host.Grids[Here] = Laptop;

        var lines = LayoutLines(host);

        var preview = Assert.IsType<SettingsItem>(lines[^1]);
        Assert.Equal(ViewsMenu.Keys.Preview("work", Laptop), preview.Key);
        Assert.Equal("1,360 × 760 · Preview from 1,920 × 1,080", preview.Text);
        Assert.Equal(Str.SettingsPages_Views_ShownOn.Format(("displays", "Screen here at 1,920\u00a0×\u00a01,080")), preview.Caption);
        Assert.Empty(preview.Tools);

        // Both layouts say no connected display has their size; a display Themia is off on, or of no known size, lists nothing.
        Assert.All(lines.OfType<SettingsItem>().Where(l => l != preview), l => Assert.Equal(Str.SettingsPages_Layouts_NoDisplay.Text(), l.Caption));
        host.State.DisabledMonitors.Add(Here);
        Assert.DoesNotContain(LayoutLines(host), l => l.Key == ViewsMenu.Keys.Preview("work", Laptop));
        host.State.DisabledMonitors.Clear();
        host.Grids.Remove(Here);
        Assert.DoesNotContain(LayoutLines(host), l => l.Key == ViewsMenu.Keys.Preview("work", Laptop));
    }
}
