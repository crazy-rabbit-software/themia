using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Themia.App.Services;
using Xunit;

namespace Themia.Widget.Music.Tests;

/// <summary>[S-20874] [S-20875] Stacked and Full art at every size: the track wins, the cover alone is the last form.</summary>
public sealed class MusicFormsTests
{
    private static List<MusicPart> All => [.. PartRules.All<MusicPart>()];

    private static MusicPlace At(MusicStyle style, double width, double height) => MusicForms.Fit(style, All, width, height);

    [Theory]
    [InlineData(MusicStyle.Stacked, PictureItemAt.Under)]
    [InlineData(MusicStyle.FullArt, PictureItemAt.Over)]
    public void S20874_a_new_card_is_every_part_on_the_row_at_scale_1(MusicStyle style, PictureItemAt at)
    {
        var card = MusicFace.Card(style, All).Natural;
        var place = At(style, card.Width, card.Height);
        Assert.Equal((All.Count, 1.0), (place.Parts.Count, place.Scale));
        Assert.Equal((ItemBase.Row, at, 60.0), (place.Spec.Item, place.Spec.At, place.Spec.ItemRoom));
    }

    /// <summary>What the lone row makes of the box a card gives it: an ordinary track is never cut in its title, whichever parts the user shows.</summary>
    [Theory]
    [InlineData(MusicStyle.Stacked, false)]
    [InlineData(MusicStyle.Stacked, true)]
    [InlineData(MusicStyle.FullArt, false)]
    [InlineData(MusicStyle.FullArt, true)]
    public void S20879_the_row_draws_the_title_whole_in_the_room_the_card_gives_it(MusicStyle style, bool pressed)
    {
        MusicPart[] shown = pressed ? [MusicPart.Title, MusicPart.Artist, MusicPart.Album, MusicPart.Previous, MusicPart.PlayPause, MusicPart.Next] : [.. All];
        var failed = new List<string>();
        for (var width = 20; width <= 800; width += width < 240 ? 20 : 80)
        {
            for (var height = 20; height <= 800; height += height < 240 ? 20 : 80)
            {
                var place = MusicForms.Fit(style, shown, width, height);
                if (place.Spec.Item != ItemBase.Row || PictureLayout.Lay(place.Spec, width, height).Item is not { } room)
                {
                    continue;
                }

                var at = place.Spec.ItemFit;
                var (across, down) = at is { } box ? (box.Width, box.Height) : (room.Width, room.Height);
                var fit = RowForms.Fit(Sample(place.Parts), at is { Whole: true } ? 1000 : across, down);
                var drawn = fit.Scale * (at?.Scale ?? 1);
                var rest = fit.Across && place.Spec.Controls > 0 ? FamilySpace.S3 + ItemControls.SlotWidth(place.Spec.Controls) : 0;
                if (drawn * 14 < ScaleFloor.Text - 0.05 || (!fit.Wraps && fit.Scale * (102 + rest) > across - (2 * FamilySpace.LeastInset)) || fit is { Title: false, Form: not RowForm.Bare }
                    || (place.Parts.Contains(MusicPart.PlayPause) && !fit.Controls))
                {
                    failed.Add($"{width}x{height}: {fit.Form} at {drawn:0.00}, wraps {fit.Wraps}, box {across:0}x{down:0}");
                }
            }
        }

        Assert.True(failed.Count == 0, $"{failed.Count}: {string.Join("; ", failed.Take(12))}");
    }

    /// <summary>"Northern Lights" of the Aurora Quartet as the row measures it.</summary>
    private static RowParts Sample(IReadOnlyCollection<MusicPart> parts)
    {
        var second = parts.Contains(MusicPart.Artist);
        var buttons = parts.Count(p => p is MusicPart.Previous or MusicPart.PlayPause or MusicPart.Next);
        var times = parts.Contains(MusicPart.Elapsed);
        return new RowParts
        {
            Title = 102,
            Subtitle = second ? 160 : 0,
            Inline = second && parts.Contains(MusicPart.Bar),
            End = times ? 72 : 0,
            EndHeight = times ? 20 : 0,
            EndText = times ? 14 : 0,
            Controls = ItemControls.SlotWidth(buttons),
            ControlsHeight = buttons > 0 ? ItemControls.SlotSquare : 0,
            Slider = parts.Contains(MusicPart.Bar) ? ItemSliders.Least : 0,
            Line = 36,
            Wrapped =
            [
                new RowWrap(64, 63, 40, second ? 64 : 0, second ? 48 : 0), new RowWrap(96, 63, 40, second ? 90 : 0, second ? 32 : 0),
                new RowWrap(144, 102, 20, second ? 90 : 0, second ? 32 : 0), new RowWrap(192, 102, 20, second ? 160 : 0, second ? 16 : 0),
            ],
        };
    }

