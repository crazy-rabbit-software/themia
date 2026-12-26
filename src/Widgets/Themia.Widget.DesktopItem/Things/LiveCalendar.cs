using System.Text.Json.Serialization;
using Themia.App.Services;
using Themia.App.Services.Accounts;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-24079] [S-24081] Today and the event that matters now, read as the Event widget reads it (<see cref="MeetingFeed"/>), on its poll and drawn
/// again every minute. Opened, it opens the event in its calendar; without one, the calendar's page; without an account, the Accounts page.
/// </summary>
internal sealed class LiveCalendar(IWidgetHost host) : LiveThing(host)
{
    private static readonly TimeSpan Poll = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

    private MeetingFeed? _feed;

    protected override void Begin(Ticker ticker)
    {
        if (Host.IsPreview)
        {
            return;
        }

        _feed = new MeetingFeed(() => new Reads { AccountIds = [.. DeskThings.Accounts(Thing)], ShowBirthdays = false });
        _feed.Changed += Changed;
        _feed.Start();
        _feed.Use(Host.Office is { } source ? new OfficeCalendarData(source) : null);
        Hold(ticker.Subscribe(Poll, () => _ = _feed?.RefreshAsync(force: false)));
        Hold(ticker.Subscribe(Minute, Changed));
    }

    private CalendarEvent? Next(DateTimeOffset now) => _feed?.Shown(now);

    public override DeskThingFace Face(Locale locale)
    {
        if (Host.IsPreview)
        {
            return DeskThings.SampleCalendar(locale, Thing);
        }

        var now = DateTimeOffset.Now;
        if (_feed is not { } feed)
        {
            return DeskThings.Calendar(locale, Thing, null, [], old: false, now, TimeZoneInfo.Local);
        }

        var screen = feed.Screen(locale);
        var held = screen.Kind is KitScreenKind.Items or KitScreenKind.Empty;
        var old = KitFreshness.Lines(locale, feed.Outcomes, now);
        IReadOnlyList<string> problems = held ? old
            : screen.Kind == KitScreenKind.NoAccounts ? [DesktopItemStr.CalendarIcon_NoAccount.Text(locale)]
            : screen.Kind == KitScreenKind.Loading || screen.Sentence.Length == 0 ? []
            : [screen.Sentence];
        return DeskThings.Calendar(locale, Thing, held ? Next(now) : null, problems, old.Count > 0, now, TimeZoneInfo.Local);
    }

    public override IReadOnlyList<FileCommand> Commands
        => _feed is null ? [] : Next(DateTimeOffset.Now)?.JoinUrl is null ? [FileCommand.Refresh] : [FileCommand.Join, FileCommand.Refresh];

    public override void Run(FileCommand command)
    {
        switch (command)
        {
            case FileCommand.Join:
                if (Next(DateTimeOffset.Now)?.JoinUrl is { } link)
                {
                    Said(Host.Launcher.OpenMeetingLink(link));
                }

                break;
            case FileCommand.Refresh:
                _ = _feed?.RefreshAsync(force: true);
                break;
            default:
                base.Run(command);
                break;
        }
    }

    /// <summary>The accounts it reads that are signed in.</summary>
    private List<AccountInfo> Read
    {
        get
        {
            var accounts = Host.Office?.Accounts(HostFeatures.Calendar) ?? [];
            return Thing.Which is { } one ? [.. accounts.Where(a => a.Id == one)] : [.. accounts];
        }
    }

    /// <summary>The event in its calendar, else a calendar's page; null where neither has one (an iCloud calendar).</summary>
    private string? Link(List<AccountInfo> read)
    {
        var link = Next(DateTimeOffset.Now) is { } next && read.Find(a => a.Id == next.AccountId) is { } of
            ? CalendarLinks.Open(next, of.Provider, of.Provider == HostProviders.Microsoft && Host.Launcher.OutlookInstalled) : null;
        return link ?? read.Select(CalendarLinks.Page).FirstOrDefault(page => page is not null);
    }

    public override bool OpensNothing => !Host.IsPreview && Read is { Count: > 0 } read && Link(read) is null;

    public override bool Open()
    {
        if (Host.IsPreview)
        {
            return true;
        }

        var read = Read;
        if (read.Count == 0)
        {
            Host.ShowAccounts();
        }
        else if (Link(read) is { } link)
        {
            Said(Host.Launcher.OpenCalendarLink(link));
        }

        return true;
    }

    private static void Said(LaunchOutcome outcome)
    {
        if (outcome != LaunchOutcome.Opened)
        {
            Log.Warn("desktop-icon", $"the calendar's icon did not open what it should ({outcome})");
        }
    }

    public override void Dispose()
    {
        if (_feed is { } feed)
        {
            feed.Changed -= Changed;
            feed.Stop();
            _feed = null;
        }

        base.Dispose();
    }

    /// <summary>What the feed asks its calendars by: the icon's accounts, each one's default calendar. Never stored.</summary>
    private sealed class Reads : CalendarConfig
    {
        [JsonIgnore]
        public override CalendarStyle Layout => CalendarStyle.Agenda;

        public override WidgetConfig Clone() => CopySharedTo(new Reads());
    }
}
