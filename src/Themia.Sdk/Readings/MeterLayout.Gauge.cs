using Themia.Sdk.Bases.Gauge;
using Themia.Core.Widgets;
using Themia.Core.Model;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>
/// [S-22606] The gauge layout (WR-179, WR-187: "making the gauge not round but go on the left edge up and then on the top edge and then on the
/// right edge down again, then a little radius on the corners as well"): a band along three edges of the space it has, so it fills a card of any
/// shape. Nothing stands in it: the title bar says the values.
/// </summary>
public static partial class MeterLayout
{
    /// <summary>[S-22606] [S-22612] Whether the space inside the margins has room for the band; a smaller one has the bar in its place.</summary>
    private static bool Arched(double width, double height) => width >= FamilySpace.S4 && height >= FamilySpace.S4;

    /// <summary>[S-22602] What the chart, the gauge and the bar keep to the card's edges and to what is over them, alike (WR-178, WR-179).</summary>
    /// <returns>
    /// One inset all round, the title's own from 100 wide on, 8 on a narrower card. Only a body under 48 high keeps 8 over and under the graph, so
    /// there is a graph; under 24 a third of it. A transparent card has none at its sides (WR-127), as its title has none.
    /// </returns>
    public static (double Side, double End) Edge(MeterRoom room)
    {
        var body = Math.Max(0, room.Height - room.Bar);
        var side = room.Width < CardForms.Of(100) ? FamilySpace.S2 : FamilySpace.Inset;
        return (room.Edgeless ? 0 : Math.Min(side, Math.Floor(room.Width / 3)), Math.Min(body < 4 * FamilySpace.Inset ? FamilySpace.S2 : side, Math.Floor(body / 3)));
    }

    /// <summary>[S-22606] The gauge's band in <paramref name="box"/>, nothing filled: how thick and how round it is, in every widget alike.</summary>
    public static MeterArch Band(GraphBox box)
    {
        // "it should still be fat like the current gauge and should still have proper spacing on the sides."
        var least = Math.Min(box.Width, box.Height);
        var stroke = Math.Min(Math.Clamp(Math.Round(least * 0.2), FamilySpace.S2, FamilySpace.S4 + FamilySpace.S2), Math.Floor(least / 3));
        return new(box, 0, null, stroke, Math.Min(FamilySpace.S3 + (stroke / 2), least / 3), []);
    }

    private sealed partial class Pen
    {
        /// <summary>The body's graph in its style; the bar chart is <see cref="MeterBars"/>'s, which the view draws.</summary>
        private void Styled()
        {
            if (f.Picture is { } picture)
            {
                Pictured(picture);
                return;
            }

            if (room.Style == MeterStyle.Bars)
            {
                return;
            }

            var (side, end) = Edge(room);
            if (room.Style == MeterStyle.Gauge && Arched(_w - (2 * side), _h - (2 * end)))
            {
                Gauges(Filled(), Ways.Count > 1 ? [] : f.Regions);
                return;
            }

            Level(Filled(), Ways.Count > 1 ? [] : f.Regions);
        }

        /// <summary>[S-22950] A picture, in the margins every graph has; which reaches a transparent card's sides.</summary>
        private void Pictured(MeterPicture picture)
        {
            var (side, end) = Edge(room);
            var box = new GraphBox(side, end, _w - (2 * side), _h - (2 * end));

            // [S-22967] What stands round it is the card's to draw, as every mark is; the graph is any other's, in the box that leaves.
            if (picture is MeterFramed framed)
            {
                var laid = box is { Width: >= 1, Height: >= 1 } ? framed.Lay(room.Chart, box.Width, box.Height) : new(MeterColumns.Awaited, default, []);
                (picture, box) = (laid.Graph, laid.Box with { X = box.X + laid.Box.X, Y = box.Y + laid.Box.Y });
            }

            switch (picture)
            {
                case MeterLevel { Arched: true } level when Arched(_w - (2 * side), _h - (2 * end)):
                    Gauges((level.Share, level.Role), level.Regions, scale: true, level.Held);
                    break;
                case MeterLevel level:
                    Level((level.Share, level.Role), level.Regions, scale: true, level.Held);
                    break;
                case MeterColumns columns when room.Chart != ChartType.Bars:
                    Parts.Add(new MeterTraced(box, MeterTraces.Of(columns, room.Chart, box.Width, box.Height, FamilyMotion.SmoothGraphs)));
                    break;
                case MeterColumns columns:
                    Parts.Add(new MeterDrawn(box, MeterPictures.Of(columns, box.Width, box.Height)));
                    break;
                case MeterStrip strip:
                    Parts.Add(new MeterDrawn(box, MeterPictures.Of(strip, box.Width, box.Height)));
                    break;
                case MeterMarks:
                    // [S-22690] The card draws the kind's own marks in its field (MeterMarksView), as it does the bar chart.
                    break;
                case MeterMoons moons:
                    Parts.AddRange(MeterPictures.Of(moons, box.Width, box.Height).Select(m => m with { Box = m.Box with { X = m.Box.X + box.X, Y = m.Box.Y + box.Y } }));
                    break;
            }
        }

