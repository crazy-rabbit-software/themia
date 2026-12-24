using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Stock.Tests;

/// <summary>[S-21120]..[S-21124] The one arrangement of the card, walked over every size.</summary>
public sealed class StockFormsTests
{
    /// <summary>A little wider than Segoe UI writes: what fits by this fits there.</summary>
    private static double Measure(string text, TypeStep step) => text.Length * step.FontSize * 0.56;

    private static StockFacts Stock(double? shares = 10, string stale = "", string name = "MSFT", ChartType chart = ChartType.Line, int hours = 19, double change = 1.51, double? cost = null, Locale? locale = null, double price = 418.62, string company = "Microsoft")
    {
        var start = new DateTimeOffset(2026, 12, 21, 14, 30, 0, TimeSpan.Zero);
        double[] walk = [412.4, 413, 412.2, 410.5, 411.8, 414, 416.6, 415.2, 417, 419.4, 421.3, 420.1, 418.62];
        List<QuoteBar> bars =
        [
            new(start.ToUnixTimeSeconds(), walk[0]),
            .. walk.Skip(1).Select((v, i) => new QuoteBar(start.AddMinutes(30 * i).ToUnixTimeSeconds(), v) { Ohlc = new Candle(walk[i], Math.Max(walk[i], v) + 0.4, Math.Min(walk[i], v) - 0.4, v) }),
        ];
        var sessions = new TradingSessions(null, new SessionWindow(start.ToUnixTimeSeconds(), start.AddHours(6.5).ToUnixTimeSeconds()), null);
        var config = new StockConfig { Symbol = "MSFT", SharesOwned = shares, BuyPrice = cost, Chart = chart };
        return StockFactRules.Stock(locale ?? Locale.En, config, name, new TickerQuote("MSFT", company, price, change, "USD", 2, bars, sessions), start.AddHours(hours), TimeZoneInfo.Utc, stale);
    }

    private static StockFacts Rate(string stale = "")
    {
        var table = SampleRates();
        return StockFactRules.Rate(Locale.En, ExchangeRules.Cross(table, "CHF", "EUR")!, table, stale);
    }

    private static RateTable SampleRates() => Themia.Sdk.Samples.SampleRates.Table().Value!;

    public static TheoryData<string> Cases => ["stock", "price", "stale", "coin", "candles", "rate", "none", "bought", "german", "long", "oldRate"];

    private static StockFacts Facts(string of) => of switch
    {
        "price" => Stock(shares: null),
        "stale" => Stock(stale: "38 min ago"),
        "coin" => Stock(shares: 0.25, name: "Wrapped staked Ethereum"),
        "candles" => Stock(chart: ChartType.Candles),
        "german" => Stock(cost: 356, locale: Locale.De),
        "bought" => Stock(cost: 356),
        "long" => Stock(shares: null, stale: "38 min ago", name: "NVRZE-PA.TO", change: -12.34, company: "Northern Valley Renewable Zero Emission Holdings"),
        "rate" => Rate(),
        "oldRate" => Rate("38 min ago"),
        "none" => StockFactRules.Nothing(Locale.En, "MSFT", "MSFT", "MSFT", "Microsoft", "No network"),
        _ => Stock(),
    };

