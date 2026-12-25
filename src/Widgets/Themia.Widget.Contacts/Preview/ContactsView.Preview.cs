using Themia.App.Shell.Gallery;
using Themia.Core.Office;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-2053]): <c>sample</c> is the contacts' sample (<see cref="ShowSampleAsync"/>); [S-18830] the
/// head's <c>search</c> open, <c>searching</c> with a name typed, <c>noHit</c> with letters nobody has, <c>searchClosed</c> typed in and closed again, <c>title</c> its
/// title being renamed; [S-15776] [S-18672] the states by the one rule: <c>none</c> (an account with no people: the
/// quiet message), <c>noAccount</c> (no account offers contacts: the card's Set up), <c>offline</c> (the one account could not be
/// reached and nothing is held: the problem message with Retry) and <c>stale</c> (the people held from before, the refresh
/// failed: the list with the corner glyph, WR-54), <c>loading</c> (the first read under way) and <c>longName</c> (the first person's name, company and address are long). Each arrangement is the style's (<c>--style</c>).
/// </summary>
internal sealed partial class ContactsView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "search", "searching", "noHit", "searchClosed", "title", "longName", "loading", "none", "noAccount", "offline", "stale"];

    private static Contact LongName => new()
    {
        Id = "long", Name = "Maximiliane Featherstonehaugh-Wollstonecraft", JobTitle = "Principal product designer", Company = "The Northwind Traders Association",
        Email = "maximiliane.featherstonehaugh@northwind.example", Phone = "+44 20 5550 0100 ext 12",
    };

    public async Task ShowPreviewStateAsync(string state)
    {
        if (state == "loading")
        {
            // Nothing read yet, and nothing comes: as before the first load.
            _feed.Stop();
            _feed.Held = null;
            Render();
            return;
        }

        if (state is "none" or "noAccount" or "longName" or "offline" or "stale")
        {
            // A load held as if it had come back; the feed stopped so no real load replaces it.
            _feed.Stop();
            _feed.Held = null;
            _feed.Hold(state switch
            {
                "none" => new OfficeLoad<IReadOnlyList<Contact>>(OfficeLoadState.Asked, [], true, [], new Dictionary<string, string>()),
                "longName" => new OfficeLoad<IReadOnlyList<Contact>>(OfficeLoadState.Asked, [LongName, .. SamplePeople()], true, [], new Dictionary<string, string>()),
                "noAccount" => OfficeLoad<IReadOnlyList<Contact>>.Of(OfficeLoadState.NoAccounts),
                "stale" => new OfficeLoad<IReadOnlyList<Contact>>(OfficeLoadState.Asked, SamplePeople(), true, [new OfficeProblem("work", FetchStatus.Offline, null)], new Dictionary<string, string> { ["work"] = "Work" }),
                _ => new OfficeLoad<IReadOnlyList<Contact>>(OfficeLoadState.Asked, null, false, [new OfficeProblem("work", FetchStatus.Offline, null)], new Dictionary<string, string> { ["work"] = "Work" }),
            });
            Render();
            return;
        }

        await ShowSampleAsync().ConfigureAwait(true);

        // Held open without the keys: a render's cards each show their box, where one taking the focus closed the others'.
        if (state is "search" or "searching" or "noHit" or "searchClosed")
        {
            _frame.Head.OpenSearch(state switch { "search" => string.Empty, "noHit" => "xyz", _ => "an" }, takeKeys: false);
            if (state == "searchClosed")
            {
                _frame.Head.CloseSearch();
            }
        }
        else if (state == "title")
        {
            _frame.Rename();
        }
    }
}

/// <summary>Debug renders only: <c>sample</c> (Ana), <c>many</c> (more numbers and addresses, a long name and address), <c>phone</c> and <c>mail</c> (that way alone), <c>named</c> (only a name), <c>stale</c> (the last read failed), <c>offline</c> (it failed with nothing held), <c>gone</c> (the one picked is no longer there), <c>nobody</c> (none picked yet: the card's Set up, [S-20521]).</summary>
internal sealed partial class ContactView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "many", "phone", "mail", "named", "stale", "offline", "gone", "nobody"];

    public Themia.Core.Model.WidgetConfig? DrawnConfig { get; private set; }

    public Task ShowPreviewStateAsync(string state)
    {
        if (state == "sample")
        {
            return ShowSampleAsync();
        }

        var people = ContactsView.SamplePeople();
        _feed.Held = people;
        _sample = true;
        DrawnConfig = null;
        switch (state)
        {
            case "phone":
                _feed.Held = [.. people.Where(IsSampled).Select(p => p with { Email = null })];
                break;
            case "mail":
                _feed.Held = [.. people.Where(IsSampled).Select(p => p with { Phone = null })];
                break;
            case "many":
                _feed.Held = [.. people.Where(IsSampled).Select(p => p with
                {
                    Name = "Alexandra Montgomery-Whitfield",
                    JobTitle = "Head of finance and operations",
                    Email = "alexandra.montgomery-whitfield@lumen.example",
                    OtherPhones = ["+41 79 555 01 14", "+41 44 555 01 00"],
                    OtherEmails = ["ana@mail.example"],
                })];
                break;
            case "named":
                _feed.Held = [.. people.Where(IsSampled).Select(p => new Contact { Id = p.Id, Name = p.Name })];
                break;
            case "stale":
                _feed.Held = null;
                _feed.Stop();
                _feed.Hold(new OfficeLoad<IReadOnlyList<Contact>>(OfficeLoadState.Asked, people, true, [new OfficeProblem("work", FetchStatus.Offline, null)], new Dictionary<string, string> { ["work"] = "Work" }));
                break;
            case "offline":
                _feed.Held = null;
                _feed.Stop();
                _feed.Hold(new OfficeLoad<IReadOnlyList<Contact>>(OfficeLoadState.Asked, null, false, [new OfficeProblem("work", FetchStatus.Offline, null)], new Dictionary<string, string> { ["work"] = "Work" }));
                break;
            case "gone":
                _config = new Themia.Core.Model.ContactConfig { Person = "gone" };
                break;
            default:
                DrawnConfig = new Themia.Core.Model.ContactConfig();
                break;
        }

        Render();
        return Task.CompletedTask;
    }
}