        /// <summary>
        /// [S-22612] The bar style (WR-188: "a bar style should also be implemented for the system widgets, with sections as well"): one thick bar
        /// from side to side over all of its space, in the gauge's regions. Two directions are one bar ([S-22606]).
        /// </summary>
        private void Level((double Share, ColourRole? Role) filled, IReadOnlyList<GaugeSegment> regions, bool scale = false, int? held = null)
        {
            var (side, end) = Edge(room);
            var wide = _w - (2 * side);
            var thick = _h - (2 * end);
            Parts.Add(new MeterArch(new(side, end, wide, thick), filled.Share, filled.Role, thick, Math.Min(Math.Min(wide, thick) / 2, FamilySpace.S3), regions) { Straight = true, Upright = room.Style == MeterStyle.Rise, Then = Then, Scale = scale, Held = held });
        }

        /// <summary>What the second direction fills after the first.</summary>
        private double Then => Ways.Count > 1 ? Combined(f).Second : 0;

        /// <summary>How far one reading fills its gauge or bar, and in which colour; null: each region's own.</summary>
        private (double Share, ColourRole? Role) Filled()
        {
            if (Ways.Count > 1)
            {
                return (Combined(f).First, ColourRole.Accent);
            }

            // [S-24831] What runs down is filled in the one colour of how much is left.
            var share = ShareOf(f);
            return (share, MeterBars.Falls(f) ? MeterBars.At(f.Regions, share) ?? f.Fill : f.Regions.Count == 0 ? f.Fill : null);
        }

        private void Gauges((double Share, ColourRole? Role) filled, IReadOnlyList<GaugeSegment> regions, bool scale = false, int? held = null)
        {
            var (side, end) = Edge(room);

            // [S-23390] A point stands a little over its band: it is whole at a transparent card's sides too.
            side = held is null ? side : Math.Max(side, MeterPictures.Over);
            var box = new GraphBox(side, end, _w - (2 * side), _h - (2 * end));

            Parts.Add(Band(box) with { Share = filled.Share, Role = filled.Role, Regions = regions, Then = Then, Scale = scale, Held = held });
        }
    }

    /// <summary>[S-22606] What a gauge, or the level at a low card's foot, is filled to; of two directions both together.</summary>
    internal static double ShareOf(MeterFacts facts) => facts switch
    {
        { Bare: true } => 0,
        { Directions.Count: > 1 } => Combined(facts) is var both ? both.First + both.Second : 0,
        _ => facts.Share ?? OfPeak(facts.Plot, facts.Plot?.Span.Now ?? double.NaN),
    };

    /// <summary>
    /// [S-22606] Two directions in one gauge, bar or level (WR-184: "the network bars should also be combined, not shown underneath each other. same
    /// for the network gauge"): the second goes on where the first ends, on the graph's scale, whose top is the most both moved together in the span.
    /// </summary>
    internal static (double First, double Second) Combined(MeterFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (facts is not { Bare: false, Directions: [{ Plot: { } one } down, { Plot: { } other } up, ..] })
        {
            return default;
        }

        static double Known(double value) => double.IsFinite(value) ? Math.Max(0, value) : 0;
        var (first, second) = (Known(down.Now), Known(up.Now));
        var most = one.Span.Means.Zip(other.Span.Means, (a, b) => Known(a) + Known(b)).DefaultIfEmpty(0).Max();
        var top = Math.Max(Math.Max(most, first + second), Math.Max(one.Floor, 1e-9));
        return (first / top, second / top);
    }

    /// <summary>[S-22606] A rate has no whole: its gauge is full at the span's own peak.</summary>
    private static double OfPeak(MeterPlot? plot, double now)
        => plot is { Span.HasReadings: true } && double.IsFinite(now) ? Math.Clamp(now / Math.Max(plot.Top ?? plot.Span.Highest, plot.Floor), 0, 1) : 0;
}
