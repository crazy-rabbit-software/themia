using Themia.App.Shell;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;
using Xunit;
using B = Themia.Sdk.Kit.ShellMetrics.Bar;
using F = Themia.Sdk.Kit.ShellMetrics.Flyout;

namespace Themia.Core.Tests;

/// <summary>[S-2320]..[S-2326] The edit bar's parts and widths, and where a page's flyout and its beak stand.</summary>
[Collection(GlobalLocaleCollection.Name)]
public sealed class EditBarLayoutTests
{
    private static readonly WidgetId Clock = new("clock");

    private static readonly double[] Pages = [52, 60, 48, 40, 76];

    private static EditBarPlan Lay(double? selection = null, bool errors = false, double widest = double.PositiveInfinity)
        => EditBarLayout.Lay(Pages, selection, errors, 80, 60, 20, widest);

    [Fact]
    public void S23460_add_widget_then_add_icon_stand_before_done_no_gallery_entry()
    {
        // Owner, 2026-11-23: "not on home should be a tab in the widget gallery now. it should be removed from the topbar root.
        // the normal Add widget page should also be removed. the widget gallery will be the new add widget page"; 2026-12-25: "there should be a
        // new add entry in the menu topbar ... create a separate top menu entry for those, same gallery style though". The five
        // pages, then Add widget and Add icon (each opens its gallery), then Done: no gallery button, at every width.
        Assert.Equal(["Page", "Divider", "Selection", "Errors", "Add", "AddIcon", "Done"], Enum.GetNames<BarPartKind>());

        foreach (var plan in new[] { Lay(), Lay(selection: 100, errors: true), Lay(selection: 100, widest: Lay(selection: 100).Width - 1) })
        {
            var add = plan.Of(BarPartKind.Add)!.Value;
            var icon = plan.Of(BarPartKind.AddIcon)!.Value;
            Assert.Equal(add.Right + B.EntryGap, icon.X);
            Assert.Equal(icon.Right + B.Pad, plan.Of(BarPartKind.Done)!.Value.X);
            Assert.Equal(Pages.Length, plan.Parts.Count(p => p.Kind == BarPartKind.Page));
            Assert.True(plan.Parts.Where(p => p.Kind == BarPartKind.Page).Max(p => p.Right) < plan.SelectionX);
        }
    }

    [Fact]
    public void S2320_the_parts_stand_in_karpos_order_with_karpos_gaps()
    {
        var plan = Lay(selection: 40, errors: true);
        var parts = plan.Parts;

        Assert.Equal(B.Pad, parts[0].X);
        Assert.Equal(B.Lead + B.Icon + B.IconGap + 52 + B.Lead, parts[0].Width);
        Assert.Equal(parts[0].Right + B.EntryGap, parts[1].X);

        var divider = plan.Of(BarPartKind.Divider)!.Value;
        Assert.Equal(plan.Of(BarPartKind.Page, 4)!.Value.Right + B.DividerRoom, divider.X);
        Assert.Equal(divider.Right + B.DividerRoom, plan.SelectionX);
        Assert.Equal(plan.SelectionX, plan.Of(BarPartKind.Selection)!.Value.X);

        // [S-11959] retired: no toggle at the bar's root. After the gutter the errors' room, then [S-16728] Add widget (the
        // gallery's button), [S-23460] Add icon, then Done.
        Assert.DoesNotContain("Toggle", Enum.GetNames<BarPartKind>());
        var errors = plan.Of(BarPartKind.Errors)!.Value;
        Assert.Equal((plan.SelectionX + B.Selection + B.Gutter, B.IconOnly), (errors.X, errors.Width));
        var add = plan.Of(BarPartKind.Add)!.Value;
        Assert.Equal(errors.Right + B.EntryGap, add.X);
        var done = plan.Of(BarPartKind.Done)!.Value;
        Assert.Equal(add.Right + B.EntryGap, plan.Of(BarPartKind.AddIcon)!.Value.X);
        Assert.Equal(plan.Of(BarPartKind.AddIcon)!.Value.Right + B.Pad, done.X);
        Assert.Equal(B.DoneLeast, done.Width);
        Assert.Equal(done.Right + B.Pad, plan.Width);
        Assert.Equal(48, B.Height);
    }

