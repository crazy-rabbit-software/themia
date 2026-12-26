using System.Reflection;
using Themia.App.Services;
using Themia.App.Services.Accounts;
using Themia.App.Services.Office;
using Themia.Core.Accounts;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.DesktopItem.Tests;

/// <summary>[S-24167] [S-24168] What the icon of a person asks for and does, over a made-up host: nothing is sent and no server is asked.</summary>
public sealed class LiveContactTests
{
    private static readonly Contact Ada = new() { Id = "c-1", AccountId = "work", Name = "Ada Byron", Email = "ada@example.com", Phone = "+41 44 555 01 01" };

    private static LiveContact Live(ContactHost fake, IWidgetHost host)
    {
        var live = new LiveContact(host);
        live.Of(DeskThings.Contact(Ada));
        live.Watch(null!, () => fake.Changes++);
        return live;
    }

    [Fact]
    public void S24167_opened_it_writes_to_them_else_calls_and_its_menu_does_each()
    {
        var host = ContactHost.Create(out var fake);
        using var live = Live(fake, host);
        Assert.Equal("Ada Byron", live.Face(Locale.En).Name);
        Assert.False(live.OpensNothing);
        Assert.True(live.Open());
        live.Run(FileCommand.Call);
        live.Run(FileCommand.CopyEmail);
        live.Run(FileCommand.CopyPhone);
        Assert.Equal(["Email ada@example.com", "Call +41 44 555 01 01", "copy ada@example.com", "copy +41 44 555 01 01"], fake.Did);

        fake.Office.People = [Ada with { Email = null }];
        fake.Office.Raise();
        fake.Did.Clear();
        live.Open();
        live.Run(FileCommand.SendEmail);
        Assert.Equal(["Call +41 44 555 01 01"], fake.Did);
    }

    [Fact]
    public void S24167_gone_nothing_is_opened_and_signed_out_it_opens_the_accounts()
    {
        var host = ContactHost.Create(out var fake);
        using var live = Live(fake, host);
        fake.Office.People = [];
        fake.Office.Raise();
        Assert.Equal(DeskThingState.Away, live.Face(Locale.En).State);
        Assert.True(live.OpensNothing);
        Assert.Empty(live.Commands);
        live.Open();
        Assert.Empty(fake.Did);

        fake.Office.SignedIn = false;
        fake.Office.Raise();
        Assert.False(live.OpensNothing);
        live.Open();
        Assert.Equal(["accounts"], fake.Did);
    }

    [Fact]
    public void S24168_the_photo_is_asked_for_only_where_it_is_drawn()
    {
        var host = ContactHost.Create(out var fake);
        using var live = Live(fake, host);
        live.Follow(live.Face(Locale.En), row: true);
        fake.Office.Raise();
        Assert.Equal(0, fake.Office.Photos);

        live.Follow(live.Face(Locale.En), row: false);
        Assert.Equal(1, fake.Office.Photos);
        Assert.Null(live.Cover);
    }

    /// <summary>One account's address book, handed over at once.</summary>
    internal sealed class Book : IOfficeSource
    {
        public event Action? Changed;

        internal IReadOnlyList<Contact> People { get; set; } = [Ada];

        internal bool SignedIn { get; set; } = true;

        internal int Photos { get; private set; }

        internal void Raise() => Changed?.Invoke();

        public IReadOnlyList<AccountInfo> Accounts(FeatureId feature)
            => SignedIn && feature == HostFeatures.Contacts ? [new("work", HostProviders.Google, "work@example.com", "Work", null, null, null)] : [];

        public Task<Synced<IReadOnlyList<Contact>>> ContactsAsync(string accountId, int max, bool force, CancellationToken cancellation)
        {
            Assert.Equal(("work", false), (accountId, force));
            return Task.FromResult(new Synced<IReadOnlyList<Contact>>(People, FetchStatus.Ok, null, DateTimeOffset.Now));
        }

        public Task<Synced<byte[]>> PhotoAsync(Contact person, CancellationToken cancellation)
        {
            Photos++;
            return Task.FromResult(new Synced<byte[]>([], FetchStatus.Ok, null, DateTimeOffset.Now));
        }

        public Task<Synced<IReadOnlyList<CalendarEvent>>> EventsAsync(CalendarTarget target, DateTimeOffset from, DateTimeOffset to, bool force, CancellationToken cancellation)
            => throw new NotSupportedException();

        public Task<Synced<IReadOnlyList<CalendarInfo>>> CalendarsAsync(string accountId, bool force, CancellationToken cancellation) => throw new NotSupportedException();

        public Task<Synced<IReadOnlyList<Birthday>>> BirthdaysAsync(string accountId, bool force, CancellationToken cancellation) => throw new NotSupportedException();
    }
}

/// <summary>The host as far as a person's icon asks it: it writes down what it is asked to do.</summary>
public class ContactHost : DispatchProxy
{
    internal LiveContactTests.Book Office { get; } = new();

    internal List<string> Did { get; private set; } = [];

    internal int Changes { get; set; }

    internal static IWidgetHost Create(out ContactHost fake)
    {
        var host = Create<IWidgetHost, ContactHost>();
        fake = (ContactHost)(object)host;
        return host;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        switch (targetMethod?.Name)
        {
            case "get_IsPreview":
                return false;
            case "get_Office":
                return Office;
            case "get_Launcher":
                return Launcher.Create(Did);
            case nameof(IWidgetHost.ShowAccounts):
                Did.Add("accounts");
                return true;
            case nameof(IWidgetHost.CopyText):
                Did.Add($"copy {args![0]}");
                return true;
            default:
                throw new NotSupportedException($"the icon asked the host for {targetMethod?.Name}");
        }
    }

    /// <summary>Writes down who it is asked to reach.</summary>
    public class Launcher : DispatchProxy
    {
        private List<string> _did = [];

        internal static IShellLauncher Create(List<string> did)
        {
            var launcher = Create<IShellLauncher, Launcher>();
            ((Launcher)(object)launcher)._did = did;
            return launcher;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name != nameof(IShellLauncher.OpenContactLink))
            {
                throw new NotSupportedException($"the icon asked the launcher for {targetMethod?.Name}");
            }

            _did.Add($"{args![0]} {args[1]}");
            return LaunchOutcome.Opened;
        }
    }
}
