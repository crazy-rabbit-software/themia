using System.Text.Json;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.RecycleBin.Tests;

/// <summary>[S-4860] [S-21696] The Recycle Bin's config: one design, what a saved widget still names of the old ones is dropped and said.</summary>
public sealed class RecycleBinConfigTests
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

    [Theory]
    [InlineData("row")]
    [InlineData("thin")]
    [InlineData("tile")]
    public void S21696_a_saved_bin_of_an_old_style_loads_as_the_one_design_and_says_so(string style)
    {
        var parsed = StateDocument.Parse($$"""
            { "schemaVersion": 4, "activeViewId": "v1", "monitorViews": {}, "views": [ { "id": "v1", "name": "Home", "widgets": [
              { "id": "b", "config": { "kind": "recycleBin", "base": "{{style}}" } } ],
              "arrangement": { "grid": { "columns": 1000, "rows": 1000 }, "boxes": [ { "id": "b", "column": 100, "row": 200, "columns": 100, "rows": 50 } ] } } ] }
            """);

        Assert.IsType<RecycleBinConfig>(Assert.Single(parsed.State!.Views[0].Widgets).Config);
        Assert.Contains("base", Assert.Single(parsed.Repairs), StringComparison.Ordinal);
    }

    [Fact]
    public void S21694_a_new_card_is_the_slim_bar_s()
    {
        var sizing = ModuleCatalog.Of(new WidgetId("recycleBin")).SizingOf();
        Assert.Equal((300d, 60d), (sizing.Natural.Width, sizing.Natural.Height));
        Assert.Empty(sizing.Problems());
    }
}
