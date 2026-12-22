using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Volume.Tests;

/// <summary>[S-19750] [S-19751] The volume as one item of the bases: its styles' cards, its item muted, read-only and without a device.</summary>
public sealed class VolumeFaceTests
{
    private static WidgetSizing Sizing(VolumeStyle style) => ModuleCatalog.Of(new WidgetId("volume")).Sizing(new VolumeConfig { Style = style });

    [Fact]
    public void S19750_each_style_is_its_bases_card()
    {
        // The row item's 60 and the thin row's 30, one item tall at every width (WR-19); the tile its 110 x 100.
        Assert.Equal((60.0, 60.0), (Sizing(VolumeStyle.Row).Min.Height, Sizing(VolumeStyle.Row).Natural.Height));
        Assert.Equal(30, Sizing(VolumeStyle.Thin).Natural.Height);
        Assert.Equal((110.0, 100.0), (Sizing(VolumeStyle.Tile).Natural.Width, Sizing(VolumeStyle.Tile).Natural.Height));
        Assert.Equal((300.0, 300.0), (Sizing(VolumeStyle.Row).Natural.Width, Sizing(VolumeStyle.Thin).Natural.Width));
        Assert.All(new[] { VolumeStyle.Row, VolumeStyle.Thin, VolumeStyle.Tile }, s => Assert.Empty(Sizing(s).Problems()));

        // The thin row by default: nearest the one-row look it had before.
        Assert.Equal(VolumeStyle.Thin, new VolumeConfig().Style);
    }

    [Fact]
    public void S19750_the_thin_rows_name_gives_way_down_to_181_the_row_and_tile_stay()
    {
        // 12 inset, the speaker's 16 and 8, the slider's least 80, 12, the value's "100 %" (41), 12 inset.
        Assert.Equal(41, Themia.Sdk.Bases.ItemSliders.ThinValue);
        Assert.Equal(12 + 16 + 8 + 80 + 12 + 41 + 12, Sizing(VolumeStyle.Thin).Min.Width);
        Assert.Equal(181, Sizing(VolumeStyle.Thin).Min.Width);
        Assert.Equal(300, Sizing(VolumeStyle.Thin).Natural.Width);
        var row = Themia.Sdk.Bases.ItemBases.Face(Themia.Sdk.Bases.ItemBase.Row, VolumeFace.Shape, ItemLayout.WidestLine([VolumeStr.Widget_Volume_Label.Text()]), ItemLayout.ReadingWidth);
        Assert.Equal((row.Min, row.Natural), (Sizing(VolumeStyle.Row).Min, Sizing(VolumeStyle.Row).Natural));
    }

    [Fact]
    public void S19751_the_level_is_the_value_the_slider_and_the_tiles_bar_and_the_speaker_mutes()
    {
        var muted = 0;
        var item = VolumeFace.Item(0.62, muted: false, canSet: true, null, () => muted++, _ => { }, _ => { });

        Assert.Equal(("62", "%"), (item.End!.Value, item.End.Unit.Trim()));
        Assert.Equal(ColourRole.TextPrimary, item.End.Role);
        Assert.Equal(62, item.Slider!.Percent);
        Assert.True(item.Slider.Enabled);
        Assert.Equal(0.62, item.Bar!.To, 3);
        Assert.Empty(item.Subtitle);
        item.Lead!.Press!();
        Assert.Equal(1, muted);
    }

    [Fact]
    public void S19751_muted_the_slider_stands_at_0_and_the_level_it_returns_to_is_disabled()
    {
        var item = VolumeFace.Item(0.62, muted: true, canSet: true, null, () => { }, _ => { }, _ => { });

        Assert.Equal(Glyphs.Mute, item.Lead!.Glyph);
        Assert.Equal(0, item.Slider!.Percent);
        Assert.Equal(("62", ColourRole.TextDisabled), (item.End!.Value, item.End.Role));
        Assert.Equal(0, item.Bar!.To);
    }

    [Fact]
    public void S19751_read_only_greys_the_slider_and_the_speaker_is_no_control()
    {
        var item = VolumeFace.Item(0.4, muted: false, canSet: false, null, () => { }, _ => { }, _ => { });

        Assert.False(item.Slider!.Enabled);
        Assert.Null(item.Lead!.Press);
        Assert.Equal(40, item.Slider.Percent);
    }

    [Fact]
    public void S19751_no_device_keeps_the_face_with_dashes_and_the_slider_disabled_at_the_middle()
    {
        // WR-48 "Keep face with "--""; [S-1941] the slider at the middle.
        var item = VolumeFace.Item(null, muted: false, canSet: true, "No output device", () => { }, _ => { }, _ => { });

        Assert.Equal(("--", ColourRole.TextDisabled), (item.End!.Value, item.End.Role));
        Assert.False(item.Slider!.Enabled);
        Assert.Equal(Unavailable.Share * 100, item.Slider.Percent);
        Assert.Null(item.Lead!.Press);
        Assert.Equal("No output device", item.Tooltip);
    }
}
