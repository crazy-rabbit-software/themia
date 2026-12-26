using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Mail;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24086] [S-24087] The unread emails as a desktop icon.</summary>
public sealed class DeskMailTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);

    private static readonly MailAccount Work = new("work", HostProviders.Google, "Work", "a@example.com", null);
    private static readonly MailAccount Home = new("home", HostProviders.Microsoft, "Home", "a@outlook.com", null);
    private static readonly MailAccount Own = new("own", HostProviders.Imap, "Own", "a@example.org", null);

    private static MailAccountOutcome Has(MailAccount account, long unread) => new(account.Id, MailAccountState.Ok, FetchStatus.Ok, null, new MailFolderStatus(5000, unread), Now);

    private static DeskThingFace Face(IReadOnlyList<MailAccount> read, params MailAccountOutcome[] outcomes) => DeskThings.Mail(Locale.En, DeskThings.Mail(Locale.En), read, outcomes, Now);

    [Fact]
    public void S24086_it_counts_what_the_servers_say_is_unread()
    {
        var face = Face([Work, Home], Has(Work, 60), Has(Home, 4));
        Assert.Equal(["64 unread", "64"], face.Words.Select(w => w.Text));
        Assert.Equal("64", Assert.IsType<LinesTile>(face.Shows).First);
        Assert.False(face.Dim);

        var many = Face([Work], Has(Work, 2480));
        Assert.Equal(("999+", "2,480 unread"), (many.Words[^1].Text, many.Tip[0]));
    }

    [Fact]
    public void S24086_nothing_unread_is_the_envelope_alone()
    {
        var face = Face([Work], Has(Work, 0));
        Assert.Empty(face.Words);
        Assert.IsType<PlainTile>(face.Tile);
        Assert.Equal(["No unread emails"], face.Tip);
    }

    [Fact]
    public void S24086_a_count_without_every_account_is_quieter_and_says_whose_is_missing()
    {
        var part = Face([Work, Home], Has(Work, 3), new MailAccountOutcome("home", MailAccountState.Failed, FetchStatus.Offline, null));
        Assert.Equal((true, "3 unread"), (part.Dim, part.Fact));
        Assert.StartsWith("Home", part.Tip[^1], StringComparison.Ordinal);

        Assert.Equal(DeskThingState.Reading, Face([Work]).State);
        Assert.Equal(DeskThingState.Away, Face([Work with { Problem = "expired" }]).State);
        Assert.Equal(DeskThingState.Here, Face([]).State);
        Assert.Single(Face([]).Tip);
    }

    [Fact]
    public void S24087_it_opens_the_inbox_with_something_unread_and_none_where_there_is_no_page()
    {
        MailFeedSnapshot Last(params MailAccountOutcome[] outcomes) => new([], outcomes, false);
        Assert.Equal("https://mail.google.com/mail/?authuser=a%40example.com", DeskThings.Inbox([Own, Work, Home], Last(Has(Own, 9))));
        Assert.Equal("https://outlook.live.com/mail/", DeskThings.Inbox([Work, Home], Last(Has(Work, 0), Has(Home, 1))));
        Assert.Null(DeskThings.Inbox([Own], Last(Has(Own, 9))));
        Assert.All(new[] { Work, Home }, a => Assert.True(MailLinks.IsLaunchable(MailLinks.Inbox(a, []))));
    }
}
