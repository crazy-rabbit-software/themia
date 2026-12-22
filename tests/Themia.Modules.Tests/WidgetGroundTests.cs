using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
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
        Assert.Equal("#445566", FillChoice.Effective(FillChoice.Of("#445566", 1), card).Colour);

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
        Assert.Equal("#101010", QuickSet.For(state, all, view.Id).Background?.Colour);

        Assert.Equal(1, QuickSet.SetBackground(view, ["a", "b"], state.Design.Background, FillChoice.Of("#334455", 1)));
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
        ["bluetooth", "contacts", "deviceBatteries", "drives", "email", "meetings", "networkAdapters", "notifications", "topProcesses", "weatherForecast"];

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

                // A table's rows and the forecast's curve are one on either ground; every other kind of list has blocks between.
                var apart = kind.TransparentSizing is not null
                    && WidgetStyles.For(kind.Id).Single(s => s.Value == style).Name is not ("table" or "curve");
                Assert.True(apart ? bare.Natural != card.Natural || bare.Max != card.Max : bare == card, $"{kind.Id} {style}");
            }
        }
    }
}
