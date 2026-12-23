using Themia.Core.Model;
using Themia.Core.Storage;

namespace Themia.Core.Tests;

/// <summary>
/// Read one widget config the way the app does: inside a state file, through the store's parser.
/// Shared by both test projects (a moved widget's tests read their config as they did in Core).
/// </summary>
internal static class ConfigJson
{
    public static WidgetConfig Read(string widgetKind, string configJson)
    {
        var state = Parse(widgetKind, configJson).State ?? throw new InvalidOperationException("the state did not parse");
        return state.Views[0].Find("w")!.Config;
    }

    /// <summary>The same state file whole, with what its load repaired; the widget is <c>w</c>.</summary>
    public static ParseResult Parse(string widgetKind, string configJson)
    {
        var json = $$"""
            {
              "schemaVersion": 4,
              "views": [ { "id": "v1", "name": "Desktop", "widgets": [
                { "id": "w", "kind": "{{widgetKind}}", "config": {{configJson}} }
              ], "arrangement": { "grid": { "columns": 1000, "rows": 1000 }, "boxes": [ { "id": "w", "column": 100, "row": 100, "columns": 200, "rows": 200 } ] } } ],
              "activeViewId": "v1",
              "monitorViews": {}
            }
            """;

        return StateDocument.Parse(json);
    }
}