    [Fact]
    public void S2320_one_width_whatever_is_selected_and_whether_there_are_errors()
    {
        var bare = Lay();

        Assert.Equal(bare.Width, Lay(selection: 300, errors: true).Width);
        Assert.Equal(bare.Of(BarPartKind.Add), Lay(selection: 40, errors: true).Of(BarPartKind.Add));
        Assert.Null(bare.Of(BarPartKind.Divider));
        Assert.Null(bare.Of(BarPartKind.Selection));
        Assert.Null(bare.Of(BarPartKind.Errors));

    }

    [Fact]
    public void S2322_a_narrow_display_takes_the_pages_words_first_then_the_selections_room()
    {
        var full = Lay(selection: 100);
        var compact = Lay(selection: 100, widest: full.Width - 1);

        Assert.True(compact.Compact);
        Assert.All(compact.Parts.Where(p => p.Kind == BarPartKind.Page), p => Assert.Equal((B.IconOnly, true), (p.Width, p.IconOnly)));
        Assert.Equal(B.Selection, compact.SelectionRoom);

        var narrower = Lay(selection: 100, widest: compact.Width - 50);
        Assert.Equal(B.Selection - 50, narrower.SelectionRoom);
        Assert.Equal(compact.Width - 50, narrower.Width);
        Assert.False(narrower.Of(BarPartKind.Add)!.Value.IconOnly);
    }

    [Fact]
    public void S23460_the_two_adds_show_their_icons_alone_where_the_bar_would_stand_over_the_displays_sides()
    {
        // The words of the English bar on a display 640 wide: with both adds' words it was 648 of the 624 it has.
        var least = Lay(selection: 100, widest: 1);
        var widest = least.Width + 30;
        var plan = Lay(selection: 100, widest: widest);

        Assert.All(new[] { BarPartKind.Add, BarPartKind.AddIcon }, kind => Assert.Equal((B.IconOnly, true), (plan.Of(kind)!.Value.Width, plan.Of(kind)!.Value.IconOnly)));
        Assert.Equal(widest, plan.Width);
        Assert.Equal(B.IconOnly + 30, plan.SelectionRoom);
        Assert.False(plan.Of(BarPartKind.Done)!.Value.IconOnly);
    }

    [Fact]
    public void S2324_the_selections_entry_is_cut_short_then_its_icon_alone()
    {
        Assert.Equal((EditBarLayout.EntryWidth(100), false), EditBarLayout.Fit(100, 256));
        Assert.Equal((200, false), EditBarLayout.Fit(300, 200));
        Assert.Equal((EditBarLayout.CutLeast, false), EditBarLayout.Fit(300, EditBarLayout.CutLeast));
        Assert.Equal((B.IconOnly, true), EditBarLayout.Fit(300, EditBarLayout.CutLeast - 1));

        // A short name fits a short room whole.
        Assert.Equal((EditBarLayout.EntryWidth(10), false), EditBarLayout.Fit(10, EditBarLayout.EntryWidth(10)));
    }

    [Fact]
    public void S2325_a_flyout_is_centred_on_its_entry_twelve_under_the_bar_its_beak_at_the_entry()
    {
        var area = new DipRect(0, 0, 1920, 1040);
        var bar = new DipRect(400, 8, 1000, 48);
        var entry = new DipRect(800, 16, 80, 32);

        var spot = FlyoutPlacement.Place(entry, bar, area, 300);

        Assert.Equal(F.Width, spot.Width);
        Assert.Equal(840 - (F.Width / 2), spot.X);
        Assert.Equal(8 + 48 + F.Gap, spot.Y);
        Assert.Equal(300, spot.Height);
        Assert.Equal(F.Width / 2, spot.Tip);
    }

