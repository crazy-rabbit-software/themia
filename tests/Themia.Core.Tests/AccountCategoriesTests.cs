using Themia.App.Services.Accounts;
using Themia.Core.Accounts;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-3563]..[S-3565] An account's categories (WR-106): which it has a switch for, how <c>accounts.json</c> keeps them,
/// and what it feeds with some off.
/// </summary>
public sealed class AccountCategoriesTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "themia-tests", Guid.NewGuid().ToString("n"));

    public AccountCategoriesTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_dir, recursive: true);
        }
        catch (IOException)
        {
            // ignore: temp cleanup is best effort and must not fail a test run
        }
    }

    private static StoredAccount Microsoft(List<string?>? off) => new() { Id = "ms-1", Provider = "microsoft", Address = "alex@contoso.com", SyncOff = off };

    [Fact]
    public void S3564_an_absent_value_is_every_category_on()
    {
        var repairs = new List<string>();
        var account = AccountRules.Validate(Microsoft(null), Now, repairs);

        Assert.Equal(FeatureSet.None, account!.Off);
        Assert.Empty(repairs);
        Assert.Null(StoredAccount.From(account).SyncOff);
    }

    [Fact]
    public void S3564_categories_switched_off_are_read_forgiving_case_and_space()
    {
        var repairs = new List<string>();
        var account = AccountRules.Validate(Microsoft([" Mail", "tasks"]), Now, repairs);

        Assert.Equal(FeatureSet.Of(HostFeatures.Mail, HostFeatures.Tasks), account!.Off);
        Assert.Empty(repairs);
    }

    [Theory]
    [InlineData("files")]
    [InlineData("")]
    [InlineData(null)]
    public void S3564_a_value_that_is_no_category_of_the_provider_is_dropped_loudly_and_the_account_kept(string? bad)
    {
        var repairs = new List<string>();
        var account = AccountRules.Validate(Microsoft(["calendar", bad]), Now, repairs);

        Assert.Equal(FeatureSet.Of(HostFeatures.Calendar), account!.Off);
        Assert.Contains(repairs, r => r.Contains("ms-1", StringComparison.Ordinal) && r.Contains("no category", StringComparison.Ordinal));
    }

    [Fact]
    public void S3564_a_category_its_provider_does_not_offer_and_a_repeat_are_dropped_loudly()
    {
        var repairs = new List<string>();
        var imap = AccountRules.Validate(new StoredAccount
        {
            Id = "imap:al@mail.example",
            Provider = "imap",
            Address = "al@example.com",
            Host = "mail.example",
            Username = "al",
            Port = 993,
            SyncOff = ["tasks", "mail", "MAIL"],
        }, Now, repairs);

        Assert.Equal(FeatureSet.Of(HostFeatures.Mail), imap!.Off);
        Assert.Equal(2, repairs.Count);
    }

    [Fact]
    public async Task S3564_the_switches_round_trip_through_accounts_json()
    {
        var store = new AccountStore(Path.Combine(_dir, "accounts.json"));
        var account = new Account
        {
            Id = "ms-1",
            Provider = HostProviders.Microsoft,
            Address = "alex@contoso.com",
            AddedAt = Now,
            Off = FeatureSet.Of(HostFeatures.Contacts, HostFeatures.Tasks),
        };

        await store.SaveAsync([account]);
        Assert.Contains("\"syncOff\"", await File.ReadAllTextAsync(store.Path), StringComparison.Ordinal);

        var load = store.Load(Now);
        Assert.Equal(account, Assert.Single(load.Accounts));
        Assert.Null(load.Detail);
    }

    [Fact]
    public void S3563_an_account_has_a_switch_for_each_category_its_provider_offers_in_the_pages_order()
    {
        Assert.Equal([HostFeatures.Mail, HostFeatures.Calendar, HostFeatures.Contacts, HostFeatures.Tasks], AccountCategories.Of(HostProviders.Microsoft.Features()));
        Assert.Equal([HostFeatures.Calendar, HostFeatures.Tasks], AccountCategories.Of(HostProviders.CalDav.Features()));
        Assert.Equal([HostFeatures.Mail], AccountCategories.Of(HostProviders.Imap.Features()));

        // A kit service's feature is its provider's id: no category, no switch.
        Assert.Empty(AccountCategories.Of(FeatureSet.Of(new FeatureId("todoist"))));
    }

    [Fact]
    public void S3565_a_category_switched_off_is_not_fed_and_the_rest_are()
    {
        var office = HostProviders.Microsoft.Features();

        Assert.Equal(office, AccountCategories.Synced(office, FeatureSet.None));
        Assert.Equal(FeatureSet.Of(HostFeatures.Calendar, HostFeatures.Contacts, HostFeatures.Tasks), AccountCategories.Synced(office, HostFeatures.Mail));
        Assert.Equal(FeatureSet.None, AccountCategories.Synced(office, office));

        // Off for a category the provider does not offer changes nothing; nor can it switch off a kit service's own feature.
        Assert.Equal(HostProviders.Imap.Features(), AccountCategories.Synced(HostProviders.Imap.Features(), HostFeatures.Tasks));
        var service = FeatureSet.Of(new FeatureId("todoist"));
        Assert.Equal(service, AccountCategories.Synced(service, service));
    }

    [Fact]
    public void S3563_a_switch_flipped_adds_or_takes_its_category_and_nothing_else()
    {
        var off = AccountCategories.Switched(FeatureSet.None, HostFeatures.Tasks, on: false);
        Assert.Equal(FeatureSet.Of(HostFeatures.Tasks), off);
        Assert.Equal(FeatureSet.Of(HostFeatures.Tasks, HostFeatures.Mail), AccountCategories.Switched(off, HostFeatures.Mail, on: false));
        Assert.Equal(FeatureSet.None, AccountCategories.Switched(off, HostFeatures.Tasks, on: true));
        Assert.Equal(off, AccountCategories.Switched(off, HostFeatures.Tasks, on: false));
    }

    [Fact]
    public void S3565_an_account_feeds_what_is_on_and_offers_every_category_its_provider_has()
    {
        var account = new AccountInfo("ms-1", HostProviders.Microsoft, "alex@contoso.com", "Alex", null, null, null);
        Assert.Equal(HostProviders.Microsoft.Features(), account.Features);
        Assert.Equal(FeatureSet.None, account.Off);

        var noMail = account with { Off = HostFeatures.Mail };
        Assert.False(noMail.Features.Has(HostFeatures.Mail));
        Assert.True(noMail.Features.Has(HostFeatures.Tasks));
        Assert.Equal(HostProviders.Microsoft.Features(), noMail.Offered);
    }

    [Fact]
    public void S3567_the_accounts_with_a_category_switched_off_are_those_offering_it_with_it_off()
    {
        var work = new AccountInfo("ms-1", HostProviders.Microsoft, "alex@contoso.com", "Alex", null, null, null);
        var noMail = work with { Id = "ms-2", Off = HostFeatures.Mail };
        var dav = new AccountInfo("dav-1", HostProviders.CalDav, "alex@cloud", "Alex", null, "https://cloud.example", null) { Off = HostFeatures.Mail };

        Assert.Equal(["ms-2"], AccountCategories.SwitchedOff([work, noMail, dav], HostFeatures.Mail).Select(a => a.Id));
        Assert.Empty(AccountCategories.SwitchedOff([work, noMail, dav], HostFeatures.Tasks));
        Assert.Empty(AccountCategories.SwitchedOff([], HostFeatures.Mail));
    }
}
