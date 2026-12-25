using System.Text.Json;
using System.Text.Json.Serialization;
using Themia.Core.Geometry;
using Themia.Core.Icons;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>Widget styles ([S-6000]..[S-6010]): the registry, the stored value and the strip's Style choice.</summary>
public sealed class WidgetStylesTests
{
    private static WidgetInstance Widget(WidgetId kind, string id)
    {
        var widget = WidgetInstance.Create(kind, new FracRect(0, 0, 0.1, 0.1));
        widget.Id = id;
        return widget;
    }

    private static (AppState State, ViewState View) State(params WidgetInstance[] widgets)
    {
        var view = ViewState.Create("v");
        view.AddRange(widgets);
        return (new AppState { Views = [view] }, view);
    }

    private static WidgetSelection Selecting(ViewState view, params string[] ids)
    {
        var selection = new WidgetSelection();
        selection.Replace(view.Id, ids);
        return selection;
    }

    [Fact]
    public void S6001_every_styled_kind_is_found_through_its_config_with_sound_options()
    {
        var kinds = WidgetStyles.StyledKinds.ToList();
        Assert.Contains(new WidgetId("clock"), kinds);

        foreach (var kind in ModuleCatalog.Widgets.Select(w => w.Id).ToArray())
        {
            var config = WidgetConfig.CreateDefault(kind);
            var styles = WidgetStyles.For(kind);

            if (config is not IStyled styled)
            {
                Assert.Empty(styles);
                Assert.Null(WidgetStyles.Current(config));
                continue;
            }

            Assert.Same(styled.Styles, styles);
            if (styled is Themia.Sdk.Items.IItemListLayout && styles.Count == 1)
            {
                // [S-22063] A list of one kind offers no choice of it.
                Assert.False(WidgetStyles.Offers(kind));
                continue;
            }

            Assert.True(styles.Count >= 2, $"{kind}: a style choice needs two styles");

            // The default config has the first style; values and names are unique; every glyph is a Fluent icon.
            Assert.Equal(styles[0].Value, styled.StyleValue);
            Assert.Equal(styles.Count, styles.Select(s => s.Value).Distinct().Count());
            Assert.Equal(styles.Count, styles.Select(s => s.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.All(styles, s => Assert.InRange(s.Glyph, 0xE700, 0xF8FF));
            Assert.All(styles, s => Assert.Contains(FluentIcons.All, icon => icon.Code == s.Glyph));
            Assert.All(styles, s => Assert.True(char.IsAsciiLetterLower(s.Name[0]), $"{kind}: '{s.Name}' is not camelCase"));
        }
    }

    [Fact]
    public void S6001_every_styled_config_keeps_its_style_through_a_clone_and_a_save()
    {
        foreach (var kind in WidgetStyles.StyledKinds)
        {
            var styles = WidgetStyles.For(kind);
            var last = styles[^1];
            var widget = Widget(kind, "w");
            Assert.True(WidgetStyles.Set(widget.Config, last.Value));

            Assert.Equal(last.Value, WidgetStyles.Current(widget.Config.Clone()));

            var (state, _) = State(widget);
            var json = JsonSerializer.Serialize(state, StateJson.AppState);
            Assert.Contains($"\"style\": \"{last.Name}\"", json, StringComparison.Ordinal);

            var back = StateDocument.Parse(json).State!.Views[0].Find("w")!;
            Assert.Equal(last.Value, WidgetStyles.Current(back.Config));
        }
    }

    [Fact]
    public void S6003_setting_a_style_the_kind_does_not_have_writes_nothing()
    {
        var clock = new ClockConfig();

        Assert.False(WidgetStyles.Set(clock, 99));
        Assert.False(WidgetStyles.Set(clock, (int)ClockStyle.Digital));
        Assert.Equal(ClockStyle.Digital, clock.Style);
        Assert.True(WidgetStyles.Set(clock, (int)ClockStyle.Word));
        Assert.Equal(ClockStyle.Word, clock.Style);
        Assert.False(WidgetStyles.Set(new CpuConfig(), 99));
        Assert.False(WidgetStyles.Set(WidgetConfig.CreateDefault(ModuleCatalog.Widgets.Select(w => w.Id).ToArray().First(k => !WidgetStyles.Offers(k))), 1));
    }

    [Theory]
    [InlineData("\"sundial\"")]
    [InlineData("4")]
    [InlineData("\"7\"")]
    [InlineData("null")]
    [InlineData("{}")]
    public void S6004_an_unknown_stored_style_is_repaired_to_the_first_and_reported(string stored)
    {
        var json = $$"""
            {
              "schemaVersion": 4,
              "views": [ { "id": "v1", "name": "Desktop", "widgets": [
                { "id": "w", "kind": "Clock", "config": { "kind": "clock", "style": {{stored}} } }
              ], "arrangement": { "grid": { "columns": 1000, "rows": 1000 }, "boxes": [ { "id": "w", "column": 100, "row": 100, "columns": 200, "rows": 200 } ] } } ],
              "activeViewId": "v1",
              "monitorViews": {}
            }
            """;

        var parsed = StateDocument.Parse(json);

        Assert.Equal(ClockStyle.Digital, ((ClockConfig)parsed.State!.Views[0].Find("w")!.Config).Style);
        Assert.Contains(parsed.Repairs, r => r.Contains("style", StringComparison.Ordinal));
    }

    [Fact]
    public void S6004_a_stored_name_reads_in_any_case_and_a_sound_style_needs_no_repair()
    {
        var config = (ClockConfig)ConfigJson.Read("Clock", """{"kind":"clock","style":"Flip"}""");
        Assert.Equal(ClockStyle.Flip, config.Style);
        Assert.Null(WidgetStyles.Repair(config));

        config.Style = (ClockStyle)42;
        Assert.NotNull(WidgetStyles.Repair(config));
        Assert.Equal(ClockStyle.Digital, config.Style);
    }

    [JsonConverter(typeof(StyleJsonConverter<Kept, Dropped>))]
    private enum Kept
    {
        First = 0,
        Second = 1,
    }

    private sealed class Dropped : IRetiredStyles<Kept>
    {
        public static IReadOnlyDictionary<string, Kept> Retired { get; } = new Dictionary<string, Kept>(StringComparer.OrdinalIgnoreCase)
        {
            ["gone"] = Kept.First,
            ["alsoGone"] = Kept.Second,
        };
    }

    [Theory]
    [InlineData("\"gone\"", 0)]
    [InlineData("\"alsoGone\"", 1)]
    [InlineData("\"ALSOGONE\"", 1)]
    [InlineData("\"sundial\"", null)]
    [InlineData("3", null)]
    public void S21330_a_retired_name_reads_as_its_successor_to_put_in_and_never_as_a_style(string stored, int? successor)
    {
        var read = JsonSerializer.Deserialize<Kept>(stored);

        Assert.False(Enum.IsDefined(read));
        Assert.Equal(successor, StyleJson.Successor((int)read));
    }

    [Fact]
    public void S21330_a_style_still_there_reads_and_writes_as_its_name()
    {
        Assert.Equal(Kept.Second, JsonSerializer.Deserialize<Kept>("\"second\""));
        Assert.Equal("\"second\"", JsonSerializer.Serialize(Kept.Second));
        Assert.Null(StyleJson.Successor((int)Kept.Second));
    }

    [Fact]
    public void S6006_a_style_is_found_by_its_wire_name()
    {
        Assert.Equal((int)ClockStyle.Word, WidgetStyles.Find(new WidgetId("clock"), "WORD")!.Value.Value);
        Assert.Null(WidgetStyles.Find(new WidgetId("clock"), "sundial"));
        Assert.Null(WidgetStyles.Find(new WidgetId("cpu"), "digital"));
    }

    [Fact]
    public void S6007_one_widget_of_a_styled_kind_offers_its_style()
    {
        var clock = Widget(new WidgetId("clock"), "a");
        ((ClockConfig)clock.Config).Style = ClockStyle.Flip;
        var (state, view) = State(clock);

        var offer = QuickSet.For(state, Selecting(view, "a"), view.Id);

        Assert.True(offer.HasStyle);
        Assert.Equal(new WidgetId("clock"), offer.StyleKind);
        Assert.Equal((int)ClockStyle.Flip, offer.Style);
    }

    [Fact]
    public void S6007_a_kind_without_styles_or_a_mixed_kind_selection_offers_none()
    {
        // Any kind without styles: which those are changes as kinds gain them.
        var plain = ModuleCatalog.Widgets.Select(w => w.Id).ToArray().First(k => !WidgetStyles.Offers(k));
        var (state, view) = State(Widget(plain, "plain"), Widget(new WidgetId("clock"), "clock"), Widget(new WidgetId("cpu"), "cpu"));

        Assert.False(QuickSet.For(state, Selecting(view, "plain"), view.Id).HasStyle);
        Assert.False(QuickSet.For(state, Selecting(view, "cpu", "clock"), view.Id).HasStyle);
    }

    [Fact]
    public void S6007_several_of_one_kind_offer_the_shared_style_or_none_ticked()
    {
        var a = Widget(new WidgetId("clock"), "a");
        var b = Widget(new WidgetId("clock"), "b");
        var (state, view) = State(a, b);

        var same = QuickSet.For(state, Selecting(view, "a", "b"), view.Id);
        Assert.True(same.HasStyle);
        Assert.Equal((int)ClockStyle.Digital, same.Style);

        ((ClockConfig)b.Config).Style = ClockStyle.Analog;
        var mixed = QuickSet.For(state, Selecting(view, "a", "b"), view.Id);
        Assert.True(mixed.HasStyle);
        Assert.Null(mixed.Style);
    }

    [Fact]
    public void S6008_setting_the_style_reaches_every_selected_widget_and_counts_the_changes()
    {
        var a = Widget(new WidgetId("clock"), "a");
        var b = Widget(new WidgetId("clock"), "b");
        var c = Widget(new WidgetId("clock"), "c");
        ((ClockConfig)b.Config).Style = ClockStyle.Flip;
        var (_, view) = State(a, b, c);

        Assert.Equal(1, QuickSet.SetStyle(view, ["a", "b"], (int)ClockStyle.Flip));
        Assert.Equal(ClockStyle.Flip, ((ClockConfig)a.Config).Style);
        Assert.Equal(ClockStyle.Digital, ((ClockConfig)c.Config).Style);
        Assert.Equal(0, QuickSet.SetStyle(view, ["a", "b"], 99));
    }

    [Fact]
    public void S6075_a_gallery_of_one_picture_offers_no_style_and_keeps_it_for_a_folder()
    {
        var one = Widget(new WidgetId("gallery"), "one");
        var folder = Widget(new WidgetId("gallery"), "folder");
        ((GalleryConfig)one.Config).Source = GallerySource.File;
        ((GalleryConfig)one.Config).Style = GalleryStyle.Grid;
        var (state, view) = State(one, folder);

        Assert.False(WidgetStyles.Applies(one.Config));
        Assert.False(QuickSet.For(state, Selecting(view, "one"), view.Id).HasStyle);

        // The photo of the day is one picture too.
        ((GalleryConfig)one.Config).Source = GallerySource.Bing;
        Assert.False(QuickSet.For(state, Selecting(view, "one"), view.Id).HasStyle);

        // With a folder among them the looks differ again: the choice is there, and the style was kept.
        Assert.True(QuickSet.For(state, Selecting(view, "one", "folder"), view.Id).HasStyle);
        ((GalleryConfig)one.Config).Source = GallerySource.Folder;
        var offer = QuickSet.For(state, Selecting(view, "one"), view.Id);
        Assert.True(offer.HasStyle);
        Assert.Equal((int)GalleryStyle.Grid, offer.Style);
    }
}
