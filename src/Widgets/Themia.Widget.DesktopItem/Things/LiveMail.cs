using Themia.App.Services;
using Themia.App.Services.Mail;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Mail;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-24086] [S-24087] The unread emails, off the feed a Mail widget of the same inboxes has (one feed, one set of requests); it changes no email.
/// Opened, it opens the inbox on the web: the first account's with something unread. Without an account it opens the Accounts page.
/// </summary>
internal sealed class LiveMail(IWidgetHost host) : LiveThing(host)
{
    private IMailSource? _source;
    private IMailFeed? _feed;

    protected override void Begin(Ticker ticker)
    {
        if (Host.IsPreview || Host.Mail is not { } source)
        {
            return;
        }

        _source = source;
        source.AccountsChanged += Changed;
        _feed = source.Open(new MailQuery(DeskThings.Accounts(Thing), MailFolder.Inbox, MailLimits.PerFolder));
        _feed.Updated += Changed;
    }

    private IReadOnlyList<MailAccount> Read => _source is { } source ? MailScreens.Targets(source.Accounts, DeskThings.Accounts(Thing)) : [];

    private MailFeedSnapshot Last => _feed?.Snapshot ?? MailFeedSnapshot.Empty;

    public override DeskThingFace Face(Locale locale)
        => Host.IsPreview ? DeskThings.SampleMail(locale, Thing) : DeskThings.Mail(locale, Thing, Read, Last.Outcomes, DateTimeOffset.Now);

    public override IReadOnlyList<FileCommand> Commands => _feed is null ? [] : [FileCommand.Refresh];

    public override void Run(FileCommand command)
    {
        if (command == FileCommand.Refresh)
        {
            _feed?.Refresh();
            return;
        }

        base.Run(command);
    }

    private string? Page => DeskThings.Inbox(Read, Last);

    public override bool OpensNothing => !Host.IsPreview && Read.Count > 0 && Page is null;

    public override bool Open()
    {
        if (Host.IsPreview)
        {
            return true;
        }

        if (Read.Count == 0)
        {
            Host.ShowAccounts();
        }
        else if (Page is { } page && Host.Launcher.OpenMailLink(page) is not LaunchOutcome.Opened and var outcome)
        {
            Log.Warn("desktop-icon", $"the inbox did not open ({outcome})");
        }

        return true;
    }

    public override void Dispose()
    {
        if (_source is { } source)
        {
            source.AccountsChanged -= Changed;
        }

        if (_feed is { } feed)
        {
            feed.Updated -= Changed;
            feed.Dispose();
        }

        (_source, _feed) = (null, null);
        base.Dispose();
    }
}