    [Fact]
    public void S2325_a_tall_page_stops_at_seventy_percent_of_the_work_area_and_scrolls()
    {
        var area = new DipRect(0, 0, 1920, 1000);
        var spot = FlyoutPlacement.Place(new DipRect(800, 16, 80, 32), new DipRect(400, 8, 1000, 48), area, 5000);

        Assert.Equal(700, spot.Height);
    }

    [Fact]
    public void S2350_hung_again_after_a_card_closes_the_flyout_is_as_tall_as_its_page_again()
    {
        // The Views page (420 tall), Work's card opened (640), closed again (420): each hanging is the page's height,
        // never the tallest it has been; past 70 % of the work area it stops there and scrolls, and shrinks back from it.
        var area = new DipRect(0, 0, 1920, 1000);
        var (entry, bar) = (new DipRect(800, 16, 80, 32), new DipRect(400, 8, 1000, 48));

        var heights = new[] { 420.0, 640, 420, 900, 420 }.Select(page => FlyoutPlacement.Place(entry, bar, area, page).Height).ToList();

        Assert.Equal([420.0, 640, 420, 700, 420], heights);
    }

    [Fact]
    public void S2326_pushed_in_at_a_screen_edge_the_beak_stays_over_its_entry()
    {
        var area = new DipRect(0, 0, 900, 1000);
        var entry = new DipRect(20, 16, 40, 32);

        var spot = FlyoutPlacement.Place(entry, new DipRect(10, 8, 880, 48), area, 200);

        Assert.Equal(F.EdgeMargin, spot.X);
        Assert.Equal(40 - F.EdgeMargin, spot.Tip);

        // At the very edge the tip stays on the top's straight: the corner and half the beak in.
        var corner = FlyoutPlacement.Place(new DipRect(0, 16, 10, 32), new DipRect(0, 8, 880, 48), area, 200);
        Assert.Equal(Themia.Sdk.Kit.ShellMetrics.OverlayRadius + (F.BeakWidth / 2), corner.Tip);
        var right = FlyoutPlacement.Place(new DipRect(850, 16, 40, 32), new DipRect(10, 8, 880, 48), area, 200);
        Assert.Equal(900 - F.EdgeMargin - F.Width, right.X);
        Assert.Equal(870 - right.X, right.Tip);
    }

    [Fact]
    public void S2341_the_selections_entry_names_the_kind_the_count_of_one_kind_or_the_widgets()
    {
        static string Name(WidgetId kind) => kind == Clock ? "Clock" : "Other";

        Assert.Null(SelectionPage.Words(QuickSetOffer.None, Name));
        Assert.Equal("Clock", SelectionPage.Words(new QuickSetOffer(1, null, "w", Clock) { CommonKind = Clock }, Name));
        Assert.Equal("2 × Clock", SelectionPage.Words(new QuickSetOffer(2, null, null, null) { CommonKind = Clock }, Name));
        Assert.Equal("3 widgets", SelectionPage.Words(new QuickSetOffer(3, null, null, null), Name));
    }

    [Fact]
    public void S2342_the_selection_page_shows_what_the_selection_shares()
    {
        var one = new SelectionModel(SelectionKind.One, new QuickSetOffer(1, null, "w", Clock), []);
        var many = new SelectionModel(SelectionKind.Several, new QuickSetOffer(3, null, null, null), []);

        Assert.Equal([SelectionSection.Shows, SelectionSection.Style, SelectionSection.Appearance], SelectionPage.Sections(one, ownLines: true, styleLines: true));
        Assert.Equal([SelectionSection.Style, SelectionSection.Appearance], SelectionPage.Sections(one, ownLines: false, styleLines: true));
        Assert.DoesNotContain("Header", Enum.GetNames<SelectionSection>());
        Assert.Equal([SelectionSection.Appearance], SelectionPage.Sections(many, ownLines: true, styleLines: false));
    }

