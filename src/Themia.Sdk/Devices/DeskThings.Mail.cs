using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Mail;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Devices;

/// <summary>[S-24086] [S-24087] The unread emails as a desktop icon: the count each server gives of its inbox, never of the messages loaded.</summary>
public static partial class DeskThings
{
    /// <summary>The one id of the mail's icon.</summary>
    public const string MailId = "mail";

    /// <summary>The highest count a tile writes; over it "999+".</summary>
    private const long MostUnread = 999;

    /// <summary>[S-24086] The mail's icon, of every account's inbox or of the one <paramref name="account"/> names.</summary>
    public static DeskThing Mail(Locale locale, string? account = null)
        => new() { Kind = DeskThingKind.Mail, Id = MailId, Name = Strings.Get(locale, Str.Desktop_Thing_Mail), Which = AccountOf(account) };

    /// <summary>The mail's icon of what a widget of <paramref name="accounts"/> shows: an icon is of one account, or of all.</summary>
    public static DeskThing Mail(Locale locale, IReadOnlyList<string> accounts)
    {
        ArgumentNullException.ThrowIfNull(accounts);
        return Mail(locale, accounts is [var only] ? only : null);
    }

    /// <summary>
    /// [S-24086] The mail's face over the accounts it reads (<paramref name="read"/>) and how each one's inbox last went. A count some account is missing
    /// from is the others', quieter, and the tip says which and why: never a sum passed off as whole.
    /// </summary>
    public static DeskThingFace Mail(Locale locale, DeskThing thing, IReadOnlyList<MailAccount> read, IReadOnlyList<MailAccountOutcome> outcomes, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(thing);
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(outcomes);
        var picture = new DeskThingPicture(Glyphs.Mail);
        if (read.Count == 0)
        {
            return new(DeskThingState.Here, thing.Name, picture, [], [Strings.Get(locale, Str.Desktop_Thing_NoMail)]);
        }

        List<KitOutcome> went = [];
        var (unread, counted) = (0L, 0);
        foreach (var account in read)
        {
            var outcome = outcomes.LastOrDefault(o => o.AccountId == account.Id);
            var status = account.Problem is not null ? FetchStatus.SignInRequired
                : outcome is null || outcome.State == MailAccountState.Pending ? FetchStatus.Loading
                : outcome.State == MailAccountState.Ok ? FetchStatus.Ok : outcome.Status;
            if (outcome?.Folder is { } inbox)
            {
                unread += Math.Max(0, inbox.Unread);
                counted++;
            }

            went.Add(new KitOutcome(read.Count > 1 ? account.Label : null, status, null, outcome?.Folder is null ? null : outcome.At));
        }

        var problems = KitFreshness.Lines(locale, went, now);
        if (counted == 0)
        {
            var failed = went.Find(o => FetchState.IsFailure(o.Status));
            return failed is null ? new(DeskThingState.Reading, thing.Name, picture, [], [])
                : new(DeskThingState.Away, thing.Name, picture, Wordings(null, [.. FetchState.Shorter(locale, failed.Status), Strings.Get(locale, Str.Desktop_Thing_NoData)]), problems);
        }

        var figure = unread > MostUnread ? $"{LocaleFormat.Number(locale, MostUnread, 0)}+" : LocaleFormat.Number(locale, unread, 0);
        return new(DeskThingState.Here, thing.Name, picture,
            unread == 0 ? [] : [new(Strings.Format(locale, Str.Desktop_Thing_Unread, ("count", figure))), new(figure)],
            [unread == 0 ? Strings.Get(locale, Str.Desktop_Thing_NoUnread) : Strings.Format(locale, Str.Desktop_Thing_Unread, ("count", LocaleFormat.Number(locale, unread, 0))), .. problems],
            Shows: unread == 0 ? null : new LinesTile(Glyphs.Mail, figure, Strings.Get(locale, Str.Desktop_Thing_New)),
            Dim: problems.Count > 0);
    }

    /// <summary>[S-24087] The inbox opening the icon opens: of the first account with something unread that has a page, else of the first that has one; null: none has.</summary>
    public static string? Inbox(IReadOnlyList<MailAccount> read, MailFeedSnapshot last)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(last);
        return read.OrderByDescending(a => last.Outcomes.Any(o => o.AccountId == a.Id && o.Folder is { Unread: > 0 })).Select(a => MailLinks.Inbox(a, last.Messages)).FirstOrDefault(page => page is not null);
    }

    /// <summary>[S-24086] What Add icon shows of the mail: a made-up inbox.</summary>
    public static DeskThingFace SampleMail(Locale locale, DeskThing thing, long unread = 4)
    {
        var now = Samples.SampleDay.Now;
        return Mail(locale, thing, [new MailAccount("sample", Core.Accounts.HostProviders.Google, "Work", "work@example.com", null)],
            [new MailAccountOutcome("sample", MailAccountState.Ok, FetchStatus.Ok, null, new MailFolderStatus(120, unread), now)], now);
    }
}
