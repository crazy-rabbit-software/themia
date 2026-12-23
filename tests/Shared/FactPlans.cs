using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Facts;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Tests;

/// <summary>[S-21974] What every one-fact card holds in every box, whatever its kind gives: a family runs its own records through <see cref="Hold"/>.</summary>
internal static class FactPlans
{
    /// <summary>The 50 boxes the scheme draws every kind in.</summary>
    public static IReadOnlyList<(double Width, double Height)> Sizes { get; } =
    [
        (20, 20), (30, 30), (40, 20), (40, 40), (80, 20), (60, 60), (60, 90), (60, 160), (80, 80), (90, 30),
        (110, 100), (100, 50), (120, 30), (130, 130), (145, 100), (160, 60), (200, 30), (200, 100), (200, 20), (200, 200),
        (200, 400), (180, 800), (250, 130), (260, 60), (260, 130), (300, 20), (300, 30), (300, 40), (300, 60), (300, 80),
        (300, 90), (300, 100), (300, 120), (300, 130), (300, 160), (300, 200), (300, 260), (300, 400), (400, 300), (400, 130),
        (500, 240), (560, 60), (560, 90), (560, 130), (600, 200), (600, 400), (800, 200), (800, 800), (20, 80), (30, 400),
    ];

    /// <summary>A text's width without a screen, on the wide side.</summary>
    public static double Measure(string text, TypeStep step) => Math.Ceiling(HeroFit.Ems(text) * step.FontSize);

    public static FactPlan Of(FactCard card, double width, double height, bool bare = false, bool gauge = false)
        => FactCardPlan.Of(card, width, height, Measure, bare, gauge);

    public static IReadOnlyList<string> Texts(FactPlan plan) => [.. plan.Parts.OfType<FactText>().Select(t => t.Text)];

    /// <summary>
    /// In every box, on a card and on a transparent one: every part inside the box, no two texts over each other, the same inset left and
    /// right, whole DIPs, a constant without a picture or a graph, and nothing in the plan the reach did not ask a feed for.
    /// </summary>
    public static void Hold(FactCard card, bool gauge = false)
    {
        foreach (var (width, height) in Sizes)
        {
            foreach (var bare in new[] { false, true })
            {
                Hold(card, width, height, bare, gauge);
            }
        }
    }

    public static void Hold(FactCard card, double width, double height, bool bare, bool gauge)
    {
        var plan = Of(card, width, height, bare, gauge);
        var where = $"{card.Names[0]} at {width}x{height}{(bare ? " bare" : "")}{(gauge ? " gauge" : "")}";
        Assert.True(plan.Shows(FactSpot.Figure), $"{where}: no figure");
        Assert.True(plan.Parts.Count(p => p.Spot == FactSpot.Figure) == 1, $"{where}: the figure twice");
        foreach (var part in plan.Parts)
        {
            var box = part.Box;
            Assert.True(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= width + 0.5 && box.Y + box.Height <= height + 0.5, $"{where}: {part} leaves the card");
            Assert.True(box.X == Math.Round(box.X) && box.Y == Math.Round(box.Y), $"{where}: {part} stands between DIPs");
        }

        // Rows and plots are one part each here: what stands in them is theirs. A Title's line box reaches one DIP into the line under it.
        var solid = plan.Parts.Where(p => p is FactText or FactRowsPart or FactPlot or FactCurve or FactSpark).ToList();
        for (var i = 0; i < solid.Count; i++)
        {
            for (var j = i + 1; j < solid.Count; j++)
            {
                var (a, b) = (solid[i].Box, solid[j].Box);
                var over = Math.Min(a.X + a.Width, b.X + b.Width) - Math.Max(a.X, b.X) > 0.5 && Math.Min(a.Y + a.Height, b.Y + b.Height) - Math.Max(a.Y, b.Y) > 1;
                Assert.False(over, $"{where}: {solid[i]} over {solid[j]}");
            }
        }

        if (width >= CardForms.Of(100) && !gauge)
        {
            var side = bare ? 0 : FamilySpace.Inset;
            foreach (var text in plan.Parts.OfType<FactText>())
            {
                Assert.True(text.Box.X >= side && text.Box.X + text.Box.Width <= width - side + 0.5, $"{where}: {text} on the inset");
            }
        }

        var reach = FactReach.Of(card.Class, width, height);
        Assert.True(reach.Rows || !plan.Shows(FactSpot.Rows), $"{where}: rows out of reach");
        Assert.True(reach.Causes || !plan.Shows(FactSpot.Causes), $"{where}: causes out of reach");
        Assert.True((card.Graph is { Other: true } ? reach.Other : reach.Graph) || !plan.Shows(FactSpot.Graph), $"{where}: a graph out of reach");
        if (card.Class == FactClass.Constant)
        {
            Assert.False(plan.Shows(FactSpot.Picture) || plan.Shows(FactSpot.Graph), $"{where}: a constant with a picture or a graph");
            Assert.All(plan.Parts.OfType<FactText>().SelectMany(t => t.Runs), r => Assert.True(r.Step.FontSize <= FamilyType.Body.FontSize && !r.Step.SemiBold, $"{where}: {r}"));
        }
    }
}
