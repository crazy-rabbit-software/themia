using System.Collections.Concurrent;
using Themia.Sdk.Faces;
using Xunit;
using ClockFace = Themia.Sdk.Faces.ClockFace;

namespace Themia.Core.Tests;

/// <summary>One clock laid in every box of a sweep, once: what every rule over the boxes reads.</summary>
internal sealed class ClockBoxes
{
    private readonly ClockPlan[,] _plans;
    private readonly int[,] _parts;

    public ClockBoxes(string look, bool twelve, bool seconds, bool city, bool bare)
    {
        // The clocks held against each other (with and without seconds or a city) stand in the same boxes.
        Sides = BoxSides.Of((twelve ? 1 : 0) + (bare ? 2 : 0));
        Name = $"{look} {(twelve ? "12" : "24")}{(seconds ? " seconds" : "")}{(city ? " city" : "")}{(bare ? " transparent" : "")}";
        (_plans, _parts) = (new ClockPlan[Sides.Length, Sides.Length], new int[Sides.Length, Sides.Length]);
        var says = ClockPlanTests.Says(twelve, seconds, city);
        for (var x = 0; x < Sides.Length; x++)
        {
            for (var y = 0; y < Sides.Length; y++)
            {
                _plans[x, y] = ClockPlanTests.Lay(look, says, Sides[x], Sides[y], bare);
                _parts[x, y] = Parts(_plans[x, y], says);
            }
        }
    }

    public string Name { get; }

    public int[] Sides { get; }

    public ClockPlan At(double width, double height) => _plans[Array.BinarySearch(Sides, (int)width), Array.BinarySearch(Sides, (int)height)];

    /// <summary>Every box with its plan and what it says.</summary>
    public IEnumerable<(int Width, int Height, ClockPlan Plan, int Parts)> All
        => from x in Enumerable.Range(0, Sides.Length) from y in Enumerable.Range(0, Sides.Length) select (Sides[x], Sides[y], _plans[x, y], _parts[x, y]);

    /// <summary>Every box beside the next narrower and the next lower one.</summary>
    public IEnumerable<(string Box, ClockPlan Was, int Said, ClockPlan Now, int Says)> Pairs
        => from x in Enumerable.Range(0, Sides.Length)
           from y in Enumerable.Range(0, Sides.Length)
           from b in new[] { (X: x - 1, Y: y), (X: x, Y: y - 1) }
           where b.X >= 0 && b.Y >= 0
           select ($"{Sides[x]}x{Sides[y]}", _plans[b.X, b.Y], _parts[b.X, b.Y], _plans[x, y], _parts[x, y]);

    /// <summary>What a card says beside the time itself: AM or PM, the seconds, the city, the day there, how far ahead.</summary>
    private static int Parts(ClockPlan plan, ClockSays says)
    {
        var text = string.Concat(plan.Lines.SelectMany(l => l.Runs).Select(r => r.Text));
        var parts = 0;
        void Has(bool said, int flag) => parts |= said ? flag : 0;
        if (plan.Look == ClockShown.Dial)
        {
            Has(text.Contains("10:42", StringComparison.Ordinal), 32);
            Has(says.Meridiem is not null && text.Contains("AM", StringComparison.Ordinal), 1);
        }

        if (plan.Look is ClockShown.Figures or ClockShown.Leaves)
        {
            Has(says.Meridiem is not null && text.Contains("AM", StringComparison.Ordinal), 1);
            Has(plan.Seconds, 2);
        }

        Has(text.Contains("Tokyo", StringComparison.Ordinal), 4);
        Has(text.Contains("tomorrow", StringComparison.Ordinal), 8);
        Has(text.Contains("ahead", StringComparison.Ordinal), 16);
        return parts;
    }
}

/// <summary>The clocks one class of rules has laid, gone with the class.</summary>
public sealed class ClockShelf
{
    private readonly ConcurrentDictionary<(bool Twelve, bool Seconds, bool City), ClockBoxes> _laid = new();

    internal ClockBoxes Of(string look, bool bare, bool twelve, bool seconds, bool city)
        => _laid.GetOrAdd((twelve, seconds, city), clock => new ClockBoxes(look, clock.Twelve, clock.Seconds, clock.City, bare));
}

/// <summary>
/// [S-21473] [S-21474] [S-21481] The clock's faces over the boxes from 20 to 800 (<see cref="BoxSides"/>): nothing cut, nothing over another, no larger
/// card with a smaller time. Four collections beside one another and no more: <see cref="FaceGrowth"/> remembers 16 faces, a clock is up to three, and
/// more of them at once than it remembers are each worked out again and again.
/// </summary>
public abstract class ClockBoxTests(ClockShelf shelf, string look, bool bare)
{
    public static TheoryData<bool, bool, bool> Clocks
    {
        get
        {
            var all = new TheoryData<bool, bool, bool>();
            for (var i = 0; i < 8; i++)
            {
                all.Add((i & 1) > 0, (i & 2) > 0, (i & 4) > 0);
            }

            return all;
        }
    }

