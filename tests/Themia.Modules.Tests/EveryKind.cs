using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;

namespace Themia.Modules.Tests;

/// <summary>
/// A state file with one widget of every kind this build has, each with its default config, on one view ("Every kind") whose
/// grid is 1000 x 1000 cells: w00, w01, … in the catalog's order. Made from the build, so a kind added since is in it.
/// </summary>
internal static class EveryKind
{
    /// <summary>The document with nothing but the widgets' ids, configs and boxes on its view.</summary>
    public static string Bare { get; } = Make();

    /// <summary>The document as the store writes it.</summary>
    public static string Json { get; } = JsonSerializer.Serialize(StateDocument.Parse(Bare).State!, StateJson.AppState);

    private static string Make()
    {
        var kinds = ModuleCatalog.Widgets;
        var widgets = new JsonArray();
        var boxes = new JsonArray();
        for (var i = 0; i < kinds.Count; i++)
        {
            var id = $"w{i:00}";
            widgets.Add(new JsonObject { ["id"] = id, ["config"] = JsonSerializer.SerializeToNode(kinds[i].CreateDefault(), StateJson.WidgetConfig) });

            // Two cells apart in the lower right quarter: no box touches another, so none is folded into its neighbour.
            boxes.Add(new JsonObject { ["id"] = id, ["column"] = 600 + (i % 16 * 22), ["row"] = 600 + (i / 16 * 22), ["columns"] = 20, ["rows"] = 20 });
        }

        var root = JsonSerializer.SerializeToNode(new AppState(), StateJson.AppState)!.AsObject();
        root["views"] = new JsonArray(new JsonObject
        {
            ["id"] = "every",
            ["name"] = "Every kind",
            ["widgets"] = widgets,
            ["arrangement"] = new JsonObject { ["grid"] = new JsonObject { ["columns"] = 1000, ["rows"] = 1000 }, ["boxes"] = boxes },
        });
        root["activeViewId"] = "every";
        return root.ToJsonString();
    }
}
