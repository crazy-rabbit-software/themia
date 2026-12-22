using Themia.Sdk.Bases.Head;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Mixer.Tests;

/// <summary>[S-19760]..[S-19762] [S-11309] The mixer as a list of the Volume's item: its styles' cards, an app's item, its states.</summary>
public sealed class MixerItemsTests
{
    private static readonly MixerRow Spotify = new("s", "Spotify", @"C:\Spotify.exe", 0.62, false, true, false, 1);

    private static Item Of(MixerRow row, bool dimmed = false, bool icons = true, Action? mute = null)
        => MixerItems.Item(row, dimmed, icons, mute ?? (() => { }), _ => { }, _ => { });

    [Fact]
    public void S19760_thin_rows_by_default_or_row_items_their_rows_their_bases_heights()
    {
        Assert.Equal(MixerStyle.Thin, new MixerConfig().Style);
        Assert.Equal(ItemStyle.ColumnList, new MixerConfig().Arrangement);
        Assert.Equal(ItemStyle.List, new MixerConfig { Style = MixerStyle.Row }.Arrangement);

        var thin = MixerLayout.Sizing(new MixerConfig());
        var row = MixerLayout.Sizing(new MixerConfig { Style = MixerStyle.Row });

        // A new mixer of four apps is 300 x 120, as it was.
        Assert.Equal((30.0, 300.0, 120.0), (thin.Min.Height, thin.Natural.Width, thin.Natural.Height));
        Assert.Equal((60.0, 240.0), (row.Min.Height, row.Natural.Height));

        // [S-19744] Never narrower than an app's lead, the start of its name, the slider's least travel and the mute; no value.
        Assert.Equal(Themia.Sdk.Bases.ItemSliders.ListLeast(ItemStyle.ColumnList, MixerItems.Shape), thin.Min.Width);
        Assert.False(MixerItems.Shape.End);
        Assert.Equal(1, MixerItems.Shape.Controls);
        Assert.Empty(row.Problems());
        Assert.Empty(thin.Problems());

        // [S-20415] The head over them.
        var card = new MixerModule().Descriptor.Sizing(new MixerConfig());
        Assert.Equal((HeadLayout.NaturalBand + 30, HeadLayout.NaturalBand + 120), (card.Min.Height, card.Natural.Height));
    }

    [Fact]
    public void S20415_the_rolled_up_head_counts_the_apps_playing_each_once()
    {
        AudioSessionInfo[] sessions =
        [
            new("1", "browser", "Browser", null, 1, false, true, false),
            new("2", "browser", "Browser", null, 1, false, true, false),
            new("3", "player", "Player", null, 1, true, true, false),
            new("4", "chat", "Chat", null, 1, false, false, false),
            new("5", "system", "", null, 1, false, true, true),
        ];
        Assert.Equal(2, MixerItems.Playing(sessions));
        Assert.Equal(0, MixerItems.Playing([]));
    }

    [Fact]
    public void S20415_its_head_is_copied_and_repaired()
    {
        var config = new MixerConfig { Head = new HeadConfig { Place = (HeadPlace)9, RollUp = true, Title = "Mine" } };
        Assert.Single(config.Repair());
        var copy = Assert.IsType<MixerConfig>(config.Clone());
        Assert.Equal((HeadPlace.Top, true, "Mine"), (copy.Head.Place, copy.Head.RollUp, copy.Head.Title));
        Assert.NotSame(config.Head, copy.Head);
    }

    [Fact]
    public void S19760_the_style_is_copied_and_offers_no_lines()
    {
        var copy = (MixerConfig)new MixerConfig { Style = MixerStyle.Row }.Clone();

        Assert.Equal(MixerStyle.Row, copy.Style);
        Assert.False(((IKitRows)copy).OffersLines);
        Assert.Equal(2, ((IStyled)copy).Styles.Count);
    }

