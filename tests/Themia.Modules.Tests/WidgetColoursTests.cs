using System.Text.Json;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Scratchpad;
using Themia.Widget.Tasks;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>A widget's own colours: the slots every kind declares, how they are stored, what a card draws of them, and the settings page's rows.</summary>
public sealed class WidgetColoursTests
{
    private static readonly RgbColor Dark = new(32, 32, 32), Light = new(251, 251, 251);

    private static WidgetInstance Widget(string kind, string id)
    {
        var widget = WidgetInstance.Create(new WidgetId(kind), new FracRect(0, 0, 0.1, 0.1));
        widget.Id = id;
        return widget;
    }

    private static IReadOnlyList<ColourSlot> Slots(WidgetInstance widget) => ModuleCatalog.Of(widget.Kind).Colours(widget.Config);

    private static (AppState State, ViewState View, WidgetSelection Selection) Selected(params WidgetInstance[] widgets)
    {
        var view = ViewState.Create("v");
        view.AddRange(widgets);
        var selection = new WidgetSelection();
        selection.Replace(view.Id, widgets.Select(w => w.Id));
        return (new AppState { Views = [view] }, view, selection);
    }

    /// <summary>Every kind's default config in each of its styles.</summary>
    private static IEnumerable<(string Name, IReadOnlyList<ColourSlot> Slots)> Faces()
    {
        foreach (var descriptor in ModuleCatalog.Widgets)
        {
            foreach (var style in WidgetStyles.For(descriptor.Id).Select(s => (int?)s.Value).DefaultIfEmpty(null))
            {
                var config = WidgetConfig.CreateDefault(descriptor.Id);
                if (style is { } value)
                {
                    WidgetStyles.Set(config, value);
                }

                yield return ($"{descriptor.Id.Value} {style}", descriptor.Colours(config));
            }
        }
    }

    [Fact]
    public void S24915_every_slot_of_every_kind_and_style_is_named_once_and_is_a_role_a_slot_may_be()
    {
        Assert.All(Faces(), face =>
        {
            Assert.All(face.Slots, slot =>
            {
                Assert.Contains(slot.Role, ColourSlots.Roles);
                Assert.False(string.IsNullOrWhiteSpace(slot.Label.Text()), $"{face.Name}: {slot.Role} has no name");
            });
            Assert.Equal(face.Slots.Count, face.Slots.Select(s => s.Role).Distinct().Count());
            Assert.Equal(face.Slots.Count, face.Slots.Select(s => s.Label.Text()).Distinct(StringComparer.CurrentCultureIgnoreCase).Count());
        });
    }

    [Fact]
    public void S24915_a_style_without_a_graph_has_no_graphs_colour()
    {
        var cpu = Widget("cpu", "a");
        Assert.Equal([ColourRole.Accent, ColourRole.Caution, ColourRole.Critical], Slots(cpu).Select(s => s.Role));

        WidgetStyles.Set(cpu.Config, (int)MeterStyle.Values);
        Assert.Equal([ColourRole.Caution, ColourRole.Critical], Slots(cpu).Select(s => s.Role));
    }

    /// <summary>[S-25137] Found by --check colours: a compact list has no bars, so a colour for them did nothing.</summary>
    [Theory]
    [InlineData("bluetooth")]
    [InlineData("deviceBatteries")]
    [InlineData("drives")]
    public void S24915_a_compact_list_has_no_graphs_colour(string kind)
    {
        var list = Widget(kind, "a");
        WidgetStyles.Set(list.Config, (int)ItemStyle.List);
        ((IListDensity)list.Config).Density = ItemDensity.Dense;
        Assert.Contains(ColourRole.Accent, Slots(list).Select(s => s.Role));

        ((IListDensity)list.Config).Density = ItemDensity.Compact;
        Assert.Equal([ColourRole.Critical], Slots(list).Select(s => s.Role));
    }

