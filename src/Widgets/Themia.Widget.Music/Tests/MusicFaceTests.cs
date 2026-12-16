using Themia.App.Services;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Xunit;

namespace Themia.Widget.Music.Tests;

/// <summary>
/// [S-16518] [S-16519] Now playing's Side cover and Strip on the item bases (WR-101): the track mapped to the base's item, every
/// part an option of its own (WR-81), the transport right-aligned at the row's end, the times held, the card the base's.
/// </summary>
public sealed class MusicFaceTests
{
    private static readonly MusicActions None = new(() => { }, () => { }, () => { }, _ => { }, _ => { });

    private static NowPlaying Track => new(MusicState.Paused, "Northern Lights", "Aurora Quartet · Long Winter", "k",
        new TrackTimeline(TimeSpan.FromSeconds(74), TimeSpan.FromSeconds(222)), DateTimeOffset.UnixEpoch, true, true, true,
        Artist: "Aurora Quartet", Album: "Long Winter");

    private static List<MusicPart> All => [.. PartRules.All<MusicPart>()];

    private static List<MusicPart> Without(params MusicPart[] hidden) => [.. PartRules.All<MusicPart>().Except(hidden)];

    [Fact]
    public void S16518_the_side_cover_and_the_strip_are_on_the_bases_a_cover_alone_and_the_other_styles_are_not()
    {
        Assert.True(MusicFace.OnBase(MusicStyle.Side, All));
        Assert.True(MusicFace.OnBase(MusicStyle.Strip, All));
        Assert.True(MusicFace.OnBase(MusicStyle.Side, [MusicPart.PlayPause]));
        Assert.False(MusicFace.OnBase(MusicStyle.Side, [MusicPart.Cover]));
        Assert.False(MusicFace.OnBase(MusicStyle.Stacked, All));
        Assert.False(MusicFace.OnBase(MusicStyle.FullArt, All));
        Assert.Equal(ItemBase.Row, MusicFace.Base(MusicStyle.Side));
        Assert.Equal(ItemBase.Thin, MusicFace.Base(MusicStyle.Strip));
    }

    [Fact]
    public void S16518_the_track_is_the_items_lead_lines_value_slider_and_controls()
    {
        var item = MusicFace.Item(MusicStyle.Side, All, Track, TimeSpan.FromSeconds(74), canSeek: true, None);
        Assert.Equal("Northern Lights", item.Title);
        Assert.Equal("Aurora Quartet · Long Winter", item.Subtitle);
        Assert.True(item.Strong);
        Assert.False(item.Muted);
        Assert.Equal(MusicFace.CoverKey, item.Lead?.Key);
        Assert.Equal("1:14 / 3:42", item.End?.Value);
        Assert.Equal(ItemEndKind.Reading, item.End?.Kind);
        var slider = Assert.IsType<ItemSlider>(item.Slider);
        Assert.InRange(slider.Percent, 33.3, 33.4);
        Assert.True(slider.Enabled);
        Assert.True(slider.KeepsSubtitle);
        Assert.Equal(MusicFace.SeekStep, slider.Step);

        // The strip draws no cover.
        Assert.Null(MusicFace.Item(MusicStyle.Strip, All, Track, TimeSpan.FromSeconds(74), true, None).Lead);

        // A stream or a preview: the slider stays, greyed (WR-12).
        Assert.False(MusicFace.Item(MusicStyle.Side, All, Track, TimeSpan.Zero, canSeek: false, None).Slider!.Enabled);
    }

    [Fact]
    public void S16517_the_transport_is_previous_play_next_left_to_right_the_play_the_primary()
    {
        // Owner, 2026-11-23: "for the now playing widget move the action buttons on the right side of the text and right align them".
        var controls = MusicFace.Item(MusicStyle.Side, All, Track, TimeSpan.Zero, true, None).Controls;
        Assert.Equal(3, controls.Count);
        Assert.Equal(1, ItemControls.Primary(controls));
        Assert.All(controls, c => Assert.True(c.Enabled));
        Assert.Equal(ControlsPlace.Slot, ItemControls.Place(ItemBase.Row, controls.Count));
        Assert.Equal(ControlsPlace.Inline, ItemControls.Place(ItemBase.Thin, controls.Count));
        Assert.Equal(controls, ItemControls.Shown(controls, ControlsPlace.Slot));

        // Play/pause hidden: the other two keep their place, none in the accent.
        var two = MusicFace.Item(MusicStyle.Side, Without(MusicPart.PlayPause), Track, TimeSpan.Zero, true, None).Controls;
        Assert.Equal(-1, ItemControls.Primary(two));
    }

