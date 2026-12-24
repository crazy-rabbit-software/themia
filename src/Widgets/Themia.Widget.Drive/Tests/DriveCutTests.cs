using Themia.Core.Model;
using Themia.Core.Storage;
using Xunit;

namespace Themia.Widget.Drive.Tests;

/// <summary>[S-21453] The drive's one design: what a saved card still names of the old looks is dropped and said.</summary>
public sealed class DriveCutTests
{
    [Theory]
    [InlineData("\"hiddenParts\": [\"bar\"]", "hiddenParts")]
    [InlineData("\"partOrder\": [\"title\"]", "partOrder")]
    [InlineData("\"style\": \"ring\"", "style")]
    [InlineData("\"style\": \"graphBelow\"", "style")]
    public void S21453_a_saved_drive_of_an_old_look_loads_as_the_one_design_with_its_drive_and_says_so(string old, string key)
    {
        var parsed = StateDocument.Parse($$"""
            { "schemaVersion": 4, "activeViewId": "v1", "monitorViews": {}, "views": [ { "id": "v1", "name": "Home", "widgets": [
              { "id": "d", "config": { "kind": "drive", "drive": "D:\\", {{old}} } } ],
              "arrangement": { "grid": { "columns": 1000, "rows": 1000 }, "boxes": [ { "id": "d", "column": 100, "row": 200, "columns": 100, "rows": 50 } ] } } ] }
            """);

        var config = Assert.IsType<DriveConfig>(Assert.Single(parsed.State!.Views[0].Widgets).Config);
        Assert.Equal("D:\\", config.Drive);
        Assert.Contains(key, Assert.Single(parsed.Repairs), StringComparison.Ordinal);
    }
}
