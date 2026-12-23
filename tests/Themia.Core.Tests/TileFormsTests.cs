using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20700]..[S-20709] The forms of a single item's tile, from the least size to the largest and at every shape.</summary>
public sealed class TileFormsTests
{
    /// <summary>A text's width for one DIP of type, near enough Segoe UI's.</summary>
    private static double Em(string text) => text.Sum(c => c switch
    {
        ' ' or '.' or ',' or ':' or '·' or 'i' or 'l' or 't' => 0.28,
        '°' or '-' or '/' or 'r' or 'f' => 0.4,
        'M' or 'W' or 'm' or '%' or 'w' => 0.9,
        >= '0' and <= '9' => 0.58,
        _ => 0.56,
    }) + 0.04;

    private static TileParts Of(string value, string unit, string name, string second = "", bool bar = false, double control = 0, bool span = false, double lead = 20)
    {
        var words = TileWords.Of(value, unit, span);
        var whole = Em(unit.Length > 0 ? value + " " + unit : value);
        var lines = words.Lines is { } two ? Math.Max(Em(two.First), Em(two.Second)) : 0;
        return new TileParts
        {
            Lead = lead, Least = Em(words.Least), Short = Em(words.Short), Whole = whole, Lines = lines < whole ? lines : 0,
            Title = Em(name), TitleLines = name.Contains(' ') ? TileWords.OnLines(name, Em) : 0, Subtitle = second.Length > 0 ? Em(second) : 0, Bar = bar,
            Control = control, ControlHeight = control > 0 ? 22 : 0, ControlGlyph = control > 0 ? 16 : 0,
        };
    }

    public static TheoryData<string> Kinds => ["temperature", "speed", "address", "pagefile", "date", "countdown", "stopwatch", "volume", "drive", "moon", "clock", "arrow", "missing", "picture", "name"];

    private static TileParts Kind(string kind) => kind switch
    {
        "temperature" => Of("-28", "°C", "Temperature"),
        "speed" => Of("8.88", "GHz", "Speed"),
        "address" => Of("255.255.255.255", "", "Public address"),
        "pagefile" => Of("888 MB / 88.8 GB", "", "Page file"),
        "date" => Of("30", "", "Wednesday", "September 2026"),
        "countdown" => Of("88d 23h", "", "Release", "Dec 26, 4:00 PM", bar: true),
        "stopwatch" => Of("88:88:88", "", "Stopwatch", "Lap 2 · 0:41", control: 22, span: true),
        "volume" => Of("100", "%", "Volume", bar: true, control: 22),
        "drive" => Of("Local Disk · NTFS", "", "Type"),
        "moon" => Of("Thu, Dec 24", "", "Next full moon"),
        "clock" => Of("10:42", "AM", "Local time"),
        "arrow" => Of("888", "ms", "Average") with { Arrow = 24 / 14.0 },
        "missing" => Of("88 %", "", "Battery health") with { Missing = true },
        "picture" => Of("-28", "°C", "Zurich", "Partly cloudy", lead: 28),
        _ => new TileParts { Title = Em("A name and no value"), TitleLines = Em("A name and") },
    };

    private static double Glyph(TilePlan plan) => plan.Lead.Shown ? plan.Lead.Size : 0;

