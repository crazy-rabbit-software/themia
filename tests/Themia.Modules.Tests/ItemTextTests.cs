using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>The item text colour, part of the item layer ([S-6540]..[S-6545]).</summary>
public sealed class ItemTextTests
{
    private static WidgetInstance Widget(string id, string text = "", FillChoice? items = null)
    {
        var widget = WidgetInstance.Create(new WidgetId("folder"), new FracRect(0, 0, 0.1, 0.1));
        widget.Id = id;
        widget.ItemTextColours = ColourPair.Of(text);
        widget.ItemBackground = items ?? new FillChoice();
        return widget;
    }

    [Fact]
    public void S6540_a_fresh_design_and_widget_keep_the_theme_text()
    {
        Assert.False(new DesignState().ItemTextColours.IsSet);
        Assert.False(WidgetInstance.Create(new WidgetId("email"), new FracRect(0, 0, 0.1, 0.1)).ItemTextColours.IsSet);
        Assert.Equal(string.Empty, ItemLook.TextColour(new DesignState(), null, dark: true));
    }

    [Fact]
    public void S6541_the_widgets_own_text_colour_wins_else_the_app_wide_one()
    {
        var design = new DesignState { ItemTextColours = ColourPair.Of("#ffffff") };

        Assert.Equal("#FFFFFF", ItemLook.TextColour(design, null, dark: true));
        Assert.Equal("#FFFFFF", ItemLook.TextColour(design, Widget("a"), dark: true));
        Assert.Equal("#C0D0E0", ItemLook.TextColour(design, Widget("b", "#C0D0E0"), dark: true));
        Assert.Equal("#C0D0E0", ItemLook.TextColour(new DesignState(), Widget("c", "#C0D0E0"), dark: true));
    }

    [Fact]
    public void S6541_the_text_colour_resolves_apart_from_the_item_background()
    {
        // A widget with a background of its own still takes the app-wide text colour, and one with a
        // text colour of its own still takes the app-wide background.
        var design = new DesignState { ItemTextColours = ColourPair.Of("#FFFFFF"), ItemBackground = FillChoice.Of("#202020", 1) };
        var ownBackground = Widget("a", items: FillChoice.Of("#303030", 1));
        var ownText = Widget("b", "#FFEECC");

        Assert.Equal("#FFFFFF", ItemLook.TextColour(design, ownBackground, dark: true));
        Assert.Equal("#FFEECC", ItemLook.TextColour(design, ownText, dark: true));
        Assert.Same(design.ItemBackground, ItemLook.Effective(design, ownText));
    }

    [Fact]
    public void S6541_a_stored_text_colour_that_is_not_one_follows_on()
    {
        Assert.Equal("#FFFFFF", ItemLook.TextColour(new DesignState { ItemTextColours = ColourPair.Of("#FFFFFF") }, Widget("a", "nonsense"), dark: true));
        Assert.Equal(string.Empty, ItemLook.TextColour(new DesignState { ItemTextColours = ColourPair.Of("nonsense") }, null, dark: true));
    }

    [Theory]
    [InlineData(ItemTextTier.Primary, "TextFillColorPrimaryBrush")]
    [InlineData(ItemTextTier.Secondary, "TextFillColorSecondaryBrush")]
    [InlineData(ItemTextTier.Tertiary, "TextFillColorTertiaryBrush")]
    [InlineData(ItemTextTier.Disabled, "TextFillColorDisabledBrush")]
    public void S6542_without_a_colour_each_tier_is_the_theme_text(ItemTextTier tier, string key)
    {
        foreach (var dark in new[] { true, false })
        {
            var ink = ItemLook.TextInk(tier, string.Empty, dark);

            Assert.Null(ink.Colour);
            Assert.Equal(key, ink.ThemeKey);
            Assert.Equal(1, ink.Opacity);
        }
    }

    [Theory]
    [InlineData(true, ItemTextTier.Primary, 1.0)]
    [InlineData(true, ItemTextTier.Secondary, 0xC5 / 255.0)]
    [InlineData(true, ItemTextTier.Tertiary, 0x87 / 255.0)]
    [InlineData(true, ItemTextTier.Disabled, 0x5D / 255.0)]
    [InlineData(false, ItemTextTier.Primary, 1.0)]
    [InlineData(false, ItemTextTier.Secondary, 0x9E / (double)0xE4)]
    [InlineData(false, ItemTextTier.Tertiary, 0x72 / (double)0xE4)]
    [InlineData(false, ItemTextTier.Disabled, 0x5C / (double)0xE4)]
    public void S6542_a_colour_keeps_fluents_hierarchy_relative_to_the_primary(bool dark, ItemTextTier tier, double opacity)
    {
        var ink = ItemLook.TextInk(tier, "#ffffff", dark);

        Assert.Equal(new RgbColor(255, 255, 255), ink.Colour);
        Assert.Null(ink.ThemeKey);
        Assert.Equal(opacity, ink.Opacity, 4);
    }

