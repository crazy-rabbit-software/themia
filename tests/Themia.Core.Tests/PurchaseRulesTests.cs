using Themia.Core.Licensing;
using Themia.Core.Settings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24775]..[S-24777] What the end of a purchase means and what is said of it.</summary>
public sealed class PurchaseRulesTests
{
    private static int H(uint code) => unchecked((int)code);

    [Theory]
    [InlineData(StoreApp.Missing, PurchaseOutcome.StoreMissing)]
    [InlineData(StoreApp.Blocked, PurchaseOutcome.StoreBlocked)]
    public void S24775_without_the_store_app_nothing_is_tried_and_it_is_said(StoreApp app, PurchaseOutcome said)
        => Assert.Equal(said, PurchaseRules.Refuses(app));

    [Theory]
    [InlineData(StoreApp.Installed)]
    [InlineData(StoreApp.Unknown)]
    public void S24775_with_it_or_not_known_the_store_is_asked(StoreApp app) => Assert.Null(PurchaseRules.Refuses(app));

    [Theory]
    [InlineData(StoreSaid.Succeeded, 0u, PurchaseOutcome.Purchased)]
    [InlineData(StoreSaid.AlreadyPurchased, 0u, PurchaseOutcome.AlreadyOwned)]
    [InlineData(StoreSaid.NotPurchased, 0u, PurchaseOutcome.NotFinished)]
    [InlineData(StoreSaid.NotPurchased, 0x80072EE7u, PurchaseOutcome.NetworkError)]
    [InlineData(StoreSaid.NotPurchased, 0x80070525u, PurchaseOutcome.NotSignedIn)]
    [InlineData(StoreSaid.NetworkError, 0u, PurchaseOutcome.NetworkError)]
    [InlineData(StoreSaid.ServerError, 0x80190191u, PurchaseOutcome.NotSignedIn)]
    [InlineData(StoreSaid.ServerError, 0x801901F7u, PurchaseOutcome.ServerError)]
    [InlineData(StoreSaid.Nothing, 0x800704CFu, PurchaseOutcome.NetworkError)]
    [InlineData(StoreSaid.Nothing, 0x80070578u, PurchaseOutcome.NotOpened)]
    [InlineData(StoreSaid.Nothing, 0x80040154u, PurchaseOutcome.NotOpened)]
    public void S24776_an_end_is_judged_by_what_the_store_and_windows_said(StoreSaid said, uint code, PurchaseOutcome outcome)
        => Assert.Equal(outcome, PurchaseRules.Judge(said, H(code)).Outcome);

    [Fact]
    public void S24776_the_error_is_shown_but_for_the_users_own_cancel()
    {
        var result = PurchaseRules.Judge(StoreSaid.ServerError, H(0x801901F7));
        Assert.Equal("0x801901F7", result.CodeText);
        Assert.EndsWith("(Error 0x801901F7)", LicenseText.Purchase(result), StringComparison.Ordinal);

        Assert.Null(PurchaseRules.Judge(StoreSaid.NotPurchased, H(0x800704C7)).CodeText);
    }

    [Fact]
    public void S24776_not_purchased_is_never_said_as_cancelled_and_names_the_account()
    {
        var said = LicenseText.Purchase(PurchaseOutcome.NotFinished);
        Assert.DoesNotContain("cancel", said, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("account", said, StringComparison.Ordinal);
    }

    [Fact]
    public void S24776_every_end_has_words_of_its_own()
    {
        var said = Enum.GetValues<PurchaseOutcome>().Select(LicenseText.Purchase).ToList();
        Assert.Equal(said.Count, said.Distinct().Count());
        Assert.DoesNotContain(said, string.IsNullOrWhiteSpace);
    }

    [Fact]
    public void S24776_what_failed_offers_help_and_the_store_only_where_it_is()
    {
        foreach (var outcome in Enum.GetValues<PurchaseOutcome>())
        {
            var said = MenuOutcome.Of(new PurchaseResult(outcome));
            var bought = outcome is PurchaseOutcome.Purchased or PurchaseOutcome.AlreadyOwned;
            Assert.Equal(!bought, said.Failed);
            Assert.Equal(!bought, said.Helps.Contains(PurchaseHelp.Support));
        }

        Assert.Contains(PurchaseHelp.OpenStore, MenuOutcome.Of(new(PurchaseOutcome.NotFinished)).Helps);
        Assert.DoesNotContain(PurchaseHelp.OpenStore, MenuOutcome.Of(new(PurchaseOutcome.StoreMissing)).Helps);
        Assert.DoesNotContain(PurchaseHelp.OpenStore, MenuOutcome.Of(new(PurchaseOutcome.StoreBlocked)).Helps);
    }

    [Fact]
    public void S24777_restore_says_whether_the_store_answered()
    {
        var free = new LicenseStatus(LicenseTier.Free, LicenseBasis.StoreFree);
        var pro = new LicenseStatus(LicenseTier.Pro, LicenseBasis.StorePro);
        var grace = new LicenseStatus(LicenseTier.Pro, LicenseBasis.OfflineGrace);

        Assert.Equal(LicenseText.Title(pro), MenuOutcome.Restored(pro, StoreAnswer.Owned, StoreApp.Installed).Text);
        Assert.Empty(MenuOutcome.Restored(pro, StoreAnswer.Owned, StoreApp.Installed).Helps);

        var none = MenuOutcome.Restored(free, StoreAnswer.NotOwned, StoreApp.Installed);
        Assert.False(none.Failed);
        Assert.Contains("account", none.Text, StringComparison.Ordinal);

        foreach (var status in new[] { free, grace })
        {
            var unanswered = MenuOutcome.Restored(status, StoreAnswer.Unavailable, StoreApp.Installed);
            Assert.True(unanswered.Failed);
            Assert.Equal(LicenseText.Purchase(PurchaseOutcome.NetworkError), unanswered.Text);
        }

        foreach (var answer in new[] { StoreAnswer.Unavailable, StoreAnswer.NotOwned })
        {
            var missing = MenuOutcome.Restored(free, answer, StoreApp.Missing);
            Assert.Equal(LicenseText.Purchase(PurchaseOutcome.StoreMissing), missing.Text);
            Assert.True(missing.Failed);
            Assert.DoesNotContain(PurchaseHelp.OpenStore, missing.Helps);
        }
    }
}