    internal ClockBoxes Boxes(bool twelve, bool seconds, bool city) => shelf.Of(look, bare, twelve, seconds, city);

    private ClockPlan Lay(ClockSays says, double width, double height) => ClockPlanTests.Lay(look, says, width, height, bare);

    protected static void None(IEnumerable<string> found)
    {
        List<string> wrong = [.. found];
        Assert.True(wrong.Count == 0, $"{wrong.Count}: " + string.Join("; ", wrong.Take(14)));
    }

    [Theory]
    [MemberData(nameof(Clocks))]
    public void S21473_every_part_stands_whole_and_a_larger_card_never_draws_the_time_smaller_nor_says_less(bool twelve, bool seconds, bool city)
    {
        var boxes = Boxes(twelve, seconds, city);
        List<string> wrong = [.. from b in boxes.All let fault = ClockPlanTests.Fault(b.Plan, b.Width, b.Height, bare) where fault is not null select $"{b.Width}x{b.Height}: {fault}"];
        foreach (var (box, was, said, now, says) in boxes.Pairs)
        {
            // A dial's side, a sentence's step and a figure's are no one measure: a size is held against its own kind's. A time fitted to its box gives way to a fact that joins.
            var smaller = was.Look == now.Look && now.Size < was.Size && !(bare && said != says);

            // A dial and a sentence tell what the figures of a card too small for them told; leaves are figures.
            var less = said & ~says & (was.Look == now.Look || now.Look == ClockShown.Leaves ? ~0 : ~3);
            if (smaller || less != 0)
            {
                wrong.Add($"{box}: {(smaller ? $"{now.Size} after {was.Size}" : $"less by {less}")}");
            }
        }

        None(wrong);
    }

    [Fact]
    public void S21474_a_missing_zone_is_said_whole_in_a_shorter_wording_or_not_at_all()
    {
        string[] wordings = ["Zone not found, local time", "Zone not found", "No zone"];
        var says = ClockPlanTests.Says(true, false, false) with { City = new ClockCity(wordings[0], []) { Shorter = wordings[1..] } };

        // Each wording says what the shorter ones do, and a larger card never has a shorter one.
        IEnumerable<string> Said(double w, double h)
        {
            var lines = Lay(says, w, h).Lines.Where(l => l.Part is "city" or "relation").Where(l => l.Runs[0].Text is not ("AM" or "PM")).ToList();
            if (lines.Count == 0)
            {
                return [];
            }

            var text = string.Join(' ', lines.Select(l => l.Runs[0].Text));
            Assert.Contains(text, wordings);
            Assert.All(lines, l => Assert.True(ClockPlanTests.Wide(l.Runs[0].Text, l.Runs[0].Step) <= l.Width, $"{w}x{h}: {text} cut"));
            return wordings.Skip(Array.IndexOf(wordings, text));
        }

        BoxWalk.Contain($"{look} {bare}", Said);
        Assert.True(Said(60, 60).Any() && Said(110, 100).Any() && Said(260, 80).Any());
    }

    protected void NamesTheCity()
        => None(from b in Boxes(true, false, true).All
                where ((b.Width >= 80 && (b.Height < 30 || b.Height >= 50)) || (b.Width >= 60 && b.Height >= 60)) && (b.Parts & 4) == 0
                select $"{look} {b.Width}x{b.Height}");

    protected void KeepsALongNameWhole()
    {
        var says = ClockPlanTests.Says(true, false, true) with { City = new ClockCity("Kiritimati", ["tomorrow, 13h ahead", "tomorrow"]) };
        BoxWalk.Contain(look, (w, h) => Lay(says, w, h).Lines.FirstOrDefault(l => l.Part == "city") is { } line && line.Held >= ClockPlanTests.Wide("Kiritimati", line.Runs[0].Step) ? ["the whole name"] : []);
    }

    /// <summary>In cards to 440 x 300. Figures of 28 are the least that seconds stand by, so a smaller time is never held down by them.</summary>
    protected void SecondsNotDrawnHoldNoSmallTimeDown()
        => None(from city in new[] { false, true }
                let without = Boxes(true, false, city)
                from b in Boxes(true, true, city).All
                where b is { Width: <= 440, Height: <= 300 }
                let off = without.At(b.Width, b.Height)
                where !b.Plan.Seconds && (b.Plan.Look != off.Look || b.Plan.Size < Math.Min(28, off.Size))
                select $"{b.Width}x{b.Height} {city}: {b.Plan.Look} {b.Plan.Size} for {off.Look} {off.Size}");

