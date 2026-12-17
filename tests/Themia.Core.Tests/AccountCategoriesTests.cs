using Themia.App.Services.Accounts;
using Themia.Core.Accounts;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-3563] [S-3565] An account's categories (WR-106): which it has a switch for, and what it feeds with some off.</summary>
public sealed class AccountCategoriesTests
{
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
}
