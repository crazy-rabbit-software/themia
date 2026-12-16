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
    public void S19760_a_row_item_list_by_default_or_thin_rows_its_rows_their_bases_heights()
    {
        Assert.Equal(MixerStyle.Row, new MixerConfig().Style);
        Assert.Equal(ItemStyle.List, new MixerConfig().Arrangement);
        Assert.Equal(ItemStyle.ColumnList, new MixerConfig { Style = MixerStyle.Thin }.Arrangement);

        var row = MixerLayout.Sizing(new MixerConfig());
        var thin = MixerLayout.Sizing(new MixerConfig { Style = MixerStyle.Thin });
        Assert.Equal((60.0, 240.0), (row.Min.Height, row.Natural.Height));
        Assert.Equal((30.0, 120.0), (thin.Min.Height, thin.Natural.Height));

        // [S-19744] Never narrower than an app's lead, the start of its name, the slider's least travel and "100 %".
        Assert.Equal(Themia.Sdk.Bases.ItemSliders.ListLeast(ItemStyle.ColumnList, MixerItems.Shape), thin.Min.Width);
        Assert.Empty(row.Problems());
        Assert.Empty(thin.Problems());
    }

    [Fact]
    public void S19760_the_style_is_copied_and_offers_no_lines()
    {
        var copy = (MixerConfig)new MixerConfig { Style = MixerStyle.Thin, Rows = 7 }.Clone();

        Assert.Equal((MixerStyle.Thin, 7), (copy.Style, copy.Rows));
        Assert.False(((IKitRows)copy).OffersLines);
        Assert.Equal(2, ((IStyled)copy).Styles.Count);
    }

    [Fact]
    public void S19761_an_app_is_its_icon_its_name_its_slider_and_its_level_and_its_lead_mutes()
    {
        var muted = 0;
        var item = Of(Spotify, mute: () => muted++);

        Assert.Equal("Spotify", item.Title);
        Assert.Equal(@"C:\Spotify.exe", item.Lead!.Key);
        Assert.Equal(("62", ColourRole.TextPrimary), (item.End!.Value, item.End.Role));
        Assert.Equal(62, item.Slider!.Percent);
        Assert.Empty(item.Subtitle);
        Assert.False(item.Muted);
        item.Lead.Press!();
        Assert.Equal(1, muted);

        // App icons off: the glyph leads, still the mute.
        Assert.Null(Of(Spotify, icons: false).Lead!.Key);
        Assert.NotNull(Of(Spotify, icons: false).Lead!.Press);
    }

    [Fact]
    public void S19761_muted_the_speaker_crossed_out_leads_the_slider_at_0_the_level_disabled()
    {
        var item = Of(Spotify with { Muted = true });

        Assert.Equal(Glyphs.Mute, item.Lead!.Glyph);
        Assert.Equal(0, item.Slider!.Percent);
        Assert.Equal(("62", ColourRole.TextDisabled), (item.End!.Value, item.End.Role));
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
    public void S11309_rows_out_of_range_are_repaired()
    {
        var config = new MixerConfig { Rows = 40 };

        Assert.NotEmpty(config.Repair());
        Assert.Equal(MixerLayout.MaxRows, config.Rows);
    }
}
