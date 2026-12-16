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
        "airQuality" => AirLayout.Face((AirQualityConfig)config),
        _ => null,
    };

    /// <summary>The faces that keep every part at every size of their range ([S-17842]).</summary>
    public static TheoryData<string, string> Whole() => new()
    {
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

        // [S-19680] The gauge's name line is the owner's exception (2026-12-16, "Yes, drop the name"): it gives way under 9.
        IReadOnlyList<double> kept = style == "gauge" ? [face.Main] : face.Sizes;
        for (var t = 1.0; t >= 0; t -= 0.02)
        {
            var width = sizing.Min.Width + (t * (sizing.Natural.Width - sizing.Min.Width)) - 24;
            var height = sizing.Min.Height + (t * (sizing.Natural.Height - sizing.Min.Height)) - 24;
            var fit = face.Fit(width, height);
            Assert.All(kept, size => Assert.True(fit.Draws(size), $"{kind} {style} {width}x{height}: {size} gave way"));
            Assert.All(kept, size => Assert.True(size * fit.Scale >= ScaleFloor.Text - 1e-6, $"{kind} {style}: {size} at {size * fit.Scale}"));
        }
    }
}