    [Fact]
    public void S6542_the_tiers_step_down_in_both_themes()
    {
        foreach (var dark in new[] { true, false })
        {
            var opacities = Enum.GetValues<ItemTextTier>().Select(t => ItemLook.TextOpacity(t, dark)).ToList();
            Assert.Equal(opacities.OrderByDescending(o => o), opacities);
            Assert.Equal(1, opacities[0]);
        }
    }

    [Fact]
    public void S6542_the_text_is_never_faded_by_the_item_opacity()
    {
        // The ink has no layer at all: the item layer's opacity is the fill's alone.
        var ink = ItemLook.TextInk(ItemTextTier.Primary, "#000000", dark: false);

        Assert.Equal(1, ink.Opacity);
    }

    [Fact]
    public void S6543_a_missing_text_colour_loads_as_the_default()
    {
        var state = AppState.CreateDefault();
        state.Design.ItemTextColours = null!;
        state.Views[0].Widgets[0].ItemTextColours = null!;

        var repairs = StateRepair.Repair(state);

        Assert.Equal(string.Empty, state.Design.ItemTextColours.Dark);
        Assert.Equal(string.Empty, state.Views[0].Widgets[0].ItemTextColours.Dark);
        Assert.DoesNotContain(repairs, r => r.Contains("item text", StringComparison.Ordinal));
    }

    [Fact]
    public void S6545_presets_own_the_text_colour_and_none_sets_one()
    {
        foreach (var preset in DesignPresets.All)
        {
            Assert.NotEqual(true, preset.Values.ItemText?.IsSet);
        }

        var design = new DesignState();
        DesignPresets.Apply(design, DesignPresetId.LiquidGlass);
        design.ItemTextColours = ColourPair.Of("#FFFFFF");
        Assert.Null(DesignPresets.Match(design));

        DesignPresets.Apply(design, DesignPresetId.Daylight);
        Assert.Equal(string.Empty, design.ItemTextColours.Dark);
        Assert.Equal(DesignPresetId.Daylight, DesignPresets.Match(design));
    }

    private static (ViewState View, WidgetInstance A, WidgetInstance B) Pair(string a, string b)
    {
        var view = ViewState.Create("v");
        var first = Widget("a", a);
        var second = Widget("b", b);
        view.AddRange([first, second]);
        return (view, first, second);
    }

    [Fact]
    public void S6544_the_offer_reads_a_shared_text_colour_none_or_mixed()
    {
        Assert.Equal(ColourPair.None, QuickSet.CommonItemText([Widget("a"), Widget("b")]));
        Assert.Equal(ColourPair.Of("#FFFFFF"), QuickSet.CommonItemText([Widget("a", "#ffffff"), Widget("b", "#FFFFFF")]));
        Assert.Null(QuickSet.CommonItemText([Widget("a", "#FFFFFF"), Widget("b")]));
        Assert.Null(QuickSet.CommonItemText([Widget("a", "#FFFFFF"), Widget("b", "#000000")]));

        var (view, _, _) = Pair("#FFFFFF", string.Empty);
        var state = new AppState { Views = [view] };
        var selection = new WidgetSelection();
        selection.Replace(view.Id, ["a"]);
        Assert.Equal(ColourPair.Of("#FFFFFF"), QuickSet.For(state, selection, view.Id).ItemText);
        selection.Replace(view.Id, ["a", "b"]);
        Assert.Null(QuickSet.For(state, selection, view.Id).ItemText);
    }

    [Fact]
    public void S6544_a_colour_or_default_sets_the_text_and_leaves_the_background_alone()
    {
        var own = FillChoice.Of("#202020", 0.5);
        var (view, a, b) = Pair(string.Empty, "#000000");
        a.ItemBackground = own;

        Assert.Equal(2, QuickSet.SetItemText(view, ["a", "b"], ColourPair.Of("#ffffff")));
        Assert.Equal("#FFFFFF", a.ItemTextColours.Dark);
        Assert.Equal("#FFFFFF", b.ItemTextColours.Dark);
        Assert.Same(own, a.ItemBackground);
        Assert.Equal(FillKind.Default, b.ItemBackground.Kind);

        Assert.Equal(0, QuickSet.SetItemText(view, ["a", "b"], ColourPair.Of("#FFFFFF")));

        Assert.Equal(2, QuickSet.SetItemText(view, ["a", "b"], ColourPair.None));
        Assert.Equal(string.Empty, a.ItemTextColours.Dark);
        Assert.Same(own, a.ItemBackground);
    }
}
