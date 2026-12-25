using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Core.Widgets;

/// <summary>[S-21333] The visualizer's body: its graph and nothing else.</summary>
/// <param name="Graph">The graph's box, in whole DIPs from the body's top left.</param>
/// <param name="Marks">How many bands, bars or spokes it draws.</param>
/// <param name="Gap">The room between two bars; 0 for the wave and the ring.</param>
/// <param name="Stroke">How thick a spoke is; 0 for the wave and the bars, which are filled.</param>
public readonly record struct VisualizerFace(GraphBox Graph, int Marks, double Gap = 0, double Stroke = 0);

/// <summary>
/// [S-21333]..[S-21335] Where the visualizer's graph stands: alone in the body with the system widgets' margins (<see cref="MeterLayout.Edge"/>), as
/// large as they leave it, the ring in the middle. The words are the title bar's. Pure.
/// </summary>
public static class VisualizerArrangement
{
    /// <summary>What a bar or a point of the wave takes of the width at the least: a narrower card has fewer of them.</summary>
    private const double Step = 10;

    /// <summary>The part of a bar's step that is the gap after it, and the least a gap is.</summary>
    private const double GapShare = 1.0 / 6, LeastGap = FamilyShape.Stroke;

    /// <summary>How much of its room on the inner circle a spoke fills.</summary>
    private const double SpokeShare = 0.7;

    /// <summary>[S-21331] A new card's size, its title bar with it: the wave and the bars a system widget's, the ring a square.</summary>
    public static WidgetSizing Sizing(AudioVisualizerConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(config.Style == AudioVisualizerStyle.Ring ? WidgetSizing.Of(200, 200 - HeadLayout.NaturalBand) : MeterLayout.Natural, config.Head);
    }

    /// <summary>The graph in <paramref name="room"/> (<see cref="MeterRoom.Bar"/> high its title bar), from the body's own top left.</summary>
    public static VisualizerFace Fit(AudioVisualizerStyle style, MeterRoom room)
    {
        var (side, end) = MeterLayout.Edge(room);
        side = room.Edgeless ? 0 : side;
        var (wide, high) = (Math.Floor(room.Width) - (2 * side), Math.Floor(Math.Max(0, room.Height - room.Bar)) - (2 * end));
        if (!(wide >= 1) || !(high >= 1))
        {
            return default;
        }

        if (style == AudioVisualizerStyle.Ring)
        {
            var across = Math.Min(wide, high);
            var spokes = Spokes(across);
            return new(
                new(side + Math.Floor((wide - across) / 2), end + Math.Floor((high - across) / 2), across, across),
                spokes,
                Stroke: Math.Max(FamilyShape.Hairline, Math.PI * across / 2 / spokes * SpokeShare));
        }

        var marks = (int)Math.Clamp(Math.Floor(wide / Step), 2, Spectrum.Bands);
        return new(new(side, end, wide, high), marks, style == AudioVisualizerStyle.Bars ? Math.Max(LeastGap, Math.Round(wide / marks * GapShare)) : 0);
    }

    /// <summary>[S-21335] The spokes round a ring <paramref name="side"/> across, an even number: fewer in a small one, so each still reads.</summary>
    public static int Spokes(double side) => side < 30 ? 12 : side < 100 ? 24 : 48;
}
