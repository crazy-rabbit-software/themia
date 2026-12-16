using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.App.Widgets;
using Themia.Sdk.WinUI;
using Themia.App.Shell;
using Xunit;

namespace Themia.Widget.Power.Tests;

/// <summary>
/// [S-17400]..[S-17402] The power button: one kind whose config holds one of the seven actions, offered as a widget per
/// action (its presets), and each placed button of the seven kinds that were folded into it with its action and look.
/// </summary>
public sealed class PowerTests
{
    private static readonly WidgetId Kind = new("power");

    /// <summary>Each action's key, as its preset, its config and the removed kind have it, in the add page's order.</summary>
    private static readonly string[] Keys = ["shutdown", "restart", "sleep", "hibernate", "lock", "signOut", "screenOff"];

    [Fact]
    public void S17400_the_action_is_written_by_its_camel_case_name_reads_back_and_is_kept_by_clone()
    {
        foreach (var action in PowerActionRules.All)
        {
            var config = new PowerButtonConfig { Action = action, Style = PowerButtonStyle.Round };
            var json = JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig);
            var back = Assert.IsType<PowerButtonConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
            Assert.Equal((action, PowerButtonStyle.Round, Kind), (back.Action, back.Style, back.Kind));
            Assert.Equal((action, PowerButtonStyle.Round), (((PowerButtonConfig)config.Clone()).Action, ((PowerButtonConfig)config.Clone()).Style));
        }

