using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Xunit;

namespace Themia.Widget.Brightness.Tests;

/// <summary>[S-21010] [S-4445] The brightness card: what its title bar says, its bar, and nothing to dim.</summary>
public sealed class BrightnessCardTests
{
    [Fact]
    public void S21010_a_new_card_is_300_by_60_with_no_style()
    {
        Assert.Equal(new SizeDip(300, 60), ModuleCatalog.Of(new WidgetId("brightness")).Sizing(new BrightnessConfig()).Natural);
        Assert.Empty(WidgetStyles.For(new WidgetId("brightness")));
    }

    [Theory]
    [InlineData("""{"kind":"brightness","style":"tile"}""")]
    [InlineData("""{"kind":"brightness","style":"row","screens":"ThisDisplay"}""")]
    public void S21010_a_card_saved_in_a_style_that_is_gone_loads_as_the_one_look(string json)
        => Assert.IsType<BrightnessConfig>(ConfigJson.Read("brightness", json));

    [Fact]
    public void S21010_its_title_bar_is_copied_and_repaired()
    {
        var config = new BrightnessConfig { Head = new HeadConfig { Place = (HeadPlace)9, Title = "Desk" } };
        Assert.Single(config.Repair());
        var copy = Assert.IsType<BrightnessConfig>(config.Clone());
        Assert.Equal((HeadPlace.Top, "Desk"), (copy.Head.Place, copy.Head.Title));
        Assert.NotSame(config.Head, copy.Head);
    }

    [Fact]
    public void S21010_the_title_bar_says_the_level_and_the_sun_stands_before_the_bar()
    {
        var told = BrightnessCard.Told(new ShownBrightness(false, 70, false));
        Assert.Equal((Formatting.Percent(0.7), 0.7, false, true), (told.Says, told.Share, told.Quiet, told.Drags));
        Assert.Equal((Glyphs.Brightness, null), (told.Glyph, told.Press));
        Assert.Null(told.Absent);
    }

    [Theory]
    [InlineData(140, 1)]
    [InlineData(-5, 0)]
    public void S21010_a_level_a_screen_reports_out_of_range_stays_on_the_bar(int level, double share)
        => Assert.Equal(share, BrightnessCard.Told(new ShownBrightness(false, level, false)).Share);

    [Fact]
    public void S21010_before_the_screens_answer_the_bar_is_empty_and_not_to_be_dragged()
    {
        var told = BrightnessCard.Told(new ShownBrightness(true, null, false));
        Assert.Equal(("--", 0.0, false), (told.Says, told.Share, told.Drags));
        Assert.Null(told.Absent);
    }

    [Fact]
    public void S4445_with_nothing_to_dim_the_message_base_says_why()
    {
        Assert.Equal(["No screen here can be dimmed", "No screen to dim", "No screen"], BrightnessCard.State(new ShownBrightness(false, null, false))!.Wordings);
        Assert.Equal("This screen cannot be dimmed", BrightnessCard.State(new ShownBrightness(false, null, true))!.Sentence);
    }
}
