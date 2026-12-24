using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Widget.Tasks;

/// <summary>
/// [S-615] Tasks' one stale rule ([S-7042]): an account list held from its last good refresh is a kit
/// outcome — named by its account, its last refresh's status in the kit's vocabulary, stamped with
/// when the tasks on screen are from — so the header's problem glyph says a failed refresh as every
/// kit widget does and the Refresh line carries the age. A list on this PC has no refresh and no age.
/// </summary>
public static class TaskFreshness
{
    /// <param name="account">The account's name, or null for a list on this PC.</param>
    /// <param name="loaded">Something is held for the list.</param>
    /// <param name="failure">Why the last refresh failed, or null.</param>
    /// <param name="fetchedAt">When what is held was fetched.</param>
    public static IReadOnlyList<KitOutcome> Outcomes(string? account, bool loaded, AccountException? failure, DateTimeOffset? fetchedAt)
    {
        if (account is null)
        {
            return [];
        }

        if (!loaded)
        {
            return [new KitOutcome(account, FetchStatus.Loading)];
        }

        return [new KitOutcome(account, failure?.ToFetchStatus() ?? FetchStatus.Ok, HeldAt: fetchedAt)];
    }

    /// <summary>
    /// [S-617] A list, or the lists of an account, that could not be read, with nothing held: <paramref name="sentence"/> and the way to try again.
    /// Without a network it has the network's picture and short words ([S-22529], [S-22523]). A sentence every widget shares ("No network") names
    /// nothing, so a card without a title bar says its name before it ([S-22530]); Tasks' own ("Could not read the tasks") need none.
    /// </summary>
    public static KitScreen Unread(Locale locale, AccountException? failure, string sentence, KitFix fix)
    {
        var offline = failure?.Error == AccountError.Offline;
        return new KitScreen(KitScreenKind.Problem, sentence, false, [])
        {
            Fix = fix,
            Offline = offline,
            Nameless = failure?.Error is not (null or AccountError.SignInRequired or AccountError.Forbidden or AccountError.NotFound or AccountError.UnknownAccount),
            Shorter = offline ? FetchState.Shorter(locale, FetchStatus.Offline) : [],
        };
    }

    /// <summary>[S-617] Asking again, in the one word every widget has for it, and its glyph where the word has no room (root [S-22526]).</summary>
    public static KitFix Retry(Locale locale, Action run) => new(Strings.Get(locale, Str.Common_Retry), run) { Glyph = Glyphs.Refresh };

    /// <summary>[S-22088] Starting a list on this PC, its glyph where the words have no room (root [S-22526]).</summary>
    public static KitFix Start(Locale locale, Action run) => new(TasksStr.WidgetsC_Tasks_StartList.Text(locale), run) { Glyph = Glyphs.Add };

    /// <summary>[S-22088] There is no list to show: in a small card "No list", never "Nothing", which reads as a list without tasks.</summary>
    public static KitScreen NoList(Locale locale, string sentence, KitFix? fix = null)
        => new(KitScreenKind.Empty, sentence, false, []) { Fix = fix, Shorter = [TasksStr.Tasks_NoList.Text(locale)] };

    /// <summary>
    /// [S-18858] One account's part of the list over every account, as the kit's outcome: signing in again, its lists that
    /// could not be read, no list at all, its feed not held yet (loading), a feed that failed with nothing held, else the
    /// feed's own outcome (<see cref="Outcomes"/>).
    /// </summary>
    public static KitOutcome Outcome(TaskAccountRead read)
    {
        ArgumentNullException.ThrowIfNull(read);
        return read switch
        {
            { NeedsSignIn: true } => new KitOutcome(read.Label, FetchStatus.SignInRequired),
            { ListsFailure: { } failed } => new KitOutcome(read.Label, failed.ToFetchStatus()),
            { NoLists: true } => new KitOutcome(read.Label, FetchStatus.Empty),
            { Held: false } => new KitOutcome(read.Label, FetchStatus.Loading),
            { Loaded: false, Failure: { } failed } => new KitOutcome(read.Label, failed.ToFetchStatus()),
            _ => Outcomes(read.Label, read.Loaded, read.Failure, read.FetchedAt)[0],
        };
    }

    /// <summary>
    /// [S-18858] What the widget over every account shows while no account's rows are held: the kit's one decision
    /// (<see cref="KitScreens.Decide"/>) over each account's outcome. No account is the card's Set up; every account to sign
    /// in again says so with the Accounts link; one still loading is loading; every account failed is the problem screen,
    /// one line per account; else the list's empty sentence.
    /// </summary>
    public static KitScreen Screen(Locale locale, IReadOnlyList<TaskAccountRead> reads, string emptySentence)
    {
        ArgumentNullException.ThrowIfNull(reads);
        var accounts = reads.Select(r => new KitAccount(r.Label, r.Label, r.NeedsSignIn ? KitAccountState.SignInRequired : KitAccountState.Ok)).ToList();
        return KitScreens.Decide(locale, accounts, [], [.. reads.Select(Outcome)], 0, emptySentence);
    }
}

/// <summary>[S-18858] How one account of the list over every account stands, for its outcome.</summary>
/// <param name="Label">The account's name, in the lines that say it failed.</param>
/// <param name="NeedsSignIn">The account needs signing in again: nothing of it is asked.</param>
/// <param name="ListsFailure">Its lists could not be read, so its default list is not known.</param>
/// <param name="NoLists">It has no list at all.</param>
/// <param name="Held">A feed of it is held.</param>
/// <param name="Loaded">That feed holds something.</param>
/// <param name="Failure">Why that feed's last refresh failed.</param>
/// <param name="FetchedAt">When what it holds is from.</param>
public sealed record TaskAccountRead(
    string Label,
    bool NeedsSignIn = false,
    AccountException? ListsFailure = null,
    bool NoLists = false,
    bool Held = false,
    bool Loaded = false,
    AccountException? Failure = null,
    DateTimeOffset? FetchedAt = null);
