using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-12833] Every one-reading face states its parts and goes down to its main reading at 9 (owner, 2026-11-19: "for the
/// widgets that can scale there should basically be no lower limit except for one that makes sense so you can still see
/// the widget"; "do this for the other widgets too"): its captions, units, glyphs and controls give way first.
/// </summary>
public sealed class ReadingFaceFloorTests
{
    /// <summary>A kind in a style: its config.</summary>
    private static WidgetConfig Config(string kind, string style)
    {
        var id = new WidgetId(kind);
        var config = ModuleCatalog.Of(id).CreateDefault();
        if (style != "default" && WidgetStyles.Find(id, style) is { } found)
        {
            WidgetStyles.Set(config, found.Value);
        }

        return config;
    }

    /// <summary>The parts a kind states for its face: the same its sizing and its view take.</summary>
    private static FaceParts? Face(string kind, WidgetConfig config) => kind switch
    {
        "weatherNow" => WeatherNowStyles.Face((WeatherNowConfig)config),
        "airQuality" => AirLayout.Face((AirQualityConfig)config),
        "screenTime" => ScreenTimeReading.Face(),
        "alarm" => AlarmFace.Face((AlarmConfig)config, Strings.Current),
        "focusSession" => FocusSessionLayout.Face((FocusSessionConfig)config),
        "countdown" => CountdownLayout.Face((CountdownConfig)config, Strings.Current),
        _ => null,
    };

    /// <summary>
    /// Each one-reading face in each style: the most its least height may be now and what it was (2026-11-19, the
    /// caption's floor: its natural box at 0.75; the bar drive's ring keeps its own).
    /// </summary>
    public static TheoryData<string, string, double, double> Faces() => new()
    {
        { "screenTime", "default", 32, 57 },
        { "moon", "phaseMonth", 113, 141 },   // [S-15805] its cells' discs at the glyph floor under its name
        { "alarm", "default", 36, 131 },
        { "focusSession", "default", 36, 131 },
        { "countdown", "text", 40, 104 },
        { "countdown", "ring", 104, 281 },
        { "countdown", "flip", 40, 74 },
    };

    /// <summary>The faces that keep every part at every size of their range ([S-17842]).</summary>
    public static TheoryData<string, string> Whole() => new()
    {
        { "weatherNow", "largeIcon" },
        { "weatherNow", "minimal" },
        { "airQuality", "gauge" },
    };

    [Theory]
    [MemberData(nameof(Whole))]
    public void S17842_a_face_keeps_every_part_down_to_its_least_card_in_whole_cells(string kind, string style)
    {
        // WR-18, owner 2026-12-08: "generally speaking a widget should not change its layout with its size": the unit, the
        // glyph and the caption stay with the reading; the least card is where the whole face's smallest text reaches 9.
        var config = Config(kind, style);
        var face = Assert.IsType<FaceParts>(Face(kind, config));
        var sizing = ModuleCatalog.Of(new WidgetId(kind)).Sizing(config);
        Assert.Empty(sizing.Problems());
        Assert.True(sizing.Min.Width < sizing.Natural.Width || sizing.Min.Height < sizing.Natural.Height, $"{kind} {style}: no least under the natural");

        var grid = ItemGrid.Default();
        Assert.All(new[] { sizing.Min, sizing.Natural }, box => Assert.True(grid.IsWhole(box.Width, 1e-6) && grid.IsWhole(box.Height, 1e-6), $"{kind} {style}: {box} not whole cells"));

        for (var t = 1.0; t >= 0; t -= 0.02)
        {
            var width = sizing.Min.Width + (t * (sizing.Natural.Width - sizing.Min.Width)) - 24;
            var height = sizing.Min.Height + (t * (sizing.Natural.Height - sizing.Min.Height)) - 24;
            var fit = face.Fit(width, height);
            Assert.All(face.Sizes, size => Assert.True(fit.Draws(size), $"{kind} {style} {width}x{height}: {size} gave way"));
            Assert.All(face.Sizes, size => Assert.True(size * fit.Scale >= ScaleFloor.Text - 1e-6, $"{kind} {style}: {size} at {size * fit.Scale}"));
        }
    }

    [Theory]
    [MemberData(nameof(Faces))]
    public void S12833_each_one_reading_faces_least_card_is_its_main_reading_at_9(string kind, string style, double most, double before)
    {
        var sizing = ModuleCatalog.Of(new WidgetId(kind)).Sizing(Config(kind, style));

        Assert.InRange(sizing.Min.Height, WidgetSizing.LeastScaled, most);
        Assert.True(sizing.Min.Height <= before, $"{kind} {style}: {sizing.Min.Height} over {before}");
        Assert.True(sizing.Min.Width >= WidgetSizing.LeastScaled && sizing.Min.Width <= sizing.Natural.Width, $"{kind} {style}");
        Assert.Empty(sizing.Problems());
    }

    [Theory]
    [MemberData(nameof(Faces))]
    public void S12833_each_face_draws_every_part_at_its_natural_box_and_its_parts_only_go_as_its_card_shrinks(string kind, string style, double most, double before)
    {
        _ = (most, before);
        var config = Config(kind, style);
        if (Face(kind, config) is not { } face)
        {
            return;
        }

        var sizing = ModuleCatalog.Of(new WidgetId(kind)).Sizing(config);
        var over = kind == "screenTime" ? ScreenTimeReading.DayLine(((ScreenTimeConfig)config).Period) : 0;
        var natural = face.Fit(sizing.Natural.Width - 24, sizing.Natural.Height - 24 - over);
        Assert.All(face.Sizes, size => Assert.True(natural.Draws(size), $"{kind} {style}: {size} gave way at its natural box"));

        // Its fit fills the card (WR-1, WR-4: the block grows back into the room a part left), so its scale may rise where a
        // part goes; a part that went never comes back, and nothing it draws is under 9.
        var lastFloor = 0.0;
        var least = face.Fit(sizing.Min.Width - 24, sizing.Min.Height - 24 - over);
        for (var t = 1.0; t >= 0; t -= 0.02)
        {
            var width = sizing.Min.Width + (t * (sizing.Natural.Width - sizing.Min.Width)) - 24;
            var height = sizing.Min.Height + (t * (sizing.Natural.Height - sizing.Min.Height)) - 24 - over;
            var fit = face.Fit(width, height);
            Assert.True(fit.Floor >= lastFloor, $"{kind} {style} {width}x{height}: a part came back");
            Assert.All(face.Sizes.Where(fit.Draws), size => Assert.True(size * fit.Scale >= ScaleFloor.Text - 1e-6, $"{kind} {style}: {size} at {size * fit.Scale}"));
            lastFloor = fit.Floor;
        }

        // At its least card the main reading alone, at the floor.
        Assert.All(face.Sizes.Where(s => s < face.Main), size => Assert.False(least.Draws(size), $"{kind} {style}: {size} at its least"));
        Assert.InRange(least.Scale * face.Main, ScaleFloor.Text - 1e-6, ScaleFloor.Text + 3);
    }
}
