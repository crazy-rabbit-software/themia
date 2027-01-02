using System.Text.RegularExpressions;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Tests;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-6570] [S-6571] [S-6572] [S-6573] Which widgets have items, and the item background a selection is offered, asked of the catalogue with every module of the build installed. Moved from Core's ItemKindsTests, unchanged in what they assert.</summary>
public sealed class ItemKindsHostTests
{

    [Fact]
    public void S6570_lists_have_items_and_a_plain_readout_and_a_meter_do_not()
    {
        Assert.True(ItemKinds.Has(new WidgetId("tasks")));
        Assert.True(ItemKinds.Has(new WidgetId("clipboard")));
        Assert.False(ItemKinds.Has(new WidgetId("alarm")));
        Assert.False(ItemKinds.Has(new WidgetId("gallery")));

        // [S-21050] One press over the whole card: nothing on it is an item.
        Assert.False(ItemKinds.Has(new WidgetId("quickToggle")));
        Assert.False(ItemKinds.Has(new WidgetId("power")));
        Assert.False(ItemKinds.Has(new WidgetId("cpu")));
    }

    private static (AppState State, ViewState View, WidgetSelection Selection) Selected(params WidgetId[] kinds)
    {
        var view = ViewState.Create("v");
        for (var i = 0; i < kinds.Length; i++)
        {
            var widget = WidgetInstance.Create(kinds[i], new FracRect(0, 0, 0.1, 0.1));
            widget.Id = $"w{i}";
            view.Add(widget);
        }

        var selection = new WidgetSelection();
        selection.Replace(view.Id, [.. view.Widgets.Select(w => w.Id)]);
        return (new AppState { Views = [view] }, view, selection);
    }

    [Fact]
    public void S6571_a_widget_without_items_offers_no_item_background()
    {
        var (state, view, selection) = Selected(new WidgetId("gallery"));

        Assert.False(QuickSet.For(state, selection, view.Id).HasItems);
        Assert.Equal(0, QuickSet.SetItemBackground(view, ["w0"], FillChoice.Transparent()));
        Assert.Equal(FillKind.Default, view.Widgets[0].ItemBackground.Kind);

        // The item text is the items' too: none to colour.
        Assert.Equal(0, QuickSet.SetItemText(view, ["w0"], ColourPair.Of("#FFFFFF")));
        Assert.Equal(string.Empty, view.Widgets[0].ItemTextColours.Dark);
    }

    [Fact]
    public void S6572_a_mixed_selection_offers_it_when_any_has_items_and_sets_only_those()
    {
        var (state, view, selection) = Selected(new WidgetId("gallery"), new WidgetId("tasks"));
        view.Widgets[0].ItemBackground = FillChoice.Of("#123456", 1);

        var offer = QuickSet.For(state, selection, view.Id);
        Assert.True(offer.HasItems);

        // The value read is the one the widgets with items share; the one without has none to show.
        Assert.Equal(FillKind.Default, offer.Items?.Kind);

        Assert.Equal(1, QuickSet.SetItemBackground(view, ["w0", "w1"], FillChoice.Transparent()));
        Assert.Equal(FillKind.Colour, view.Widgets[0].ItemBackground.Kind);
        Assert.Equal(FillKind.Transparent, view.Widgets[1].ItemBackground.Kind);
    }

    private static WidgetInstance Styled(WidgetId kind, string style)
    {
        var widget = WidgetInstance.Create(kind, new FracRect(0, 0, 0.1, 0.1));
        Assert.True(WidgetStyles.Find(kind, style) is { } option && (WidgetStyles.Set(widget.Config, option.Value) || WidgetStyles.Current(widget.Config) == option.Value));
        return widget;
    }

    [Theory]
    [InlineData("clock", "digital", false)]
    [InlineData("clock", "analog", false)]
    [InlineData("clock", "word", false)]
    [InlineData("clock", "flip", true)]

    public void S6573_a_style_that_paints_no_item_has_no_item_lines(string kind, string style, bool draws)
    {
        var widget = Styled(new WidgetId(kind), style);
        Assert.Equal(draws, ItemKinds.Draws(widget));

        var (state, view, selection) = Selected(new WidgetId(kind));
        view.Widgets[0].Config = widget.Config;
        Assert.Equal(draws, QuickSet.For(state, selection, view.Id).HasItems);
        Assert.Equal(draws ? 1 : 0, QuickSet.SetItemBackground(view, ["w0"], FillChoice.Transparent()));
    }

