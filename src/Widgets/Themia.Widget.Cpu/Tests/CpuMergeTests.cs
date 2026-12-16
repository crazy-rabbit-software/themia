using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.Cpu.Tests;

/// <summary>[S-17479] A placed CPU cores widget loads as the CPU reading, in its own box, in the reading's first style.</summary>
public sealed class CpuMergeTests
{
    [Fact]
    public void S17479_a_placed_cpu_cores_widget_in_any_style_becomes_the_cpu_reading_where_it_stood()
    {
        var json = """
            { "schemaVersion": 3, "activeViewId": "v1", "monitorViews": {}, "views": [ { "id": "v1", "name": "Home", "widgets": [
              { "id": "b", "config": { "kind": "cpuCores", "style": "bars" } },
              { "id": "g", "config": { "kind": "cpuCores", "style": "graphs", "graphSpanSeconds": 300 } },
              { "id": "c", "config": { "kind": "cpu", "style": "gauge" } } ], "layouts": [ { "grid": { "columns": 1000, "rows": 1000 }, "boxes": [ { "id": "b", "column": 100, "row": 200, "columns": 100, "rows": 50 }, { "id": "g", "column": 300, "row": 200, "columns": 200, "rows": 200 }, { "id": "c", "column": 600, "row": 200, "columns": 100, "rows": 50 } ] } ] } ] }
            """;
        var result = StateDocument.Parse(json);

        var widgets = result.State!.Views[0].OnlyLayout().Widgets;
        Assert.Equal(["b", "g", "c"], widgets.Select(w => w.Id));
        Assert.All(widgets, w => Assert.Equal(new WidgetId("cpu"), w.Kind));
        Assert.Equal([CpuStyle.Number, CpuStyle.Number, CpuStyle.Gauge], widgets.Select(w => Assert.IsType<CpuConfig>(w.Config).Style));
        Assert.Equal((0.3, 0.2, 0.2, 0.2), (widgets[1].X, widgets[1].Y, widgets[1].W, widgets[1].H));
        Assert.Contains(result.Repairs, r => r.Contains("cpuCores 'b'", StringComparison.Ordinal));
        Assert.Contains(result.Repairs, r => r.Contains("cpuCores 'g'", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Repairs, r => r.Contains("'c'", StringComparison.Ordinal));
    }
}
