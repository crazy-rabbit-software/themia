using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Clock.Tests;

/// <summary>[S-6025]..[S-6027] The clock's base styles: its item, its parts and its card on each base.</summary>
public sealed class ClockItemTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 16, 9, 42, 18, TimeSpan.Zero);

    [Fact]
    public void S6025_the_base_styles_follow_the_clocks_own_and_the_default_stays_digital()
    {
        var styles = ((IStyled)new ClockConfig()).Styles;
        Assert.Equal(ClockStyle.Digital, new ClockConfig().Style);
        Assert.Equal(
            [(int)ClockStyle.Digital, (int)ClockStyle.Analog, (int)ClockStyle.Stacked, (int)ClockStyle.Flip, (int)ClockStyle.Word, (int)ClockStyle.Minimal, (int)ClockStyle.Thin, (int)ClockStyle.Row, (int)ClockStyle.Tile],
            styles.Select(s => s.Value));
        Assert.Equal(BaseStyles.Thin(ClockStyle.Thin).Label, styles.Single(s => s.Value == (int)ClockStyle.Thin).Label);
        Assert.Equal(ItemBase.Thin, new ClockConfig { Style = ClockStyle.Thin }.OnBase);
        Assert.Equal(ItemBase.Row, new ClockConfig { Style = ClockStyle.Row }.OnBase);
        Assert.Equal(ItemBase.Tile, new ClockConfig { Style = ClockStyle.Tile }.OnBase);
        Assert.Null(new ClockConfig().OnBase);
        Assert.False(((IItemBase)new ClockConfig { Style = ClockStyle.Row }).OffersBase);
    }

    [Fact]
    public void S6025_a_base_style_offers_the_seconds_and_the_offset_but_does_not_align()
    {
        var row = new ClockConfig { Style = ClockStyle.Row };
        Assert.True(((Themia.Sdk.Parts.IHasParts<ClockPart>)row).Offers(ClockPart.Seconds));
        Assert.Contains(ClockSetting.Offset, row.ShownSettings);
        Assert.False(((IContentAligned)row).AlignApplies);
        Assert.True(((IContentAligned)new ClockConfig()).AlignApplies);
        Assert.True(((IDrawsItems)row).DrawsItems);
    }

    [Fact]
    public void S6026_the_item_is_the_time_with_its_meridiem_as_unit_titled_local_time()
    {
        var item = ClockItem.Item(At, new ClockConfig { Style = ClockStyle.Row, TimeZoneId = "Etc/UTC" }, ItemBase.Row, Locale.En, use24Hour: false);
        Assert.Equal("9:42", item.End!.Value);
        Assert.Equal(" AM", item.End.Unit);
        Assert.Equal(ItemEndKind.Reading, item.End.Kind);
        Assert.NotNull(item.Lead);
        Assert.Equal(string.Empty, item.Subtitle);

        var local = ClockItem.Item(At, new ClockConfig { Style = ClockStyle.Row }, ItemBase.Row, Locale.En, use24Hour: true);
        Assert.Equal("Local time", local.Title);
        Assert.Equal(string.Empty, local.End!.Unit);
    }

    [Fact]
    public void S6026_a_world_clock_is_titled_by_its_place_its_offset_under_and_seconds_as_its_part_says()
    {
        var config = new ClockConfig { Style = ClockStyle.Thin, TimeZoneId = "Asia/Tokyo", OffsetMode = ClockOffsetMode.Utc, HiddenParts = [] };
        var item = ClockItem.Item(At, config, ItemBase.Thin, Locale.En, use24Hour: true);
        Assert.Equal("Tokyo", item.Title);
        Assert.Equal("UTC+9", item.Subtitle);
        Assert.Equal("18:42:18", item.End!.Value);
    }

    [Fact]
    public void S6026_a_zone_this_windows_lacks_says_so_under_the_title()
    {
        var config = new ClockConfig { Style = ClockStyle.Row, TimeZoneId = "Etc/Nowhere" };
        Assert.True(config.ZoneMissing);
        Assert.Equal("Local time", ClockItem.Title(config, Locale.En));
        Assert.Equal("Zone not found, local time", ClockItem.Subtitle(At, config, Locale.En));
    }

    [Fact]
    public void S6026_the_tile_lets_its_glyph_go_only_where_the_time_would_not_fit_beside_it()
    {
        var config = new ClockConfig { Style = ClockStyle.Tile };
        Assert.True(ClockItem.Lead(config, ItemBase.Tile, Locale.En, use24Hour: true));
        Assert.False(ClockItem.Lead(config, ItemBase.Tile, Locale.En, use24Hour: false));
        Assert.True(ClockItem.Lead(config, ItemBase.Row, Locale.En, use24Hour: false));
        Assert.NotNull(ClockItem.Item(At, config, ItemBase.Tile, Locale.En, use24Hour: false).Lead);
        Assert.False(ClockItem.ShapeOn(config, ItemBase.Tile, Locale.En, use24Hour: false).Lead);

        // Where the glyph went the widest time fits the tile's band (WR-51: one value size, never cut).
        Assert.True(TileLayout.LineWidth(TileLayout.ValueStep(ClockItem.Worst(config, Locale.En, false), lead: false), ClockItem.Worst(config, Locale.En, false))
            <= TileLayout.EndRoom(TileLayout.Width, lead: false));
    }

    [Fact]
    public void S6027_the_card_is_the_bases_own()
    {
        var thin = ClockItem.Sizing(new ClockConfig { Style = ClockStyle.Thin }, ItemBase.Thin, Locale.En, use24Hour: false);
        var row = ClockItem.Sizing(new ClockConfig { Style = ClockStyle.Row }, ItemBase.Row, Locale.En, use24Hour: false);
        var tile = ClockItem.Sizing(new ClockConfig { Style = ClockStyle.Tile }, ItemBase.Tile, Locale.En, use24Hour: false);
        Assert.Equal(30, thin.Natural.Height);
        Assert.Equal(60, row.Natural.Height);
        Assert.Equal(new SizeDip(TileLayout.Width, TileLayout.Natural), tile.Natural);

        // A world clock's furthest offset is held whole: never narrower than its texts and its widest time.
        var world = new ClockConfig { Style = ClockStyle.Thin, TimeZoneId = "Asia/Tokyo", OffsetMode = ClockOffsetMode.Local };
        var wide = ClockItem.Sizing(world, ItemBase.Thin, Locale.En, use24Hour: false);
        Assert.True(wide.Natural.Width >= ClockItem.LineWidth(world, ItemBase.Thin, Locale.En) + ItemLayout.ValueWidth(ClockItem.Worst(world, Locale.En, false)));
    }
}
