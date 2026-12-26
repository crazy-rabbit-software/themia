using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.Contacts.Tests;

/// <summary>[S-23670..S-23673] The Contact: what it says of a person, and where that stands in every body.</summary>
public sealed class ContactLayoutTests
{
    private static readonly Contact Ana = new() { Id = "1", Name = "Ana Silva", JobTitle = "Design lead", Company = "Lumen Labs", Email = "ana.silva@lumen.example", Phone = "+41 44 555 01 14" };

    public static TheoryData<string> People => ["ana", "long", "phone", "mail", "bare", "waiting"];

    private static ContactFacts Of(string name) => name switch
    {
        "long" => ContactFacts.Of(Ana with { Name = "Alexandra Montgomery-Whitfield", JobTitle = "Head of finance and operations", Email = "alexandra.montgomery-whitfield@lumen.example" }),
        "phone" => ContactFacts.Of(Ana with { Email = null }),
        "mail" => ContactFacts.Of(Ana with { Phone = null, JobTitle = null }),
        "bare" => ContactFacts.Of(new Contact { Id = "2", Name = "Kira" }),
        "waiting" => ContactFacts.Waiting("Loading"),
        _ => ContactFacts.Of(Ana),
    };

    private static double Wide(string text, TypeStep step) => Math.Ceiling(text.Length * step.FontSize * 0.52);

    private static IReadOnlyList<ContactSpot> Fit(string person, double width, double height, bool bar = false, bool bare = false)
        => ContactLayout.Fit(Of(person), new MeterRoom(width, height, bar ? 30 : 0, Edgeless: bare), Wide);

    private static IEnumerable<string> Says(string person, double width, double height, bool bar = false) => Fit(person, width, height, bar).Select(s => s.Text);

    private static IEnumerable<ContactSpot> Tiles(string person, double width, double height, bool bar = false) => Fit(person, width, height, bar).Where(s => s.Slot == ContactSlot.Tile);

