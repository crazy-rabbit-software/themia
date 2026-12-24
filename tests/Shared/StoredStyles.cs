using System.Text.Json.Nodes;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Tests;

/// <summary>[S-1050] A stored widget that still names a style, or parts, its kind no longer has.</summary>
internal static class StoredStyles
{
    public static readonly string[] Keys = ["base", "hiddenParts", "partOrder"];

    /// <summary><paramref name="config"/> stored with the retired keys beside its own and read back; the lines the log gets are in <paramref name="repairs"/>.</summary>
    public static WidgetConfig Read(WidgetConfig config, out IReadOnlyList<string> repairs)
    {
        var state = AppState.CreateDefault();
        var widget = state.ActiveView().Design.Widgets[0];
        widget.Config = config;
        var json = JsonNode.Parse(SettingsTransfer.Serialize(state))!;
        var stored = json["views"]![0]!["widgets"]![0]!["config"]!.AsObject();
        stored["base"] = "Tile";
        stored["hiddenParts"] = new JsonArray("End");
        stored["partOrder"] = new JsonArray();

        var parsed = StateDocument.Parse(json.ToJsonString());
        repairs = parsed.Repairs;
        return parsed.State!.ActiveView().Design.Widgets[0].Config;
    }
}
