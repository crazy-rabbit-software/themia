using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Meetings.Tests;

/// <summary>[S-21900]..[S-21905] The Meeting's arrangement in every box: a larger one never says less nor smaller, nothing overlaps, every length is whole.</summary>
public sealed class MeetingCardTests
{
    private const double Eps = 0.001;

    /// <summary>A text's width without the app: near Segoe's average.</summary>
    private static double Wide(string text, TypeStep step) => Math.Ceiling((text.Length - (text.EndsWith('′') ? 0.6 : 0)) * step.FontSize * (step.SemiBold ? 0.54 : 0.5));

    private static FactRow Fact(string name, string value) => new(name, FactValue.Plain(value));

    private static readonly MeetingSaid Next = new("In 18m", "Design review: new onboarding")
    {
        Short = [FactValue.Of("in 18m", "18m"), FactValue.Figure("18′")],
        Start = "11:00",
        Spans = ["11:00–11:45", "11:00"],
        Places = ["Room 4.12 · Microsoft Teams", "Room 4.12"],
        Where = Fact("Where", "Room 4.12"),
        Facts = [Fact("With", "Ana Silva"), Fact("After", "45m free")],
        Days = [Fact("Today", "3 more"), Fact("Tomorrow", "3 events")],
        Join = (40, 24),
        Track = 34,
        Then = true,
    };

    public static TheoryData<string> Cases => ["next", "running", "no link", "no organiser", "no facts", "stale", "12 hour", "nothing", "tomorrow", "short name"];

    private static MeetingSaid Of(string name) => name switch
    {
        "running" => Next with { When = "Now", Start = "Now", Spans = ["25m left · ends 11:45", "ends 11:45"], Run = 0.44 },
        "no link" => Next with { Join = default },
        "no organiser" => Next with { Facts = [Next.Facts[1]] },
        "no facts" => Next with { Where = null, Places = [], Facts = [], Then = false },
        "stale" => Next with { Stale = true },
        "nothing" => new MeetingSaid("Nothing coming up", "in the next 14 days") { Short = [FactValue.Plain("free"), FactValue.Plain("0")], Quiet = true },
        "short name" => Next with { Name = "Standup" },
        "tomorrow" => Next with { When = "Tomorrow", Start = "9:00 AM", Short = [FactValue.Plain("tomorrow"), FactValue.Plain("Thu")], Spans = ["9:00 AM–9:15 AM", "9:00 AM"], Join = default },
        "12 hour" => Next with { Start = "11:00 AM", Spans = ["11:00–11:45 AM", "11:00 AM"] },
        _ => Next,
    };

    private static IEnumerable<double> Steps => Enumerable.Range(2, 79).Select(i => i * 10.0);