    /// <summary>[S-25137] Found by --check colours: the pad's only colour marks the selected tool.</summary>
    [Fact]
    public void S24915_a_scratchpad_without_its_tools_has_no_colour_for_the_selected_one()
    {
        var pad = Widget("scratchpad", "a");
        Assert.Equal([ColourRole.Accent], Slots(pad).Select(s => s.Role));

        ((ScratchpadConfig)pad.Config).HiddenParts = [ScratchpadPart.Tools];
        Assert.Empty(Slots(pad));
    }

    /// <summary>[S-25137] Found by --check colours: a task list without due dates marks none as overdue.</summary>
    [Fact]
    public void S24915_tasks_without_their_due_dates_have_no_colour_for_the_overdue_ones()
    {
        var tasks = Widget("tasks", "a");
        Assert.Contains(ColourRole.Critical, Slots(tasks).Select(s => s.Role));

        ((TasksConfig)tasks.Config).HiddenParts = [TasksPart.DueDate];
        Assert.Equal([ColourRole.Accent], Slots(tasks).Select(s => s.Role));
    }

    [Fact]
    public void S24915_each_role_is_stored_by_a_name_that_reads_back()
        => Assert.All(ColourSlots.Roles, role => Assert.Equal(role, ColourSlots.Of(ColourSlots.Key(role))));

    [Fact]
    public void S24916_the_colours_survive_a_save_a_load_a_duplicate_and_a_taken_look()
    {
        var state = AppState.CreateDefault();
        var widget = state.Views[0].Widgets[0];
        widget.Colours = WidgetColours.None.With(ColourRole.Accent, new ColourPair("#C42B1C", "#FF99A4")).With(ColourRole.Critical, ColourPair.Of("#123456"));

        var back = JsonSerializer.Deserialize(JsonSerializer.Serialize(state, StateJson.AppState), StateJson.AppState)!;

        Assert.True(widget.Colours.SameAs(back.Views[0].Widgets[0].Colours));
        Assert.Equal(("#C42B1C", "#FF99A4"), (back.Views[0].Widgets[0].Colours.Of(ColourRole.Accent).Light, back.Views[0].Widgets[0].Colours.Of(ColourRole.Accent).Dark));
        Assert.False(back.Views[0].Widgets[1].Colours.IsSet);
        Assert.True(widget.Colours.SameAs(widget.Clone().Colours));
    }

    [Fact]
    public void S24916_a_widget_without_colours_of_its_own_writes_nothing_of_them()
    {
        var widget = Widget("cpu", "a");
        Assert.False(JsonSerializer.SerializeToElement(widget.Widget, StateJson.ViewWidget).TryGetProperty("colours", out _));

        widget.Colours = WidgetColours.None.With(ColourRole.Accent, ColourPair.Of("#FF8000"));
        Assert.True(JsonSerializer.SerializeToElement(widget.Widget, StateJson.ViewWidget).TryGetProperty("colours", out _));
    }

    [Theory]
    [InlineData("""{ "accent": { "dark": "#FF0000" }, "sparkle": { "dark": "#00FF00" } }""")]
    [InlineData("""{ "accent": { "dark": "#FF0000" }, "critical": "#00FF00" }""")]
    [InlineData("""{ "accent": { "dark": "#FF0000" }, "critical": { "dark": 7 } }""")]
    [InlineData("""{ "accent": { "dark": "#FF0000" }, "critical": null, "textPrimary": { "dark": "#00FF00" } }""")]
    public void S24916_an_unknown_or_a_broken_slot_is_left_out_and_the_others_stay(string json)
    {
        var colours = JsonSerializer.Deserialize<WidgetColours>(json)!;

        Assert.Equal("#FF0000", Assert.Single(colours.Set).Colours.Dark);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("\"red\"")]
    [InlineData("3")]
    public void S24916_colours_that_are_no_object_are_none(string json)
        => Assert.False(JsonSerializer.Deserialize<WidgetColours>(json)!.IsSet);

