using System.Text.Json;
using Themia.App.Services.Office;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24161]..[S-24164] A person as a desktop icon.</summary>
public sealed class DeskContactTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);

    private static readonly Contact Ada = new() { Id = "c-1", AccountId = "work", Name = "Ada Byron", Email = "ada@example.com", Phone = "+41 44 555 01 01", JobTitle = "Engineer", Company = "Example" };

    private static DeskThingFace Face(IReadOnlyList<Contact>? book, FetchStatus status = FetchStatus.Ok, bool signedIn = true)
        => DeskThings.Contact(Locale.En, DeskThings.Contact(Ada), signedIn, new(book, status, null, book is null ? null : Now), Now);

    [Fact]
    public void S24161_an_icon_keeps_who_it_is_of_and_nothing_of_how_to_reach_them()
    {
        var thing = DeskThings.Contact(Ada);
        Assert.Equal((DeskThingKind.Contact, "c-1", "work", "Ada Byron"), (thing.Kind, thing.Id, thing.Which, thing.Name));
        Assert.Equal(thing.Which, DeskThingRules.Of(thing).UsableWhich(thing));
        var stored = JsonSerializer.Serialize(new { thing.Id, thing.Which, thing.Name, thing.Volume, thing.Device, thing.Picture, thing.Medium });
        Assert.DoesNotContain("example.com", stored, StringComparison.Ordinal);
        Assert.DoesNotContain("555", stored, StringComparison.Ordinal);
    }

    [Fact]
    public void S24161_the_sync_keeps_their_accounts_book_and_none_for_one_not_chosen()
    {
        static IReadOnlyList<ContactsInterest> Wants(DeskThing thing)
        {
            var wants = new InterestsBuilder(new RefreshPreferences(), TemperatureUnit.Celsius);
            DeskThingRules.Of(thing).AddInterests(thing, wants);
            return wants.Of<ContactsInterest>().ToList();
        }

        Assert.Equal(["work"], Assert.Single(Wants(DeskThings.Contact(Ada))).AccountIds);
        Assert.Empty(Wants(new DeskThing { Kind = DeskThingKind.Contact }));
        Assert.Empty(Wants(new DeskThing { Kind = DeskThingKind.Contact, Id = "c-1" }));
    }

    [Fact]
    public void S24162_the_tile_has_their_initials_where_a_photo_goes_and_the_label_their_name_alone()
    {
        var face = Face([Ada with { Id = "c-2", Name = "Someone Else" }, Ada]);
        Assert.Equal((DeskThingState.Here, "Ada Byron"), (face.State, face.Name));
        Assert.Empty(face.Words);
        Assert.Equal(["Engineer \u00B7 Example", "+41 44 555 01 01", "ada@example.com"], face.Tip);
        Assert.Equal("AB", Assert.IsType<PictureTile>(face.Tile).Initials);

        foreach (var side in new[] { 32d, 48, 96 })
        {
            var places = DeskThingTile.Of(side, face);
            var text = Assert.Single(places.Texts);
            Assert.Null(places.Glyph);
            Assert.True(text.Centred && text.Ink < places.Face.Height / 2);
            Assert.True(HeroFit.Ems(text.Text) * text.Size <= places.Face.Width);
        }
    }

    [Fact]
    public void S24162_one_who_is_gone_or_signed_out_is_faded_with_why_and_one_not_read_yet_claims_nothing()
    {
        var gone = Face([Ada with { Id = "c-2" }]);
        Assert.Equal((DeskThingState.Away, "Ada Byron", "No longer in your contacts"), (gone.State, gone.Name, gone.Fact));
        Assert.Equal(["Not in contacts", "Not found"], gone.Words.Skip(1).Select(w => w.Text));

        var signedOut = Face(null, signedIn: false);
        Assert.Equal((DeskThingState.Away, "Signed out"), (signedOut.State, signedOut.Fact));

        Assert.Equal(DeskThingState.Reading, Face(null, FetchStatus.Loading).State);
        Assert.Equal((DeskThingState.Away, "No data"), (Face(null, FetchStatus.Offline).State, Face(null, FetchStatus.Offline).Words[^1].Text));

        // A sync that failed later leaves who was read, and the tip says so.
        var old = Face([Ada], FetchStatus.SignInRequired);
        Assert.Equal(DeskThingState.Here, old.State);
        Assert.Equal(4, old.Tip.Count);
    }

    [Fact]
    public void S24163_the_menu_has_what_there_is_a_way_for()
    {
        Assert.Equal([FileCommand.SendEmail, FileCommand.Call, FileCommand.CopyEmail, FileCommand.CopyPhone], DeskThings.ContactCommands(Ada));
        Assert.Equal([FileCommand.Call, FileCommand.CopyPhone], DeskThings.ContactCommands(Ada with { Email = null }));
        Assert.Equal([FileCommand.SendEmail, FileCommand.CopyEmail], DeskThings.ContactCommands(Ada with { Phone = " " }));
        Assert.Empty(DeskThings.ContactCommands(null));
    }

    [Fact]
    public void S24164_a_cards_photo_is_what_it_holds_and_never_an_address_elsewhere()
    {
        byte[] photo = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];
        var data = Convert.ToBase64String(photo);
        static string Card(string uid, string line) => $"BEGIN:VCARD\r\nVERSION:3.0\r\nUID:{uid}\r\nFN:Ada\r\n{line}\r\nEND:VCARD\r\n";

        Assert.Equal(photo, VCards.Photo(Card("a", $"PHOTO;ENCODING=b;TYPE=JPEG:{data[..4]}\r\n {data[4..]}"), "a"));
        Assert.Equal(photo, VCards.Photo(Card("a", $"PHOTO;JPEG;BASE64:{data}"), "a"));
        Assert.Equal(photo, VCards.Photo(Card("a", $"PHOTO:data:image/jpeg;base64,{data}"), "a"));
        Assert.Equal(photo, VCards.Photo(Card("a", "NOTE:none") + Card("b", $"PHOTO:data:image/jpeg;base64,{data}"), uid: null, at: 1));

        Assert.Empty(VCards.Photo(Card("a", "PHOTO;VALUE=uri:https://pictures.example/a.jpg"), "a"));
        Assert.Empty(VCards.Photo(Card("a", "PHOTO;ENCODING=b:not base64!"), "a"));
        Assert.Empty(VCards.Photo(Card("a", "PHOTO:data:image/jpeg,raw"), "a"));
        Assert.Empty(VCards.Photo(Card("a", $"PHOTO;ENCODING=b:{data}"), "someone else"));
        Assert.Empty(VCards.Photo(Card("a", "NOTE:none"), "a"));
        Assert.Empty(VCards.Photo(null, "a"));
    }

    [Theory]
    [InlineData("https://lh3.googleusercontent.com/cm/abc=s100", "https://lh3.googleusercontent.com/cm/abc=s256-c")]
    [InlineData("https://lh3.googleusercontent.com/a-/abc", "https://lh3.googleusercontent.com/a-/abc=s256-c")]
    [InlineData("http://lh3.googleusercontent.com/cm/abc=s100", null)]
    [InlineData("https://googleusercontent.com.example/abc=s100", null)]
    [InlineData("https://user@lh3.googleusercontent.com/abc=s100", null)]
    [InlineData("not an address", null)]
    public void S24164_googles_photo_is_its_own_hosts_and_large_enough(string given, string? asked)
        => Assert.Equal(asked, OfficeWire.PhotoFromGoogle(new GooglePersonRecord { Photos = [null, new() { Url = given }] })?.AbsoluteUri);

    [Fact]
    public void S24164_the_letter_google_draws_for_one_without_a_photo_is_none()
    {
        var person = JsonSerializer.Deserialize("""{"resourceName":"people/c1","photos":[{"url":"https://lh3.googleusercontent.com/x=s100","default":true}]}""", OfficeJsonContext.Default.GooglePersonRecord)!;
        Assert.Null(OfficeWire.PhotoFromGoogle(person));
        Assert.Null(OfficeWire.PhotoFromGoogle(new GooglePersonRecord()));
    }
}