    [Fact]
    public void S16501_every_part_left_out_is_none_of_the_items()
    {
        // WR-81 (owner, 2026-12-12): every part an option; a part left out takes no room (its slot is none of the item's).
        Item Of(params MusicPart[] hidden) => MusicFace.Item(MusicStyle.Side, Without(hidden), Track, TimeSpan.FromSeconds(74), true, None);
        Assert.Null(Of(MusicPart.Cover).Lead);
        Assert.Null(Of(MusicPart.Bar).Slider);
        Assert.Equal("Aurora Quartet", Of(MusicPart.Album).Subtitle);
        Assert.Equal("Long Winter", Of(MusicPart.Artist).Subtitle);
        Assert.Equal(string.Empty, Of(MusicPart.Artist, MusicPart.Album).Subtitle);
        Assert.Equal("1:14", Of(MusicPart.Length).End?.Value);
        Assert.Equal("3:42", Of(MusicPart.Elapsed).End?.Value);
        Assert.Null(Of(MusicPart.Elapsed, MusicPart.Length).End);
        Assert.Equal(2, Of(MusicPart.Next).Controls.Count);
        Assert.Empty(Of(MusicPart.Previous, MusicPart.PlayPause, MusicPart.Next).Controls);

        // No title: the artist and album stand in its place, secondary; nothing of the lines: no name at all.
        var untitled = Of(MusicPart.Title);
        Assert.Equal(("Aurora Quartet · Long Winter", string.Empty, true, false), (untitled.Title, untitled.Subtitle, untitled.Muted, untitled.Strong));
        Assert.Equal(string.Empty, Of(MusicPart.Title, MusicPart.Artist, MusicPart.Album).Title);

        // The shape follows: what is left out is not drawn and its room closes.
        var shape = MusicFace.Shape(MusicStyle.Side, Without(MusicPart.Cover, MusicPart.Bar, MusicPart.Next));
        Assert.Equal((false, false, 2), (shape.Lead, shape.Slider, shape.Controls));
    }

    [Fact]
    public void S16508_with_nothing_to_play_the_item_keeps_its_face_with_dashes_and_why()
    {
        var idle = MusicFace.Item(MusicStyle.Side, All, NowPlaying.Of(MusicState.Idle), TimeSpan.Zero, true, None);
        Assert.Equal((MusicWords.NoReading, MusicRules.StatusMessage(MusicState.Idle)), (idle.Title, idle.Subtitle));
        Assert.True(idle.Muted);
        Assert.Equal("-:-- / -:--", idle.End?.Value);
        Assert.Equal(ColourRole.TextDisabled, idle.End?.Role);
        Assert.All(idle.Controls, c => Assert.False(c.Enabled));
        Assert.Equal(3, idle.Controls.Count);
        Assert.False(idle.Slider!.Enabled);
        Assert.Equal(0, idle.Slider.Percent);

        // Without the line under it, why stands in the title's place.
        var bare = MusicFace.Item(MusicStyle.Strip, Without(MusicPart.Artist, MusicPart.Album), NowPlaying.Of(MusicState.NoSession), TimeSpan.Zero, true, None);
        Assert.Equal(MusicRules.StatusMessage(MusicState.NoSession), bare.Title);
    }

    [Fact]
    public void S16510_the_times_are_held_to_the_tracks_template()
    {
        // WR-15: the value's room is the template's, so the times never move as the seconds go by.
        Assert.Equal("8:88 / 8:88", MusicFace.Held("8:88", All).Value);
        Assert.Equal("8:88", MusicFace.Held("8:88", Without(MusicPart.Length)).Value);
        Assert.True(MusicFace.ValueWidth(ItemBase.Row, MusicPlan.WidestTemplate, All) > MusicFace.ValueWidth(ItemBase.Row, "8:88", All));
        Assert.True(MusicFace.ValueWidth(ItemBase.Thin, "8:88", All) < MusicFace.ValueWidth(ItemBase.Row, "8:88", All));
        Assert.Equal(0, MusicFace.ValueWidth(ItemBase.Row, "8:88", Without(MusicPart.Elapsed, MusicPart.Length)));
    }

    [Theory]
    [InlineData(MusicStyle.Side, 60)]
    [InlineData(MusicStyle.Strip, 30)]
    public void S17103_the_card_is_its_bases_one_item_tall_and_holds_the_widest_times_and_the_transport(MusicStyle style, double height)
    {
        // Owner, 2026-11-23: the height "limited to not exceed where the spacings at the bottom or top are not the same as they
        // are in the other widgets": the base's item is as tall as it is, whatever the width.
        var sizing = MusicFace.Sizing(style, All);
        Assert.True(sizing.KeepsHeight);
        Assert.Equal((height, height, height), (sizing.Min.Height, sizing.Natural.Height, sizing.Max.Height));
        Assert.Empty(sizing.Problems());
        var on = MusicFace.Base(style);
        var transport = BaseStyles.Beside(ItemControls.Place(on, 3), 3);
        Assert.True(sizing.Min.Width >= MusicFace.ValueWidth(on, MusicPlan.WidestTemplate, All) + transport + ItemSliders.Least + (2 * FamilySpace.Inset));

        // A part hidden never widens the card.
        foreach (var hidden in PartRules.All<MusicPart>())
        {
            var less = MusicFace.Sizing(style, Without(hidden));
            Assert.True(less.Min.Width <= sizing.Min.Width && less.Natural.Width <= sizing.Natural.Width, $"{style} -{hidden}");
        }
    }
}
