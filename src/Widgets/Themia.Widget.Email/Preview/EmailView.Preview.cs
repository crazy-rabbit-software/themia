using Themia.App.Shell.Gallery;
using Themia.Core.Accounts;
using Themia.Core.Mail;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-2711], [S-2056]): <c>--render widget Email --state sample</c> draws the
/// sample (<see cref="ShowSampleAsync"/>). <c>accounts</c> reads two accounts, so the compose button asks
/// which; <c>empty</c> is an empty folder, which still offers compose. <c>focused</c> is the messages
/// with the second row under the keyboard, so its quick actions show ([S-1284]). <c>stale</c> is the
/// messages with the last refresh of the account failed (no network), the list held from 20 minutes
/// ago (the list with the corner glyph, WR-54); <c>offline</c> the same failure with nothing held (the problem message with
/// Retry, [S-18672]). [S-18840] The head's <c>search</c> open, <c>searching</c> with words typed, <c>searchClosed</c> typed in
/// and closed again, <c>noMatch</c> with words nothing has, <c>title</c> its title being renamed, each over the sample. The other states a
/// list of mail reaches: <c>noAccount</c> (none signed in: the card's Set up), <c>signedOut</c> (its account asks for a sign-in again),
/// <c>loading</c> (no answer yet) and <c>texts</c>: a very long subject and sender, no subject, a sender without a name, no first words, no date,
/// and ages from now to last year. Every state but <c>sample</c> stands on one fixed day.
/// </summary>
internal sealed partial class EmailView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "accounts", "empty", "focused", "stale", "offline", "search", "searching", "searchClosed", "noMatch", "title", "noAccount", "signedOut", "loading", "texts"];

    /// <summary>The moment of every state but the sample: Thursday 12 November 2026, 10:42.</summary>
    private static DateTimeOffset Moment => SampleDay.On(new DateOnly(2026, 11, 12), TimeZoneInfo.Local);

    public async Task ShowPreviewStateAsync(string state)
    {
        if (state is "search" or "searching" or "searchClosed" or "noMatch" or "title")
        {
            // Held open without the keys: a render's cards each show their box.
            HoldSample(Moment, twoAccounts: false, empty: false, failed: false);
            if (state == "title")
            {
                _frame.Rename();
                return;
            }

            _frame.Head.OpenSearch(state switch { "search" => string.Empty, "noMatch" => "zeppelin", _ => "re" }, takeKeys: false);
            if (state == "searchClosed")
            {
                _frame.Head.CloseSearch();
            }

            return;
        }

        await ShowStateAsync(state).ConfigureAwait(true);
    }

    private Task ShowStateAsync(string state)
    {
        if (!PreviewStates.Contains(state, StringComparer.Ordinal))
        {
            return Task.CompletedTask;
        }

        if (state == "sample")
        {
            return ShowSampleAsync();
        }

        switch (state)
        {
            case "noAccount":
                Hold(Moment, [], [], Fetched);
                return Task.CompletedTask;
            case "signedOut":
                Hold(Moment, [SampleWork with { Problem = "sign in again" }], [], Fetched);
                return Task.CompletedTask;
            case "loading":
                Hold(Moment, [SampleWork], [], static account => new MailAccountOutcome(account.Id, MailAccountState.Pending, FetchStatus.Loading, null));
                return Task.CompletedTask;
            case "texts":
                Hold(Moment, [SampleWork], Texts(), Fetched);
                return Task.CompletedTask;
        }

        HoldSample(
            Moment,
            twoAccounts: state == "accounts",
            empty: state is "empty" or "offline",
            failed: state is "stale" or "offline");

        if (state == "focused")
        {
            _binding.List.Point(1);
        }

        return Task.CompletedTask;
    }

    private static MailAccountOutcome Fetched(MailAccount account) => new(account.Id, MailAccountState.Ok, FetchStatus.Ok, null, At: Moment.AddMinutes(-3));

    /// <summary>Messages whose words are missing or too long, from one just come to last year's.</summary>
    private static MailMessage[] Texts()
    {
        static MailMessage Message(int minutes, string from, string address, string subject, string preview, bool read = true, bool dated = true)
            => new(SampleWork.Id, SampleWork.Provider, MailFolder.Inbox, "t" + minutes, subject, from, address, dated ? Moment.AddMinutes(-minutes) : null, read, preview, string.Empty);

        const int Hour = 60, Day = 24 * Hour;
        return
        [
            Message(0, "Ana Silva", "ana.silva@lumen.example", "Design review of the onboarding flow, the new empty states and everything we left open last Thursday afternoon", "Room 4.12, or join on Teams.", read: false),
            Message(24, string.Empty, "no-reply@accounts.lumen.example", "Your weekly report", "Twelve builds, two of them red.", read: false),
            Message(3 * Hour, "Dana Ruiz", "dana.ruiz@lumen.example", string.Empty, "Sorry, sent too early. The numbers follow."),
            Message(26 * Hour, "Alexandra Montgomery-Whitfield of the Northwind planning office", "alexandra@northwind.example", "Site plan", "The second draft, with your notes in it."),
            Message(3 * Day, "Sam Okafor", "sam.okafor@lumen.example", "Photos", string.Empty),
            Message(40 * Day, "Bea Lindqvist", "bea@northwind.example", "Forecast for October", "The final version."),
            Message(400 * Day, "Liam O'Brien", "liam.obrien@northwind.example", "Contract, signed", "Both copies are in the post."),
            Message(401 * Day, "Priya Natarajan", "priya@lumen.example", "Draft without a date", "Not sent yet.", dated: false),
        ];
    }
}