    private static IEnumerable<(double Width, double Height)> Boxes()
    {
        double[] sides = [20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120, 140, 160, 200, 240, 300, 400, 600, 800];
        return sides.SelectMany(w => sides.Select(h => (w, h)));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20700_at_its_natural_size_it_is_the_tile_a_grid_draws(string kind)
    {
        Assert.Null(TileForms.Fit(Kind(kind), TileLayout.Width, TileLayout.Natural));

        // [S-20701] Not where that tile would cut its value.
        Assert.NotNull(TileForms.Fit(Kind(kind) with { Cut = true }, TileLayout.Width, TileLayout.Natural));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20700_a_name_stands_on_the_values_line_in_a_strip_only(string kind)
    {
        Assert.NotEqual(TileShape.Line, TileForms.Fit(Kind(kind), 800, 200)!.Shape);
        Assert.NotEqual(TileShape.Line, TileForms.Fit(Kind(kind), 300, 100)!.Shape);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20707_a_larger_card_never_says_less_nor_draws_it_smaller(string kind)
    {
        var parts = Kind(kind);
        foreach (var bare in new[] { false, true })
        {
            foreach (var other in new[] { 20.0, 40, 60, 100, 160, 300, 800 })
            {
                Walk(side => (side, other), bare);
                Walk(side => (other, side), bare);
            }

            foreach (var shape in new[] { 0.25, 0.5, 1.0, 2, 4 })
            {
                Walk(side => (side, Math.Max(20, side * shape)), bare);
            }
        }

        void Walk(Func<double, (double Width, double Height)> box, bool bare)
        {
            TilePlan? before = null;
            for (var side = 20.0; side <= 800; side += 10)
            {
                var (width, height) = box(side);
                if (TileForms.Fit(parts, width, height, bare) is not { } plan)
                {
                    // The step into the natural card keeps that card as it is.
                    continue;
                }

                if (before is not null)
                {
                    var at = $"{width}x{height} bare {bare}: {before} to {plan}";
                    if (before.Shows.Says != TileSays.Nothing)
                    {
                        Assert.True(plan.Size >= before.Size - 0.01, at);
                    }

                    Assert.True(plan.Shows.Says == TileSays.Nothing || before.Shows.Says == TileSays.Nothing || Glyph(plan) >= Glyph(before) - 0.01, at);
                    Assert.True(plan.Shows.Says >= before.Shows.Says, at);
                    Assert.True(Shown(plan).Zip(Shown(before)).All(pair => pair.First || !pair.Second), at);
                }

                before = plan;
            }
        }

        static bool[] Shown(TilePlan plan) => [plan.Lead.Shown || plan.Shows is { Lead: false }, plan.Title.Shown, plan.Subtitle.Shown, plan.Bar.Shown, plan.Control.Shown];
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20700_every_part_is_legible_whole_and_inside_the_card_on_none_other(string kind)
    {
        var parts = Kind(kind);
        foreach (var bare in new[] { false, true })
        {
            foreach (var (width, height) in Boxes())
            {
                if (TileForms.Fit(parts, width, height, bare) is not { } plan)
                {
                    continue;
                }

                var at = $"{width}x{height} bare {bare}: {plan}";
                var boxes = plan.Boxes.ToList();
                Assert.NotEmpty(boxes);
                Assert.All(boxes, b => Assert.True(b.X >= -0.001 && b.Y >= -0.001 && b.X + b.Width <= width + 0.001 && b.Y + b.Height <= height + 0.001, $"{at} {b}"));
                for (var i = 0; i < boxes.Count; i++)
                {
                    for (var j = i + 1; j < boxes.Count; j++)
                    {
                        var (a, b) = (boxes[i], boxes[j]);
                        Assert.True(a.X + a.Width <= b.X + 0.01 || b.X + b.Width <= a.X + 0.01 || a.Y + a.Height <= b.Y + 0.01 || b.Y + b.Height <= a.Y + 0.01, $"{at} {a} {b}");
                    }
                }

                Assert.True(!plan.Value.Shown || kind == "name" || plan.Value.Size >= TileForms.LeastValue - 0.01, at);
                Assert.True(!plan.Lead.Shown || plan.Lead.Size >= ScaleFloor.Glyph - LayoutMath.Tolerance, at);
                Assert.True(!plan.Title.Shown || (plan.Title.Size >= ScaleFloor.Text - 0.01 && plan.Title.Box.Width + 0.01 >= (plan.TitleLines > 1 ? parts.TitleLines : parts.Title) * plan.Title.Size), at);
                Assert.True(!plan.Subtitle.Shown || (plan.Subtitle.Size >= ScaleFloor.Text - 0.01 && plan.Subtitle.Box.Width + 0.01 >= parts.Subtitle * plan.Subtitle.Size), at);
            }
        }
    }

    [Theory]
    [InlineData("temperature", 20, 20)]
    [InlineData("speed", 20, 20)]
    [InlineData("address", 20, 20)]
    [InlineData("pagefile", 20, 20)]
    [InlineData("date", 20, 20)]
    [InlineData("countdown", 20, 20)]
    [InlineData("stopwatch", 20, 20)]
    [InlineData("moon", 20, 20)]
    [InlineData("clock", 20, 20)]
    [InlineData("drive", 40, 20)]
    [InlineData("volume", 20, 20)]
    public void S20708_a_reading_ends_in_a_figure_in_the_least_card(string kind, double width, double height)
        => Assert.True(TileForms.Fit(Kind(kind), width, height)!.Value.Shown);

    [Theory]
    [InlineData("9", "°C", false, "9°", "9°")]
    [InlineData("-28 °C", "", false, "-28°", "-28°")]
    [InlineData("3.41", "GHz", false, "3.4", "3.4")]
    [InlineData("4,186.20", "", false, "4.2k", "4k")]
    [InlineData("4\u202F186,20", "", false, "4,2k", "4k")]
    [InlineData("418.62", "", false, "419", "419")]
    [InlineData("1,012", "hPa", false, "1,012", "1,012")]
    [InlineData("1012", "hPa", false, "1012", "1012")]
    [InlineData("203.0.113.24", "", false, "113.24", "24")]
    [InlineData("318 MB / 4.5 GB", "", false, "318 MB", "318")]
    [InlineData("H 13°  L 6°", "", false, "13° 6°", "13°")]
    [InlineData("25 · Fair", "", false, "25", "25")]
    [InlineData("Local Disk · NTFS", "", false, "NTFS", "NTFS")]
    [InlineData("Thu, Dec 24", "", false, "Dec 24", "24")]
    [InlineData("3d 5h", "", false, "3d", "3d")]
    [InlineData("12 days", "", false, "12 days", "12")]
    [InlineData("10:42:18", "AM", false, "10:42", "10")]
    [InlineData("10.42", "", false, "10.42", "10")]
    [InlineData("1:02:03", "", true, "1:02", "1h")]
    [InlineData("12:41", "", true, "12:41", "12m")]
    [InlineData("0:07", "", true, "0:07", "07s")]
    [InlineData("--", "%", false, "--", "--")]
    public void S20708_a_value_has_shorter_statements(string value, string unit, bool span, string shorter, string least)
    {
        var words = TileWords.Of(value, unit, span, dotted: value == "10.42");
        Assert.Equal((shorter, least), (words.Short, words.Least));
    }

    [Fact]
    public void S20708_a_value_breaks_at_its_own_mark_and_never_starts_a_line_with_it()
    {
        Assert.Equal(("203.0.", "113.24"), TileWords.Of("203.0.113.24", "").Lines);
        Assert.Equal(("25", "Fair"), TileWords.Of("25 · Fair", "").Lines);
        Assert.Equal(("25", "Fair"), TileWords.Of("25", "· Fair").Lines);
        Assert.Equal(("318 MB", "/ 4.5 GB"), TileWords.Of("318 MB / 4.5 GB", "").Lines);
        Assert.Equal(("3.41", "GHz"), TileWords.Of("3.41", "GHz").Lines);
        Assert.Null(TileWords.Of("9", "°C").Lines);
        Assert.Null(TileWords.Of("9 °C", "").Lines);
    }

    [Fact]
    public void S20704_a_transparent_card_is_filled_to_its_edges()
    {
        var parts = Kind("temperature");
        foreach (var (width, height) in Boxes().Where(b => !TileForms.Natural(b.Width, b.Height)))
        {
            Assert.True(TileForms.Fit(parts, width, height, bare: true)!.Shows.Says >= TileForms.Fit(parts, width, height)!.Shows.Says);
        }

        Assert.True(TileForms.Fit(parts, 60, 20, bare: true)!.Size > TileForms.Fit(parts, 60, 20)!.Size);
    }

    [Fact]
    public void S20709_without_a_reading_the_least_card_shows_what_it_is()
        => Assert.True(TileForms.Fit(Kind("missing"), 20, 20) is { Lead.Shown: true, Value.Shown: false });

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20702_the_status_mark_changes_no_form_and_no_size_and_stands_on_nothing(string kind)
    {
        foreach (var (width, height) in Boxes())
        {
            if (TileForms.Fit(Kind(kind), width, height, mark: 24) is not { } stale)
            {
                continue;
            }

            var fresh = TileForms.Fit(Kind(kind), width, height)!;
            Assert.Equal((fresh.Shows, fresh.Shape, fresh.Size), (stale.Shows, stale.Shape, stale.Size));
            if (stale.Mark is { } mark)
            {
                Assert.All(stale.Boxes, b => Assert.True(b.X >= 0 && (b.X + b.Width <= mark.Right - 16 || b.Y >= mark.Middle + 8), $"{width}x{height} {stale}"));
            }
        }

        // No room for it in the least cards: the value itself is drawn as old.
        Assert.Null(TileForms.Fit(Kind(kind), 20, 20, mark: 24)!.Mark);
    }
}
