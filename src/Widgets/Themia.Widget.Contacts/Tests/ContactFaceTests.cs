using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Mail;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.Contacts.Tests;

/// <summary>[S-21663..S-21667] The Contact's card: its facts, what of them stands in every box, and what the desktop holds about the person.</summary>
public sealed class ContactFaceTests
{
    private static readonly Contact Ana = new() { Id = "1", Name = "Ana Silva", JobTitle = "Design lead", Company = "Lumen Labs", Email = "ana@lumen.example", Phone = "+41 44 555 01 14" };

    private static readonly ContactMeeting Meeting = new("Design review", "in 18m", "11:00", "Room 4.12");
    private static readonly ContactMail Mail = new("Design review at 11", "4m", "Room 4.12, or join on Teams. I'll walk through the onboarding flow first.");

    public static TheoryData<string> People => ["ana", "about", "many", "phone", "mail", "bare", "nobody", "stale"];

    private static ContactFacts Of(string name) => name switch
    {
        "about" => ContactFacts.Of(Ana) with { Meeting = Meeting, Mail = Mail },
        "many" => ContactFacts.Of(Ana with
        {
            Name = "Alexandra Montgomery-Whitfield",
            JobTitle = "Head of finance and operations",
            OtherPhones = ["+41 79 555 01 14", "+41 44 555 01 00"],
            OtherEmails = ["ana@mail.example"],
        }, "Work") with { Meeting = Meeting, Mail = Mail },
        "phone" => ContactFacts.Of(Ana with { Email = null }),
        "mail" => ContactFacts.Of(Ana with { Phone = null, JobTitle = null }),
        "bare" => ContactFacts.Of(new Contact { Id = "2", Name = "Kira" }),
        "nobody" => ContactFacts.Nobody("No contacts found."),
        "stale" => ContactFacts.Of(Ana) with { Stale = true },
        _ => ContactFacts.Of(Ana),
    };

    private static IReadOnlyList<CardPart> Fit(string person, double width, double height, bool bare = false) => ContactFace.Fit(Of(person), width, height, bare, CardBoxes.Wide);

    private static IEnumerable<string> Texts(string person, double width, double height) => Fit(person, width, height).OfType<CardText>().Select(t => t.Text);