    /// <summary>[S-24287] A face that only lights under the pointer paints nothing at rest: no line that would colour nothing.</summary>
    [Theory]
    [InlineData("brightness")]
    [InlineData("drive")]
    [InlineData("driveUsed")]
    [InlineData("driveFree")]
    [InlineData("driveCapacity")]
    [InlineData("driveFileSystem")]
    [InlineData("driveType")]
    [InlineData("bluetoothDevice")]
    [InlineData("contact")]
    [InlineData("header")]
    [InlineData("icon")]
    [InlineData("music")]
    [InlineData("volume")]
    [InlineData("text")]
    [InlineData("meeting")]
    [InlineData("weatherForecast")]
    [InlineData("calendarWeek")]
    [InlineData("calendarStrip")]
    [InlineData("calendarYear")]
    public void S24287_a_face_that_only_lights_has_no_item_lines(string kind)
    {
        Assert.True(ItemKinds.Has(new WidgetId(kind)));
        foreach (var style in WidgetStyles.For(new WidgetId(kind)).Select(s => (int?)s.Value).DefaultIfEmpty(null))
        {
            var (state, view, selection) = Selected(new WidgetId(kind));
            if (style is { } value)
            {
                WidgetStyles.Set(view.Widgets[0].Config, value);
            }

            var offer = QuickSet.For(state, selection, view.Id);
            Assert.False(offer.HasItems);
        }
    }

    /// <summary>[S-24287] Screen time apps: the list's rows are items, the graphs' apps only light.</summary>
    [Theory]
    [InlineData("list", true)]
    [InlineData("bars", false)]
    [InlineData("columns", false)]
    [InlineData("split", false)]
    [InlineData("gauge", false)]
    [InlineData("areas", false)]
    public void S24287_of_screen_time_apps_the_list_alone_has_items(string style, bool draws)
    {
        var widget = Styled(new WidgetId("screenTimeApps"), style);
        Assert.Equal(draws, ItemKinds.Draws(widget));
    }

    [Fact]
    public void S6572_a_mixed_selection_offers_the_text_colour_for_the_widgets_that_draw_items()
    {
        var (state, view, selection) = Selected(new WidgetId("music"), new WidgetId("tasks"));
        view.Widgets[1].ItemTextColours = ColourPair.Of("#123456");

        var offer = QuickSet.For(state, selection, view.Id);
        Assert.True(offer.HasItems);
        Assert.Equal("#123456", offer.ItemText!.Dark);

        Assert.Equal(1, QuickSet.SetItemText(view, ["w0", "w1"], ColourPair.Of("#FFFFFF")));
        Assert.Equal(string.Empty, view.Widgets[0].ItemTextColours.Dark);
        Assert.Equal("#FFFFFF", view.Widgets[1].ItemTextColours.Dark);
    }

    /// <summary>[S-25016] A tone of its own is offered where file icons are drawn, its strength while there is a colour, and reaches those widgets alone.</summary>
    [Fact]
    public void S25016_a_fence_and_the_file_lists_offer_an_icon_tint_and_nothing_else_does()
    {
        Assert.Equal(
            ["apps", "fence", "fileQuery", "folder", "recentFiles"],
            ModuleCatalog.Widgets.Select(d => d.Id).Where(ItemKinds.ShowsFileIcons).Select(id => id.Value).Order(StringComparer.Ordinal));

        var (state, view, selection) = Selected(new WidgetId("fence"), new WidgetId("clock"));
        IReadOnlyList<AppearanceLine> Lines() => SelectionPage.AppearanceLines(QuickSet.For(state, selection, view.Id));
        Assert.Contains(AppearanceLine.IconTint, Lines());
        Assert.DoesNotContain(AppearanceLine.IconTintStrength, Lines());

        Assert.Equal(1, QuickSet.SetIconTint(view, ["w0", "w1"], FillChoice.Of("#0099BC", 0.5)));
        Assert.Contains(AppearanceLine.IconTintStrength, Lines());
        Assert.Equal(FillKind.Default, view.Widgets[1].IconTint.Kind);

        selection.Replace(view.Id, ["w1"]);
        Assert.DoesNotContain(AppearanceLine.IconTint, Lines());
    }

    /// <summary>[S-25020] The exception is offered while the app fades what is not used, for every widget but a desktop icon.</summary>
    [Fact]
    public void S25020_a_widget_is_excepted_from_the_fade_only_while_there_is_one()
    {
        var (state, view, selection) = Selected(new WidgetId("fence"), new WidgetId("desktopItem"));
        QuickSetOffer Offer() => QuickSet.For(state, selection, view.Id);
        Assert.DoesNotContain(AppearanceLine.Fade, SelectionPage.AppearanceLines(Offer()));

        state.Design.FadeUnused = true;
        Assert.Equal(WidgetFade.AsApp, Offer().Fade);
        Assert.Contains(AppearanceLine.Fade, SelectionPage.AppearanceLines(Offer()));
        Assert.Equal(1, QuickSet.SetNeverFades(view, ["w0", "w1"], never: true));
        Assert.Equal(WidgetFade.Never, Offer().Fade);
        Assert.False(view.Widgets[1].NeverFades);

        selection.Replace(view.Id, ["w1"]);
        Assert.Equal(WidgetFade.None, Offer().Fade);
    }
}