    [Fact]
    public void S20879_the_times_leave_first_then_the_buttons_the_progress_and_the_artist_and_the_title_last()
    {
        var sets = MusicForms.Sets(All);
        Assert.Equal(6, sets.Count);
        int First(MusicPart part) => sets.ToList().FindIndex(s => !s.Contains(part));
        Assert.Equal([1, 2, 3, 4, 5, -1], new[] { MusicPart.Elapsed, MusicPart.Next, MusicPart.PlayPause, MusicPart.Bar, MusicPart.Artist, MusicPart.Title }.Select(First));
        for (var i = 1; i < sets.Count; i++)
        {
            Assert.Subset(sets[i - 1].ToHashSet(), sets[i].ToHashSet());
        }
    }

    [Theory]
    [InlineData(MusicStyle.Stacked)]
    [InlineData(MusicStyle.FullArt)]
    public void S20874_the_least_card_is_the_cover_alone_and_a_strip_has_the_title_beside_it(MusicStyle style)
    {
        Assert.Same(PictureSpec.Bare, At(style, 20, 20).Spec);
        var strip = At(style, 600, 20);
        Assert.Equal((PictureItemAt.Beside, 580.0), (strip.Spec.At, strip.Spec.ItemRoom));
        Assert.Contains(MusicPart.Title, strip.Parts);
        Assert.DoesNotContain(MusicPart.PlayPause, strip.Parts);
    }

    [Theory]
    [InlineData(60, 36)]
    [InlineData(120, 74)]
    [InlineData(200, 120)]
    [InlineData(383, 324)]
    [InlineData(800, 710)]
    public void S20875_the_glyph_stands_clear_of_the_foot_and_in_the_middle_where_it_can(double height, double clear)
    {
        var size = MusicForms.GlyphSize(height, clear);
        var lift = MusicForms.GlyphLift(height, clear, size);
        Assert.InRange((height / 2) - lift + (size / 2), 0, clear);
        Assert.InRange((height / 2) - lift - (size / 2), 0, clear);
        Assert.Equal(height > 300, lift == 0);
    }

    /// <summary>The part sets a user can leave: all of them, and the ones with something switched off.</summary>
    public static TheoryData<MusicStyle, MusicPart[]> Settings()
    {
        var data = new TheoryData<MusicStyle, MusicPart[]>();
        MusicPart[] texts = [MusicPart.Title, MusicPart.Artist, MusicPart.Album];
        MusicPart[] buttons = [MusicPart.Previous, MusicPart.PlayPause, MusicPart.Next];
        foreach (var style in new[] { MusicStyle.Stacked, MusicStyle.FullArt })
        {
            foreach (var set in new MusicPart[][]
            {
                [.. All], [.. All.Where(p => p != MusicPart.Cover)], [.. texts, .. buttons], [MusicPart.Cover, .. texts, .. buttons], [MusicPart.Title], buttons,
                [MusicPart.PlayPause], [MusicPart.Elapsed, MusicPart.Bar, MusicPart.Length], [MusicPart.Cover, .. buttons], [MusicPart.Cover, MusicPart.Title], [MusicPart.Artist, .. buttons],
            })
            {
                data.Add(style, set);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Settings))]
    public void S20879_a_larger_box_never_shows_less_and_the_title_is_never_cut(MusicStyle style, MusicPart[] shown)
    {
        const int Step = 10;
        const int Most = 80;
        var at = new MusicPlace[Most + 1, Most + 1];
        var title = Math.Ceiling(FamilyType.EstimateWidth(FamilyType.Body, MusicFace.OrdinaryName));
        for (var w = 2; w <= Most; w++)
        {
            for (var h = 2; h <= Most; h++)
            {
                var place = at[w, h] = MusicForms.Fit(style, shown, w * Step, h * Step);
                var box = $"{w * Step}x{h * Step}";
                if (w > 2)
                {
                    Assert.True(at[w - 1, h].Parts.All(place.Parts.Contains), $"{box} lost a part of the narrower");
                }

                if (h > 2)
                {
                    Assert.True(at[w, h - 1].Parts.All(place.Parts.Contains), $"{box} lost a part of the lower");
                }

                if (place.Spec.ItemFit is not { } fit)
                {
                    continue;
                }

                // Its texts and glyphs read, and it lies in its room with its cover left.
                Assert.True(place.Scale * FamilyType.Body.FontSize >= ScaleFloor.Text - 1e-3, $"{box}: {place.Scale}");
                Assert.True(place.Spec.Controls == 0 || place.Scale * (place.Spec.Item == ItemBase.Thin ? ItemControls.Square : ItemControls.SlotSquare) / 2 >= ScaleFloor.Glyph - 1e-3, $"{box}: {place.Scale}");
                var lay = PictureLayout.Lay(place.Spec, w * Step, h * Step);
                Assert.True(fit.Width * fit.Scale <= lay.Item!.Value.Width + 1e-3 && fit.Height * fit.Scale <= lay.Item.Value.Height + 1e-3, $"{box}: over its room");
                Assert.Equal(shown.Contains(MusicPart.Cover), lay.Picture.Width * lay.Picture.Height > 1);

                // A stack's box is too narrow for the row's own line, which would put the buttons beside a cut title.
                if (double.IsFinite(fit.Width) && fit.Height > 60 && place.Parts.Contains(MusicPart.Title) && place.Spec.Controls == 3)
                {
                    var stack = FamilySpace.Within(fit.Height);
                    Assert.True(FamilySpace.Within(fit.Width) / (RowForms.NameLeast + FamilySpace.S3 + ItemControls.SlotWidth(3)) < stack / (stack + FamilySpace.S3), $"{box}: the row's line takes the stack");
                }

                // What stands on the title's line leaves it an ordinary title whole.
                var stacked = double.IsFinite(fit.Width) && fit.Height > 60;
                var beside = stacked ? 0 : (place.Spec.Controls > 0 ? FamilySpace.S3 + (place.Spec.Item == ItemBase.Thin ? ItemControls.Width(place.Spec.Controls) : ItemControls.SlotWidth(place.Spec.Controls)) : 0)
                    + (place.Spec.Shape.End ? FamilySpace.S3 + MusicFace.ValueWidth(MusicFace.WidestTemplate, place.Parts) : 0);
                Assert.True(!place.Parts.Contains(MusicPart.Title) || (FamilySpace.Within(fit.Width) * fit.Scale / place.Scale) - beside >= title - 1e-3, $"{box}: the title is cut");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Settings))]
    public void S20881_no_button_stands_without_a_name_the_user_shows(MusicStyle style, MusicPart[] shown)
    {
        var named = shown.Any(p => p is MusicPart.Title or MusicPart.Artist or MusicPart.Album);
        for (var width = 20; width <= 800; width += 20)
        {
            for (var height = 20; height <= 800; height += 20)
            {
                var place = MusicForms.Fit(style, shown, width, height);
                Assert.True(place.Spec.Item is null || !named || place.Parts.Any(p => p is MusicPart.Title or MusicPart.Artist or MusicPart.Album), $"{width}x{height}");
                Assert.Subset(shown.ToHashSet(), place.Parts.ToHashSet());
            }
        }
    }

