using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Date.Tests;

/// <summary>[S-10805] [S-10806] The date's base styles: its item and its card on each base.</summary>
public sealed class DateItemTests
{
    [Fact]
    public void S10805_the_base_styles_follow_the_dates_own_and_the_default_stays_long()
    {
        var styles = ((IStyled)new DateConfig()).Styles;
        Assert.Equal(DateWidgetStyle.Long, new DateConfig().Style);
        Assert.Equal(
            [(int)DateWidgetStyle.Long, (int)DateWidgetStyle.Short, (int)DateWidgetStyle.Numeric, (int)DateWidgetStyle.Page, (int)DateWidgetStyle.Thin, (int)DateWidgetStyle.Row, (int)DateWidgetStyle.Tile],
            styles.Select(s => s.Value));
        Assert.Equal(ItemBase.Tile, new DateConfig { Style = DateWidgetStyle.Tile }.OnBase);
        Assert.Null(new DateConfig { Style = DateWidgetStyle.Page }.OnBase);
        Assert.False(((IContentAligned)new DateConfig { Style = DateWidgetStyle.Row }).AlignApplies);
        Assert.True(((IDrawsItems)new DateConfig { Style = DateWidgetStyle.Row }).DrawsItems);
        Assert.False(((IDrawsItems)new DateConfig()).DrawsItems);
        Assert.Equal(DateWidgetStyle.Thin, Assert.IsType<DateConfig>(new DateConfig { Style = DateWidgetStyle.Thin }.Clone()).Style);
    }

    [Fact]
    public void S10806_the_item_is_the_weekday_over_the_month_and_the_day_its_value()
    {
        var item = DateItem.Item(Locale.En, new DateOnly(2026, 9, 30));
        Assert.Equal("Wednesday", item.Title);
        Assert.Equal("September", item.Subtitle);
        Assert.Equal("30", item.End!.Value);
        Assert.Equal(ItemEndKind.Reading, item.End.Kind);
        Assert.Equal(DateLayout.Full(Locale.En, new DateOnly(2026, 9, 30)), item.Tooltip);
        Assert.Equal("Mittwoch", DateItem.Item(Locale.De, new DateOnly(2026, 9, 30)).Title);
    }

    [Fact]
    public void S10805_the_card_is_the_bases_own_and_holds_the_widest_weekday_and_month()
    {
        Assert.Equal(30, DateItem.Sizing(ItemBase.Thin, Locale.En).Natural.Height);
        Assert.Equal(60, DateItem.Sizing(ItemBase.Row, Locale.En).Natural.Height);
        Assert.Equal(new SizeDip(TileLayout.Width, TileLayout.Natural), DateItem.Sizing(ItemBase.Tile, Locale.En).Natural);
        var thin = DateItem.Sizing(ItemBase.Thin, Locale.En);
        Assert.True(thin.Natural.Width >= DateItem.LineWidth(ItemBase.Thin, Locale.En) + ItemLayout.ValueWidth(DateItem.Worst(Locale.En)));

        // The day's widest number fits the tile's band beside its glyph.
        Assert.True(TileLayout.Fits(DateItem.Worst(Locale.En), lead: true));
    }
}
