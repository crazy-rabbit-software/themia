using System.Text.Json;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Scenes;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-2470]..[S-2475] The ready-made groups: every recipe held to the rules (here, where every widget
/// is), placed as one group in one placement, and offered first in the add menu.
/// </summary>
public sealed class ReadyMadeGroupsTests
{
    /// <summary>[S-2472] The work area a recipe must fit, in DIPs.</summary>
    private const double WorkWidth = 1280;
    private const double WorkHeight = 720;

    private static readonly ScreenMetrics Screen = new(1920, 1080);

    /// <summary>Holds every group to <paramref name="rules"/>; a failure names its group and rule, and no group hides another's.</summary>
    private static void EveryGroup(params Action<string>[] rules)
    {
        var failures = new List<string>();
        foreach (var recipe in ReadyMadeGroups.All)
        {
            foreach (var rule in rules)
            {
                try
                {
                    rule(recipe.Id);
                }
                catch (Exception e)
                {
                    failures.Add($"{recipe.Id}, {rule.Method.Name}: {e.Message}");
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }

    private static ReadyMadeGroup Of(string id) => ReadyMadeGroups.Find(id)!;

    // ---- [S-2472] the rules every recipe keeps ---------------------------------------------------

    [Fact]
    public void S2472_S11606_S11870_every_group_is_whole_boxes_that_touch_and_draw_as_one_panel()
        => EveryGroup(EveryKindIsInstalledAndEveryConfigFragmentNamesOnlyItsProperties, HasTwoWidgetsOrMoreAndNoTwoBoxesOverlap, EveryWidgetTouchesAnotherSoTheRecipeDrawsAsOnePanel, ARecipePlacedDrawsItsOuterBorderOnly, EveryWidgetSBoxIsASizeItsKindTakesForItsConfig, TheBoxesFillTheGroupSBoundsWithNoNotch, FitsA1280By720WorkArea, HasItsWordsAndAGlyph);

    [Fact]
    public void S12485_S12802_S21303_every_groups_header_says_its_name_once_and_no_place()
        => EveryGroup(EveryReadyMadeGroupStartsWithItsHeaderWidgetOrAMemberThatSaysItsName, APlacedGroupSHeaderCarriesTheTitleInItsConfig, AGroupSHeaderNeverRepeatsAMemberSTitleNorStandsAsABarOverABar, AGroupsHeaderHoldsItsPlaceWithItsMatesAndNamesNoneUntilOneIsSet);

    [Fact]
    public void S2475_every_groups_scene_is_its_widgets_selected_only_in_edit_mode()
        => EveryGroup(TheRecipeSceneIsItsWidgetsWithNoEditChrome, AskedForEditModeThePlacedWidgetsAreSelectedUnderTheBar);

    /// <summary>[S-2472] Every kind is installed and every config fragment names only its properties.</summary>
    private static void EveryKindIsInstalledAndEveryConfigFragmentNamesOnlyItsProperties(string id)
    {
        foreach (var part in Of(id).Widgets)
        {
            // [S-16682] A kind, or a preset of an installed kind.
            Assert.True(WidgetPick.TryParse(part.Kind, out var kind), $"{id}: '{part.Kind}' is not an installed widget or preset");
            var descriptor = kind.Descriptor;

            if (part.Fragment is { } fragment)
            {
                var known = StateJson.Options.GetTypeInfo(descriptor.ConfigType).Properties.Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
                using var document = JsonDocument.Parse(fragment);
                foreach (var property in document.RootElement.EnumerateObject())
                {
                    Assert.True(known.Contains(property.Name), $"{id}: {part.Kind} has no config property '{property.Name}'");
                }

                Assert.NotNull(StateJson.Merged(kind.CreateConfig(), fragment));
            }
        }
    }

    /// <summary>[S-2472] Has two widgets or more and no two boxes overlap.</summary>
    private static void HasTwoWidgetsOrMoreAndNoTwoBoxesOverlap(string id)
    {
        var boxes = Of(id).Widgets.Select(w => w.Box).ToList();

        // A Header is no widget of the group: over one widget it makes none.
        Assert.True(Of(id).Widgets.Count(w => w.Kind != "header") >= 2, $"{id}: a group holds two widgets or more, its Header not counted");
        Assert.All(boxes, b => Assert.True(b.Width > 0 && b.Height > 0 && b.X >= 0 && b.Y >= 0, $"{id}: a box is empty or before the corner"));
        for (var i = 0; i < boxes.Count; i++)
        {
            for (var j = i + 1; j < boxes.Count; j++)
            {
                var (a, b) = (boxes[i], boxes[j]);
                var overlaps = a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom;
                Assert.False(overlaps, $"{id}: widgets {i} and {j} overlap");
            }
        }
    }

    /// <summary>[S-2472] Every widget touches another so the recipe draws as one panel.</summary>
    private static void EveryWidgetTouchesAnotherSoTheRecipeDrawsAsOnePanel(string id)
    {
        DipRect?[] boxes = [.. Of(id).Widgets.Select(w => (DipRect?)new DipRect(w.Box.X, w.Box.Y, w.Box.Width, w.Box.Height))];

        var outlines = CardJoins.Outlines(boxes, 1);

        for (var i = 0; i < outlines.Length; i++)
        {
            Assert.NotEqual(CardOutline.Free, outlines[i]);
        }
    }

    /// <summary>[S-11870] A recipe placed draws its outer border only.</summary>
    private static void ARecipePlacedDrawsItsOuterBorderOnly(string id)
    {
        var boxes = Of(id).Widgets.Select(w => new DipRect(w.Box.X, w.Box.Y, w.Box.Width, w.Box.Height)).ToList();
        var tol = 0.5;

        var outlines = CardJoins.Outlines([.. boxes.Select(b => (DipRect?)b)], 1);

        for (var i = 0; i < boxes.Count; i++)
        {
            var box = boxes[i];
            foreach (var side in Enum.GetValues<CardSide>())
            {
                var drawn = side switch
                {
                    CardSide.Left => outlines[i].DrawsLeft,
                    CardSide.Top => outlines[i].DrawsTop,
                    CardSide.Right => outlines[i].DrawsRight,
                    _ => outlines[i].DrawsBottom,
                };
                if (!drawn)
                {
                    continue;
                }

                // The side's own axis, and what of it the seams leave out.
                var (from, length) = side is CardSide.Top or CardSide.Bottom ? (box.X, box.Width) : (box.Y, box.Height);
                var seams = (outlines[i].Seams ?? []).Where(s => s.Side == side).Select(s => (From: from + (s.From * length), To: from + (s.To * length))).ToList();

                for (var j = 0; j < boxes.Count; j++)
                {
                    var other = boxes[j];
                    var meets = side switch
                    {
                        CardSide.Left => Math.Abs((other.X + other.Width) - box.X) <= tol,
                        CardSide.Top => Math.Abs((other.Y + other.Height) - box.Y) <= tol,
                        CardSide.Right => Math.Abs(other.X - (box.X + box.Width)) <= tol,
                        _ => Math.Abs(other.Y - (box.Y + box.Height)) <= tol,
                    };
                    if (j == i || !meets)
                    {
                        continue;
                    }

                    var (a, b) = side is CardSide.Top or CardSide.Bottom ? (other.X, (other.X + other.Width)) : (other.Y, (other.Y + other.Height));
                    var across = Math.Min(b, from + length) - Math.Max(a, from);
                    var left = across - seams.Sum(s => Math.Max(0, Math.Min(b, s.To) - Math.Max(a, s.From)));
                    Assert.True(across <= tol || left <= tol, $"{id}: widget {i} draws a line along widget {j}");
                }
            }
        }
    }

    /// <summary>[S-11606] Every widget s box is a size its kind takes for its config.</summary>
    private static void EveryWidgetSBoxIsASizeItsKindTakesForItsConfig(string id)
    {
        foreach (var part in Of(id).Widgets)
        {
            var config = part.Pick!.Value.CreateConfig();
            if (part.Fragment is { } fragment)
            {
                config = StateJson.Merged(config, fragment)!;
            }

            // Placed, the box is painted fitted into the sizing ([S-2446]): a box it is not moves the panel apart.
            var box = new SizeDip(part.Box.Width, part.Box.Height);
            var fitted = SizeFit.Of(config).Fit(box);
            Assert.True(fitted == box, $"{id}: {part.Kind} at {box.Width} x {box.Height} is painted {fitted.Width} x {fitted.Height}");
        }
    }

    /// <summary>[S-11606] The boxes fill the group s bounds with no notch.</summary>
    private static void TheBoxesFillTheGroupSBoundsWithNoNotch(string id)
    {
        var recipe = Of(id);
        var bounds = recipe.Bounds;

        // No two overlap (S2472_), so they fill the box round them exactly when their areas add up to it.
        Assert.Equal(bounds.Width * bounds.Height, recipe.Widgets.Sum(w => w.Box.Width * w.Box.Height), 3);
    }

    /// <summary>[S-12485] The groups whose Header says less than their name: the subject alone.</summary>
    private static readonly Dictionary<string, Str> ShorterTitles = new(StringComparer.Ordinal)
    {
        ["weatherStation"] = Str.Groups_Recipe_Weather,
        ["cpuDetails"] = Str.Groups_Recipe_Cpu,
        ["memoryDetails"] = Str.Groups_Recipe_Memory,
        ["gpuDetails"] = Str.Groups_Recipe_Gpu,
        ["networkDetails"] = Str.Groups_Recipe_Network,
        ["pingDetails"] = Str.Groups_Recipe_Ping,
        ["batteryDetails"] = Str.Groups_Recipe_Battery,
    };

    /// <summary>[S-12485] Every ready made group starts with its header widget or a member that says its name.</summary>
    private static void EveryReadyMadeGroupStartsWithItsHeaderWidgetOrAMemberThatSaysItsName(string id)
    {
        var recipe = Of(id);
        var header = recipe.Widgets[0];
        var bounds = recipe.Bounds;
        var title = ShorterTitles.TryGetValue(id, out var shorter) ? shorter : recipe.Name;
        if (header.Kind != "header")
        {
            // [S-21303] None only where a member's own bar says the title.
            Assert.Contains(title.Text(), BarTitles(ReadyMadeGroups.Build(recipe, Screen)!));
            return;
        }

        // Across the group's top; no other Header in it.
        Assert.Equal("header", header.Kind);
        Assert.Equal(new ReadyMadeBox(bounds.X, bounds.Y, bounds.Width, header.Box.Height), header.Box);
        Assert.DoesNotContain(recipe.Widgets.Skip(1), w => w.Kind == "header");

        // Its fragment: the recipe's title (or the shorter one) in the language now, and nothing else.
        using var fragment = JsonDocument.Parse(header.Fragment!);
        Assert.Equal(title.Text(), Assert.Single(fragment.RootElement.EnumerateObject()).Value.GetString());

        // Every member stands under it, and something meets its foot all along: the group is one panel under its header.
        Assert.All(recipe.Widgets.Skip(1), w => Assert.True(w.Box.Y >= header.Box.Bottom, $"{id}: {w.Kind} stands over the header"));
        var under = recipe.Widgets.Skip(1).Where(w => w.Box.Y == header.Box.Bottom).ToList();
        Assert.Equal(header.Box.Width, under.Sum(w => w.Box.Width), 3);
    }

    /// <summary>[S-12485] A placed group s header carries the title in its config.</summary>
    private static void APlacedGroupSHeaderCarriesTheTitleInItsConfig(string id)
    {
        var widgets = ReadyMadeGroups.Build(Of(id), Screen)!;
        if (widgets[0].Config is not Themia.Widget.Header.HeaderConfig header)
        {
            return;
        }

        Assert.False(string.IsNullOrWhiteSpace(header.Text));
        Assert.Equal(string.Empty, header.Glyph);
    }

    /// <summary>The titles the members' own bars say, and whether any has one.</summary>
    private static List<string> BarTitles(IEnumerable<WidgetInstance> widgets)
        => [.. widgets.Where(w => w.Config is IHeaded { Head.Place: not HeadPlace.Hidden }).Select(w => ModuleCatalog.Of(w.Kind).Label.Text())];

    /// <summary>[S-21303] A name is written once: no Header says what a member's own bar says, and it is a bar only where no member has one.</summary>
    private static void AGroupSHeaderNeverRepeatsAMemberSTitleNorStandsAsABarOverABar(string id)
    {
        var widgets = ReadyMadeGroups.Build(Of(id), Screen)!;
        if (widgets[0].Config is not Themia.Widget.Header.HeaderConfig header)
        {
            return;
        }

        var bars = BarTitles(widgets.Skip(1));
        Assert.DoesNotContain(header.Text, bars);
        Assert.Equal(bars.Count > 0 ? HeaderArrangement.Heading : HeaderArrangement.Bar, Of(id).Widgets[0].Box.Height);
    }

    [Fact]
    public void S21303_the_first_run_desktop_places_no_header_that_repeats_a_widget_s_title()
    {
        foreach (var seeds in new[] { FirstRunDesktop.Home, FirstRunDesktop.Work })
        {
            var widgets = seeds.Select(s => FirstRunDesktop.Build(s)!).ToList();
            var titles = BarTitles(widgets);
            Assert.All(widgets.Select(w => w.Config).OfType<Themia.Widget.Header.HeaderConfig>(), h => Assert.DoesNotContain(h.Text, titles));
        }
    }

    /// <summary>[S-12802] A groups header holds its place with its mates and names none until one is set.</summary>
    private static void AGroupsHeaderHoldsItsPlaceWithItsMatesAndNamesNoneUntilOneIsSet(string id)
    {
        // [S-12801] The members name no place; the header over them holds the group's place ([S-11753]) and names it
        // once it is set with them, never before (no switch of its own, owner 2026-11-19).
        var widgets = ReadyMadeGroups.Build(Of(id), Screen)!;
        if (widgets[0].Config is not Themia.Widget.Header.HeaderConfig header)
        {
            return;
        }

        Assert.IsAssignableFrom<IPlaced>(header);
        Assert.Null(header.PlaceLabel);
    }

    /// <summary>[S-2472] Fits a1280 by720 work area.</summary>
    private static void FitsA1280By720WorkArea(string id)
    {
        var bounds = Of(id).Bounds;

        Assert.True(bounds.Width <= WorkWidth && bounds.Height <= WorkHeight, $"{id} is {bounds.Width} x {bounds.Height} DIPs");
    }

    /// <summary>[S-2472] Has its words and a glyph.</summary>
    private static void HasItsWordsAndAGlyph(string id)
    {
        var recipe = Of(id);

        Assert.False(string.IsNullOrWhiteSpace(recipe.Name.Text()));
        Assert.False(string.IsNullOrWhiteSpace(recipe.About.Text()));
        Assert.False(string.IsNullOrEmpty(recipe.Glyph));
        Assert.Single(ReadyMadeGroups.All, r => r.Id == id);
    }

    [Fact]
    public void S2474_the_three_seeds_are_offered_in_order()
    {
        Assert.Equal(["thisPc", "myDay", "weatherStation"], ReadyMadeGroups.Offered().Select(r => r.Id).Take(3));
    }

    [Fact]
    public void S2474_this_pc_is_one_column_of_one_width_each_reading_over_its_graph()
    {
        // [S-20959] Each is the meters' card at the size it has, its graph where the box has room; [S-1194] the network's is the Download widget's under it.
        var recipe = ReadyMadeGroups.ThisPc;
        Assert.Equal(["header", "cpu", "memory", "disk", "network", "networkDownload"], recipe.Widgets.Select(w => w.Kind));
        Assert.All(recipe.Widgets.Where(w => w.Kind != "header"), w => Assert.Null(w.Config));

        // One left edge, one width, each box right under the one before it.
        Assert.All(recipe.Widgets, w => Assert.Equal((0d, recipe.Bounds.Width), (w.Box.X, w.Box.Width)));
        for (var i = 1; i < recipe.Widgets.Count; i++)
        {
            Assert.Equal(recipe.Widgets[i - 1].Box.Bottom, recipe.Widgets[i].Box.Y);
        }
    }

    [Fact]
    public void S11209_my_files_is_offered_and_its_two_widgets_sit_at_their_kinds_sizes_and_join()
    {
        var recipe = Assert.Single(ReadyMadeGroups.Offered(), r => r.Id == "myFiles");
        Assert.Equal(["header", "folder", "recentFiles"], recipe.Widgets.Select(w => w.Kind));

        // Each box is what its kind's sizing makes of it, so placing it moves nothing.
        foreach (var part in recipe.Widgets)
        {
            var widget = FirstRunDesktop.Build(new FirstRunDesktop.Seed(part.Kind, new Themia.Core.Geometry.FracRect(0, 0, 0.1, 0.1), Config: part.Fragment))!;
            var sizing = ModuleCatalog.Of(new WidgetId(part.Kind)).Sizing(widget.Config);
            Assert.Equal(new SizeDip(part.Box.Width, part.Box.Height), sizing.Fit(new SizeDip(part.Box.Width, part.Box.Height)));
        }

        // One panel: the folder as tall as the recent files beside it.
        Assert.Equal(recipe.Widgets[1].Box.Height, recipe.Widgets[2].Box.Height);
    }

    /// <summary>
    /// [S-21974] Every single metric of a ready-made group stands in the box the group draws, any being the card's, so the group lays as drawn: nothing grows, no hole under a metric, its neighbours still touching.
    /// </summary>
    [Fact]
    public void S21974_a_group_s_metrics_stand_in_their_boxes_and_lay_as_drawn()
    {
        foreach (var recipe in ReadyMadeGroups.All)
        {
            var widgets = ReadyMadeGroups.Build(recipe, Screen);
            Assert.NotNull(widgets);
            var laid = ReadyMadeGroups.Laid(recipe, Screen, new PlacementSizes(1)).Select(r => GridGeometry.PaintedCell(r, Screen, 1)).ToList();
            for (var i = 0; i < recipe.Widgets.Count; i++)
            {
                if (widgets![i].Config is not IMetric)
                {
                    continue;
                }

                var box = recipe.Widgets[i].Box;
                var sizing = SizeFit.Of(widgets[i].Config);
                Assert.True(box.Height >= sizing.Min.Height - 1e-6 && box.Height <= sizing.Max.Height + 1e-6, $"{recipe.Id}: {recipe.Widgets[i].Kind} {box.Height} tall");
                Assert.Equal(box.Height, laid[i].Height, 6);
            }
        }
    }

    // ---- [S-2471] placing one ---------------------------------------------------------------------

    [Fact]
    public void S2471_placing_lands_every_widget_loose_and_selected_in_one_step()
    {
        var state = new AppState { Views = [ViewState.Create("v")] };
        state.ActiveViewId = state.Views[0].Id;
        var history = new LayoutHistory(state);
        var payload = PlacementPayload.ForReadyMade(ReadyMadeGroups.ThisPc);

        var plan = payload.Plan(0.5, 0.5, Screen);
        state.ApplyPlacement(plan, state.Views[0].Id, v => v.Design);
        history.Commit(state, UndoActions.ForPlacement(payload.Mode));

        // [S-2475] After the placement a collection of regular widgets: what the placement selects, nothing more.
        var view = state.Views[0];
        Assert.Equal(ReadyMadeGroups.ThisPc.Widgets.Count, view.Widgets.Count);
        Assert.Equal(plan.Roots, view.Widgets.Select(w => w.Id));
        Assert.Equal(1, history.UndoCount);

        history.Undo(state);
        Assert.Empty(state.Views[0].Widgets);
    }

    [Fact]
    public void S2471_the_widgets_land_where_the_ghost_was_and_still_touch()
    {
        var payload = PlacementPayload.ForReadyMade(ReadyMadeGroups.MyDay);

        var ghost = payload.Outlines(0.4, 0.4, Screen);
        var plan = payload.Plan(0.4, 0.4, Screen);

        Assert.Equal(ghost.Select(g => g.Rect), plan.Added.Select(w => w.Rect));
        Assert.Equal(ReadyMadeGroups.MyDay.Widgets.Select(w => new WidgetId(w.Kind)), ghost.Select(g => g.Kind));
        var clock = GridGeometry.PaintedCell(plan.Added[1].Rect, Screen, 1);
        var meeting = GridGeometry.PaintedCell(plan.Added[2].Rect, Screen, 1);
        Assert.Equal(clock.Y + clock.Height, meeting.Y, 6);
        Assert.Equal(320, clock.Width, 6);
    }

    [Fact]
    public void S2471_the_licence_counts_a_recipe_as_its_widgets_one_by_one()
    {
        var payload = PlacementPayload.ForReadyMade(ReadyMadeGroups.ThisPc);
        var state = new AppState { Views = [ViewState.Create("v")] };

        Assert.Equal(ReadyMadeGroups.ThisPc.Widgets.Count, payload.Creates);
        Assert.Equal(ReadyMadeGroups.ThisPc.Widgets.Count, payload.Count);
        Assert.Equal(ReadyMadeGroups.ThisPc.Widgets.Count, payload.Plan(0.5, 0.5, Screen).NetAdded(state));
        Assert.Equal(UndoAction.Add, UndoActions.ForPlacement(payload.Mode));
    }

    [Fact]
    public void S2471_each_placement_is_new_widgets_with_new_ids()
    {
        var payload = PlacementPayload.ForReadyMade(ReadyMadeGroups.Weather);

        var first = payload.Plan(0.3, 0.3, Screen);
        var second = payload.Plan(0.6, 0.3, Screen);

        Assert.Empty(first.Roots.Intersect(second.Roots));
    }

    // ---- [S-2473] the add menu ---------------------------------------------------------------------

    [Fact]
    public void S2473_the_add_page_opens_on_the_ready_made_groups_first()
    {
        var page = AddPage.Of([.. ModuleCatalog.Widgets.Select(w => w.Id)], ReadyMadeGroups.Offered());

        Assert.Equal(AddFolderId.Start, page.Rail[0].Id);
        var first = page.Sections(AddFolderId.Start)[0];
        Assert.Equal(AddSectionKind.ReadyMade, first.Kind);
        Assert.Equal(new AddGroupTile(ReadyMadeGroups.MyDay), first.Tiles[0]);
    }

    [Fact]
    public void S2473_no_ready_made_group_no_ready_made_section()
    {
        var page = AddPage.Of([.. ModuleCatalog.Widgets.Select(w => w.Id)], []);

        Assert.DoesNotContain(page.Rail.SelectMany(t => page.Sections(t.Id)), s => s.Kind == AddSectionKind.ReadyMade);
    }

    // ---- [S-2475] the picture ----------------------------------------------------------------------

    /// <summary>[S-2475] The recipe scene is its widgets with no edit chrome.</summary>
    private static void TheRecipeSceneIsItsWidgetsWithNoEditChrome(string id)
    {
        var recipe = Of(id);

        var scene = ReadyMadeScene.Of(recipe, new Dictionary<string, string>()).Scenes[0];

        Assert.Equal(recipe.Widgets.Count, scene.Widgets.Count);
        Assert.Null(scene.Edit);
        Assert.Empty(scene.Selected);
        Assert.Empty(SceneWidgets.Check(scene, SceneScreen.Default));
    }

    /// <summary>[S-2475] Asked for edit mode the placed widgets are selected under the bar.</summary>
    private static void AskedForEditModeThePlacedWidgetsAreSelectedUnderTheBar(string id)
    {
        var recipe = Of(id);

        var scene = ReadyMadeScene.Of(recipe, new Dictionary<string, string>(), edit: true).Scenes[0];

        Assert.True(scene.Edit is { Bar: true });
        Assert.Equal(scene.Widgets, scene.Selected);
        Assert.Empty(SceneWidgets.Check(scene, SceneScreen.Default));
    }
}
