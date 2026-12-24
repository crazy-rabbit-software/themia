using System.Runtime.CompilerServices;
using System.Text.Json;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-44] A state file of the shape users have: one widget of every kind with its default config,
/// generated once (Fixtures/state-every-kind.json, ids w00.., not anyone's real file). The module
/// registry work (docs/WIDGET-KIT.md section 11.1, M2) moves every per-kind table; this pins that
/// such a file still loads with no repair and writes back byte for byte.
/// </summary>
public sealed class StateFixtureTests
{
    private static string Fixture([CallerFilePath] string here = "")
        => Path.Combine(Path.GetDirectoryName(here)!, "Fixtures", "state-every-kind.json");

    /// <summary>
    /// The fixture as this build writes it: files from before module ids also gave each widget its
    /// kind beside its config's ([S-6908]); that copy is not read and no longer written.
    /// </summary>
    private static System.Text.Json.Nodes.JsonNode WithoutWidgetKinds(string json)
    {
        var root = System.Text.Json.Nodes.JsonNode.Parse(json)!;
        foreach (var widget in root["views"]![0]!["widgets"]!.AsArray())
        {
            widget!.AsObject().Remove("kind");
        }

        return root;
    }

    [Fact]
    public void S44_a_state_with_every_kinds_default_config_loads_without_a_repair()
    {
        var parsed = StateDocument.Parse(File.ReadAllText(Fixture()));

        Assert.NotNull(parsed.State);
        Assert.Empty(parsed.Repairs);
        var widgets = Assert.Single(parsed.State.Views).Widgets;

        // One widget of each kind the fixture was made with, every one still installed; a widget
        // added since is not in it ([S-6911]: adding a module touches nothing outside its folder).
        Assert.Equal(57, widgets.Count);
        Assert.Equal(widgets.Count, widgets.Select(w => w.Kind).Distinct().Count());
        Assert.All(widgets, w => Assert.True(ModuleCatalog.TryGet(w.Kind, out _), $"{w.Kind} is not installed"));
    }

    [Fact]
    public void S44_a_state_with_every_kinds_default_config_writes_back_unchanged()
    {
        var json = File.ReadAllText(Fixture());
        var parsed = StateDocument.Parse(json);

        Assert.NotNull(parsed.State);
        var written = JsonSerializer.Serialize(parsed.State, StateJson.AppState);
        var differences = new List<string>();
        Differences(WithoutWidgetKinds(json), System.Text.Json.Nodes.JsonNode.Parse(written), "$", differences);
        Assert.True(
            differences.Count == 0,
            "the every-kind state does not write back as it was read:\n" + string.Join("\n", differences.Take(40)));
    }

    /// <summary>
    /// Where two documents differ, each as its path with what is read and what is written: a failure names the
    /// widget and the key, so whoever changed a kind's config sees which line of the fixture to change.
    /// </summary>
    private static void Differences(
        System.Text.Json.Nodes.JsonNode? read, System.Text.Json.Nodes.JsonNode? written, string path, List<string> found)
    {
        if (System.Text.Json.Nodes.JsonNode.DeepEquals(read, written))
        {
            return;
        }

        if (read is System.Text.Json.Nodes.JsonObject readObject && written is System.Text.Json.Nodes.JsonObject writtenObject)
        {
            var kind = readObject["config"] is System.Text.Json.Nodes.JsonObject config ? config["kind"]?.ToJsonString() : null;
            var here = kind is null ? path : $"{path} ({kind})";
            foreach (var (key, value) in readObject)
            {
                if (!writtenObject.ContainsKey(key))
                {
                    found.Add($"{here}.{key} is read and not written");
                }
                else
                {
                    Differences(value, writtenObject[key], $"{here}.{key}", found);
                }
            }

            foreach (var (key, value) in writtenObject)
            {
                if (!readObject.ContainsKey(key))
                {
                    found.Add($"{here}.{key} is written and not read: {value?.ToJsonString() ?? "null"}");
                }
            }

            return;
        }

        if (read is System.Text.Json.Nodes.JsonArray readArray && written is System.Text.Json.Nodes.JsonArray writtenArray
            && readArray.Count == writtenArray.Count)
        {
            for (var i = 0; i < readArray.Count; i++)
            {
                Differences(readArray[i], writtenArray[i], $"{path}[{i}]", found);
            }

            return;
        }

        found.Add($"{path}: read {read?.ToJsonString() ?? "null"}, written {written?.ToJsonString() ?? "null"}");
    }
}