    [Fact]
    public void S11755_several_widgets_page_is_what_they_share_and_their_look_never_a_widget_alone()
    {
        SharedRow[] place = [new(SharedSettings.Place, ["a", "b"], Mixed: false)];
        var offer = new QuickSetOffer(2, null, null, null);
        var several = new SelectionModel(SelectionKind.Several, offer, place);
        var bare = new SelectionModel(SelectionKind.Several, offer, []);

        Assert.Equal([SelectionSection.Shared, SelectionSection.Appearance], SelectionPage.Sections(several, ownLines: true, styleLines: false));
        Assert.Equal([SelectionSection.Appearance], SelectionPage.Sections(bare, ownLines: true, styleLines: false));
        Assert.DoesNotContain("Members", Enum.GetNames<SelectionSection>());

        // There are no groups: no group or member page, no link back to one.
        Assert.Equal(["One", "Several"], Enum.GetNames<SelectionKind>());
        Assert.DoesNotContain("InGroup", Enum.GetNames<SelectionSection>());
    }

    [Fact]
    public void S2378_a_widget_with_looks_to_choose_has_a_style_tab_second_and_its_settings_tab_no_style_picker()
    {
        // Owner, 2026-12-11 (WR-74): "style should get an own tab in the settings everywhere ... style should be the second tab".
        var styled = new QuickSetOffer(1, null, "w", Clock, StyleKind: Clock, Style: 0);
        var one = new SelectionModel(SelectionKind.One, styled, []);

        // The style and what that look draws stand on the Layout tab; Content holds the widget's own lines alone.
        Assert.Equal([SelectionSection.Shows, SelectionSection.Style, SelectionSection.Appearance], SelectionPage.Sections(one, ownLines: true, styleLines: true));
        var tabs = SelectionPage.Tabs(SelectionPage.Sections(one, ownLines: true, styleLines: true));
        Assert.Equal([SelectionTab.Settings, SelectionTab.Style, SelectionTab.Appearance], tabs.Select(t => t.Tab));
        Assert.Equal([SelectionSection.Style], tabs[1].Sections);

        // No lines of its own: no Content tab, the Layout tab first.
        Assert.Equal([SelectionTab.Style, SelectionTab.Appearance], SelectionPage.Tabs(SelectionPage.Sections(one, ownLines: false, styleLines: true)).Select(t => t.Tab));

        // One look only: the tab all the same, for what the look draws.
        var plain = new SelectionModel(SelectionKind.One, new QuickSetOffer(1, null, "w", Clock), []);
        Assert.Equal([SelectionSection.Shows, SelectionSection.Style, SelectionSection.Appearance], SelectionPage.Sections(plain, ownLines: true, styleLines: true));
        Assert.Equal([SelectionSection.Style, SelectionSection.Appearance], SelectionPage.Sections(plain, ownLines: false, styleLines: true));

        // [S-25136] Nothing on it, no tab: one look that has no lines, and no alignment.
        Assert.Equal([SelectionSection.Shows, SelectionSection.Appearance], SelectionPage.Sections(plain, ownLines: true, styleLines: false));
        Assert.Equal([SelectionSection.Shows, SelectionSection.Style, SelectionSection.Appearance], SelectionPage.Sections(one, ownLines: true, styleLines: false));
        var aligns = plain with { Offer = plain.Offer with { CanAlign = true } };
        Assert.Equal([SelectionSection.Style, SelectionSection.Appearance], SelectionPage.Sections(aligns, ownLines: false, styleLines: false));

        Assert.Equal(SelectionTab.Style, SelectionPage.TabOf(SelectionSection.Style));
        Assert.Equal(SelectionPage.TabTitle(SelectionTab.Style), SelectionPage.Heading(SelectionSection.Style));
    }