    [Fact]
    public void S24916_load_validation_takes_out_a_text_that_is_no_colour_and_says_so()
    {
        var state = AppState.CreateDefault();
        var widget = state.Views[0].Widgets[0];
        widget.Colours = WidgetColours.None.With(ColourRole.Accent, new ColourPair(dark: "reddish")).With(ColourRole.Gain, ColourPair.Of("#abcdef"));

        var repairs = StateRepair.Repair(state);

        Assert.Equal((ColourRole.Gain, "#ABCDEF"), (Assert.Single(widget.Colours.Set).Role, widget.Colours.Of(ColourRole.Gain).Dark));
        Assert.Contains(repairs, r => r.Contains(widget.Id, StringComparison.Ordinal) && r.Contains("accent colour", StringComparison.Ordinal));
    }

    [Fact]
    public void S24917_a_widget_with_no_colour_of_its_own_draws_in_the_themes_alone()
        => Assert.All(Faces(), face => Assert.Null(CardColours.Of(WidgetColours.None, face.Slots, dark: true, Dark)));

    [Fact]
    public void S24917_a_slot_with_a_colour_is_drawn_in_it_and_every_other_in_the_themes()
    {
        var own = CardColours.Of(WidgetColours.None.With(ColourRole.Accent, ColourPair.Of("#FF8000")), Slots(Widget("cpu", "a")), dark: true, Dark)!;

        Assert.Equal((new RgbColor(255, 128, 0), 1.0), own.For("AccentFillColorDefaultBrush", text: false));
        Assert.Equal((new RgbColor(255, 128, 0), 0.9), own.For("AccentFillColorSecondaryBrush", text: false));
        Assert.Null(own.For("SystemFillColorCriticalBrush", text: false));
        Assert.Null(own.For("TextFillColorPrimaryBrush", text: true));
    }

    [Fact]
    public void S24917_a_colour_of_another_styles_slot_is_kept_and_not_drawn()
    {
        var cpu = Widget("cpu", "a");
        cpu.Colours = WidgetColours.None.With(ColourRole.Accent, ColourPair.Of("#FF8000"));
        WidgetStyles.Set(cpu.Config, (int)MeterStyle.Values);

        Assert.Null(CardColours.Of(cpu.Colours, Slots(cpu), dark: true, Dark));
        Assert.True(cpu.Colours.IsSet);
    }

    [Theory]
    [InlineData("#202020", true)]
    [InlineData("#FFFFFF", false)]
    [InlineData("#FFF200", false)]
    public void S24917_a_colour_that_would_vanish_is_moved_until_it_reads_and_a_word_further_than_a_shape(string picked, bool dark)
    {
        var ground = dark ? Dark : Light;
        var own = CardColours.Of(WidgetColours.None.With(ColourRole.Critical, ColourPair.Of(picked)), Slots(Widget("cpu", "a")), dark, ground)!;

        Assert.True(ReadableColour.Contrast(own.For("SystemFillColorCriticalBrush", text: false)!.Value.Colour, ground) >= 3);
        Assert.True(ReadableColour.Contrast(own.For("SystemFillColorCriticalBrush", text: true)!.Value.Colour, ground) >= 4.5);
    }

    [Fact]
    public void S24917_on_no_known_ground_a_colour_is_as_picked()
        => Assert.Equal(new RgbColor(32, 32, 32), CardColours.Of(WidgetColours.None.With(ColourRole.Accent, ColourPair.Of("#202020")), Slots(Widget("cpu", "a")), dark: true, ground: null)!.For("AccentFillColorDefaultBrush", text: false)!.Value.Colour);

    [Fact]
    public void S24917_the_rendering_mode_has_its_say_over_a_picked_colour_too()
        => Assert.Equal(new RgbColor(200, 200, 200), CardColours.Of(WidgetColours.None.With(ColourRole.Accent, ColourPair.Of("#FF0000")), Slots(Widget("cpu", "a")), dark: true, Dark, _ => new RgbColor(200, 200, 200))!.For("AccentFillColorDefaultBrush", text: false)!.Value.Colour);