    [Theory]
    [MemberData(nameof(People))]
    public void S23671_every_part_stands_in_the_body_on_whole_dips_and_on_no_other(string person)
    {
        foreach (var bare in new[] { false, true })
        {
            foreach (var bar in new[] { false, true })
            {
                for (var width = bar ? 100 : 16; width <= 900; width += 7)
                {
                    for (var height = bar ? 90 : 16; height <= 600; height += 7)
                    {
                        var spots = Fit(person, width, height, bar, bare);
                        var at = $"{person} {width} x {height}, bar {bar}, bare {bare}";
                        Assert.True(spots.Count > 0, at);
                        foreach (var spot in spots)
                        {
                            var b = spot.Box;
                            Check.True(b.X >= 0 && b.Y >= 0 && b.X + b.Width <= width && b.Y + b.Height <= height - (bar ? 30 : 0), $"{at}: {spot.Slot} {b}");
                            Check.True(b.X == Math.Floor(b.X) && b.Y == Math.Floor(b.Y) && b.Width >= 1 && b.Height >= 1, $"{at}: {spot.Slot} {b}");
                            Assert.All(spots.Where(o => o != spot), o => Check.False(b.X < o.Box.X + o.Box.Width && o.Box.X < b.X + b.Width && b.Y < o.Box.Y + o.Box.Height && o.Box.Y < b.Y + b.Height, $"{at}: {spot.Slot} {b} on {o.Slot} {o.Box}"));
                            if (spot.Slot == ContactSlot.Tile)
                            {
                                // What a tile says is whole, never cut.
                                var room = b.Width - (spot.Middle ? 2 * FamilySpace.S1 : (2 * spot.Pad) + FamilyShape.Icon + FamilySpace.S3);
                                Assert.All(spot.Text.Split('\n'), line => Check.True(line.Length == 0 || Wide(line, spot.Step) <= room, $"{at}: {line} in {b}"));
                            }
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void S23670_the_title_bar_says_who_they_are_the_body_the_ways_to_reach_them_and_no_more_in_a_larger_card()
    {
        var sizing = new ContactModule().Descriptor.Sizing(new ContactConfig());
        Assert.Equal((300d, 130d), (sizing.Natural.Width, sizing.Natural.Height));
        Assert.Equal(["+41 44 555 01 14", "ana.silva@lumen.example"], Says("ana", 300, 130, bar: true));
        Assert.Equal(["Design lead · Lumen Labs", "Ana Silva", "+41 44 555 01 14", "ana.silva@lumen.example"], Says("ana", 300, 130));

        foreach (var (width, height) in new[] { (300, 230), (460, 230), (900, 130), (900, 600), (300, 600) })
        {
            Assert.Equal(Fit("ana", 300, 130, bar: true).Select(s => (s.Text, s.Step)), Fit("ana", width, height, bar: true).Select(s => (s.Text, s.Step)));
        }
    }

    [Fact]
    public void S23671_the_tiles_fill_the_body_whatever_there_is_of_them()
    {
        foreach (var person in new[] { "ana", "phone", "mail" })
        {
            foreach (var (width, height) in new[] { (140, 130), (300, 130), (300, 230), (460, 230), (900, 130), (140, 600) })
            {
                var tiles = Tiles(person, width, height, bar: true).Select(t => t.Box).ToList();
                Assert.Equal((12d, 12d), (tiles[0].X, tiles[0].Y));
                Assert.Equal((width - 12d, height - 30d - 12d), (tiles[^1].X + tiles[^1].Width, tiles[^1].Y + tiles[^1].Height));
            }
        }

        // One over the other, on a flat card beside each other.
        Assert.Single(Tiles("ana", 460, 230, bar: true).Select(t => t.Box.X).Distinct());
        Assert.Single(Tiles("ana", 900, 130, bar: true).Select(t => t.Box.Y).Distinct());
    }

    [Fact]
    public void S23671_what_is_not_whole_as_a_number_and_an_address_says_what_a_press_does_in_every_tile()
    {
        Assert.Equal([ContactsStr.CtxMenu_Call.Text(), ContactsStr.Contacts_Write.Text()], Says("ana", 140, 130, bar: true));

        // A tall one has the room for both, the address on two lines.
        Assert.Equal(["+41 44 555 01 14", "ana.silva@\nlumen.example"], Says("ana", 140, 300, bar: true));

        // An address too long for its tile leaves the number where it is.
        Assert.Equal(["+41 44 555 01 14", ContactsStr.Contacts_Write.Text()], Says("long", 300, 130, bar: true));
    }

    [Fact]
    public void S23671_the_least_card_is_a_whole_name_an_icon_or_a_dash_never_a_cut_name()
    {
        Assert.Equal(["Ana Silva"], Says("ana", 100, 30));
        Assert.Equal([ContactSlot.Glyph], Fit("ana", 20, 20).Select(s => s.Slot));
        Assert.Equal(["--"], Says("bare", 20, 20));
        Assert.Equal(["Kira"], Says("bare", 60, 60));
    }

    [Fact]
    public void S23671_the_mark_in_the_corner_takes_its_room_from_the_first_line_alone()
    {
        var spots = ContactLayout.Fit(Of("ana"), new MeterRoom(300, 130, 0), Wide, ContactLayout.MarkRoom(300));
        Assert.Equal(300 - 12 - ContactLayout.MarkRoom(300), spots.Where(s => s.Slot == ContactSlot.Role).Max(s => s.Box.X + s.Box.Width));
        Assert.All(spots.Where(s => s.Slot == ContactSlot.Tile), t => Assert.Equal(300 - 12, t.Box.X + t.Box.Width));
    }

    [Fact]
    public void S23671_a_low_card_is_the_name_over_their_role_with_the_tiles_at_the_end()
    {
        Assert.Equal(["", "", "Ana Silva", "Design lead · Lumen Labs"], Says("ana", 300, 60));
        Assert.Equal([ContactLinkKind.Call, ContactLinkKind.Email], Tiles("ana", 300, 60).Select(t => t.Way!.Kind));
        Assert.Equal(["+41 44 555 01 14", "ana.silva@lumen.example", "Ana Silva", "Design lead · Lumen Labs"], Says("ana", 900, 60));
        Assert.Equal(["Ana Silva", "Design lead"], Says("ana", 140, 60));
    }

    [Fact]
    public void S23671_the_least_card_is_the_icon_of_what_a_click_does_never_initials()
    {
        var spot = Assert.Single(Fit("ana", 20, 20));
        Assert.Equal((ContactSlot.Glyph, Themia.App.Shell.Glyphs.Mail), (spot.Slot, spot.Glyph));
        Assert.Equal(Themia.App.Shell.Glyphs.Call, Assert.Single(Fit("phone", 20, 20)).Glyph);
        for (var width = 16; width <= 400; width += 4)
        {
            for (var height = 16; height <= 200; height += 4)
            {
                Assert.DoesNotContain("AS", Says("ana", width, height));
            }
        }
    }

    [Fact]
    public void S23671_someone_without_a_number_or_an_address_says_so_under_the_title_bar_and_is_their_name_without_it()
    {
        Assert.Equal([ContactsStr.Contacts_NoWays.Text()], Says("bare", 300, 130, bar: true));
        Assert.Equal(["Kira", ContactsStr.Contacts_NoWays.Text()], Says("bare", 300, 130));
        Assert.Equal(["Kira"], Says("bare", 300, 60));
    }

    [Fact]
    public void S23672_a_tile_is_the_first_number_and_the_first_address_that_open_something()
    {
        var facts = ContactFacts.Of(Ana with { Phone = "ask reception", OtherPhones = ["+41 79 555 01 14"], OtherEmails = ["ana@mail.example"] });
        Assert.Equal([("+41 79 555 01 14", true), ("ana.silva@lumen.example", true)], facts.Ways.Select(w => (w.Value, w.Works)));

        // One that opens nothing is said, never dropped.
        Assert.Equal([("ask reception", false)], ContactFacts.Of(Ana with { Phone = "ask reception", Email = " " }).Ways.Select(w => (w.Value, w.Works)));
    }

    /// <summary>Before, someone picked and no longer there was "--" and "No contacts", with the other contacts still in the book.</summary>
    [Theory]
    [InlineData(KitScreenKind.Items, false, "7", false, true)]
    [InlineData(KitScreenKind.Empty, false, "7", false, true)]
    [InlineData(KitScreenKind.Items, false, "7", true, false)]
    [InlineData(KitScreenKind.Items, false, "", false, false)]
    [InlineData(KitScreenKind.Items, true, "7", false, false)]
    [InlineData(KitScreenKind.Loading, false, "7", false, false)]
    [InlineData(KitScreenKind.Problem, true, "7", false, false)]
    public void S16973_someone_is_gone_only_when_every_address_book_answered_without_them(KitScreenKind screen, bool failed, string picked, bool found, bool gone)
        => Assert.Equal(gone, ContactFacts.Gone(screen, failed, picked, found));

    [Fact]
    public void S23670_a_stored_style_is_dropped_loudly_and_the_widget_loads()
    {
        var read = StoredStyles.Read(new ContactConfig { Person = "7" }, out var repairs);

        Assert.Equal("7", Assert.IsType<ContactConfig>(read).Person);
        foreach (var key in StoredStyles.Keys)
        {
            Assert.Contains(repairs, r => r.Contains($"dropped the unknown config key '{key}'", StringComparison.Ordinal));
        }
    }
}