    protected void SecondsNeverLeave(params (bool Twelve, bool City)[] clocks)
        => Assert.All(clocks, clock =>
        {
            var boxes = Boxes(clock.Twelve, true, clock.City);
            BoxWalk.Contain(boxes.Name, boxes.Sides, (w, h) => boxes.At(w, h).Seconds ? ["the seconds"] : []);
        });

    protected void LeavesComeByTheCardAlone(params (bool Twelve, bool Seconds, bool City)[] clocks)
        => Assert.All(clocks, clock =>
        {
            var (boxes, plain) = (Boxes(clock.Twelve, clock.Seconds, clock.City), Boxes(clock.Twelve, false, false));
            BoxWalk.Contain(boxes.Name, boxes.Sides, (w, h) => boxes.At(w, h).Look == ClockShown.Leaves ? ["the leaves"] : []);
            None(from b in boxes.All
                 where b is { Width: <= 440, Height: <= 300 } && plain.At(b.Width, b.Height).Look == ClockShown.Leaves && b.Plan.Look != ClockShown.Leaves
                 select $"{b.Width}x{b.Height} {boxes.Name}");
        });

    /// <summary>[S-21481] The room a face leaves in its box at the nearer pair of edges, by the widest text it is held to and by what is seen of figures: 4 at most.</summary>
    protected void StandsWithin4OfItsEdges()
        => None(from i in Enumerable.Range(0, 8)
                from b in Boxes((i & 1) > 0, (i & 2) > 0, (i & 4) > 0).All
                where b.Width >= 40
                let room = Room(b.Plan, b.Width, b.Height)
                where room > 4
                select $"{i} {b.Width}x{b.Height}: {room}");

    private static double Room(ClockPlan plan, double width, double height)
    {
        var boxes = plan.Lines.Select(l => (X: FaceRules.Begin(l.X, l.Width, l.Held, l.Place), l.Y, W: l.Held, H: l.Height)).Concat(plan.Leaves.Select(l => (l.X, l.Y, W: l.Width, H: l.Height))).ToList();
        var across = Math.Max(boxes.Min(b => b.X), width - boxes.Max(b => b.X + b.W));
        return Math.Min(across, Math.Max(boxes.Min(b => b.Y), height - boxes.Max(b => b.Y + b.H)) - (plan.Leaves.Count > 0 ? 0 : (FaceRules.Round * plan.Size)));
    }
}

[Collection("digital clocks")]
public sealed class ClockDigitalBoxTests(ClockShelf shelf) : ClockBoxTests(shelf, "digital", bare: false), IClassFixture<ClockShelf>
{
    [Fact]
    public void S21474_a_city_is_named_from_60_by_60_and_from_80_by_20_on() => NamesTheCity();

    [Fact]
    public void S21474_a_name_that_is_whole_in_a_card_is_whole_in_every_larger_one() => KeepsALongNameWhole();

    [Fact]
    public void S21473_seconds_that_are_not_drawn_do_not_hold_a_small_time_down() => SecondsNotDrawnHoldNoSmallTimeDown();
}

[Collection("transparent digital clocks")]
public sealed class ClockDigitalBareBoxTests(ClockShelf shelf) : ClockBoxTests(shelf, "digital", bare: true), IClassFixture<ClockShelf>
{
    [Fact]
    public void S21481_a_transparent_clock_stands_within_4_of_the_nearer_edges_of_its_box() => StandsWithin4OfItsEdges();

    [Fact]
    public void S21481_no_row_of_a_fitted_figures_pixels_is_cut_by_its_box()
        => None(from boxes in new[] { Boxes(true, false, false), Boxes(false, true, false) }
                from b in boxes.All
                where b.Width >= 40
                from line in b.Plan.Lines

                // Round figures reach 0.012 of their size over the capitals and under the baseline; a drawn edge takes up half a DIP more.
                let size = line.Step.FontSize
                let foot = line.TextTop + (2210 / 2724.0 * line.Step.LineHeight)
                where foot + (0.012 * size) + 0.5 > b.Height || foot - (0.712 * size) < 0
                select $"{b.Width}x{b.Height}: {line.Part} on {size}, {foot - (0.712 * size):0.0} to {foot + (0.012 * size):0.0}");
}

[Collection("flip clocks")]
public sealed class ClockFlipBoxTests(ClockShelf shelf) : ClockBoxTests(shelf, "flip", bare: false), IClassFixture<ClockShelf>
{
    [Fact]
    public void S21474_a_city_is_named_from_60_by_60_and_from_80_by_20_on() => NamesTheCity();

    [Fact]
    public void S21473_seconds_that_are_not_drawn_do_not_hold_a_small_time_down() => SecondsNotDrawnHoldNoSmallTimeDown();