    [Theory]
    [InlineData("#FFD60A", 0)]
    [InlineData("#5B2BE0", 255)]
    public void S24918_what_stands_on_an_accent_of_its_own_is_black_or_white(string accent, int ink)
    {
        var own = CardColours.Of(WidgetColours.None.With(ColourRole.Accent, ColourPair.Of(accent)), [CommonSlots.Graph], dark: true, ground: null)!;

        Assert.Equal(new RgbColor((byte)ink, (byte)ink, (byte)ink), own.For("TextOnAccentFillColorPrimaryBrush", text: true)!.Value.Colour);
    }

    [Fact]
    public void S24919_the_page_has_a_section_of_the_widgets_colours_only_where_it_has_any()
    {
        var (state, view, selection) = Selected(Widget("cpu", "a"));
        var cpu = new SelectionModel(SelectionKind.One, QuickSet.For(state, selection, view.Id), []);
        Assert.Equal(SelectionSection.Colours, SelectionPage.Sections(cpu, ownLines: true, styleLines: true)[^1]);

        (state, view, selection) = Selected(Widget("quote", "a"));
        Assert.DoesNotContain(SelectionSection.Colours, SelectionPage.Sections(new SelectionModel(SelectionKind.One, QuickSet.For(state, selection, view.Id), []), ownLines: true, styleLines: true));
    }

    [Fact]
    public void S24919_several_widgets_offer_the_slots_they_share_and_say_where_they_differ()
    {
        var (cpu, memory, disk) = (Widget("cpu", "a"), Widget("memory", "b"), Widget("disk", "c"));
        cpu.Colours = WidgetColours.None.With(ColourRole.Accent, ColourPair.Of("#FF8000"));

        var two = QuickSet.ColoursOf([cpu, memory]);

        Assert.Equal([ColourRole.Accent, ColourRole.Caution, ColourRole.Critical], two.Select(c => c.Slot.Role));
        Assert.Null(two[0].Colours);
        Assert.False(two[1].Colours!.IsSet);
        Assert.Empty(QuickSet.ColoursOf([cpu, disk]));
    }

    [Fact]
    public void S24919_a_colour_is_set_on_the_selected_widgets_alone_and_taken_back_one_or_all()
    {
        var (_, view, _) = Selected(Widget("cpu", "a"), Widget("cpu", "b"), Widget("quote", "c"));
        var (first, second, quote) = (view.Widgets[0], view.Widgets[1], view.Widgets[2]);

        Assert.Equal(1, QuickSet.SetColour(view, ["a", "c"], ColourRole.Accent, ColourPair.Of("#FF8000")));
        Assert.Equal((true, false, false), (first.Colours.IsSet, second.Colours.IsSet, quote.Colours.IsSet));
        Assert.Equal(0, QuickSet.SetColour(view, ["a"], ColourRole.Accent, ColourPair.Of("#FF8000")));

        QuickSet.SetColour(view, ["a"], ColourRole.Critical, ColourPair.Of("#00AA00"));
        QuickSet.SetColour(view, ["a"], ColourRole.Accent, ColourPair.None);
        Assert.Equal(ColourRole.Critical, Assert.Single(first.Colours.Set).Role);

        Assert.Equal(1, QuickSet.ResetColours(view, ["a", "b"]));
        Assert.Same(WidgetColours.None, first.Colours);
    }

    [Fact]
    public void S24921_an_air_indexs_bands_are_named_by_its_scale()
    {
        Assert.Equal(6, CommonSlots.Air(us: true).Count);
        Assert.Equal("Fair", CommonSlots.Air(us: false)[1].Label.Text());
        Assert.Equal("Moderate", CommonSlots.Air(us: true)[1].Label.Text());
    }
}
