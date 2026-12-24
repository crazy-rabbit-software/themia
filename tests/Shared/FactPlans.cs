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
    public static double Measure(string text, TypeStep step) => Math.Ceiling(Ems.GetOrAdd(text, HeroFit.Ems) * step.FontSize);

    /// <summary>The walk asks for the same few words thousands of times.</summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, double> Ems = new(StringComparer.Ordinal);

    public static FactPlan Of(FactCard card, double width, double height, bool bare = false, bool gauge = false)
        => FactCardPlan.Of(card, width, height, Measure, bare, gauge);

    public static IReadOnlyList<string> Texts(FactPlan plan) => [.. plan.Parts.OfType<FactText>().Select(t => t.Text)];

    /// <summary>
    /// In every box, on a card and on a transparent one: every part inside the box, no two texts over each other, the same inset left and
    /// right, whole DIPs, a constant without a picture or a graph, and nothing in the plan the reach did not ask a feed for.
    /// </summary>
    public static void Hold(FactCard card, bool gauge = false, bool turns = false)
    {
        NeverLess(card, gauge, turns);
        Aged(card, gauge);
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

        // A figure broken over lines is one: its lines together are the figure [S-21963].
        var figure = plan.Parts.Where(p => p.Spot == FactSpot.Figure).ToList();
        Assert.True(figure.Count == 1 || card.Figures.Concat(card.ShortFigures).Any(f => f.Text == string.Concat(figure.OfType<FactText>().Select(t => t.Text))), $"{where}: the figure twice");
        foreach (var part in plan.Parts)
        {
            var box = part.Box;
            Assert.True(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= width + 0.5 && box.Y + box.Height <= height + 0.5, $"{where}: {part} leaves the card");
            Assert.True(box.X == Math.Round(box.X) && box.Y == Math.Round(box.Y), $"{where}: {part} stands between DIPs");
        }

        // A picture's end says nothing the lines above it say [S-21965].
        var lines = plan.Parts.OfType<FactText>().Where(t => t.Spot is FactSpot.Context or FactSpot.Note).Select(t => t.Text).ToList();
        Assert.All(plan.Parts.OfType<FactText>().Where(t => t.Spot == FactSpot.Picture), end => Assert.False(lines.Exists(l => l.Split(", ").Contains(end.Text)), $"{where}: {end.Text} twice"));

        // Rows end 6 above the card's edge, whatever stands over them.
        Assert.All(plan.Parts.OfType<FactRowsPart>(), r => Assert.True(r.Box.Y + r.Box.Height <= height - 6 + 0.5, $"{where}: {r} below the foot"));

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
            // One line grows into its inset from 100 to 116 wide.
            var side = bare ? 0 : height < CardForms.Of(50) ? Math.Min(FamilySpace.Inset, Math.Floor((width - CardForms.Of(92)) / 2)) : FamilySpace.Inset;
            foreach (var text in plan.Parts.OfType<FactText>())
            {
                // A figure in one piece in Caption may stand in the middle, 2 from the edges.
                var middle = text.Spot == FactSpot.Figure && Math.Abs(width - text.Box.Width - (2 * text.Box.X)) <= 1;
                Assert.True(middle || (text.Box.X >= side && text.Box.X + text.Box.Width <= width - side + 0.5), $"{where}: {text} on the inset");
            }
        }

        var reach = FactReach.Of(card.Class, width, height);
        Assert.True(reach.Rows || !plan.Shows(FactSpot.Rows), $"{where}: rows out of reach");
        Assert.True(reach.Causes || !plan.Shows(FactSpot.Causes), $"{where}: causes out of reach");
        Assert.True((card.Graph is { Other: true } ? reach.Other : reach.Graph) || !plan.Shows(FactSpot.Graph), $"{where}: a graph out of reach");
        if (card.Class == FactClass.Constant)
        {
            Assert.False(plan.Shows(FactSpot.Picture) || plan.Shows(FactSpot.Graph), $"{where}: a constant with a picture or a graph");
            Assert.All(plan.Parts.OfType<FactText>().SelectMany(t => t.Runs), r => Assert.True((height >= CardForms.Of(88) || r.Step.FontSize <= FamilyType.Body.FontSize) && !r.Step.SemiBold, $"{where}: {r}"));
        }
    }

    /// <summary>
    /// [S-21969] An old reading changes no part of its card but the colour of its figure, and adds its mark: from 100 wide on every card of a
    /// kind that can get old, but where name and figure fill one line.
    /// </summary>
    public static void Aged(FactCard card, bool gauge = false)
    {
        if (card.Off is not null)
        {
            return;
        }

        var old = card with { Stale = new TimeOnly(8, 12) };
        foreach (var (width, height) in Sizes)
        {
            foreach (var bare in new[] { false, true })
            {
                var where = $"{card.Names[0]} at {width}x{height}{(bare ? " bare" : "")}";
                var marks = Of(old, width, height, bare, gauge).Parts.OfType<FactGlyph>().Count(IsMark);
                Assert.Equal(Drawn(card with { Stale = null }), Drawn(old));
                Assert.True(marks <= (width < CardForms.Of(60) ? 0 : 1) && (marks == 1 || !card.Ages || width < CardForms.Of(100) || (width < CardForms.Of(260) && height < CardForms.Of(50))), $"{where}: {marks} marks of an old reading, {string.Join(" | ", Of(old, width, height, bare, gauge).Parts.Take(4).Select(p => $"{p.Spot} {p.Box.X} {p.Box.Y} {p.Box.Width} {p.Box.Height}"))}");

                string Drawn(FactCard drawn) => where + "\n" + string.Join('\n', Of(drawn, width, height, bare, gauge).Parts.Where(p => !(p is FactGlyph g && IsMark(g)))
                    .Select(p => p is FactText t ? $"{t.Spot} {t.Box} {t.Text} {string.Join(' ', t.Runs.Select(r => r.Step.FontSize))}" : $"{p.GetType().Name} {p.Spot} {p.Box}"));
            }
        }

        static bool IsMark(FactGlyph glyph) => glyph.Spot == FactSpot.Note && glyph.Role == ColourRole.Caution;
    }

    /// <summary>Where a card turns into another form or gains a part, and one DIP before.</summary>
    private static readonly double[] Turns = [20, 25, 26, 29, 30, 39, 40, 49, 50, 59, 60, 87, 88, 89, 90, 99, 100, 125, 126, 129, 130, 149, 150, 159, 160, 179, 180, 199, 200, 259, 260, 289, 290, 299, 300, 359, 360, 379, 380, 559, 560, 800];

    /// <summary>Every ten from 20 to 800, and every turn.</summary>
    private static readonly double[] All = [.. Enumerable.Range(2, 79).Select(i => i * 10.0).Concat(Turns).Distinct().Order()];

    /// <summary>
    /// A box that contains another never says less than it: walked from 20 to 800 both ways, what a card says (its subject, each piece of its
    /// sentence, each row, its causes) only ever grows; and in none of these boxes a part stands outside the card.
    /// </summary>
    /// <param name="card">The record.</param>
    /// <param name="gauge">As the gauge.</param>
    /// <param name="turns">Only at the forms' turns: for a sweep over many kinds.</param>
    public static void NeverLess(FactCard card, bool gauge = false, bool turns = false)
    {
        var at = turns ? Turns : All;
        var less = new List<string>();
        foreach (var bare in turns ? new[] { false } : [false, true])
        {
            var said = new HashSet<string>[at.Length, at.Length];
            var figures = new (string Text, int Digits, bool Unit, bool Limited, double Size)[at.Length, at.Length];
            var lay = FactCardPlan.For(card, Measure, bare, gauge);
            for (var x = 0; x < at.Length; x++)
            {
                for (var y = 0; y < at.Length; y++)
                {
                    var plan = lay(at[x], at[y]);
                    if (plan.Parts.FirstOrDefault(p => p.Box.X < 0 || p.Box.Y < 0 || p.Box.X + p.Box.Width > at[x] + 0.5 || p.Box.Y + p.Box.Height > at[y] + 0.5) is { } outside)
                    {
                        less.Add($"{at[x]}x{at[y]}{(bare ? " bare" : "")} draws outside the card: {outside}");
                    }

                    said[x, y] = Says(card, plan);
                    var figure = figures[x, y] = Figured(card, plan);
                    foreach (var (px, py) in new[] { (x - 1, y), (x, y - 1) })
                    {
                        if (px < 0 || py < 0)
                        {
                            continue;
                        }

                        // The figure keeps its digits and its unit (an amount beside its limit is written in the limit's unit), on the card if not in its place,
                        // and never stands smaller. Only a short figure the record declares the same one in another notation ("15d" for "Jan 7") gives way
                        // to it whatever its digits, and one that says the smaller card's and the level's word with it ("High 230/m³" for "230/m³") may do
                        // so in Caption.
                        var before = figures[px, py];
                        var own = card.Figures.Any(f => f.Text == figure.Text);
                        var notation = own && card.ShortFigures.Append(card.Dot).Any(f => f is { StandIn: true } && f.Text == before.Text);
                        var worded = own && FactFigure.Says(figure.Text, before.Text) && card.Level?.Said is { } level && level.Ways.Any(way => FactFigure.Says(figure.Text, way) && !FactFigure.Says(before.Text, way));
                        if (!notation && ((figure.Digits < before.Digits && figure.Limited == before.Limited) || (before.Unit && !figure.Unit)) && !Texts(plan).Any(t => FactFigure.Says(t, before.Text)))
                        {
                            less.Add($"{at[px]}x{at[py]} to {at[x]}x{at[y]}{(bare ? " bare" : "")} turns {before.Text} into {figure.Text}");
                        }

                        // What leads never goes back to another quantity: once "512 of 931 GB", then never "55%". In the gauge's arc stands the share.
                        var (now, then) = (Place(figure.Text), Place(before.Text));
                        if (!gauge && then >= 0 && now > then && !FactFigure.Alike(card.Figures[now], card.Figures[then]))
                        {
                            less.Add($"{at[px]}x{at[py]} to {at[x]}x{at[y]}{(bare ? " bare" : "")} leads with {figure.Text} after {before.Text}");
                        }

                        if (!gauge && figure.Size < before.Size && !worded)
                        {
                            less.Add($"{at[px]}x{at[py]} to {at[x]}x{at[y]}{(bare ? " bare" : "")} sets the figure in {figure.Size} after {before.Size}");
                        }

                        if (px >= 0 && py >= 0 && said[px, py].Except(said[x, y]).ToList() is { Count: > 0 } lost)
                        {
                            less.Add($"{at[px]}x{at[py]} to {at[x]}x{at[y]}{(bare ? " bare" : "")} loses {string.Join("; ", lost)}");
                        }
                    }
                }
            }
        }

        int Place(string text) => card.Figures.ToList().FindIndex(f => f.Text == text);

        if (less.Count > 0)
        {
            lock (Listed)
            {
                File.AppendAllText(Listed, $"== {card.Names[0]}{(gauge ? " gauge" : "")}, {card.Figures[0].Text}\n{string.Join('\n', less)}\n");
            }
        }

        Assert.True(less.Count == 0, $"{card.Names[0]}{(gauge ? " gauge" : "")}: {less.Count} boxes say less than one inside them or draw outside:\n{string.Join('\n', less.Take(40))}");
    }

    /// <summary>
    /// [S-21976] Two states of one card whose values differ only in width: in every box the same parts on the same steps and lines, with the
    /// same words once <paramref name="plain"/> has made the values alike.
    /// </summary>
    public static void Same(FactCard one, FactCard other, Func<string, string> plain)
    {
        var apart = new List<string>();
        foreach (var bare in new[] { false, true })
        {
            var (first, second) = (FactCardPlan.For(one, Measure, bare, false), FactCardPlan.For(other, Measure, bare, false));
            foreach (var width in All)
            {
                foreach (var height in All)
                {
                    var (a, b) = (Drawn(first), Drawn(second));
                    if (a != b)
                    {
                        apart.Add($"{width}x{height}{(bare ? " bare" : "")}:\n{a}\n--\n{b}");
                    }

                    string Drawn(Func<double, double, FactPlan> lay) => string.Join('\n', lay(width, height).Parts.Select(p => p is FactText t
                        ? $"{t.Spot} {t.Box.Y} {t.Runs[0].Step.FontSize} {t.Runs[0].Step.SemiBold} {plain(t.Text)}"
                        : $"{p.GetType().Name} {p.Spot} {p.Box.Y} {p.Box.Height}"));
                }
            }
        }

        Assert.True(apart.Count == 0, $"{one.Names[0]}: {apart.Count} boxes follow the value:\n{string.Join('\n', apart.Take(8))}");
    }

    /// <summary>The figure as drawn: its text, how many digits it has, whether a unit stands with it, its size.</summary>
    private static (string Text, int Digits, bool Unit, bool Limited, double Size) Figured(FactCard card, FactPlan plan)
    {
        var drawn = plan.Parts.OfType<FactText>().Where(p => p.Spot == FactSpot.Figure).ToList();
        if (drawn.Count == 0 || card.Off is not null)
        {
            return (string.Empty, 0, false, false, 0);
        }

        var text = string.Concat(drawn.Select(t => t.Text));
        var known = card.Figures.Concat(card.ShortFigures).FirstOrDefault(f => f.Text == text);
        var last = card.Figures[^1].Parts[0].Unit.Trim();

        // What it says of the limit is the limit's; a unit that opens the line under the figure is with it.
        var digits = text.Count(char.IsDigit) - (known is { Limited: true } ? card.Limit?.Ways[0].Count(char.IsDigit) ?? 0 : 0);
        // (the k of "148k" is no unit of 148,320).
        var unit = last.Length > 0 && (known is not null && known.Parts.Any(p => p.Unit.Trim().Length > 0) || Texts(plan).Any(t => t.StartsWith(last, StringComparison.Ordinal)));
        return (text, digits, unit, known is { Limited: true }, drawn[0].Runs[0].Step.FontSize);
    }

    /// <summary>One step of the walk: the larger box says everything the smaller says.</summary>
    public static void Grows(FactCard card, (double Width, double Height) small, (double Width, double Height) large)
    {
        var before = Says(card, Of(card, small.Width, small.Height));
        Assert.NotEmpty(before);
        Assert.Empty(before.Except(Says(card, Of(card, large.Width, large.Height))));
    }

    /// <summary>Every box the walk found saying less, beside the tests; the assertion names the first forty of a card.</summary>
    private static readonly string Listed = Path.Combine(AppContext.BaseDirectory, "fact-walk.txt");

    private static HashSet<string> Says(FactCard card, FactPlan plan)
    {
        var texts = Texts(plan).ToList();
        var rows = plan.Parts.OfType<FactRowsPart>().SelectMany(p => p.Lines).ToList();

        // Whole words: "75%" does not say a row's "5%".
        bool Has(string words) => texts.Any(t => FactFigure.Says(t, words)) || rows.Exists(l => l.Row.Values.Any(v => v.Text.Equals(words, StringComparison.CurrentCultureIgnoreCase)));
        var said = new HashSet<string>(StringComparer.Ordinal);
        if (plan.Shows(FactSpot.Graph))
        {
            said.Add("the graph");
        }

        if (plan.Shows(FactSpot.Name))
        {
            said.Add("the name");
        }

        // A phrase in one of its wordings is the phrase: what a longer one adds counts as said, so a row it stands for does too.
        FactWords?[] once = [card.Limit, card.Note, card.Level?.Said];
        List<FactWords> all = [.. card.Off ?? [.. once.OfType<FactWords>(), .. card.Context, .. card.ContextTall ?? [], .. card.Line ?? [], .. card.Tile ?? [], .. card.Stack ?? []]];
        var stands = all.Where(p => p.Ways.Any(Has)).ToList();
        texts.AddRange(stands.SelectMany(p => p.Ways));

        // A graph's highest is no row's value, even where the two are the same number.
        var drawn = plan.Parts.OfType<FactText>().Where(t => t.Spot == FactSpot.Graph).Select(t => t.Text).ToHashSet();
        texts.RemoveAll(drawn.Contains);
        foreach (var piece in card.Off ?? [.. once.OfType<FactWords>(), .. card.Context])
        {
            if (piece.Ways.Any(Has))
            {
                said.Add(piece.Ways[0]);
            }
        }

        foreach (var line in card.Off is null ? [.. card.Rows, .. card.Causes?.Rows ?? []] : Array.Empty<FactLine>())
        {
            if (rows.Exists(l => line.Row.Names.Contains(l.Row.Name)) || texts.Any(t => line.Row.Names.Contains(t)) || line.Row.Values.Any(v => Has(v.Text)))
            {
                said.Add(line.Row.Name);
            }
        }

        return said;
    }
}