    [Fact]
    public void S20879_both_styles_show_the_same_parts_in_the_same_box()
    {
        for (var width = 20; width <= 800; width += 20)
        {
            for (var height = 20; height <= 800; height += 20)
            {
                Assert.Equal(At(MusicStyle.Stacked, width, height).Parts, At(MusicStyle.FullArt, width, height).Parts);
            }
        }
    }

    [Theory]
    [InlineData(MusicState.Idle)]
    [InlineData(MusicState.NoSession)]
    public void S20882_nothing_playing_is_said_in_the_title_without_a_reading_before_it(MusicState state)
    {
        var act = new MusicActions(() => { }, () => { }, () => { }, _ => { }, _ => { });
        foreach (var style in new[] { MusicStyle.Stacked, MusicStyle.FullArt })
        {
            var item = MusicFace.Item(style, All, NowPlaying.Of(state), TimeSpan.Zero, false, act);
            Assert.Equal(MusicRules.StatusMessage(MusicState.Idle), item.Title);
            Assert.True(string.IsNullOrWhiteSpace(item.Subtitle));
            Assert.Equal(MusicRules.StatusMessage(state), item.Tooltip);
        }
    }

    [Theory]
    [InlineData(20, 20, 0)]
    [InlineData(30, 30, 1)]
    [InlineData(40, 40, 1)]
    [InlineData(90, 30, 1)]
    [InlineData(100, 30, 3)]
    [InlineData(110, 100, 3)]
    public void S20881_buttons_alone_show_as_soon_as_they_read(double width, double height, int buttons)
        => Assert.Equal(buttons, MusicForms.Fit(MusicStyle.Stacked, [MusicPart.Previous, MusicPart.PlayPause, MusicPart.Next], width, height).Spec.Controls);

    [Fact]
    public void S20874_a_part_hidden_is_in_no_form_and_buttons_alone_still_show()
    {
        List<MusicPart> buttons = [MusicPart.Cover, MusicPart.PlayPause];
        var place = MusicForms.Fit(MusicStyle.Stacked, buttons, 200, 200);
        Assert.Equal(1, place.Spec.Controls);
        Assert.Same(PictureSpec.Bare, MusicForms.Fit(MusicStyle.Stacked, buttons, 20, 20).Spec);
        Assert.Same(PictureSpec.Bare, MusicForms.Fit(MusicStyle.Stacked, [MusicPart.Cover], 400, 400).Spec);
    }

    [Theory]
    [InlineData("Northern Lights", "NL")]
    [InlineData("  (Intro) to nothing", "IT")]
    [InlineData("solo", "S")]
    [InlineData("...", "")]
    [InlineData(null, "")]
    public void S20875_a_cover_that_is_missing_reads_as_the_titles_first_letters(string? title, string letters)
        => Assert.Equal(letters, MusicForms.Letters(title));

    [Fact]
    public void S20875_the_music_glyph_keeps_its_size_on_a_new_card_and_fits_the_least()
    {
        Assert.Equal(32, MusicForms.GlyphSize(383, 383));
        Assert.Equal(12, MusicForms.GlyphSize(20, 20));
        Assert.True(MusicForms.GlyphSize(800, 800) > 100);
    }
}
