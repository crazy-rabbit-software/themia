using Themia.App.Services;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Picture;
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
        // [S-16522] With no cover Stacked and Full art have no picture: the row item alone.
        Assert.True(MusicFace.OnBase(MusicStyle.Stacked, Without(MusicPart.Cover)));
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
        Assert.Equal((ItemEndKind.Text, ColourRole.TextSecondary), (item.End?.Kind, item.End?.Role));
        Assert.True(item.End?.Holds);
        var slider = Assert.IsType<ItemSlider>(item.Slider);
        Assert.InRange(slider.Percent, 33.3, 33.4);
        Assert.True(slider.Enabled);
        Assert.True(slider.KeepsSubtitle);
        Assert.Equal(MusicFace.SeekStep, slider.Step);
        Assert.True(slider.NameWhole);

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
        Assert.True(MusicFace.ValueWidth(MusicFace.WidestTemplate, All) > MusicFace.ValueWidth("8:88", All));
        Assert.Equal(0, MusicFace.ValueWidth("8:88", Without(MusicPart.Elapsed, MusicPart.Length)));
    }

    [Theory]
    [InlineData(MusicStyle.Side, 60)]
    [InlineData(MusicStyle.Strip, 30)]
    public void S16518_the_card_is_its_bases_one_item_tall_and_holds_the_widest_times_and_the_transport(MusicStyle style, double height)
    {
        // Owner, 2026-11-23: the height "limited to not exceed where the spacings at the bottom or top are not the same as they
        // are in the other widgets": the base's item is as tall as it is, whatever the width.
        var sizing = MusicFace.Sizing(style, All);
        Assert.True(sizing.KeepsHeight);
        Assert.Equal((StretchRoom.Standard, null), (sizing.Room, sizing.Shape));
        Assert.Equal((height, height, height), (sizing.Min.Height, sizing.Natural.Height, sizing.Max.Height));
        Assert.Empty(sizing.Problems());
        var on = MusicFace.Base(style);
        var transport = BaseStyles.Beside(ItemControls.Place(on, 3), 3);
        Assert.True(MusicFace.Need(style, All) >= MusicFace.ValueWidth(MusicFace.WidestTemplate, All) + transport + ItemSliders.Least + (2 * FamilySpace.Inset));

        // A part hidden never widens the card.
        foreach (var hidden in PartRules.All<MusicPart>())
        {
            var less = MusicFace.Sizing(style, Without(hidden));
            Assert.True(MusicFace.Need(style, Without(hidden)) <= MusicFace.Need(style, All) && less.Natural.Width <= sizing.Natural.Width, $"{style} -{hidden}");
        }
    }

    [Fact]
    public void S16520_the_line_is_ordinary_names_in_the_lines_type()
    {
        Assert.Equal(Math.Ceiling(FamilyType.EstimateWidth(FamilyType.Body, 3 * MusicFace.OrdinaryName) + FamilySpace.S2), MusicFace.Line(All));
        Assert.Equal(Math.Ceiling(FamilyType.EstimateWidth(FamilyType.Body, MusicFace.OrdinaryName)), MusicFace.Line(Without(MusicPart.Artist, MusicPart.Album)));
        Assert.Equal(0, MusicFace.Line(Without(MusicPart.Title, MusicPart.Artist, MusicPart.Album)));

        // The sample's title, artist and album are an ordinary track's; the long state's are not.
        static double Ems(string text) => HeroFit.Ems(text) * FamilyType.Body.FontSize;
        Assert.True(Ems("Northern Lights") + FamilySpace.S2 + Ems("Aurora Quartet · Long Winter") <= MusicFace.Line(All));
        Assert.True(Ems("Northern Lights") + FamilySpace.S2 + Ems("Aurora Quartet") <= MusicFace.Line(Without(MusicPart.Album)));
        Assert.True(Ems("Variations on a Theme That Keeps Going Long After the Card Ends") > MusicFace.Line(All));
    }

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Strip)]
    public void S16520_the_natural_holds_the_line_whole_past_the_full_least(MusicStyle style)
    {
        var on = MusicFace.Base(style);
        var sizing = MusicFace.Sizing(style, All);
        var start = FamilySpace.ColumnGap * 8;
        var end = MusicFace.ValueWidth(MusicFace.WidestTemplate, All) + BaseStyles.Beside(ItemControls.Place(on, 3), 3);
        var face = ItemBases.Face(on, MusicFace.Shape(style, All), start, end);
        Assert.Equal(face.Min.Width, MusicFace.Need(style, All));

        var line = MusicFace.Line(All);
        var whole = on == ItemBase.Thin ? ItemSliders.NameFirstMiddle(line) : Math.Max(line, ItemSliders.Least);
        Assert.Equal(Math.Ceiling(face.Min.Width + whole - ItemSliders.Middle(on, true, start)), sizing.Natural.Width);
        Assert.True(sizing.Max.Width >= sizing.Natural.Width);

        // On the thin row the name goes first: at the natural it has the whole line beside the slider's least.
        if (on == ItemBase.Thin)
        {
            Assert.Equal(line, ItemSliders.NameFirst(whole, line).Name);
        }
    }

    [Theory]
    [InlineData(MusicStyle.Side, 226)]
    [InlineData(MusicStyle.Strip, 327)]
    public void S16521_as_the_row_narrows_the_times_give_way_first_then_previous_and_next_the_least_no_more_than_before(MusicStyle style, double before)
    {
        var sizing = MusicFace.Sizing(style, All);
        Assert.InRange(sizing.Min.Width, ItemLayout.LeastWidth, before);
        Assert.Equal(sizing.Min.Width, MusicFace.Need(style, MusicFace.Fit(style, All, sizing.Min.Width)));

        // Wide enough for all: nothing gives way.
        Assert.Equal(All, MusicFace.Fit(style, All, MusicFace.Need(style, All)));

        // Just under it the times go first, the transport whole.
        var noTimes = Without(MusicPart.Elapsed, MusicPart.Length);
        Assert.Equal(noTimes, MusicFace.Fit(style, All, MusicFace.Need(style, All) - 1));

        // Under that previous and next; play/pause, the title, the slider stay.
        var least = MusicFace.Fit(style, All, MusicFace.Need(style, noTimes) - 1);
        Assert.Equal(Without(MusicPart.Elapsed, MusicPart.Length, MusicPart.Previous, MusicPart.Next), least);
        Assert.Equal(least, MusicFace.Fit(style, All, 1));

        // Never a step that leaves nothing to draw; no width yet: everything.
        Assert.Equal([MusicPart.Previous, MusicPart.Next], MusicFace.Fit(style, [MusicPart.Previous, MusicPart.Next], 1));
        Assert.Equal(All, MusicFace.Fit(style, All, double.NaN));
    }

    [Fact]
    public void S16521_a_cover_alone_has_nothing_to_give_way()
    {
        Assert.Equal([MusicPart.Cover], MusicFace.Fit(MusicStyle.Stacked, [MusicPart.Cover], 1));
    }

    [Fact]
    public void S16510_a_times_template_is_the_tracks_length_with_every_figure_an_8()
    {
        Assert.Equal("8:88", MusicFace.TimeTemplate(TimeSpan.FromSeconds(222)));
        Assert.Equal("88:88", MusicFace.TimeTemplate(TimeSpan.FromMinutes(12)));
        Assert.Equal("8:88:88", MusicFace.TimeTemplate(TimeSpan.FromSeconds(3750)));
        Assert.Equal("88:88", MusicFace.TimeTemplate(TimeSpan.Zero));
        Assert.Equal("8:88:88", MusicFace.WidestTemplate);
    }

    [Fact]
    public void S16522_stacked_puts_the_side_item_under_the_cover_and_full_art_over_its_foot()
    {
        var stacked = MusicFace.Picture(MusicStyle.Stacked, All);
        var full = MusicFace.Picture(MusicStyle.FullArt, All);
        Assert.Equal((ItemBase.Row, PictureItemAt.Under), (stacked.Item, stacked.At));
        Assert.Equal((ItemBase.Row, PictureItemAt.Over), (full.Item, full.At));
        Assert.False(stacked.Chip);

        // One item: the Side's, without its lead (the cover is the picture), its parts and its transport.
        Assert.Equal(MusicFace.Shape(MusicStyle.Side, All) with { Lead = false }, stacked.Shape);
        Assert.Equal(3, stacked.Controls);
        Assert.True(stacked.Titled);

        // A part hidden is none of the item's.
        Assert.Equal(1, MusicFace.Picture(MusicStyle.FullArt, Without(MusicPart.Previous, MusicPart.Next)).Controls);
        Assert.False(MusicFace.Picture(MusicStyle.Stacked, Without(MusicPart.Bar)).Shape.Slider);
    }

    [Theory]
    [InlineData(MusicStyle.Stacked, 190)]
    [InlineData(MusicStyle.FullArt, 169)]
    public void S16523_the_picture_cards_least_is_the_items_own_no_more_than_before_its_height_stopping_where_the_cover_is_square(MusicStyle style, double before)
    {
        var card = MusicFace.Card(style, All);
        Assert.Equal(MusicFace.Least(style, All), card.Min.Width);
        Assert.True(card.Min.Width <= before, $"{card.Min.Width}");
        Assert.Equal(StretchRoom.Face, card.Room);

        // The cover square at every width: the item under it adds its height (Stacked), over it nothing (Full art).
        var under = style == MusicStyle.Stacked ? PictureLayout.ItemHeight(MusicFace.Picture(style, All)) : 0;
        Assert.Equal(400 + under, card.MostHeight(400), 6);
        Assert.Equal(card.Natural.Width + under, card.Natural.Height);

        // The natural holds every part at its least and an ordinary title whole.
        Assert.True(card.Natural.Width >= MusicFace.Need(style, All));
    }

    [Theory]
    [InlineData(MusicStyle.Stacked)]
    [InlineData(MusicStyle.FullArt)]
    public void S16521_on_the_picture_the_item_gives_way_as_the_sides_does(MusicStyle style)
    {
        var least = MusicFace.Card(style, All).Min.Width;
        Assert.Equal(All, MusicFace.Fit(style, All, MusicFace.Need(style, All)));
        Assert.Equal(Without(MusicPart.Elapsed, MusicPart.Length, MusicPart.Previous, MusicPart.Next), MusicFace.Fit(style, All, least));
    }

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Stacked)]
    [InlineData(MusicStyle.FullArt)]
    [InlineData(MusicStyle.Strip)]
    public void S16507_a_cover_alone_is_the_picture_base_bare_a_square_of_160_down_to_the_least_widget(MusicStyle style)
    {
        Assert.Same(PictureSpec.Bare, MusicFace.Picture(style, [MusicPart.Cover]));
        var card = MusicFace.Card(style, [MusicPart.Cover]);
        Assert.Equal((160.0, 160.0), (card.Natural.Width, card.Natural.Height));
        Assert.Equal((WidgetSizing.LeastScaled, WidgetSizing.LeastScaled), (card.Min.Width, card.Min.Height));
        Assert.Equal(StretchRoom.Picture, card.Room);
    }

    [Theory]
    [InlineData(MusicStyle.Stacked, 60)]
    [InlineData(MusicStyle.FullArt, 0)]
    public void S16524_at_its_least_width_the_cover_is_whole_in_its_shape(MusicStyle style, double under)
    {
        var card = MusicFace.Card(style, All);
        Assert.Equal(card.Min.Width + under, card.Min.Height);
        Assert.Equal(under, PictureLayout.ItemHeight(MusicFace.Picture(style, All)) * (style == MusicStyle.Stacked ? 1 : 0));

        // Wider, the card may stand shorter than its shape, never under the least height.
        Assert.Equal(new SizeDip(400, card.Min.Height), card.Fit(new SizeDip(400, 100)));
    }
    /// <summary>Every set of parts with something besides the cover (1023 of them).</summary>
    private static IEnumerable<List<MusicPart>> Sets()
    {
        var parts = PartRules.All<MusicPart>().ToList();
        for (var mask = 1; mask < 1 << parts.Count; mask++)
        {
            var set = parts.Where((_, i) => (mask & (1 << i)) != 0).ToList();
            if (set.Any(p => p != MusicPart.Cover))
            {
                yield return set;
            }
        }
    }

    [Theory]
    [InlineData(MusicStyle.Side, 60)]
    [InlineData(MusicStyle.Stacked, 60)]
    [InlineData(MusicStyle.FullArt, 60)]
    [InlineData(MusicStyle.Strip, 30)]
    public void S16525_every_part_combination_stands_one_row_tall(MusicStyle style, double height)
    {
        // WR-11, WR-19: the row item is 60 (the thin row 30) whatever parts are shown; a part hidden never makes it shorter.
        foreach (var shown in Sets())
        {
            // The item's box as its base lays it (the list's one size, on the grid).
            var shape = MusicFace.Shape(style, shown);
            Assert.True(height == ItemBases.Size(MusicFace.Base(style), shape, ItemGrid.Default()).Height, $"{style} {string.Join(",", shown)} item");
            if (MusicFace.OnBase(style, shown))
            {
                var card = MusicFace.Card(style, shown);
                Assert.True((height, height, height) == (card.Min.Height, card.Natural.Height, card.Max.Height), $"{style} {string.Join(",", shown)} card {card.Natural.Height}");
            }
            else
            {
                Assert.True(height == PictureLayout.ItemHeight(MusicFace.Picture(style, shown)), $"{style} {string.Join(",", shown)} picture item");
            }
        }
    }

    [Fact]
    public void S16525_the_row_keeps_the_lines_room_but_draws_no_subtitle_where_none_shows()
    {
        // The room is the shape's; the item has no subtitle to draw (the play button alone, the title alone).
        Assert.True(MusicFace.Shape(MusicStyle.Side, [MusicPart.PlayPause]).Subtitle);
        Assert.Equal(string.Empty, MusicFace.Item(MusicStyle.Side, [MusicPart.Title], Track, TimeSpan.Zero, true, None).Subtitle);
        Assert.Equal(string.Empty, MusicFace.Item(MusicStyle.Side, [MusicPart.PlayPause], Track, TimeSpan.Zero, true, None).Title);
    }

    [Fact]
    public void S16509_full_art_lights_its_item_over_the_cover_every_other_style_the_card()
    {
        // WR-13, WR-92 ([S-18721]): the cover hides the card's own light, so Full art lights the item over its foot.
        Assert.True(MusicFace.LightsFoot(MusicStyle.FullArt, All));
        Assert.True(MusicFace.LightsFoot(MusicStyle.FullArt, [MusicPart.Cover, MusicPart.PlayPause]));
        Assert.False(MusicFace.LightsFoot(MusicStyle.Stacked, All));
        Assert.False(MusicFace.LightsFoot(MusicStyle.Side, All));
        Assert.False(MusicFace.LightsFoot(MusicStyle.Strip, All));

        // No cover: the row item alone on its base, the card lights; a cover alone has no item.
        Assert.False(MusicFace.LightsFoot(MusicStyle.FullArt, Without(MusicPart.Cover)));
        Assert.False(MusicFace.LightsFoot(MusicStyle.FullArt, [MusicPart.Cover]));
    }
}