    [Fact]
    public void S21473_flips_seconds_never_leave_as_it_grows() => SecondsNeverLeave((true, false), (true, true), (false, false), (false, true));

    [Fact]
    public void S21473_the_leaves_come_by_the_card_alone() => LeavesComeByTheCardAlone((false, true, false), (true, false, true), (true, true, true));
}

[Collection("flip clocks")]
public sealed class ClockFlipBareBoxTests(ClockShelf shelf) : ClockBoxTests(shelf, "flip", bare: true), IClassFixture<ClockShelf>
{
    [Fact]
    public void S21481_a_transparent_clock_stands_within_4_of_the_nearer_edges_of_its_box() => StandsWithin4OfItsEdges();

    [Fact]
    public void S21473_flips_seconds_never_leave_as_it_grows() => SecondsNeverLeave((true, true));

    [Fact]
    public void S21473_the_leaves_come_by_the_card_alone() => LeavesComeByTheCardAlone((false, true, true));
}

[Collection("words and analog clocks")]
public sealed class ClockWordsBoxTests(ClockShelf shelf) : ClockBoxTests(shelf, "words", bare: false), IClassFixture<ClockShelf>
{
    [Fact]
    public void S21474_a_city_is_named_from_60_by_60_and_from_80_by_20_on() => NamesTheCity();
}

[Collection("words and analog clocks")]
public sealed class ClockWordsBareBoxTests(ClockShelf shelf) : ClockBoxTests(shelf, "words", bare: true), IClassFixture<ClockShelf>;

[Collection("words and analog clocks")]
public sealed class ClockAnalogBareBoxTests(ClockShelf shelf) : ClockBoxTests(shelf, "analog", bare: true), IClassFixture<ClockShelf>;

[Collection("words and analog clocks")]
public sealed class ClockAnalogBoxTests(ClockShelf shelf) : ClockBoxTests(shelf, "analog", bare: false), IClassFixture<ClockShelf>
{
    [Fact]
    public void S21474_a_city_is_named_from_60_by_60_and_from_80_by_20_on() => NamesTheCity();

    [Fact]
    public void S21474_a_name_that_is_whole_in_a_card_is_whole_in_every_larger_one() => KeepsALongNameWhole();

    /// <summary>Every second width to 340, where a dial still grows, then every 38th: over 300 a dial is one size, so an odd width more is the same half DIP again.</summary>
    [Fact]
    public void S21478_a_dial_alone_stands_in_the_cards_middle()
        => None(from width in Enumerable.Range(10, 161).Select(i => i * 2).Concat(Enumerable.Range(0, 13).Select(i => 344 + (i * 38)))
                from height in BoxSides.Of(width / 2)
                let plan = ClockFace.Analog(ClockPlanTests.Says(true, false, false), width, height, false, ClockPlanTests.Wide)
                where plan.Dial is { } dial && plan.Lines.Count == 0 && Math.Abs((2 * dial.X) + dial.Side - width) > 1
                select $"{width}x{height}: {plan.Dial!.Value.X} + {plan.Dial.Value.Side}");

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void S21473_a_dial_has_the_time_wherever_there_is_room_and_never_loses_it_again(bool twelve, bool city)
    {
        var boxes = Boxes(twelve, false, city);
        ClockPlan At(double w, double h) => ClockPlanTests.Lay("analog", ClockPlanTests.Says(twelve, false, city), w, h, false);
        static bool Told(ClockPlan plan) => plan.Lines.Any(l => l.Part == "time");
        BoxWalk.Contain(boxes.Name, boxes.Sides, (w, h) => boxes.At(w, h) is { Look: ClockShown.Dial } plan && Told(plan) ? ["the time in figures"] : []);
        foreach (var (w, h) in new[] { (180, 60), (180, 80), (200, 120), (240, 160), (300, 200), (400, 400), (800, 800), (120, 240), (150, 300) })
        {
            Assert.True(Told(At(w, h)), $"{w}x{h}");
        }

        foreach (var side in new[] { 400, 800 })
        {
            var plan = At(side, side);
            Assert.True(plan.Lines[0].Y > plan.Dial!.Value.Y + plan.Dial.Value.Side, $"{side}: beside");
        }

        Assert.All(boxes.All.Where(b => b.Plan.Dial is not null && Told(b.Plan)), b => Assert.True(b.Plan.Dial!.Value.Side >= 48, $"{b.Width}x{b.Height}: {b.Plan.Dial.Value.Side}"));
        None(from p in boxes.Pairs
             where p.Now.Dial is not null && Told(p.Now) && Told(p.Was) && p.Was.Look == ClockShown.Dial && p.Was.Lines[0].Step.FontSize > p.Now.Lines[0].Step.FontSize
             select $"{p.Box}: figures smaller");
    }
}