    /// <summary>The body of a card of a size, as the view hands it on.</summary>
    private static StockPlan Plan(StockFacts facts, double width, double height, bool hidden = false, bool bare = false)
    {
        var bar = width >= StockForms.Least.Width && height >= StockForms.Least.Height + CardForms.Row && !hidden;
        return StockForms.Plan(facts, new StockBox(width, bar ? height - CardForms.Row : height, bar || hidden, bare, hidden), Measure);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void S21120_at_every_size_every_part_stands_whole_inside_the_card_and_none_over_another(string of)
    {
        var facts = Facts(of);
        foreach (var (hidden, bare) in new[] { (false, false), (true, false), (false, true) })
        {
            for (var w = 20; w <= 800; w += 10)
            {
                for (var h = 20; h <= 800; h += 10)
                {
                    var plan = Plan(facts, w, h, hidden, bare);
                    var bar = !hidden && w >= 180 && h >= 130 ? 30 : 0;
                    var at = $"{of} {w}x{h} hidden={hidden} bare={bare} {plan.Form}";
                    List<(string Name, GraphBox Box)> parts = [.. plan.Lines.Select(l => (l.Text, l.Box))];
                    if (plan.Stale is { } glyph)
                    {
                        parts.Add(("stale", glyph));
                    }

                    parts.AddRange(plan.Rows.Select(r => ("rows", r.Box)));
                    if (plan.Trend is { } trend)
                    {
                        parts.Add(("graph", trend.Box));
                        Assert.All(trend.Labels, l => Inside(l.Box, trend.Box.Width, trend.Box.Height, $"{at} {l.Text}"));
                        Apart([.. trend.Labels.Select(l => (l.Text, l.Box))], at);
                    }

                    Assert.NotEmpty(plan.Lines);

                    // The family's steps, 9 in a least form, nothing between.
                    Assert.All(plan.Lines.SelectMany(l => l.Words), p => Assert.True(p.Step.FontSize is 9 or 12 or 14 or 20 or 28, $"{at} {p.Text}: {p.Step.FontSize}"));
                    Assert.All(parts, p => Inside(p.Box, w, h - bar, $"{at} {p.Name}"));
                    Apart(parts, at);
                }
            }
        }
    }

    private static void Inside(GraphBox box, double width, double height, string what)
    {
        Assert.True(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= width && box.Y + box.Height <= height, $"{what} outside: {box}");
        Assert.True(new[] { box.X, box.Y, box.Width, box.Height }.All(double.IsInteger), $"{what} on no whole DIP: {box}");
    }

    private static void Apart(List<(string Name, GraphBox Box)> parts, string at)
    {
        for (var i = 0; i < parts.Count; i++)
        {
            for (var j = i + 1; j < parts.Count; j++)
            {
                var (a, b) = (parts[i].Box, parts[j].Box);
                Assert.False(a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height, $"{at}: {parts[i].Name} over {parts[j].Name}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void S21120_a_larger_card_never_says_less_nor_smaller(string of)
    {
        var facts = Facts(of);
        var less = new List<string>();
        foreach (var hidden in new[] { false, true })
        {
            for (var w = 20; w <= 800; w += 10)
            {
                for (var h = 20; h <= 800; h += 10)
                {
                    var small = Said(facts, Plan(facts, w, h, hidden));
                    foreach (var (x, y) in new[] { (w + 10, h), (w, h + 10) })
                    {
                        var large = Said(facts, Plan(facts, x, y, hidden));
                        if (small.Any(p => large.GetValueOrDefault(p.Key) < p.Value))
                        {
                            less.Add($"{w}x{h} [{Written(small)}] to {x}x{y} [{Written(large)}] hidden={hidden}");
                        }
                    }
                }
            }
        }

        static string Written(Dictionary<string, double> said) => string.Join(" ", said.Where(p => p.Value > 0).Select(p => $"{p.Key}={p.Value}"));
        Assert.True(less.Count == 0, $"{of}: {less.Count} say less: {string.Join("; ", less.Take(24))}");
    }

    /// <summary>
    /// What a plan says and how much of it: the subject (the title bar's, or hidden with it by the user), the figure and its type, the
    /// change with its money and its span, the sentence in its place, the price beside a worth, the graph by its details, the facts by their number.
    /// </summary>
    private static Dictionary<string, double> Said(StockFacts facts, StockPlan plan)
    {
        var words = plan.Lines.SelectMany(l => l.Words).ToList();
        bool Has(params string[] texts) => words.Any(p => texts.Any(t => t.Length > 0 && p.Text.Contains(t, StringComparison.Ordinal)));
        double On(bool said) => said ? 1 : 0;
        var c = facts.Change;
        var figure = words.Where(p => p.Text == facts.Figure || p.Text == facts.Short).ToList();
        var said = new Dictionary<string, double>
        {
            ["name"] = On(plan.Form == StockForm.Panel || words.Any(p => p.Text.Length > 0 && (facts.Title.StartsWith(p.Text, StringComparison.Ordinal) || facts.Heading.StartsWith(p.Text, StringComparison.Ordinal)))),
            ["figure"] = On(figure.Count > 0),
            ["exact"] = figure.Where(p => p.Text == facts.Figure).Select(p => p.Step.FontSize).DefaultIfEmpty(0).Max(),
            ["change"] = On(c.Percent.Length > 0 && Has(c.Percent, facts.Tight, facts.Tiny)),
            ["money"] = On(Has(c.Money)),
            ["span"] = On(c.Percent.Length > 0 && Has(" " + c.Span, " " + c.Brief)),
            ["instead"] = On(Has(c.Instead, c.InsteadBrief)),
            ["detail"] = On(Has(facts.Detail)),
            ["company"] = On(Has(facts.Name)),
            ["unit"] = On(facts.Pair && Has(facts.Unit)),
            ["graph"] = On(plan.Trend is not null),
            ["marks"] = plan.Trend?.Dots.Count ?? 0,
            ["base"] = On(plan.Trend?.Base is not null),
        };

        // What the change counts from is a fact only while the graph has no place for its words: not one more.
        foreach (var fact in plan.Rows.SelectMany(r => r.Facts).Where(f => f.Name != facts.History.BaseFact?.Name))
        {
            said[fact.Name] = 1;
        }

        return said;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S21125_a_wider_change_and_a_longer_day_leave_every_part_where_it_was(bool owned)
    {
        // The four of one class of worth, then Monday's session seen on Tuesday (yesterday) and on Wednesday (Monday, Mon), the change of one figure and of two.
        double? shares = owned ? 10 : null;
        StockFacts[] states = [.. new[] { 0.987, 40.54, 418.62, 9_345.9 }.Select(p => Stock(shares, price: p)), Stock(shares, change: 0.4), Stock(shares, change: -11.37), Stock(shares, hours: 43, change: 9.99)];
        foreach (var hidden in new[] { false, true })
        {
            for (var w = 20; w <= 800; w += 10)
            {
                for (var h = 20; h <= 800; h += 10)
                {
                    var parts = states.Select(f => Parts(f, Plan(f, w, h, hidden))).ToList();
                    Assert.True(parts.All(p => p == parts[0]), $"{w}x{h} hidden={hidden}: {string.Join(" / ", parts)}");
                }
            }
        }

        static string Parts(StockFacts facts, StockPlan plan) => string.Join(
            " ",
            Said(facts, plan).Where(p => p.Value > 0 && p.Key != "exact").Select(p => $"{p.Key}={p.Value}")
                .Append(plan.Trend is { } trend ? $"{trend.Box}" : "none")
                .Append(string.Join(",", plan.Lines.SelectMany(l => l.Words).Select(p => p.Step.FontSize))));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void S21121_a_larger_card_s_graph_is_never_lower_but_for_the_title_bar_and_a_fact_that_joined(string of)
    {
        var facts = Facts(of);
        var less = new List<string>();
        for (var w = 20; w <= 800; w += 10)
        {
            for (var h = 20; h <= 800; h += 10)
            {
                var small = Plan(facts, w, h);
                foreach (var (x, y) in new[] { (w + 10, h), (w, h + 10) })
                {
                    var large = Plan(facts, x, y);
                    if (small.Trend is not { } a || large.Rows.Sum(r => r.Facts.Count) > small.Rows.Sum(r => r.Facts.Count))
                    {
                        continue;
                    }

                    var bar = large.Form == StockForm.Panel && small.Form != StockForm.Panel ? CardForms.Row : 0;

                    // [S-21129] The company, cut beside the headline of a low card, has a line of its own from 240 high.
                    bool Beside(StockPlan p) => p.Form == StockForm.Panel && p.Lines.Any(l => l.Text == facts.Name && l.Box.X > 12);
                    bar += h == 230 && Beside(small) && !Beside(large) ? 16 : 0;

                    // From 560 wide it stands beside the words or under them, wherever it is larger.
                    var larger = w >= 560 && large.Trend is { } t && t.Box.Width * t.Box.Height >= a.Box.Width * a.Box.Height;
                    if (large.Trend is not { } b || (b.Box.Height < a.Box.Height - bar && !larger) || (small.Form == StockForm.Row && b.Box.Width < a.Box.Width))
                    {
                        less.Add($"{w}x{h} {a.Box} to {x}x{y} {large.Trend?.Box}");
                    }
                }
            }
        }

        Assert.True(less.Count == 0, $"{of}: {less.Count}: {string.Join("; ", less.Take(12))}");
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void S21123_a_small_card_s_change_is_never_smaller_in_a_larger_one(string of)
    {
        var facts = Facts(of);
        if (facts.Pair)
        {
            return; // its small figure is the rate, which goes to 9 for its currencies [S-21127]
        }

        foreach (var bare in new[] { false, true })
        {
            double Size(int w, int h) => Plan(facts, w, h, bare: bare).Lines.SelectMany(l => l.Words).Where(p => p.Text == facts.Tight || p.Text == facts.Tiny || p.Text == facts.Change.Percent).Select(p => p.Step.FontSize).DefaultIfEmpty(0).Max();
            for (var w = 20; w < 170; w += 10)
            {
                for (var h = 20; h < 90; h += 10)
                {
                    var size = Size(w, h);
                    foreach (var (x, y) in new[] { (w + 10, h), (w, h + 10) })
                    {
                        Assert.True(Size(x, y) is 0 || Size(x, y) >= size, $"{of} {w}x{h} bare={bare}: {size}, in {x}x{y} {Size(x, y)}");
                    }
                }
            }
        }
    }

    [Fact]
    public void S21123_a_long_symbol_stands_whole_or_with_enough_of_it_to_tell_it_apart_at_every_size()
    {
        foreach (var facts in new[] { Facts("long"), Stock(name: "NVRZE-PA.TO") })
        {
            foreach (var (hidden, bare) in new[] { (false, false), (true, false), (false, true) })
            {
                for (var w = 20; w <= 800; w += 10)
                {
                    for (var h = 20; h <= 800; h += 10)
                    {
                        var plan = Plan(facts, w, h, hidden, bare);
                        var at = $"{w}x{h} hidden={hidden} bare={bare} {plan.Form}";
                        if (plan.Form == StockForm.Panel)
                        {
                            continue; // the title bar says it, or the user hid it
                        }

                        if (plan.Form == StockForm.Figure)
                        {
                            // No room for a name beside the figure, nor for a line of its own.
                            Assert.True(w < 50 || (h < 40 && w < 80) , at);
                            continue;
                        }

                        var name = Assert.Single(plan.Lines, l => l.Text == facts.Title);
                        var step = name.Words[0].Step;
                        Assert.True(step.FontSize >= 9, at);
                        var whole = Measure(facts.Title, step) <= name.Box.Width;
                        Assert.True(whole || Measure("NVRZ\u2026", step) <= name.Box.Width, $"{at}: cut to {name.Box.Width}");
                        Assert.True(whole || w < 100 || (h < 40 && w < 120), $"{at}: cut");
                    }
                }
            }
        }
    }

    [Fact]
    public void S21127_a_rate_names_both_currencies_beside_its_figure_and_cuts_no_code()
    {
        var facts = Rate();
        var alone = new List<string>();
        for (var w = 20; w <= 800; w += 10)
        {
            for (var h = 20; h <= 800; h += 10)
            {
                var plan = Plan(facts, w, h);
                var at = $"{w}x{h} {plan.Form}: {string.Join(" / ", plan.Lines.Select(l => l.Text))}";
                Assert.All(plan.Lines, l => Assert.True(l.Box.Width >= Math.Ceiling(l.Words.Sum(p => Measure(p.Text, p.Step))) - 1, $"{at}: {l.Text} cut"));
                var text = string.Join(" ", plan.Lines.Select(l => l.Text));
                if (plan.Form == StockForm.Figure)
                {
                    alone.Add($"{w}x{h}");
                    Assert.True(w < 50 || (h < 40 && w < 80), at);
                }
                else if (plan.Form != StockForm.Panel)
                {
                    Assert.True(text.Contains("CHF", StringComparison.Ordinal) && text.Contains("EUR", StringComparison.Ordinal), at);
                }
                else
                {
                    Assert.True(text.Contains("EUR", StringComparison.Ordinal), at); // the title bar says both
                }
            }
        }

        Assert.NotEmpty(alone);

        // Two low lines hold both at the least type.
        foreach (var (w, h) in new[] { (80, 20), (100, 30) })
        {
            Assert.Equal(["CHF/EUR", facts.Short], Plan(facts, w, h).Lines.Select(l => l.Text));
            Assert.All(Plan(facts, w, h).Lines, l => Assert.Equal(9, l.Words[0].Step.FontSize));
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void S21128_a_coloured_change_on_no_card_lies_on_its_colour_s_ground_and_on_a_card_on_none(string of)
    {
        var facts = Facts(of);
        for (var w = 20; w <= 800; w += 10)
        {
            for (var h = 20; h <= 800; h += 10)
            {
                Assert.Empty(Plan(facts, w, h).Plates);
                var plan = Plan(facts, w, h, bare: true);
                var at = $"{of} {w}x{h} {plan.Form}";
                var bar = w >= 180 && h >= 130 ? 30 : 0;
                Assert.All(plan.Plates, p => Inside(p.Box, w, h - bar, $"{at} plate"));
                foreach (var line in plan.Lines)
                {
                    var role = line.Words[0].Role;
                    var under = plan.Plates.Where(p => p.Box.X < line.Box.X + line.Box.Width && line.Box.X < p.Box.X + p.Box.Width && p.Box.Y < line.Box.Y + line.Box.Height && line.Box.Y < p.Box.Y + p.Box.Height).ToList();
                    if (role is ColourRole.Gain or ColourRole.Critical)
                    {
                        var plate = Assert.Single(under);
                        Assert.Equal(role == ColourRole.Gain ? ColourRole.GainGround : ColourRole.CriticalGround, plate.Ground);
                        Assert.True(plate.Box.X <= line.Box.X && plate.Box.X + plate.Box.Width >= line.Box.X + line.Box.Width, $"{at}: {line.Text} over its plate's side");
                    }
                    else
                    {
                        Assert.True(under.Count == 0, $"{at}: {line.Text} on the change's plate");
                    }
                }
            }
        }
    }

    [Fact]
    public void S21120_a_widget_scale_of_1_05_takes_no_part_from_a_card()
    {
        // The card's box is the smaller by the scale.
        foreach (var facts in new[] { Stock(), Stock(shares: null), Rate() })
        {
            foreach (var (w, h) in new[] { (300, 130), (110, 100) })
            {
                var (whole, scaled) = (Plan(facts, w, h), Plan(facts, w / 1.05, h / 1.05));
                Assert.Equal(whole.Trend is null, scaled.Trend is null);
                Assert.Equal(whole.Form == StockForm.Panel, scaled.Form == StockForm.Panel);
                Assert.Equal(Said(facts, whole)["change"], Said(facts, scaled)["change"]);
                if (whole.Form == StockForm.Panel)
                {
                    Assert.Equal(Said(facts, whole)["detail"], Said(facts, scaled)["detail"]);
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void S21120_between_the_grid_s_steps_too_a_higher_card_never_says_less(string of)
    {
        var facts = Facts(of);
        foreach (var w in new[] { 50, 80, 104, 110, 140, 180, 250, 300, 340, 560 })
        {
            for (var h = 40; h < 200; h++)
            {
                var (small, large) = (Said(facts, Plan(facts, w, h)), Said(facts, Plan(facts, w, h + 1)));
                var gone = small.Where(p => large.GetValueOrDefault(p.Key) < p.Value).Select(p => p.Key).ToList();
                Assert.True(gone.Count == 0, $"{of} {w}x{h} to {h + 1}: {string.Join(", ", gone)}");
            }
        }
    }

    [Fact]
    public void S21129_without_shares_the_company_stands_in_the_body_under_the_title_bar_too()
    {
        foreach (var (w, h) in new[] { (190, 120), (180, 130), (190, 130), (200, 130), (300, 130), (300, 300), (560, 130), (800, 800) })
        {
            Assert.Contains(Plan(Stock(shares: null, company: "Microsoft Corporation"), w, h).Lines, l => l.Text == "Microsoft Corporation");
            Assert.DoesNotContain(Plan(Stock(company: "Microsoft Corporation"), w, h).Lines, l => l.Text == "Microsoft Corporation");
        }
    }

    [Fact]
    public void S21129_in_a_new_card_the_headline_stays_large_and_a_long_company_is_cut_beside_it()
    {
        var facts = Stock(shares: null, company: "Microsoft Corporation");
        var plan = Plan(facts, 300, 130);
        var figure = plan.Lines.Single(l => l.Words[0].Text == facts.Figure);
        var company = plan.Lines.Single(l => l.Text == facts.Name);
        Assert.Equal(28, figure.Words[0].Step.FontSize);
        Assert.InRange(company.Box.Width, 72, Measure(facts.Name, FamilyType.Caption) - 1);
        Assert.True(company.Box.X >= figure.Box.X + figure.Box.Width && company.Box.Y < figure.Box.Y + figure.Box.Height, "the company is not beside the headline");

        // A higher card has a line for it under the same headline.
        plan = Plan(facts, 300, 240);
        Assert.Equal(28, plan.Lines.Single(l => l.Words[0].Text == facts.Figure).Words[0].Step.FontSize);
        Assert.True(plan.Lines.Single(l => l.Text == facts.Name).Box.Width >= Measure(facts.Name, FamilyType.Caption));
    }

    [Theory]
    [InlineData(null, "Microsoft Corporation")]
    [InlineData(null, "Northern Valley Renewable Zero Emission Holdings")]
    [InlineData(10.0, "Microsoft Corporation")]
    [InlineData(1234.0, "Microsoft Corporation")]
    public void S21120_the_headline_never_falls_in_type_as_the_card_grows(double? shares, string company)
    {
        var facts = Stock(shares, company: company);
        foreach (var (hidden, bare) in new[] { (false, false), (true, false), (false, true) })
        {
            double Size(double w, double h) => Plan(facts, w, h, hidden, bare).Lines.SelectMany(l => l.Words).Where(p => p.Text == facts.Figure || p.Text == facts.Short).Select(p => p.Step.FontSize).DefaultIfEmpty(0).Max();
            for (var w = 20; w <= 800; w += 10)
            {
                for (var h = 20; h <= 800; h += 10)
                {
                    var size = Size(w, h);
                    Assert.True(Size(w + 10, h) >= size && Size(w, h + 10) >= size, $"{w}x{h} hidden={hidden} bare={bare}: {size}, wider {Size(w + 10, h)}, higher {Size(w, h + 10)}");
                }
            }
        }
    }

    [Fact]
    public void S21120_the_change_of_a_row_stands_at_its_end_at_every_width()
    {
        for (var w = 150; w <= 800; w += 10)
        {
            var plan = Plan(Stock(), w, 60);
            if (plan.Form == StockForm.Row)
            {
                var change = plan.Lines.Single(l => l.Text.Contains('%')).Box;
                Assert.Equal(w - 12, change.X + change.Width);
            }
        }
    }

    [Fact]
    public void S21122_a_rate_s_rows_split_only_where_each_stands_whole_in_half_the_width()
    {
        int Count(double width) => Plan(Rate(), width, 500).Rows.Sum(r => r.Facts.Count);
        Assert.Single(Plan(Rate(), 330, 500).Rows);
        Assert.True(Count(340) >= Count(330));
        Assert.Equal(2, Plan(Rate(), 500, 500).Rows.Count);
    }

    [Fact]
    public void S21120_the_forms_go_by_the_box_alone()
    {
        StockForm Of(double w, double h) => Plan(Stock(), w, h).Form;
        Assert.Equal(
            [StockForm.Figure, StockForm.Strip, StockForm.Narrow, StockForm.Row, StockForm.Compact, StockForm.Panel],
            [Of(40, 40), Of(300, 30), Of(60, 60), Of(300, 60), Of(160, 160), Of(300, 130)]);

        // A new card: the headline large, the change with all it has, the graph to the foot.
        var natural = Plan(Stock(), 300, 130);
        Assert.Equal("4,186.20 USD", natural.Lines[0].Text);
        Assert.Contains(natural.Lines, l => l.Text.StartsWith("+62.27 · +1.51%", StringComparison.Ordinal));
        Assert.Equal((0, 300, 100), (natural.Trend!.Box.X, natural.Trend.Box.Width, natural.Trend.Box.Y + natural.Trend.Box.Height));
    }

    [Fact]
    public void S21120_with_the_title_bar_hidden_the_body_repeats_no_name()
    {
        foreach (var (w, h) in new[] { (300, 130), (300, 300), (640, 300), (640, 200) })
        {
            foreach (var hidden in new[] { false, true })
            {
                Assert.DoesNotContain(Plan(Stock(), w, h, hidden).Lines, l => l.Text == "MSFT");
            }
        }
    }

    [Fact]
    public void S21121_the_graph_adds_its_marks_then_what_the_change_counts_from_and_the_times()
    {
        var low = Plan(Stock(), 300, 180).Trend!;
        Assert.Equal((0, null, 0), (low.Dots.Count, low.Base, low.Labels.Count));
        var middle = Plan(Stock(), 300, 200).Trend!;
        Assert.Equal((2, null, 2), (middle.Dots.Count, middle.Base, middle.Labels.Count));
        var tall = Plan(Stock(), 400, 300).Trend!;
        Assert.Equal(2, tall.Dots.Count);
        Assert.NotNull(tall.Base);
        Assert.Contains(tall.Labels, l => l.Text.StartsWith("High 421.30 per share at ", StringComparison.Ordinal));
        Assert.Equal(ColourRole.Gain, tall.Role);

        // Its dots stand on the line's own values.
        Assert.True(tall.Dots[0].Y < tall.Dots[1].Y);
    }

    [Fact]
    public void S21122_the_facts_stand_beside_the_graph_of_a_wide_card_and_under_the_headline_of_a_tall_one()
    {
        var wide = Plan(Stock(), 640, 400);
        Assert.Equal(640, wide.Rows.Single().Box.X + wide.Rows.Single().Box.Width);
        Assert.Contains(wide.Rows.Single().Facts, f => f.Name == "Trading hours");
        var tall = Plan(Stock(), 300, 400);
        Assert.Equal(0, tall.Rows.Single().Box.X);
        Assert.Empty(Plan(Stock(), 300, 130).Rows);

        // A rate's other currencies in two columns.
        Assert.Equal(2, Plan(Rate(), 400, 400).Rows.Count);
    }

    [Fact]
    public void S21123_the_change_leaves_its_span_s_length_then_its_money_then_its_span()
    {
        string Change(double width) => Plan(Stock(), width, 100).Lines.Single(l => l.Text.Contains('%')).Text;
        List<string> forms = [.. Enumerable.Range(10, 30).Select(i => Change(i * 10)).Distinct()];
        Assert.Equal("+62.27 · +1.51% yesterday", forms[^1]);
        Assert.True(forms.FindIndex(f => f.Contains("62.27", StringComparison.Ordinal)) > forms.FindIndex(f => !f.Contains("62.27", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData(19, "yesterday", "yesterday")]
    [InlineData(43, "Monday", "Mon")]
    [InlineData(2, "today", "today")]
    public void S21103_the_day_stands_in_its_word_where_the_change_fits_whole_with_it_else_the_same_word_short(int hoursAfterOpening, string word, string brief)
    {
        var facts = Stock(hours: hoursAfterOpening);
        string Change(double width, double height) => Plan(facts, width, height).Lines.Single(l => l.Text.Contains('%')).Text;
        Assert.EndsWith(" " + word, Change(300, 130));
        Assert.All(Enumerable.Range(10, 60).Select(w => Change(w * 10, 150)).Where(t => !t.EndsWith('%')), t => Assert.True(t.EndsWith(" " + word, StringComparison.Ordinal) || t.EndsWith(" " + brief, StringComparison.Ordinal), t));
    }

    [Fact]
    public void S21122_a_fact_with_no_room_for_its_shortest_words_is_left_out_whole()
    {
        bool Hours(double width) => Plan(Stock(), width, 500).Rows.SelectMany(r => r.Facts).Any(f => f.Name == "Trading hours");
        Assert.False(Hours(180));
        Assert.True(Hours(260));
    }

    [Fact]
    public void S21122_a_wide_low_card_s_graph_starts_24_after_its_words_column()
    {
        foreach (var (w, h) in new[] { (560, 130), (680, 200), (800, 250) })
        {
            Assert.Equal(12 + 240 + 24, Plan(Stock(), w, h).Trend!.Box.X);
            Assert.Equal(12 + 240 + 24, Plan(Rate(), w, h).Trend!.Box.X);
        }
    }

    /// <summary>The same facts now and as an old answer.</summary>
    public static TheoryData<string> Kinds => ["stock", "price", "coin", "bought", "german", "long", "rate"];

    private static (StockFacts Now, StockFacts Old) Both(string of) => Facts(of) is var facts ? (facts with { Stale = string.Empty }, facts with { Stale = "38 min ago" }) : default;

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S21107_an_old_answer_changes_no_form_no_word_and_no_type_at_any_size(string of)
    {
        var (now, old) = Both(of);
        foreach (var (hidden, bare) in new[] { (false, false), (true, false), (false, true), (true, true) })
        {
            for (var w = 20; w <= 800; w += 10)
            {
                for (var h = 20; h <= 800; h += 10)
                {
                    var (fresh, stale) = (Plan(now, w, h, hidden, bare), Plan(old, w, h, hidden, bare));
                    var at = $"{of} {w}x{h} hidden={hidden} bare={bare}";
                    Assert.True(fresh.Form == stale.Form, $"{at}: {fresh.Form}, old {stale.Form}");
                    Assert.Equal(Read(fresh), Read(stale));
                    Assert.Equal(fresh.Trend?.Box, stale.Trend?.Box);
                    Assert.Equal(fresh.Plates.Select(p => p.Ground), stale.Plates.Select(p => p.Ground));
                    Assert.Null(fresh.Stale);
                }
            }
        }

        static string Read(StockPlan plan) => string.Join(" / ", plan.Lines.SelectMany(l => l.Words).Select(p => $"{p.Text}@{p.Step.FontSize}"));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S21107_an_old_price_and_its_change_are_dimmed_at_every_size_and_a_fresh_one_never(string of)
    {
        var (now, old) = Both(of);
        foreach (var (hidden, bare) in new[] { (false, false), (true, false), (false, true) })
        {
            for (var w = 20; w <= 800; w += 10)
            {
                for (var h = 20; h <= 800; h += 10)
                {
                    var (fresh, stale) = (Plan(now, w, h, hidden, bare), Plan(old, w, h, hidden, bare));
                    var at = $"{of} {w}x{h} hidden={hidden} bare={bare}";
                    Assert.All(fresh.Lines, l => Assert.False(l.Old, $"{at}: {l.Text}"));
                    foreach (var line in stale.Lines)
                    {
                        // Its own hue, dimmed: never grey instead.
                        var coloured = line.Words.Any(p => p.Role is ColourRole.Gain or ColourRole.Critical);
                        Assert.True(line.Old || !coloured, $"{at}: {line.Text} is as bright as a fresh one");
                        var price = line.Words.Any(p => p.Text == old.Figure || p.Text == old.Short);
                        Assert.True(line.Old || !price || line.Words.All(p => p.Role == ColourRole.TextSecondary), $"{at}: {line.Text} is as bright as a fresh one");
                    }

                    Assert.True(stale.Lines.Count(l => l.Words.Any(p => p.Role is ColourRole.Gain or ColourRole.Critical)) == fresh.Lines.Count(l => l.Words.Any(p => p.Role is ColourRole.Gain or ColourRole.Critical)), $"{at}: a hue went");
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S21107_the_glyph_stands_right_after_the_first_words_of_the_first_line_or_not_at_all(string of)
    {
        var (_, old) = Both(of);
        foreach (var hidden in new[] { false, true })
        {
            for (var w = 20; w <= 800; w += 10)
            {
                for (var h = 20; h <= 800; h += 10)
                {
                    var (card, clear) = (Plan(old, w, h, hidden), Plan(old, w, h, hidden, bare: true));
                    var at = $"{of} {w}x{h} hidden={hidden}";
                    Assert.True(card.Form == StockForm.Panel || card.Stale is null == clear.Stale is null, $"{at}: on one ground only");
                    foreach (var plan in new[] { card, clear })
                    {
                        if (plan.Stale is not { } glyph)
                        {
                            continue;
                        }

                        // After the symbol; in the panel, which never says it, after the headline.
                        var first = plan.Lines.OrderBy(l => l.Box.X).First(l => l.Box.Y <= glyph.Y + 8 && l.Box.Y + l.Box.Height >= glyph.Y + 8);
                        Assert.InRange(glyph.X - (first.Box.X + first.Box.Width), 4, 4);
                        Assert.DoesNotContain(plan.Lines, l => l.Box.Y + l.Box.Height <= glyph.Y);
                        Assert.True(plan.Form == StockForm.Panel ? hidden && first.Text.StartsWith(old.Figure, StringComparison.Ordinal) : first.Text == old.Title || first.Text == old.Heading || first.Text == old.Codes, $"{at}: after {first.Text}");
                    }
                }
            }
        }
    }

    [Fact]
    public void S21107_the_glyph_stands_wherever_the_first_line_has_the_room()
    {
        foreach (var (w, h) in new[] { (60, 40), (60, 60), (80, 80), (110, 60), (110, 100), (160, 60), (160, 160), (330, 60) })
        {
            Assert.True(Plan(Stock(null, "38 min ago"), w, h).Stale is not null, $"{w}x{h}");
        }

        // The least lines have none: the symbol stays, the dimming alone says it.
        foreach (var (w, h) in new[] { (20, 20), (40, 40), (60, 20), (70, 20), (80, 20), (100, 30), (300, 130) })
        {
            Assert.True(Plan(Stock(null, "38 min ago"), w, h).Stale is null, $"{w}x{h}");
        }

        Assert.Contains(Plan(Stock(null, "38 min ago"), 80, 20).Lines, l => l.Text == "MSFT");
        Assert.NotNull(Plan(Stock(null, "38 min ago"), 300, 130, hidden: true).Stale);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S21120_one_box_has_one_form_whatever_the_state_and_the_ground(string of)
    {
        var (now, _) = Both(of);
        StockFacts[] states = of == "rate"
            ? [now, StockFactRules.NoRate(Locale.En, "CHF", "EUR", "No network")]
            : [now, now with { Change = now.Change with { Role = ColourRole.Critical } }, StockFactRules.Nothing(of == "german" ? Locale.De : Locale.En, now.Title, now.Heading, now.Bar, now.Name, "No network")];
        for (var w = 20; w <= 800; w += 10)
        {
            for (var h = 20; h <= 800; h += 10)
            {
                var form = Plan(now, w, h).Form;

                // A moment is pointed at on the graph alone.
                Assert.True(Plan(now, w, h).Trend is null || Plan(StockFactRules.At(now, now.Figure, now.Detail, "14:30"), w, h).Form == form, $"{of} {w}x{h}: {form}, else at a moment");
                foreach (var (state, bare) in states.SelectMany(s => new[] { (s, false), (s, true) }))
                {
                    Assert.True(Plan(state, w, h, bare: bare).Form == form, $"{of} {w}x{h}: {form}, {state.Change.Instead} bare={bare} {Plan(state, w, h, bare: bare).Form}");
                }
            }
        }
    }
}