    [Fact]
    public void S19920_the_tabs_read_content_layout_appearance_in_that_order()
    {
        // Owner, 2026-12-22: "content layout appearance is better. use this."
        Assert.Equal(["Content", "Layout", "Appearance"], Enum.GetValues<SelectionTab>().Select(SelectionPage.TabTitle));

        // The page leaves out a heading that says its tab's words: the looks stand first on Layout, under no heading.
        Assert.Equal("Layout", SelectionPage.Heading(SelectionSection.Style));
        Assert.Equal("Style", Str.Styles_Label.Text());
    }

    [Fact]
    public void S2379_several_have_the_style_tab_where_they_are_of_one_kind()
    {
        SharedRow[] place = [new(SharedSettings.Place, ["a", "b"], Mixed: false)];
        var same = new SelectionModel(SelectionKind.Several, new QuickSetOffer(2, null, null, null, StyleKind: Clock, Style: null) { CommonKind = Clock }, place);
        var mixed = new SelectionModel(SelectionKind.Several, new QuickSetOffer(2, null, null, null), place);

        Assert.Equal([SelectionTab.Settings, SelectionTab.Style, SelectionTab.Appearance], SelectionPage.Tabs(SelectionPage.Sections(same, ownLines: true, styleLines: false)).Select(t => t.Tab));
        Assert.Equal([SelectionTab.Settings, SelectionTab.Appearance], SelectionPage.Tabs(SelectionPage.Sections(mixed, ownLines: true, styleLines: false)).Select(t => t.Tab));
    }

    [Fact]
    public void S2345_the_selection_page_has_a_settings_a_style_and_an_appearance_tab()
    {
        SharedRow[] place = [new(SharedSettings.Place, ["a", "b"], Mixed: false)];
        var one = new SelectionModel(SelectionKind.One, new QuickSetOffer(1, null, "w", Clock), []);
        var group = new SelectionModel(SelectionKind.Several, new QuickSetOffer(2, null, null, null), place);
        var bare = new SelectionModel(SelectionKind.Several, new QuickSetOffer(2, null, null, null), []);

        // One widget: what it shows on Content, what its look draws on Layout, what it stands on and its dress on Appearance.
        var tabs = SelectionPage.Tabs(SelectionPage.Sections(one, ownLines: true, styleLines: true));
        Assert.Equal([SelectionTab.Settings, SelectionTab.Style, SelectionTab.Appearance], tabs.Select(t => t.Tab));
        Assert.Equal([SelectionSection.Shows], tabs[0].Sections);
        Assert.Equal([SelectionSection.Appearance], tabs[2].Sections);

        // Several: For all of them on Content, the look on Appearance.
        var grouped = SelectionPage.Tabs(SelectionPage.Sections(group, ownLines: true, styleLines: false));
        Assert.Equal([SelectionSection.Shared], grouped[0].Sections);
        Assert.Equal(SelectionTab.Appearance, grouped[1].Tab);

        // Nothing of their own to set: Appearance alone.
        Assert.Equal([SelectionTab.Appearance], SelectionPage.Tabs(SelectionPage.Sections(bare, ownLines: true, styleLines: false)).Select(t => t.Tab));
        Assert.All(Enum.GetValues<SelectionSection>(), s => Assert.Equal(
            s switch { SelectionSection.Appearance or SelectionSection.Colours => SelectionTab.Appearance, SelectionSection.Style => SelectionTab.Style, _ => SelectionTab.Settings },
            SelectionPage.TabOf(s)));
    }

    [Fact]
    public void S2341_the_entry_says_the_kind_or_how_many()
    {
        var two = new SelectionModel(SelectionKind.Several, new QuickSetOffer(4, null, null, null), []);
        Assert.Equal(Glyphs.Apps, SelectionPage.Glyph(two));
        Assert.Null(SelectionPage.Words((SelectionModel?)null, _ => "?"));
    }
}
