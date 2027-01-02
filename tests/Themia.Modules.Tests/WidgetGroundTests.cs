using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-20050]..[S-20053] A widget on its card or Transparent (WR-126): one state, the widget's fill, read and written.</summary>
public sealed class WidgetGroundTests
{
    private const string Lake = @"C:\Pictures\lake.jpg";

    private static readonly FillChoice Cards = FillChoice.Default();
    private static readonly FillChoice Bare = FillChoice.Transparent();

    private static WidgetInstance Widget(string id, FillChoice? fill = null)
    {
        var widget = WidgetInstance.Create(new WidgetId("clock"), new FracRect(0, 0, 0.1, 0.1));
        widget.Id = id;
        widget.Background = fill ?? FillChoice.Default();
        return widget;
    }

    private static (AppState State, ViewState View, WidgetSelection All) Page(FillChoice appWide, params WidgetInstance[] widgets)
    {
        var view = ViewState.Create("v");
        view.AddRange(widgets);
        var selection = new WidgetSelection();
        selection.Replace(view.Id, widgets.Select(w => w.Id));
        var state = new AppState { Views = [view] };
        state.Design.Background = appWide;
        return (state, view, selection);
    }

    [Fact]
    public void S20050_a_widget_is_transparent_by_its_own_fill_or_by_an_app_wide_one_it_follows()
    {
        Assert.Equal(WidgetGround.Card, WidgetGrounds.Of(Cards, FillChoice.Default(), null));
        Assert.Equal(WidgetGround.Card, WidgetGrounds.Of(Cards, FillChoice.Of("#101010", 0), null));
        Assert.Equal(WidgetGround.Transparent, WidgetGrounds.Of(Cards, FillChoice.Transparent(), null));

        // Under the Transparent style ([S-17251]): Default follows it, a colour, a card of its own and a picture do not.
        Assert.Equal(WidgetGround.Transparent, WidgetGrounds.Of(Bare, FillChoice.Default(), null));
        Assert.Equal(WidgetGround.Card, WidgetGrounds.Of(Bare, FillChoice.Of("#101010", 1), null));
        Assert.Equal(WidgetGround.Card, WidgetGrounds.Of(Bare, new FillChoice { Kind = FillKind.Card }, null));
        Assert.Equal(WidgetGround.Card, WidgetGrounds.Of(Bare, FillChoice.Default(), Lake));

        // Its own word wins over the picture it keeps.
        Assert.Equal(WidgetGround.Transparent, WidgetGrounds.Of(Cards, FillChoice.Transparent(), Lake));
    }

    [Fact]
    public void S23711_full_screen_has_the_cards_own_fill_and_never_none()
    {
        var purple = FillChoice.Of("#5B2A86", 0.7);
        Assert.True(purple.SameAs(WidgetGrounds.FullScreen(Cards, purple)));
        Assert.True(purple.SameAs(WidgetGrounds.FullScreen(Bare, purple)));
        Assert.True(WidgetGrounds.FullScreen(Cards, FillChoice.Default()).SameAs(WidgetGrounds.CardFill(Cards, FillChoice.Default())));

        // On no card, by its own word or the app-wide one: the card it would stand on.
        Assert.True(purple.SameAs(WidgetGrounds.FullScreen(Cards, WidgetGrounds.On(WidgetGround.Transparent, Cards, purple))));
        Assert.NotEqual(FillKind.Transparent, WidgetGrounds.FullScreen(Cards, FillChoice.Transparent()).Kind);
        Assert.NotEqual(FillKind.Transparent, FillChoice.Effective(Bare, WidgetGrounds.FullScreen(Bare, FillChoice.Default())).Kind);
    }