        Assert.Equal(Keys.Order(), PowerActionRules.All.Select(a => (string)JsonNode.Parse(JsonSerializer.Serialize<WidgetConfig>(new PowerButtonConfig { Action = a }, StateJson.WidgetConfig))!["action"]!).Order());
    }

    [Fact]
    public void S17400_an_action_this_build_does_not_know_is_repaired_to_lock_and_said()
    {
        var config = Assert.IsType<PowerButtonConfig>(JsonSerializer.Deserialize("""{"kind":"power","action":"selfDestruct"}""", StateJson.WidgetConfig));

        Assert.Single(config.Repair());
        Assert.Equal(PowerAction.Lock, config.Action);
        Assert.Empty(config.Repair());
    }

    [Fact]
    public void S17400_its_action_line_lists_every_action_by_its_name_and_a_pick_sets_it()
    {
        var saves = 0;
        var config = new PowerButtonConfig();
        var menu = new WidgetMenuLines(() => saves++);
        new PowerModule().MenuLines(menu, config);

        var line = Assert.IsType<Themia.Core.Settings.SettingsChoice>(Assert.Single(menu.Lines));
        Assert.Equal(PowerStr.Power_Action_Label.Text(), line.Text);
        Assert.Equal(7, line.Options.Count);
        Assert.Equal(PowerActionRules.Label(PowerAction.Lock), line.Value);

        line.Options.Single(o => o.Text == PowerActionRules.Label(PowerAction.Hibernate)).Pick();
        Assert.Equal((PowerAction.Hibernate, 1), (config.Action, saves));
    }

    [Fact]
    public void S17401_each_action_is_a_preset_named_and_drawn_as_it_and_placed_with_its_action()
    {
        var picks = ModuleCatalog.Of(Kind).Picks;
        Assert.Equal(Keys, picks.Select(p => p.Preset));
        foreach (var pick in picks)
        {
            var action = ((PowerButtonConfig)pick.CreateConfig()).Action;
            Assert.Equal(PowerActionRules.Label(action), pick.Name);
            Assert.Equal(PowerButtonView.Glyph(action), pick.Glyph);
            Assert.Equal(AddFolderId.PowerButtons, pick.Add.Shelf);
            Assert.Equal(pick, WidgetPick.Of(pick.CreateConfig()));
            Assert.True(WidgetPick.TryParse("power/" + pick.Preset, out var parsed));
            Assert.Equal(pick, parsed);
            Assert.Equal(new SizeDip(100, 100), pick.Natural);
        }

        // [S-1913] Shut down, restart, sign out and hibernate still arm first.
        Assert.Equal(["shutdown", "restart", "hibernate", "signOut"],
            picks.Where(p => PowerActionRules.NeedsArming(((PowerButtonConfig)p.CreateConfig()).Action)).Select(p => p.Preset));
    }

    [Fact]
    public void S17402_every_placed_old_power_button_becomes_the_power_button_of_its_action_in_its_box_with_its_style()
    {
        var placed = new JsonArray();
        for (var i = 0; i < Keys.Length; i++)
        {
            placed.Add(new JsonObject
            {
                ["id"] = $"p{i}",
                ["x"] = 0.05 * i,
                ["y"] = 0.1,
                ["w"] = 0.05,
                ["h"] = 0.05,
                ["config"] = new JsonObject { ["kind"] = Keys[i], ["style"] = i % 2 == 0 ? "round" : "tile" },
            });
        }

        var document = new JsonObject { ["views"] = new JsonArray(new JsonObject { ["name"] = "Home", ["widgets"] = placed }) };
        var notes = KindMerges.Replace(document);

        Assert.Equal(7, notes.Count);
        var widgets = document["views"]![0]!["widgets"]!.AsArray();
        Assert.Equal(7, widgets.Count);
        for (var i = 0; i < Keys.Length; i++)
        {
            var widget = widgets[i]!;
            Assert.Equal(($"p{i}", 0.05 * i, 0.05, "power", Keys[i]),
                ((string)widget["id"]!, (double)widget["x"]!, (double)widget["w"]!, (string)widget["config"]!["kind"]!, (string)widget["config"]!["action"]!));
            var config = Assert.IsType<PowerButtonConfig>(JsonSerializer.Deserialize(widget["config"]!.ToJsonString(), StateJson.WidgetConfig));
            Assert.Equal((Keys[i], i % 2 == 0 ? PowerButtonStyle.Round : PowerButtonStyle.Tile),
                (char.ToLowerInvariant(config.Action.ToString()[0]) + config.Action.ToString()[1..], config.Style));
        }
    }

    [Fact]
    public void S17402_a_state_with_an_old_power_button_loads_as_the_power_button_of_its_action()
    {
        var json = """
            { "schemaVersion": 3, "activeViewId": "v1", "monitorViews": {}, "views": [ { "id": "v1", "name": "Home", "widgets": [
              { "id": "w1", "config": { "kind": "signOut", "style": "round" } } ], "layouts": [ { "grid": { "columns": 1000, "rows": 1000 }, "boxes": [ { "id": "w1", "column": 100, "row": 200, "columns": 50, "rows": 50 } ] } ] } ] }
            """;
        var result = StateDocument.Parse(json);

        var widget = Assert.Single(result.State!.Views[0].Widgets);
        var config = Assert.IsType<PowerButtonConfig>(widget.Config);
        Assert.Equal(("w1", Kind, PowerAction.SignOut, PowerButtonStyle.Round), (widget.Id, widget.Kind, config.Action, config.Style));
        Assert.Contains(result.Repairs, r => r.Contains("signOut 'w1'", StringComparison.Ordinal));
    }

    // ---- [S-17403] the Thin row style ---------------------------------------------------------------------------------

    [Fact]
    public void S17403_tile_and_round_are_the_button_and_thin_the_thin_row_its_words_giving_way()
    {
        Assert.Equal(Themia.Sdk.Kit.TileLook.Tile, new PowerButtonConfig().Look);
        Assert.Equal(Themia.Sdk.Kit.TileLook.Round, new PowerButtonConfig { Style = PowerButtonStyle.Round }.Look);
        Assert.Null(new PowerButtonConfig { Style = PowerButtonStyle.Thin }.Look);
        Assert.Equal(["tile", "round", "thin"], Enum.GetValues<PowerButtonStyle>().Select(s => WidgetStyles.WireName(s)));

        var thin = PowerButtonFace.Sizing(new PowerButtonConfig { Style = PowerButtonStyle.Thin }, Themia.Core.Localization.Locale.En);
        Assert.Equal(30.0, thin.Natural.Height);
        Assert.Equal(Math.Ceiling(Themia.Sdk.Kit.FamilyShape.Icon + Themia.Sdk.Kit.FamilySpace.GlyphGap + (2 * Themia.Sdk.Kit.FamilySpace.Inset)), thin.Min.Width);
    }

    [Fact]
    public void S17403_its_item_says_armed_and_failed_in_the_critical_role_and_unavailable_muted()
    {
        var en = Themia.Core.Localization.Locale.En;
        var rest = PowerButtonFace.Item(en, PowerAction.Shutdown, Glyphs.Power, available: true, armed: false, failed: false, string.Empty, "Shut down");
        Assert.Equal(("Shut down", string.Empty, Themia.Sdk.Kit.ColourRole.TextSecondary), (rest.Title, rest.Subtitle, rest.Lead!.Role));

        var armed = PowerButtonFace.Item(en, PowerAction.Shutdown, Glyphs.Power, available: true, armed: true, failed: false, "Click again to shut down", "Click again to shut down");
        Assert.Equal((Themia.Sdk.Kit.ColourRole.Critical, Themia.Sdk.Kit.ColourRole.Critical), (armed.Lead!.Role, armed.SubtitleRole));

        var off = PowerButtonFace.Item(en, PowerAction.Hibernate, Glyphs.Hibernate, available: false, armed: false, failed: false, "Hibernation is turned off on this PC", "x");
        Assert.Equal((true, Themia.Sdk.Kit.ColourRole.TextDisabled), (off.Muted, off.Lead!.Role));
        Assert.Empty(off.Controls);
    }
}