    [Fact]
    public void S21663_every_way_to_reach_them_has_its_own_button_the_first_two_the_cards()
    {
        var facts = Of("many");
        Assert.Equal((3, 2), (facts.Phones.Count, facts.Emails.Count));
        Assert.Equal((ContactLinkKind.Call, "+41 44 555 01 00"), facts.Link("call:2"));
        Assert.Equal((ContactLinkKind.Email, "ana@mail.example"), facts.Link("mail:1"));
        Assert.Null(facts.Link("mail:9"));

        // The natural card: call before write, at its end; one without its fact is not there.
        Assert.Equal(["call:0", "mail:0"], Fit("ana", 300, 60).OfType<CardButton>().OrderBy(b => b.Box.X).Select(b => b.Key));
        Assert.Equal(["call:0"], Fit("phone", 300, 60).OfType<CardButton>().Select(b => b.Key));
        Assert.Empty(Fit("bare", 300, 60).OfType<CardButton>());
        Assert.Empty(Fit("nobody", 300, 60).OfType<CardButton>());

        // A larger card: a button at the end of every row that has something to open.
        Assert.Equal(["call:0", "call:1", "call:2", "mail:0", "mail:1"], Fit("many", 400, 400).OfType<CardButton>().Select(b => b.Key).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void S21664_the_natural_card_is_their_picture_name_job_and_number()
    {
        var sizing = new ContactModule().Descriptor.Sizing(new ContactConfig());
        Assert.Equal((300d, 60d), (sizing.Natural.Width, sizing.Natural.Height));
        Assert.Equal(["Ana Silva", "Design lead · Lumen Labs", "+41 44 555 01 14"], Texts("ana", 300, 60));
        var disc = Assert.Single(Fit("ana", 300, 60).OfType<CardDisc>());
        Assert.Equal((12d, 14d, 32d, "AS"), (disc.Box.X, disc.Box.Y, disc.Box.Width, disc.Initials));
    }

    [Fact]
    public void S16973_no_one_to_show_yet_is_two_dashes_and_why()
        => Assert.Equal(["--", "No contacts found."], Texts("nobody", 300, 60));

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

    /// <summary>Before, the number read "+41 44 55..." at 110 to 150 and again at 200 to 220 wide, where the buttons took its room.</summary>
    [Theory]
    [MemberData(nameof(People))]
    public void S21665_a_number_is_whole_or_not_there_and_an_ellipsis_never_stands_alone(string person)
    {
        var facts = Of(person);
        foreach (var width in CardBoxes.Sides)
        {
            foreach (var height in CardBoxes.Sides)
            {
                foreach (var text in Fit(person, width, height).OfType<CardText>().Where(t => t.Cut))
                {
                    Assert.False(facts.Phones.Any(p => p.Value == text.Text) || width < CardForms.Of(40), $"{person} {width}x{height}: {text}");
                }
            }
        }
    }

    /// <summary>A long name is cut and moves nothing: what stands beside it, and where, goes by the card's width.</summary>
    [Fact]
    public void S21665_a_long_name_moves_nothing_on_a_low_card()
    {
        foreach (var width in CardBoxes.Sides.Where(w => w >= 110))
        {
            foreach (var height in new[] { 30d, 40, 60, 90 }.Where(h => h >= 60 || width >= 200))
            {
                IEnumerable<string> Around(string name) => ContactFace.Fit(Of("ana") with { Name = name }, width, height, bare: false, CardBoxes.Wide)
                    .Where(p => p is not CardText t || t.Text != name).Select(p => $"{p.GetType().Name} {p.Box}");
                Assert.Equal(Around("Ana Silva"), Around("Alexandra Montgomery-Whitfield"));
            }
        }
    }

    /// <summary>Before, a place that was not whole beside the time was not said at all.</summary>
    [Fact]
    public void S21667_a_place_too_long_for_the_line_says_its_first_part_until_it_has_a_line_of_its_own()
    {
        var facts = Of("about") with { Meeting = Meeting with { Place = "Room 4.12 · Microsoft Teams" } };
        IEnumerable<string> Said(double height) => ContactFace.Fit(facts, 300, height, bare: false, CardBoxes.Wide).OfType<CardText>().Select(t => t.Text);
        Assert.Contains("in 18m · 11:00 · Room 4.12", Said(210));
        Assert.Contains("in 18m · 11:00", Said(300));
        Assert.Contains("Room 4.12 · Microsoft Teams", Said(300));
    }

    /// <summary>Before, the mark was missing under 200 wide on one line and under 110 wide on every card.</summary>
    [Theory]
    [InlineData("Ana Silva")]
    [InlineData("Alexandra Montgomery-Whitfield")]
    public void S21665_what_could_not_be_read_again_is_marked_from_60_wide_and_dimmed_under_it(string name)
    {
        var facts = Of("stale") with { Name = name };
        foreach (var width in CardBoxes.Sides)
        {
            foreach (var height in CardBoxes.Sides)
            {
                var parts = ContactFace.Fit(facts, width, height, bare: false, CardBoxes.Wide);
                CardBoxes.Sound(parts, width, height, $"{name} {width}x{height}");
                Assert.Equal(width >= 60 ? 1 : 0, parts.OfType<CardGlyph>().Count(g => g.Role == ColourRole.Caution));
                if (width < 60)
                {
                    Assert.All(parts.OfType<CardText>(), t => Assert.All(t.Runs, r => Assert.Equal(ColourRole.TextSecondary, r.Role)));
                }
            }
        }
    }

    /// <summary>Before, "AM" filled the least card from edge to edge. A widget's scale divides the box and draws it larger: the card looks alike at each.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(1.05)]
    [InlineData(1.25)]
    public void S21665_initials_keep_the_least_inset_at_the_least_type_else_the_person_glyph_stands(double scale)
    {
        var side = 20 / scale;
        CardPart Least(string name) => Assert.Single(ContactFace.Fit(Of("ana") with { Name = name }, side, side, bare: false, (text, step) => text.Sum(c => c is 'M' or 'W' ? 0.9 : c is 'I' ? 0.27 : 0.6) * step.FontSize));

        var glyph = Assert.IsType<CardGlyph>(Least("Alexandra Montgomery"));
        Assert.Equal((Glyphs.Contact, 12d, 4d, 4d), (glyph.Glyph, Math.Round(glyph.Box.Width * scale, 6), Math.Round(glyph.Box.X * scale, 6), Math.Round(glyph.Box.Y * scale, 6)));

        var text = Assert.IsType<CardText>(Least("Ina Ivers"));
        Assert.Equal(("II", false), (text.Text, text.Cut));
        Assert.True(text.Box.X * scale >= 4 - 1e-6 && (side - text.Box.X - text.Box.Width) * scale >= 4 - 1e-6 && text.Step.FontSize * scale >= 9 - 1e-6, $"{text}");
    }

    /// <summary>Before, the last mail stood 5 over the card's edge at 300 x 200.</summary>
    [Theory]
    [MemberData(nameof(People))]
    public void S21666_the_last_row_keeps_the_cards_inset_at_its_foot(string person)
    {
        foreach (var width in CardBoxes.Sides.Where(w => w >= 200))
        {
            foreach (var height in CardBoxes.Sides.Where(h => h >= (width >= 280 ? 130 : 200)))
            {
                Assert.All(Fit(person, width, height), p => Assert.True(p.Box.Y + p.Box.Height <= height - 12, $"{person} {width}x{height}: {p}"));
            }
        }

        if (person == "about")
        {
            Assert.Contains("Design review at 11", Texts(person, 300, 200));
            Assert.Contains("in 18m", Texts(person, 300, 200));
        }
    }

    [Fact]
    public void S21666_on_a_narrow_card_an_address_is_whole_on_two_lines_and_what_follows_it_stands()
    {
        var texts = Texts("about", 120, 400).ToList();
        Assert.Equal("lumen.example", texts[texts.IndexOf("ana@") + 1]);
        Assert.Contains("Design review", texts);

        // The mail's age stands at its label's end, not in it.
        Assert.Contains("4m", texts);
    }

    [Theory]
    [MemberData(nameof(People))]
    public void S21664_every_box_is_whole_and_nothing_stands_over_another(string person)
    {
        foreach (var width in CardBoxes.Sides)
        {
            foreach (var height in CardBoxes.Sides)
            {
                foreach (var bare in new[] { false, true })
                {
                    CardBoxes.Sound(Fit(person, width, height, bare), width, height, $"{person} {width}x{height}{(bare ? " bare" : "")}");
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(People))]
    public void S21664_a_larger_card_never_says_less(string person)
    {
        var facts = Of(person);
        CardBoxes.Grows(Says, person);

        IReadOnlyDictionary<string, double> Says(double width, double height)
        {
            var parts = Fit(person, width, height);
            var texts = parts.OfType<CardText>().ToList();
            var said = new Dictionary<string, double>(StringComparer.Ordinal);
            void Whole(string fact, string text)
            {
                if (text.Length > 0 && texts.Any(t => !t.Cut && (t.Text == text || t.Text.Contains(text, StringComparison.Ordinal))))
                {
                    said[fact] = 1;
                }
            }

            // A long name is cut where the number and the buttons come in beside it: it is still their name.
            if (texts.Any(t => t.Text == facts.Name && (!t.Cut || person == "many")))
            {
                said["name"] = 1;
            }

            Whole("job", facts.Job);
            Whole("company", facts.Company);
            var number = facts.Phones.FirstOrDefault()?.Value ?? string.Empty;
            Whole("number", number);

            // On a narrow card a number stands whole on two lines.
            if (number.Length > 0 && texts.Zip(texts.Skip(1)).Any(t => $"{t.First.Text} {t.Second.Text}" == number))
            {
                said["number"] = 1;
            }

            Whole("why", facts.Why ?? string.Empty);
            Whole("meeting", facts.Meeting?.Subject ?? string.Empty);
            Whole("how long until it", facts.Meeting?.In ?? string.Empty);
            Whole("where it is", facts.Meeting?.Place ?? string.Empty);
            Whole("last mail", facts.Mail?.Subject ?? string.Empty);

            // A way to reach them is there as its words or as its button.
            foreach (var way in new[] { facts.Phones.FirstOrDefault(), facts.Emails.FirstOrDefault() }.OfType<ContactWay>())
            {
                if (parts.OfType<CardButton>().Any(b => b.Key == way.Key))
                {
                    said["reach " + way.Key] = 1;
                }
            }

            return said;
        }
    }

    /// <summary>As a card grows on one side its buttons change between marks and words once at most, never back.</summary>
    [Theory]
    [MemberData(nameof(People))]
    public void S21663_the_buttons_never_swap_back_as_a_card_grows(string person)
    {
        var sides = CardBoxes.Sides.ToList();
        foreach (var other in sides)
        {
            Once(sides.Select(s => Worded(s, other)), $"{person} {other} high");
            Once(sides.Select(s => Worded(other, s)), $"{person} {other} wide");
        }

        bool? Worded(double width, double height) => Fit(person, width, height).OfType<CardButton>().Select(b => (bool?)b.Worded).FirstOrDefault();

        static void Once(IEnumerable<bool?> walk, string at)
        {
            var seen = walk.OfType<bool>().ToList();
            var swaps = seen.Zip(seen.Skip(1)).Count(p => p.First != p.Second);
            Assert.True(swaps <= 1, $"{at}: {swaps} swaps");
        }
    }

    [Fact]
    public void S21664_a_stored_style_is_dropped_loudly_and_the_widget_loads()
    {
        var read = StoredStyles.Read(new ContactConfig { Person = "7" }, out var repairs);

        Assert.Equal("7", Assert.IsType<ContactConfig>(read).Person);
        foreach (var key in StoredStyles.Keys)
        {
            Assert.Contains(repairs, r => r.Contains($"dropped the unknown config key '{key}'", StringComparison.Ordinal));
        }
    }

    // ---- what the desktop holds about them ----------------------------------------------------------------

    private static readonly DateTimeOffset Now = new(2026, 11, 26, 10, 42, 0, TimeSpan.Zero);

    private static CalendarEvent Event(string id, double inMinutes, string? by = "ana@lumen.example", double minutes = 30) => new()
    {
        Id = id, Subject = id, Start = Now.AddMinutes(inMinutes), End = Now.AddMinutes(inMinutes + minutes), OrganizerAddress = by,
    };

    private static MailMessage Message(string id, string from, double? minutesAgo) => new("work", HostProviders.Microsoft, MailFolder.Inbox, id, id, "Ana", from, minutesAgo is { } m ? Now.AddMinutes(-m) : null, true, "One\r\n  two", string.Empty);

    [Fact]
    public void S21667_the_next_meeting_is_the_first_they_organize_that_is_not_over_nor_declined()
    {
        Assert.Null(ContactAbout.NextMeeting(Ana, [], Now));
        Assert.Null(ContactAbout.NextMeeting(Ana, [Event("other", 10, "bea@north.example"), Event("nobody", 10, null), Event("over", -60), Event("far", 8 * 24 * 60)], Now));
        Assert.Null(ContactAbout.NextMeeting(Ana, [Event("declined", 10) with { Declined = true }, Event("day", 10) with { AllDay = true }], Now));

        // One that runs counts; any case, any of their addresses.
        Assert.Equal("runs", ContactAbout.NextMeeting(Ana, [Event("later", 90), Event("runs", -10, "ANA@Lumen.example")], Now)!.Id);
        Assert.Equal("private", ContactAbout.NextMeeting(Ana with { OtherEmails = ["ana@mail.example"] }, [Event("private", 10, "ana@mail.example")], Now)!.Id);

        // Someone without an address has none, whatever is held.
        Assert.Null(ContactAbout.NextMeeting(Ana with { Email = null }, [Event("nobody", 10, string.Empty)], Now));
    }

    [Fact]
    public void S21667_the_last_mail_is_the_newest_from_any_of_their_addresses()
    {
        var both = Ana with { OtherEmails = ["ana@mail.example"] };
        MailMessage[] held = [Message("old", "ana@lumen.example", 90), Message("new", "Ana@Mail.example", 4), Message("other", "bea@north.example", 1), Message("undated", "ana@lumen.example", null)];
        Assert.Equal("new", ContactAbout.LastMail(both, held)!.RawId);
        Assert.Equal("old", ContactAbout.LastMail(Ana, held)!.RawId);
        Assert.Null(ContactAbout.LastMail(Ana, []));
        Assert.Null(ContactAbout.LastMail(Ana with { Email = null }, [Message("blank", string.Empty, 1)]));
    }

    /// <summary>Every time and length is the app's own wording of it, in any language.</summary>
    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21667_they_are_said_as_the_app_says_when_and_how_long_ago(Locale locale)
    {
        var meeting = ContactAbout.Say(Event("Design review", 18) with { Location = "Room 4.12" }, Now, TimeZoneInfo.Utc, locale);
        Assert.Equal(new ContactMeeting(
            "Design review",
            ScheduleWords.When(locale, Event("x", 18), Now, TimeZoneInfo.Utc),
            LocaleFormat.Time(locale, new DateTime(2026, 11, 26, 11, 0, 0)),
            "Room 4.12"), meeting);
        Assert.Equal(meeting.In + " · " + meeting.Clock, meeting.When);

        var mail = ContactAbout.Say(Message("Hello", "ana@lumen.example", 4), Now, locale);
        Assert.Equal(new ContactMail("Hello", KitText.Compact(locale, Now.AddMinutes(-4), Now), "One two"), mail);
    }
}
