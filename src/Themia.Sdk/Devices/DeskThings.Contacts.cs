using Themia.App.Services.Office;
using Themia.App.Shell;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Samples;

namespace Themia.Sdk.Devices;

/// <summary>[S-24161]..[S-24164] A person of an address book as a desktop icon: their photo, else their initials, over their name.</summary>
public static partial class DeskThings
{
    /// <summary>[S-24161] The icon of <paramref name="person"/>: what finds them again and what they are called, never how to reach them nor their photo.</summary>
    public static DeskThing Contact(Contact person)
    {
        ArgumentNullException.ThrowIfNull(person);
        var id = DeskThingRules.Of(DeskThingKind.Contact).Usable(person.Id);
        return new() { Kind = DeskThingKind.Contact, Id = id, Which = AccountOf(person.AccountId), Name = id.Length > 0 ? DeviceRules.DisplayName(person.Name) : string.Empty };
    }

    /// <summary>The person <paramref name="thing"/> stands for in its account's <paramref name="book"/>; null where they are in it no more.</summary>
    public static Contact? PersonOf(DeskThing thing, IReadOnlyList<Contact>? book)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return thing.Chosen ? book?.FirstOrDefault(c => string.Equals(c.Id, thing.Id, StringComparison.Ordinal)) : null;
    }

    /// <summary>
    /// [S-24162] A person's face: their initials, until their photo stands in their place, and nothing on the label but their name. One in the
    /// address book no more, or whose account is signed out, is faded and says so.
    /// </summary>
    /// <param name="signedIn">Whether their account is there and brings contacts.</param>
    /// <param name="book">Their account's address book as it was last read; null before it was.</param>
    public static DeskThingFace Contact(Locale locale, DeskThing thing, bool signedIn, Synced<IReadOnlyList<Contact>>? book, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(thing);
        var picture = new DeskThingPicture(Glyphs.Contact);
        if (!thing.Chosen)
        {
            return new(DeskThingState.Waiting, thing.Name, picture, [], []);
        }

        DeskThingFace Of(DeskThingState state, string name, IReadOnlyList<DeskThingWord> words, IReadOnlyList<string> tip)
            => new(state, name, picture, words, tip, Shows: name.Length == 0 ? null : new PictureTile(Glyphs.Contact, $"{thing.Which}|{thing.Id}") { Initials = Formatting.Monogram(name) });

        if (!signedIn)
        {
            return Of(DeskThingState.Away, thing.Name, Wordings(Strings.Get(locale, Str.AccountsBlock_SignedOut)), [Strings.Get(locale, Str.Desktop_Thing_NoContacts)]);
        }

        if (book?.Value is not { } people)
        {
            return book is null || !FetchState.IsFailure(book.Status) ? Of(DeskThingState.Reading, thing.Name, [], [])
                : Of(DeskThingState.Away, thing.Name, Wordings(null, [.. FetchState.Shorter(locale, book.Status), Strings.Get(locale, Str.Desktop_Thing_NoData)]), [FetchState.Message(locale, book.Status)]);
        }

        if (PersonOf(thing, people) is not { } person)
        {
            return Of(DeskThingState.Away, thing.Name, Wordings(Strings.Get(locale, Str.Contacts_Gone_Short), Strings.Get(locale, Str.Contacts_Gone_Brief), Strings.Get(locale, Str.Shell_Fetch_NotFound)), [Strings.Get(locale, Str.Contacts_Gone)]);
        }

        string[] facts = [ContactRules.Role(person), person.Phone?.Trim() ?? string.Empty, person.Email?.Trim() ?? string.Empty];
        return Of(DeskThingState.Here, person.Name.Trim(), [],
            [.. facts.Where(f => f.Length > 0), .. KitFreshness.Lines(locale, [new KitOutcome(null, book.Status, null, book.At)], now)]);
    }

    /// <summary>[S-24163] What the menu of a person's icon can do, as their menu in a contacts widget: write, call, copy the address, copy the number, each where there is one.</summary>
    public static IReadOnlyList<FileCommand> ContactCommands(Contact? person)
    {
        List<FileCommand> can = [];
        var writes = ContactLinks.Build(ContactLinkKind.Email, person?.Email) is not null;
        if (writes)
        {
            can.Add(FileCommand.SendEmail);
        }

        if (ContactLinks.Build(ContactLinkKind.Call, person?.Phone) is not null)
        {
            can.Add(FileCommand.Call);
        }

        if (writes)
        {
            can.Add(FileCommand.CopyEmail);
        }

        if (!string.IsNullOrWhiteSpace(person?.Phone))
        {
            can.Add(FileCommand.CopyPhone);
        }

        return can;
    }

    /// <summary>The person a sample icon is of: one of the sample cast.</summary>
    public static Contact PersonSampled { get; } = new()
    {
        Id = "sample-person", AccountId = "sample", Name = SampleCast.Ana.Name, Email = SampleCast.Ana.Email, Phone = SampleCast.Ana.Phone, JobTitle = SampleCast.Ana.JobTitle, Company = SampleCast.Ana.Company,
    };

    /// <summary>[S-24161] What Add icon shows of it: a made-up person, called what the tile is called while no one is chosen.</summary>
    public static DeskThingFace SampleContact(Locale locale, DeskThing thing)
        => Contact(locale, Contact(PersonSampled), signedIn: true, new([PersonSampled], FetchStatus.Ok, null, SampleDay.Now), SampleDay.Now) with { Name = Called(locale, thing) };
}