    [Fact]
    public void S20051_transparent_and_back_gives_the_widget_its_colour_again()
    {
        var bare = WidgetGrounds.On(WidgetGround.Transparent, Cards, FillChoice.Of("#202530", 0.4));
        Assert.Equal(FillKind.Transparent, bare.Kind);
        Assert.True(FillChoice.Of("#202530", 0.4).SameAs(WidgetGrounds.On(WidgetGround.Card, Cards, bare)));

        // Without a colour it follows the app-wide card again.
        var plain = WidgetGrounds.On(WidgetGround.Transparent, Cards, FillChoice.Default());
        Assert.Equal(FillKind.Default, WidgetGrounds.On(WidgetGround.Card, Cards, plain).Kind);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S20051_every_choice_reads_back_as_itself_whatever_the_app_wide_fill(bool bare)
    {
        var appWide = bare ? Bare : Cards;
        FillChoice[] fills = [FillChoice.Default(), FillChoice.Transparent(), FillChoice.Of("#303030", 0.5), new FillChoice { Kind = FillKind.Card }];
        foreach (var own in fills)
        {
            foreach (var ground in Enum.GetValues<WidgetGround>())
            {
                Assert.Equal(ground, WidgetGrounds.Of(appWide, WidgetGrounds.On(ground, appWide, own), null));
            }
        }
    }

    [Fact]
    public void S20052_a_card_under_a_transparent_look_is_themias_own_and_follows_any_other()
    {
        var card = WidgetGrounds.On(WidgetGround.Card, Bare, FillChoice.Default());
        Assert.Equal(FillKind.Card, card.Kind);
        Assert.Equal(FillKind.Default, FillChoice.Effective(Bare, card).Kind);
        Assert.Equal("#445566", FillChoice.Effective(FillChoice.Of("#445566", 1), card).Colours.Dark);

        // It is stored and loads as itself.
        Assert.Empty(card.Repair("background"));
        Assert.Equal(FillKind.Card, card.Kind);
    }

    [Fact]
    public void S20051_the_choice_reaches_every_selected_widget_and_says_mixed_while_they_differ()
    {
        var (state, view, all) = Page(FillChoice.Default(), Widget("a"), Widget("b", FillChoice.Transparent()));
        var mixed = QuickSet.For(state, all, view.Id);
        Assert.Null(mixed.Ground);
        Assert.True(mixed.HasCard);

        Assert.Equal(1, QuickSet.SetGround(view, ["a", "b"], state.Design.Background, WidgetGround.Transparent));
        var bare = QuickSet.For(state, all, view.Id);
        Assert.Equal(WidgetGround.Transparent, bare.Ground);
        Assert.False(bare.HasCard);

        Assert.Equal(2, QuickSet.SetGround(view, ["a", "b"], state.Design.Background, WidgetGround.Card));
        Assert.Equal(WidgetGround.Card, QuickSet.For(state, all, view.Id).Ground);
    }

    [Fact]
    public void S20053_a_colour_or_a_picture_never_gives_a_transparent_widget_a_card()
    {
        var (state, view, all) = Page(FillChoice.Default(), Widget("a", FillChoice.Of("#101010", 1)), Widget("b", FillChoice.Transparent()));

        // The offer reads the card there is.
        Assert.Equal("#101010", QuickSet.For(state, all, view.Id).Background?.Colours.Dark);

        Assert.Equal(1, QuickSet.SetBackground(view, ["a", "b"], state.Design.Background, FillChoice.Of("#334455", 0.5)));
        Assert.Equal(1, QuickSet.SetBackgroundImage(view, ["a", "b"], state.Design.Background, Lake));
        Assert.Equal(FillKind.Transparent, view.Find("b")!.Background.Kind);
        Assert.Null(view.Find("b")!.BackgroundImage);
        Assert.Equal(Lake, view.Find("a")!.BackgroundImage);
    }

    [Fact]
    public void S20053_default_picked_for_a_card_under_a_transparent_look_keeps_the_card()
    {
        var (state, view, all) = Page(FillChoice.Transparent(), Widget("a", FillChoice.Of("#101010", 1)));
        Assert.Equal(1, QuickSet.SetBackground(view, ["a"], state.Design.Background, FillChoice.Default()));
        Assert.Equal(WidgetGround.Card, QuickSet.For(state, all, view.Id).Ground);
    }

    /// <summary>The lists on the item base whose items stand apart when Transparent.</summary>
    private static readonly string[] Lists =
        ["bluetooth", "contacts", "deviceBatteries", "drives", "email", "fence", "networkAdapters", "notifications", "topProcesses", "weatherForecast"];

    [Fact]
    public void S20059_only_a_list_whose_items_stand_apart_sees_its_ground_in_its_sizing()
    {
        Assert.Equal(Lists, ModuleCatalog.Widgets.Where(w => w.TransparentSizing is not null).Select(w => w.Id.Value).Order(StringComparer.Ordinal));
        foreach (var kind in ModuleCatalog.Widgets)
        {
            var config = kind.CreateDefault();
            foreach (var style in WidgetStyles.For(kind.Id).Select(s => (int?)s.Value).DefaultIfEmpty(null))
            {
                if (style is { } value)
                {
                    WidgetStyles.Set(config, value);
                }

                var (card, bare) = (kind.SizingOn(WidgetGround.Card, config), kind.SizingOn(WidgetGround.Transparent, config));
                Assert.Equal(kind.Sizing(config), card);

                // A table's rows, columns as high as the card, one line of cells and the forecast's curve are one on either ground; every other kind of list has blocks between.
                var apart = kind.TransparentSizing is not null
                    && WidgetStyles.For(kind.Id).Single(s => s.Value == style).Name is not ("table" or "columns" or "chartColumns" or "curve")
                    && !(((config as IItemList)?.Arrangement ?? ItemStyle.List) == ItemStyle.Cells && ((IKitRows)config).Rows <= ItemLayout.GridColumns);

                // [S-24632] Two that stand at the least height a list has are as high.
                apart &= Math.Max(bare.Natural.Height, card.Natural.Height) > HeadForms.ListTall;
                Assert.True(apart ? bare.Natural != card.Natural || bare.Max != card.Max : bare == card, $"{kind.Id} {style}");
            }
        }
    }

    /// <summary>A widget of <paramref name="kind"/> in each of its styles, or its one look.</summary>
    private static IEnumerable<(string Look, WidgetInstance Widget)> Looks(WidgetDescriptor kind)
    {
        var styles = WidgetStyles.For(kind.Id);
        foreach (var style in styles.Select(s => (int?)s.Value).DefaultIfEmpty(null))
        {
            var widget = WidgetInstance.Create(kind.Id, new FracRect(0, 0, 0.1, 0.1));
            if (style is { } held)
            {
                WidgetStyles.Set(widget.Config, held);
            }

            yield return (styles.Where(s => s.Value == style).Select(s => s.Name).SingleOrDefault() ?? string.Empty, widget);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S20064_with_background_transparent_no_kind_offers_a_line_that_reaches_nothing(bool byAppWide)
    {
        foreach (var kind in ModuleCatalog.Widgets)
        {
            foreach (var (look, widget) in Looks(kind))
            {
                widget.Background = byAppWide ? FillChoice.Default() : FillChoice.Transparent();
                var (state, view, all) = Page(byAppWide ? FillChoice.Transparent() : FillChoice.Default(), widget);
                var bare = SelectionPage.AppearanceLines(QuickSet.For(state, all, view.Id));
                Assert.Equal(AppearanceLine.Ground, bare[0]);

                // The picture is drawn on the widget's own card alone; the colour on that or on its items' cards.
                var apart = Lists.Contains(kind.Id.Value) && look is not ("table" or "curve");
                Assert.DoesNotContain(AppearanceLine.Image, bare);
                Assert.True(bare.Contains(AppearanceLine.Background) == apart, $"{kind.Id} {look}: Card colour");

                // [S-25135] On a card both are there, and every other line on either ground, the first still the choice itself.
                QuickSet.SetGround(view, [widget.Id], state.Design.Background, WidgetGround.Card);
                var card = SelectionPage.AppearanceLines(QuickSet.For(state, all, view.Id));
                Assert.Equal([AppearanceLine.Ground, AppearanceLine.Background], card.Take(2));
                Assert.Contains(AppearanceLine.Image, card);
                Assert.Equal(card.Where(l => l is not (AppearanceLine.Image or AppearanceLine.Background)), bare.Where(l => l is not AppearanceLine.Background));
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S20065_a_transparent_lists_colour_is_its_items_cards_and_never_gives_the_widget_one(bool byAppWide)
    {
        var list = WidgetInstance.Create(new WidgetId("contacts"), new FracRect(0, 0, 0.1, 0.1));
        list.Id = "list";
        list.Background = byAppWide ? FillChoice.Default() : FillChoice.Transparent();
        var (state, view, all) = Page(byAppWide ? FillChoice.Transparent() : FillChoice.Default(), list, Widget("bare", FillChoice.Transparent()));
        var appWide = state.Design.Background;

        Assert.Equal(0, QuickSet.SetBackground(view, ["list", "bare"], appWide, FillChoice.Default()));
        Assert.Equal(1, QuickSet.SetBackground(view, ["list", "bare"], appWide, FillChoice.Of("#334455", 0.5)));
        Assert.Equal(WidgetGround.Transparent, WidgetGrounds.Of(appWide, list));
        Assert.Equal("#334455", QuickSet.For(state, all, view.Id).Background?.Colours.Dark);
        Assert.Equal(0, QuickSet.SetBackgroundImage(view, ["list", "bare"], appWide, Lake));

        // Its card, given back, has the colour; taken away again, the items keep it, until Default.
        QuickSet.SetGround(view, ["list"], appWide, WidgetGround.Card);
        Assert.True(list.Background.SameAs(FillChoice.Of("#334455", 0.5)));
        QuickSet.SetGround(view, ["list"], appWide, WidgetGround.Transparent);
        Assert.Equal(1, QuickSet.SetBackground(view, ["list"], appWide, FillChoice.Default()));
        Assert.Equal(WidgetGround.Transparent, WidgetGrounds.Of(appWide, list));
        Assert.NotEqual(FillKind.Colour, WidgetGrounds.On(WidgetGround.Card, appWide, list.Background).Kind);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S23470_a_new_widget_shown_on_the_app_wide_ground_follows_it_and_on_the_other_stands_there_itself(bool appWideTransparent)
    {
        var appWide = appWideTransparent ? FillChoice.Transparent() : FillChoice.Default();
        var follows = appWideTransparent ? WidgetGround.Transparent : WidgetGround.Card;
        foreach (var ground in Enum.GetValues<WidgetGround>())
        {
            var fill = WidgetGrounds.Shown(ground, appWide, FillChoice.Default());
            Assert.Equal(ground, WidgetGrounds.Of(appWide, fill, null));
            Assert.Equal(ground == follows, fill.SameAs(FillChoice.Default()));
        }
    }

    [Fact]
    public void S20065_a_picture_taken_off_leaves_the_card_it_stood_on()
    {
        var widget = Widget("a");
        widget.BackgroundImage = Lake;
        var (state, view, all) = Page(FillChoice.Transparent(), widget);
        Assert.Equal(WidgetGround.Card, QuickSet.For(state, all, view.Id).Ground);

        Assert.Equal(1, QuickSet.SetBackgroundImage(view, ["a"], state.Design.Background, string.Empty));
        Assert.Equal(WidgetGround.Card, QuickSet.For(state, all, view.Id).Ground);
    }

    [Fact]
    public void S20064_several_that_differ_offer_the_lines_and_reach_the_widgets_with_a_card_alone()
    {
        var (state, view, all) = Page(FillChoice.Default(), Widget("a"), Widget("b", FillChoice.Transparent()));
        var lines = SelectionPage.AppearanceLines(QuickSet.For(state, all, view.Id));
        Assert.Contains(AppearanceLine.Background, lines);
        Assert.Contains(AppearanceLine.Image, lines);
        Assert.Null(QuickSet.For(state, all, view.Id).Ground);
    }

    [Fact]
    public void S25135_a_card_taken_away_and_given_back_has_its_colour_its_picture_and_how_much_of_it_shows()
    {
        // A colour see-through enough to leave the picture in sight, so all three rows are there.
        var widget = Widget("a", FillChoice.Of("#334455", 0.5));
        (widget.BackgroundImage, widget.BackgroundImageOpacity) = (Lake, 0.3);
        var (state, view, all) = Page(FillChoice.Default(), widget);
        var before = SelectionPage.AppearanceLines(QuickSet.For(state, all, view.Id));

        QuickSet.SetGround(view, ["a"], state.Design.Background, WidgetGround.Transparent);
        AppearanceLine[] ofACard = [AppearanceLine.Background, AppearanceLine.Image, AppearanceLine.ImageOpacity];
        Assert.Empty(SelectionPage.AppearanceLines(QuickSet.For(state, all, view.Id)).Intersect(ofACard));

        QuickSet.SetGround(view, ["a"], state.Design.Background, WidgetGround.Card);
        var offer = QuickSet.For(state, all, view.Id);
        Assert.Equal(before, SelectionPage.AppearanceLines(offer));
        Assert.True(offer.Background!.SameAs(FillChoice.Of("#334455", 0.5)));
        Assert.Equal((Lake, 0.3), (offer.BackgroundImage, offer.ImageOpacity));
    }

    [Fact]
    public void S20066_the_look_of_cards_reaches_something_while_a_widget_paints_one()
    {
        var (state, view, _) = Page(FillChoice.Transparent(), Widget("a"));
        Assert.False(WidgetGrounds.PaintsCards(state));
        view.Find("a")!.Background = FillChoice.Of("#101010", 1);
        Assert.True(WidgetGrounds.PaintsCards(state));

        var (lists, _, _) = Page(FillChoice.Transparent(), WidgetInstance.Create(new WidgetId("drives"), new FracRect(0, 0, 0.1, 0.1)));
        Assert.True(WidgetGrounds.PaintsCards(lists));
        Assert.True(WidgetGrounds.PaintsCards(Page(FillChoice.Default(), Widget("a", FillChoice.Transparent())).State));
    }

    [Fact]
    public void S20350_a_widget_with_a_fill_of_its_own_keeps_what_it_reads_offered_on_the_appearance_page()
    {
        // The app-wide card is the user's opaque colour; one widget's own can be seen through.
        var (state, view, _) = Page(FillChoice.Of("#204060", 1), Widget("a"), Widget("b"));
        Assert.True(new AppearanceReach(state, dark: true) is { Frosts: false, ThemeCard: false });
        view.Find("a")!.Background = FillChoice.Of("#101010", 0.5);
        Assert.True(new AppearanceReach(state, dark: true) is { Frosts: true, ThemeCard: false });

        // Its picture covers the wallpaper: nothing is blurred under it.
        view.Find("a")!.BackgroundImage = @"C:\pictures\a.png";
        Assert.False(new AppearanceReach(state, dark: true).Frosts);
    }
}
