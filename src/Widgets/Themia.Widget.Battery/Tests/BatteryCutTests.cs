using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.SystemData;
using Xunit;

namespace Themia.Widget.Battery.Tests;

/// <summary>[S-21445] The battery's one design: what a saved card still names of the old looks is dropped and said.</summary>
public sealed class BatteryCutTests
{
    [Theory]
    [InlineData("\"base\": \"Row\"", "base")]
    [InlineData("\"base\": \"ThinRow\"", "base")]
    [InlineData("\"base\": \"Tile\"", "base")]
    [InlineData("\"style\": \"gaugeGraph\"", "style")]
    [InlineData("\"style\": \"value\"", "style")]
    [InlineData("\"hiddenParts\": [\"bar\"]", "hiddenParts")]
    public void S21445_a_saved_battery_of_an_old_look_loads_as_the_one_design_in_its_place_and_says_so(string old, string key)
    {
        var parsed = StateDocument.Parse($$"""
            { "schemaVersion": 4, "activeViewId": "v1", "monitorViews": {}, "views": [ { "id": "v1", "name": "Home", "widgets": [
              { "id": "b", "config": { "kind": "battery", {{old}} } } ],
              "arrangement": { "grid": { "columns": 1000, "rows": 1000 }, "boxes": [ { "id": "b", "column": 100, "row": 200, "columns": 100, "rows": 50 } ] } } ] }
            """);

        var widget = Assert.Single(parsed.State!.Views[0].Widgets);
        Assert.Equal("b", widget.Id);
        Assert.IsType<BatteryConfig>(widget.Config);
        Assert.Contains(key, Assert.Single(parsed.Repairs), StringComparison.Ordinal);
    }

    [Fact]
    public void S21442_it_wants_the_charge_with_its_hour_and_the_pack_each_read_once()
    {
        var wants = new BatteryConfig().SystemWants("C:\\");
        Assert.Equal([SystemSource.Battery, SystemSource.BatteryPack], wants.Feeds.Select(f => f.Source));
        Assert.Equal(SystemSource.Battery, Assert.Single(wants.Series).Key.Source);
    }
}
