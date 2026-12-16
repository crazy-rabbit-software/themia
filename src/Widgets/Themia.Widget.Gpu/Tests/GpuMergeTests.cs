using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.Gpu.Tests;

/// <summary>[S-17471] A placed GPU engines widget loads as the GPU reading on the same adapter, in its own box.</summary>
public sealed class GpuMergeTests
{
    [Fact]
    public void S17471_a_placed_gpu_engines_widget_becomes_the_gpu_reading_on_its_adapter_where_it_stood()
    {
        var json = """
            { "schemaVersion": 3, "activeViewId": "v1", "monitorViews": {}, "views": [ { "id": "v1", "name": "Home", "widgets": [
              { "id": "e", "config": { "kind": "gpuEngines", "adapter": 1 } },
              { "id": "z", "config": { "kind": "gpuEngines" } } ], "layouts": [ { "grid": { "columns": 1000, "rows": 1000 }, "boxes": [ { "id": "e", "column": 100, "row": 200, "columns": 150, "rows": 100 }, { "id": "z", "column": 400, "row": 200, "columns": 150, "rows": 100 } ] } ] } ] }
            """;
        var result = StateDocument.Parse(json);

        var widgets = result.State!.Views[0].OnlyLayout().Widgets;
        Assert.Equal(["e", "z"], widgets.Select(w => w.Id));
        Assert.All(widgets, w => Assert.Equal(new WidgetId("gpu"), w.Kind));
        Assert.Equal([1, 0], widgets.Select(w => Assert.IsType<GpuConfig>(w.Config).Adapter));
        Assert.Equal((0.1, 0.2, 0.15, 0.1), (widgets[0].X, widgets[0].Y, widgets[0].W, widgets[0].H));
        Assert.Contains(result.Repairs, r => r.Contains("gpuEngines 'e'", StringComparison.Ordinal));
    }
}