    /// <summary>What a plan says, a part a name.</summary>
    private static HashSet<string> Says(MeetingPlan plan, MeetingSaid said)
    {
        var says = new HashSet<string>();
        if (plan.When.Shown || plan.Short >= 0)
        {
            says.Add("when");
        }

        if (plan.Name.Shown)
        {
            says.Add("name");
        }

        foreach (var row in plan.Facts)
        {
            says.Add(row == said.Where ? "place" : row.Name);
        }

        foreach (var row in plan.Days)
        {
            says.Add(row.Name);
        }

        foreach (var text in new[] { plan.Span, plan.Foot }.Where(t => t.Shown))
        {
            if (said.Places.Any(p => text.Text.EndsWith(p, StringComparison.Ordinal)))
            {
                says.Add("place");
            }
        }

        void If(bool shown, string part)
        {
            if (shown)
            {
                says.Add(part);
            }
        }

        If(plan.Join.Width > 0, "join");
        If(plan.Run.Width > 0, "run");
        If(plan.Track.Width > 0, "track");
        If(plan.Then.Width > 0, "then");
        return says;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void S21900_every_part_stands_whole_in_the_card_on_whole_lengths_over_no_other(string name)
    {
        var said = Of(name);
        foreach (var w in Steps)
        {
            foreach (var h in Steps)
            {
                var plan = MeetingCard.For(w, h, said, Wide);
                var boxes = plan.Boxes.ToArray();
                Assert.NotEmpty(boxes);
                foreach (var b in boxes.Append(plan.Item))
                {
                    Assert.True(b.X >= 0 && b.Y >= 0 && b.X + b.Width <= w + Eps && b.Y + b.Height <= h + Eps, $"{w}x{h}: {b} leaves the card");
                    Assert.True(new[] { b.X, b.Y, b.Width, b.Height }.All(v => Math.Abs(v - Math.Round(v)) < Eps), $"{w}x{h}: {b} is not whole");
                }

                for (var i = 0; i < boxes.Length; i++)
                {
                    for (var j = i + 1; j < boxes.Length; j++)
                    {
                        var (a, b) = (boxes[i], boxes[j]);
                        Assert.False(a.X < b.X + b.Width - Eps && b.X < a.X + a.Width - Eps && a.Y < b.Y + b.Height - Eps && b.Y < a.Y + a.Height - Eps, $"{w}x{h}: {a} over {b}");
                    }
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void S21900_a_larger_card_never_says_less(string name)
    {
        var said = Of(name);
        foreach (var w in Steps)
        {
            foreach (var h in Steps)
            {
                var here = Says(MeetingCard.For(w, h, said, Wide), said);
                foreach (var (w2, h2) in new[] { (w + 10, h), (w, h + 10) })
                {
                    var there = Says(MeetingCard.For(w2, h2, said, Wide), said);
                    if (there.Contains("After"))
                    {
                        // Its row says what comes next where the meetings after it have no room.
                        there.Add("then");
                    }

                    Assert.True(here.IsSubsetOf(there), $"{w}x{h} says {string.Join(' ', here)}; {w2}x{h2} only {string.Join(' ', there)}");
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void S21900_the_figure_is_a_step_a_Title_at_most_and_never_smaller_on_a_larger_card(string name)
    {
        var said = Of(name);
        double Size(double w, double h)
        {
            var plan = MeetingCard.For(w, h, said, Wide);
            return plan.When.Shown ? plan.When.Step.FontSize : FamilyType.Caption.FontSize;
        }

        foreach (var w in Steps)
        {
            foreach (var h in Steps)
            {
                var size = Size(w, h);
                Assert.Contains(size, new[] { FamilyType.CaptionSize, FamilyType.BodySize, FamilyType.TitleSize });
                Assert.True(size <= Size(w + 10, h) && size <= Size(w, h + 10), $"{w}x{h}: {size}");
            }
        }
    }

    [Fact]
    public void S21904_the_natural_card_says_how_long_until_when_where_and_what_beside_join()
    {
        var plan = MeetingCard.For(300, 60, Next, Wide);
        Assert.Equal((12.0, 6.0, FamilyType.TitleSize), (plan.When.Box.X, plan.When.Box.Y, plan.When.Step.FontSize));
        Assert.Equal((12.0, 34.0), (plan.Name.Box.X, plan.Name.Box.Y));
        Assert.Equal(new GraphBox(248, 18, 40, 24), plan.Join);
        Assert.StartsWith("11:00–11:45", plan.Span.Text, StringComparison.Ordinal);
        Assert.Equal(new GraphBox(0, 0, 300, 60), plan.Item);
    }

    [Fact]
    public void S21904_without_a_link_the_texts_take_joins_room_and_an_organiser_missing_moves_the_rows_up()
    {
        Assert.Equal(288, MeetingCard.For(300, 60, Of("no link"), Wide).Name.Box is var name ? name.X + name.Width : 0);
        Assert.Equal(["Where", "After"], MeetingCard.For(300, 130, Of("no organiser"), Wide).Facts.Select(f => f.Name));
        Assert.Equal(["Where", "With", "After"], MeetingCard.For(300, 200, Next, Wide).Facts.Select(f => f.Name));
    }

    [Fact]
    public void S21904_the_item_ends_under_the_meetings_own_parts_where_others_follow()
    {
        var plan = MeetingCard.For(400, 300, Next, Wide);
        Assert.Equal(plan.FactsBox.Y + plan.FactsBox.Height, plan.Item.Height);
        Assert.True(plan.Track.Y >= plan.Item.Height && plan.Then.Y >= plan.Track.Y + plan.Track.Height);
    }

    [Theory]
    [InlineData(20, 20, 1)]
    [InlineData(40, 20, 1)]
    [InlineData(80, 20, 0)]
    public void S21901_the_smallest_cards_say_the_longest_way_that_fits(double w, double h, int at)
        => Assert.Equal(at, MeetingCard.For(w, h, Next, Wide).Short);

    [Theory]
    [MemberData(nameof(Cases))]
    public void S21901_a_card_too_small_for_its_words_draws_the_glyph_never_a_word_cut(string name)
    {
        var said = Of(name);
        foreach (var w in Steps.Where(w => w < 100))
        {
            foreach (var h in Steps)
            {
                var plan = MeetingCard.For(w, h, said, Wide);
                Assert.True(plan.Short >= 0 || plan.When.Shown || plan.Icon.Width > 0);
                Assert.True(plan.Short < 0 || Wide(said.Short[plan.Short].Text, FamilyType.Caption) <= plan.ShortBox.Width, $"{w}x{h}");
            }
        }

        Assert.Equal(name == "tomorrow", MeetingCard.For(20, 20, said, Wide).Icon.Width > 0);
    }

    [Fact]
    public void S21903_bare_room_stands_at_the_foot_and_what_follows_the_name_follows_its_last_line()
    {
        var said = Next with { Name = "Standup" };
        foreach (var plan in new[] { MeetingCard.For(240, 120, said, Wide), MeetingCard.For(200, 400, said, Wide), MeetingCard.For(120, 240, said, Wide) })
        {
            Assert.InRange(plan.Join.Y - plan.Name.Box.Y - plan.Name.Box.Height, 0, FamilySpace.S2);
        }

        Assert.Equal(12, MeetingCard.For(300, 300, Of("nothing"), Wide).When.Box.Y);
    }

    [Fact]
    public void S21900_a_transparent_card_reaches_its_edges()
    {
        var plan = MeetingCard.For(300, 60, Next, Wide, bare: true);
        Assert.Equal((0.0, 300.0), (plan.Name.Box.X, plan.Join.X + plan.Join.Width));

        var halves = MeetingCard.For(800, 300, Next, Wide, bare: true);
        Assert.True(halves.Then.X - (halves.FactsBox.X + halves.FactsBox.Width) >= 2 * FamilySpace.Inset, "the halves run into each other");
    }
}
