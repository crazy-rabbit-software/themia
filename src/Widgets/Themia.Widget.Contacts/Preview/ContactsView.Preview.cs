using Themia.App.Shell.Gallery;
using Themia.Core.Office;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-2053]): <c>sample</c> is the contacts' sample (<see cref="ShowSampleAsync"/>); <c>search</c>
/// with the keys in the box, <c>searching</c> with a name typed; <c>nobox</c> the sample with the box off, <c>opened</c> the same
/// after the card menu's Search; [S-15776] [S-18672] the states by the one rule: <c>none</c> (an account with no people: the
/// quiet message), <c>noAccount</c> (no account offers contacts: the card's Set up), <c>offline</c> (the one account could not be
/// reached and nothing is held: the problem message with Retry) and <c>stale</c> (the people held from before, the refresh
/// failed: the list with the corner glyph, WR-54). Each arrangement is the style's (<c>--style</c>).
/// </summary>
internal sealed partial class ContactsView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "search", "searching", "nobox", "opened", "none", "noAccount", "offline", "stale"];

    /// <summary>[S-11603] [S-14500] A state without the box is sized without it.</summary>
    public Themia.Core.Model.WidgetConfig? DrawnConfig { get; private set; }

    public async Task ShowPreviewStateAsync(string state)
    {
        // The states without the box hide it; every other state draws what the card's config says (a render's --config too).
        if (state is "nobox" or "opened")
        {
            _config.HiddenDetails = [Themia.Core.Model.ContactsDetail.Search];
        }
        DrawnConfig = _config.StandsSearch ? null : _config;
        if (state is "none" or "noAccount" or "offline" or "stale")
        {
            // A load held as if it had come back; the feed stopped so no real load replaces it.
            _feed.Stop();
            _feed.Held = null;
            _feed.Hold(state switch
            {
                "none" => new OfficeLoad<IReadOnlyList<Contact>>(OfficeLoadState.Asked, [], true, [], new Dictionary<string, string>()),
                "noAccount" => OfficeLoad<IReadOnlyList<Contact>>.Of(OfficeLoadState.NoAccounts),
                "stale" => new OfficeLoad<IReadOnlyList<Contact>>(OfficeLoadState.Asked, SamplePeople(), true, [new OfficeProblem("work", FetchStatus.Offline, null)], new Dictionary<string, string> { ["work"] = "Work" }),
                _ => new OfficeLoad<IReadOnlyList<Contact>>(OfficeLoadState.Asked, null, false, [new OfficeProblem("work", FetchStatus.Offline, null)], new Dictionary<string, string> { ["work"] = "Work" }),
            });
            Render();
            return;
        }

        await ShowSampleAsync().ConfigureAwait(true);
        if (state == "opened")
        {
            // [S-17942] Opened and held, not focused: the renders draw several cards in one window, where only the last
            // keeps the focus and the others' empty box folded away on its blur ([S-1275]), so the field had seemed to come
            // and go with the card's size (WR-18).
            _searchOpen = true;
            Render();
            return;
        }

        if (state is "search" or "searching")
        {
            OpenSearch();
            if (state == "searching")
            {
                _search.Text = "an";
            }
        }
    }
}

/// <summary>Debug renders only: <c>sample</c> (the first of the cast), <c>nobody</c> (none picked yet).</summary>
internal sealed partial class ContactView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "nobody"];

    public Task ShowPreviewStateAsync(string state)
    {
        if (state == "sample")
        {
            return ShowSampleAsync();
        }

        _feed.Held = ContactsView.SamplePeople();
        _sample = false;
        Render();
        return Task.CompletedTask;
    }
}
