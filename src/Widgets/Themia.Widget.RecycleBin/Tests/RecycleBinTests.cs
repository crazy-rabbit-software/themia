using System.Text.Json;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Widget.RecycleBin.Tests;

/// <summary>
/// [S-4860]..[S-4862] The Recycle Bin widget: its config, its count and size, its one item. Moved
/// with the widget from Core's DeskInfoWidgetsTests, unchanged in what they assert.
/// </summary>
public sealed class RecycleBinTests
{
    [Fact]
    public void S4860_its_config_round_trips_and_it_never_asks_to_be_set_up()
    {
        var kind = new WidgetId("recycleBin");
        var config = WidgetConfig.CreateDefault(kind);
        Assert.IsType<RecycleBinConfig>(config);
        Assert.Equal(kind, config.Kind);

        var json = JsonSerializer.Serialize(config, StateJson.WidgetConfig);
        var back = JsonSerializer.Deserialize(json, StateJson.WidgetConfig);
        Assert.IsType<RecycleBinConfig>(back);
        Assert.Empty(back!.Repair());

        Assert.False(WidgetSetup.Needed(new RecycleBinConfig(), FeatureSet.None));
    }

    [Fact]
    public void S4861_says_how_many_items_and_how_much_or_that_it_is_empty()
    {
        Assert.Null(RecycleBinLayout.CountText(Locale.En, null));
        Assert.Equal("No items", RecycleBinLayout.CountText(Locale.En, new RecycleBinState(0, 0)));
        Assert.Equal("1 item", RecycleBinLayout.CountText(Locale.En, new RecycleBinState(1, 10)));
        Assert.Equal("37 items", RecycleBinLayout.CountText(Locale.En, new RecycleBinState(37, 10)));
        Assert.Equal("No items", RecycleBinLayout.Line(Locale.En, new RecycleBinState(0, 0)));
        Assert.StartsWith("37 items · 1.2", RecycleBinLayout.Line(Locale.En, new RecycleBinState(37, 1_288_490_189)), StringComparison.Ordinal);
    }

    [Fact]
    public void S4862_the_bin_is_one_item_its_glyph_name_line_and_empty_at_its_end_off_with_nothing_to_empty()
    {
        var full = RecycleBinLayout.Item(Locale.En, new RecycleBinState(37, 1_288_490_189), emptying: false);
        Assert.Equal("Recycle Bin", full.Title);
        Assert.NotNull(full.Lead);
        Assert.Equal(ItemEndKind.Action, full.End!.Kind);
        Assert.Equal("Empty", full.End.Value);
        Assert.True(full.End.Enabled);
        Assert.Null(full.Bar);

        Assert.False(RecycleBinLayout.Item(Locale.En, new RecycleBinState(0, 0), emptying: false).End!.Enabled);
        Assert.False(RecycleBinLayout.Item(Locale.En, new RecycleBinState(37, 10), emptying: true).End!.Enabled);
        var unknown = RecycleBinLayout.Item(Locale.En, null, emptying: false);
        Assert.False(unknown.End!.Enabled);
        Assert.Equal("Loading…", unknown.Subtitle);
    }

    [Fact]
    public void S11201_one_item_tall_from_the_least_width_to_a_relaxed_most()
    {
        var sizing = ModuleCatalog.Of(new WidgetId("recycleBin")).SizingOf();

        // [S-16957] The item base's one face: one item tall (the inset, the 36 line, the inset on whole cells), no bar under it.
        Assert.Equal(ItemLayout.Face(RecycleBinLayout.Shape, 0, RecycleBinLayout.EndWidth).Natural.Height, sizing.Natural.Height);
        Assert.Equal(sizing.Min.Height, sizing.Max.Height);
        Assert.True(sizing.Min.Width >= ItemLayout.LeastWidth);
        Assert.True(sizing.Max.Width > sizing.Natural.Width);
        Assert.Empty(sizing.Problems());
    }
}