    [Fact]
    public void S2771_an_app_is_its_icon_its_name_its_slider_and_its_mute_button_and_no_number()
    {
        var muted = 0;
        var item = Of(Spotify, mute: () => muted++);

        Assert.Equal("Spotify", item.Title);
        Assert.Equal(@"C:\Spotify.exe", item.Lead!.Key);
        Assert.Null(item.Lead.Press);
        Assert.Null(item.End);
        Assert.Equal(62, item.Slider!.Percent);
        Assert.Empty(item.Subtitle);
        Assert.False(item.Muted);

        // The mute: one icon button at the item's end, its glyph the level's band.
        var button = Assert.Single(item.Controls);
        Assert.Equal((Glyphs.Volume2, Str.Mixer_Mute.Text()), (button.Glyph, button.Name));
        Assert.True(button.Quiet);
        button.Run();
        Assert.Equal(1, muted);

        // App icons off: the glyph leads, still no button.
        Assert.Null(Of(Spotify, icons: false).Lead!.Key);
        Assert.Null(Of(Spotify, icons: false).Lead!.Press);
    }

    [Fact]
    public void S2771_muted_the_mute_is_crossed_out_the_slider_at_0_and_the_icon_stays()
    {
        var item = Of(Spotify with { Muted = true });

        Assert.Equal(Glyphs.Apps, item.Lead!.Glyph);
        Assert.Equal(@"C:\Spotify.exe", item.Lead.Key);
        Assert.Equal(0, item.Slider!.Percent);
        Assert.Equal((Glyphs.Mute, Str.Mixer_Unmute.Text()), (item.Controls[0].Glyph, item.Controls[0].Name));
        Assert.Null(item.End);
    }

    [Fact]
    public void S19761_a_quiet_app_is_secondary_and_says_so_and_a_nameless_one_is_unknown()
    {
        var quiet = Of(Spotify with { Active = false }, dimmed: true);
        Assert.True(quiet.Muted);
        Assert.Contains("Spotify", quiet.Tooltip, StringComparison.Ordinal);

        Assert.Equal(MixerStr.Mixer_UnknownApp.Text(), Of(Spotify with { Name = "" }).Title);
        Assert.Equal(MixerStr.Mixer_SystemSounds.Text(), Of(Spotify with { IsSystem = true }).Title);
        Assert.Null(Of(Spotify with { IsSystem = true }).Lead!.Key);
    }

    [Fact]
    public void S19761_its_menu_is_mute_then_reset()
    {
        Assert.Equal(2, MixerItems.Menu(Spotify, () => { }, () => { }).Count);
        Assert.Equal(Str.Mixer_Unmute.Text(), MixerItems.Menu(Spotify with { Muted = true }, () => { }, () => { })[0].Text);
    }

    [Fact]
    public void S19762_no_device_is_a_problem_nothing_playing_is_empty()
    {
        Assert.Equal((StatusKind.Problem, "No output device"), (MixerItems.State("No output device").Kind, MixerItems.State("No output device").Sentence));
        Assert.Equal((StatusKind.Empty, MixerStr.Mixer_Empty.Text()), (MixerItems.State(null).Kind, MixerItems.State(null).Sentence));
    }

    [Fact]
    public void S11309_the_quiet_apps_fill_the_rows_left_and_none_while_nothing_plays()
    {
        Assert.Equal(2, MixerLayout.Quiet(4, 2, 5));
        Assert.Equal(1, MixerLayout.Quiet(4, 2, 1));
        Assert.Equal(0, MixerLayout.Quiet(4, 6, 3));
        Assert.Equal(0, MixerLayout.Quiet(4, 0, 3));
    }

    [Fact]
    public void S20025_the_rows_are_the_cards_no_setting_holds_them()
    {
        IKitRows rows = new MixerConfig();
        Assert.Equal(4, rows.Rows);
        Assert.DoesNotContain("\"rows\"", System.Text.Json.JsonSerializer.Serialize((MixerConfig)rows), StringComparison.OrdinalIgnoreCase);
    }
}
