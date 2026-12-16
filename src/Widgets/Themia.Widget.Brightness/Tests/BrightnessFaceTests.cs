using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Brightness.Tests;

/// <summary>[S-19755] [S-19756] The brightness as one item of the bases: its styles' cards, its item with a level and without.</summary>
public sealed class BrightnessFaceTests
{
    private static WidgetSizing Sizing(BrightnessStyle style) => ModuleCatalog.Of(new WidgetId("brightness")).Sizing(new BrightnessConfig { Style = style });

    [Fact]
    public void S19755_each_style_is_its_bases_card_and_the_volumes()
    {
        Assert.Equal(60, Sizing(BrightnessStyle.Row).Natural.Height);
        Assert.Equal(30, Sizing(BrightnessStyle.Thin).Natural.Height);
        Assert.Equal((110.0, 100.0), (Sizing(BrightnessStyle.Tile).Natural.Width, Sizing(BrightnessStyle.Tile).Natural.Height));
        Assert.All(new[] { BrightnessStyle.Row, BrightnessStyle.Thin, BrightnessStyle.Tile }, s => Assert.Empty(Sizing(s).Problems()));

        // WR-19: the volume and the brightness, items of one base, stand at one size; both thin rows by default.
        Assert.Equal(BrightnessStyle.Thin, new BrightnessConfig().Style);
        var volume = ModuleCatalog.Of(new WidgetId("volume")).Sizing(new VolumeConfig());
        Assert.Equal((volume.Min, volume.Natural), (Sizing(BrightnessStyle.Thin).Min, Sizing(BrightnessStyle.Thin).Natural));

        // [S-18656] The thin row's name gives way: the sun, the slider's least 80 and the value, 181.
        Assert.Equal(181, Sizing(BrightnessStyle.Thin).Min.Width);
    }

    [Fact]
    public void S19756_the_level_is_the_value_the_slider_and_the_tiles_bar()
    {
        var set = -1.0;
        var item = BrightnessFace.Item(62, null, v => set = v, _ => { });

        Assert.Equal(("62", ColourRole.TextPrimary), (item.End!.Value, item.End.Role));
        Assert.Equal(62, item.Slider!.Percent);
        Assert.Equal(0.62, item.Bar!.To, 3);
        Assert.Null(item.Lead!.Press);
        item.Slider.Set(40);
        Assert.Equal(40, set);
    }

    [Fact]
    public void S19756_no_display_keeps_the_face_with_dashes_and_the_slider_disabled_at_the_middle()
    {
        // WR-48 "Keep face with "--""; [S-4445] the reason its tooltip; [S-1941] the slider at the middle.
        var item = BrightnessFace.Item(null, "No display brightness to set", _ => { }, _ => { });

        Assert.Equal(("--", ColourRole.TextDisabled), (item.End!.Value, item.End.Role));
        Assert.False(item.Slider!.Enabled);
        Assert.Equal(Unavailable.Slider(null), item.Slider.Percent);
        Assert.Equal("No display brightness to set", item.Tooltip);
    }
}
