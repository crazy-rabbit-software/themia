using Themia.Core.Geometry;
using Themia.Core.Licensing;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>Microsoft Store licensing rules ([S-1064..S-1069]).</summary>
public sealed class LicensingTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 4, 12, 0, 0, TimeSpan.Zero);

    private static AppState StateWith(int widgets, int views)
    {
        var state = new AppState();
        for (var v = 0; v < views; v++)
        {
            state.Views.Add(ViewState.Create($"View {v + 1}"));
        }

        for (var w = 0; w < widgets; w++)
        {
            state.Views[w % views].Add(WidgetInstance.Create(new WidgetId("clock"), new FracRect(0, 0, 0.1, 0.1)));
        }

        state.ActiveViewId = state.Views[0].Id;
        return state;
    }

    [Fact]
    public void S1064_unpackaged_is_unrestricted_whatever_the_store_says()
    {
        foreach (var answer in Enum.GetValues<StoreAnswer>())
        {
            var status = LicenseRules.Decide(packaged: false, answer, lastConfirmedPro: null, Now);
            Assert.Equal(LicenseTier.Unrestricted, status.Tier);
            Assert.Equal(LicenseBasis.DeveloperBuild, status.Basis);
            Assert.False(status.IsLimited);
        }
    }

    [Fact]
    public void S1064_store_answers_decide_the_tier()
    {
        Assert.Equal(new LicenseStatus(LicenseTier.Pro, LicenseBasis.StorePro), LicenseRules.Decide(true, StoreAnswer.Owned, null, Now));
        Assert.Equal(new LicenseStatus(LicenseTier.Free, LicenseBasis.StoreFree), LicenseRules.Decide(true, StoreAnswer.NotOwned, null, Now));
    }

    [Fact]
    public void S1064_not_owned_wins_over_a_recent_confirmation()
    {
        // A refund or a revoked licence: the Store's "no" is current, the cache is history.
        var status = LicenseRules.Decide(true, StoreAnswer.NotOwned, Now.AddHours(-1), Now);
        Assert.Equal(LicenseTier.Free, status.Tier);
    }

    [Fact]
    public void S1064_unknown_without_a_confirmation_is_free()
    {
        Assert.Equal(new LicenseStatus(LicenseTier.Free, LicenseBasis.Checking), LicenseRules.Decide(true, StoreAnswer.NotAsked, null, Now));
        Assert.Equal(new LicenseStatus(LicenseTier.Free, LicenseBasis.StoreUnavailable), LicenseRules.Decide(true, StoreAnswer.Unavailable, null, Now));
    }

    [Theory]
    [InlineData(true, null, StoreAnswer.Owned)]
    [InlineData(true, false, StoreAnswer.Owned)]
    [InlineData(false, true, StoreAnswer.Owned)]
    [InlineData(false, false, StoreAnswer.NotOwned)]
    [InlineData(false, null, StoreAnswer.Unavailable)]
    public void S24703_pro_is_owned_when_either_of_the_stores_lists_has_it(bool licensed, bool? collected, StoreAnswer expected)
    {
        // Regression (owner, 2026-12-29: "i bought themia pro and it said themia pro is on in themia but it does not recognize it
        // now"): Windows gave the app no add-on licence for a purchase the user's collection had.
        Assert.Equal(expected, LicenseRules.Weigh(licensed, collected));
    }

    [Fact]
    public void S24703_a_collection_that_cannot_be_read_keeps_the_grace()
    {
        var answer = LicenseRules.Weigh(licensed: false, collected: null);
        Assert.Equal(LicenseBasis.OfflineGrace, LicenseRules.Decide(true, answer, Now.AddDays(-1), Now).Basis);
    }

    [Fact]
    public void S24704_a_purchase_done_here_is_not_taken_back_by_a_list_that_lags()
    {
        foreach (var answer in Enum.GetValues<StoreAnswer>())
        {
            Assert.Equal(StoreAnswer.Owned, LicenseRules.Settle(answer, bought: true));
            Assert.Equal(answer, LicenseRules.Settle(answer, bought: false));
        }
    }

    [Fact]
    public void S24705_the_thank_you_is_for_the_first_time_only()
    {
        Assert.True(LicenseRules.IsFirstPro(StoreAnswer.Owned, null));
        Assert.False(LicenseRules.IsFirstPro(StoreAnswer.Owned, Now.AddDays(-30)));
        Assert.False(LicenseRules.IsFirstPro(StoreAnswer.NotOwned, null));
        Assert.False(LicenseRules.IsFirstPro(StoreAnswer.Unavailable, null));
    }

    [Fact]
    public void S1066_offline_grace_carries_pro_for_seven_days()
    {
        var confirmed = Now.AddDays(-3);
        var status = LicenseRules.Decide(true, StoreAnswer.Unavailable, confirmed, Now);

        Assert.Equal(LicenseTier.Pro, status.Tier);
        Assert.Equal(LicenseBasis.OfflineGrace, status.Basis);
        Assert.Equal(confirmed.AddDays(7), status.GraceUntil);

        // Also while the first answer is still pending, so a Pro user never starts limited.
        Assert.Equal(LicenseTier.Pro, LicenseRules.Decide(true, StoreAnswer.NotAsked, confirmed, Now).Tier);
    }

    [Fact]
    public void S1066_grace_ends_exactly_after_seven_days()
    {
        Assert.NotNull(LicenseRules.GraceUntil(Now - LicenseRules.OfflineGrace, Now));
        Assert.Null(LicenseRules.GraceUntil(Now - LicenseRules.OfflineGrace - TimeSpan.FromSeconds(1), Now));
        Assert.Equal(LicenseTier.Free, LicenseRules.Decide(true, StoreAnswer.Unavailable, Now.AddDays(-8), Now).Tier);
    }

    [Fact]
    public void S1066_a_confirmation_from_the_future_gives_no_grace()
    {
        Assert.Null(LicenseRules.GraceUntil(Now.AddDays(2), Now));
        Assert.NotNull(LicenseRules.GraceUntil(Now.AddMinutes(5), Now)); // within clock skew
    }

    [Fact]
    public void S1065_usage_counts_every_widget_in_every_view()
    {
        var state = StateWith(widgets: 7, views: 3);
        Assert.Equal(new LicenseUsage(7, 3), LicenseUsage.Of(state));
    }

    [Fact]
    public void S1065_free_tier_refuses_the_twenty_first_widget_and_fourth_view()
    {
        var nineteen = new LicenseUsage(19, 1);
        Assert.False(LicenseRules.WouldExceed(LicenseTier.Free, nineteen, 1));
        Assert.True(LicenseRules.WouldExceed(LicenseTier.Free, new LicenseUsage(20, 1), 1));

        // A paste of a group is all or nothing.
        Assert.True(LicenseRules.WouldExceed(LicenseTier.Free, new LicenseUsage(18, 1), 3));
    }

    [Fact]
    public void S1065_the_first_run_seed_fits_the_free_tier()
    {
        var usage = LicenseUsage.Of(AppState.CreateDefault());
        Assert.False(LicenseRules.WouldExceed(LicenseTier.Free, usage, 1, 0));
        Assert.True(usage.Views <= LicenseRules.FreeViewLimit);

        Assert.False(LicenseRules.WouldExceed(LicenseTier.Free, new LicenseUsage(0, 2), 0, 1));
        Assert.True(LicenseRules.WouldExceed(LicenseTier.Free, new LicenseUsage(0, 3), 0, 1));
    }

    [Fact]
    public void S1065_over_the_limit_never_refuses_adding_nothing()
    {
        var over = new LicenseUsage(25, 5);
        Assert.False(LicenseRules.WouldExceed(LicenseTier.Free, over, 0, 0));
    }

    [Fact]
    public void S1065_paste_counts_every_copied_widget_and_a_cut_as_nothing()
    {
        var state = StateWith(widgets: 0, views: 1);
        var view = state.Views[0];
        var first = WidgetInstance.Create(new WidgetId("clock"), new FracRect(0, 0, 0.3, 0.3));
        var second = WidgetInstance.Create(new WidgetId("clock"), new FracRect(0.5, 0, 0.1, 0.1));
        view.Add(first);
        view.Add(second);

        var screen = new ScreenMetrics(1920, 1080);
        var copyPaste = PlacementPayload.FromView(view.Design, [first.Id, second.Id], PlacementMode.Copy)!.Plan(0.5, 0.5, screen);
        Assert.Equal(2, LicenseUsage.AddedByPaste(state, copyPaste));

        var move = PlacementPayload.FromView(view.Design, [first.Id, second.Id], PlacementMode.Move)!;
        Assert.Equal(0, LicenseUsage.AddedByPaste(state, move.Plan(0.5, 0.5, screen)));

        // The cut original was deleted meanwhile: the paste adds it back, and counts.
        view.RemoveAll(_ => true);
        var orphanCut = move.Plan(0.5, 0.5, screen);
        Assert.Equal(2, LicenseUsage.AddedByPaste(state, orphanCut));
    }

    [Fact]
    public void S24774_icons_are_counted_beside_the_widgets_and_never_against_the_limit()
    {
        var state = StateWith(widgets: 20, views: 1);
        var icon = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0, 0, 0.1, 0.1));
        state.Views[0].Add(icon);
        for (var i = 0; i < 40; i++)
        {
            state.Views[0].Add(WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0, 0, 0.1, 0.1)));
        }

        var usage = LicenseUsage.Of(state);
        Assert.Equal(new LicenseUsage(20, 1, 41), usage);

        var screen = new ScreenMetrics(1920, 1080);
        var copy = PlacementPayload.FromView(state.Views[0].Design, [icon.Id], PlacementMode.Copy)!;
        Assert.Equal(0, copy.Creates);
        Assert.Equal(0, LicenseUsage.AddedByPaste(state, copy.Plan(0.5, 0.5, screen)));
        Assert.Equal(0, PlacementPayload.ForNew(new WidgetId("desktopItem"), 80, 90).Creates);
        Assert.False(LicenseRules.WouldExceed(LicenseTier.Free, usage, copy.Creates));
        Assert.True(LicenseRules.WouldExceed(LicenseTier.Free, usage, 1));
    }

    [Fact]
    public void S1065_pro_and_developer_builds_are_never_limited()
    {
        var huge = new LicenseUsage(500, 50);
        Assert.False(LicenseRules.WouldExceed(LicenseTier.Pro, huge, 10, 10));
        Assert.False(LicenseRules.WouldExceed(LicenseTier.Unrestricted, huge, 10, 10));
    }

    [Fact]
    public void S1067_add_on_ownership_matches_the_product_prefix_of_an_active_sku()
    {
        const string Pro = "9NBLGGH4R2R6";
        Assert.True(LicenseRules.OwnsAddOn([("9NBLGGH4R2R6/0010", true)], Pro));
        Assert.False(LicenseRules.OwnsAddOn([("9NBLGGH4R2R6/0010", false)], Pro));
        Assert.False(LicenseRules.OwnsAddOn([("9NBLGGH4R2R7/0010", true)], Pro));
        Assert.False(LicenseRules.OwnsAddOn([("9NBLGGH4R2R6X/0010", true)], Pro));
        Assert.False(LicenseRules.OwnsAddOn([], Pro));
    }

    [Fact]
    public void S1067_a_placeholder_product_id_is_never_owned()
    {
        Assert.False(LicenseRules.IsStoreId("PRO-ADDON-STORE-ID"));
        Assert.False(LicenseRules.IsStoreId(null));
        Assert.False(LicenseRules.IsStoreId("9nblggh4r2r6"));
        Assert.True(LicenseRules.IsStoreId("9NBLGGH4R2R6"));
        Assert.False(LicenseRules.OwnsAddOn([("PRO-ADDON-STORE-ID/0010", true)], "PRO-ADDON-STORE-ID"));
    }

    [Fact]
    public void S1069_cache_round_trips_and_rejects_anything_else()
    {
        var confirmed = new DateTimeOffset(2026, 9, 30, 8, 15, 0, TimeSpan.Zero);
        Assert.Equal(((LicenseCacheState, DateTimeOffset?))(LicenseCacheState.Valid, confirmed), LicenseCache.Parse(LicenseCache.Format(confirmed)));

        Assert.Equal(LicenseCacheState.Absent, LicenseCache.Parse(null).State);
        Assert.Equal(LicenseCacheState.Absent, LicenseCache.Parse("").State);
        foreach (var bad in new[] { "themia-license:v2:1759220100", "themia-license:v1:", "themia-license:v1:-5", "themia-license:v1:12x", "pro", "themia-license:v1:99999999999999999999" })
        {
            Assert.Equal((LicenseCacheState.Corrupt, (DateTimeOffset?)null), LicenseCache.Parse(bad));
        }
    }

    [Fact]
    public void S3570_the_free_plan_is_named_in_the_users_language()
    {
        var status = new LicenseStatus(LicenseTier.Free, LicenseBasis.StoreFree);
        Assert.Equal("Themia Free", LicenseText.Title(Locale.En, status));
        Assert.Equal("Themia (Kostenlos)", LicenseText.Title(Locale.De, status));
    }

    [Fact]
    public void S1068_every_state_and_outcome_has_words()
    {
        foreach (var basis in Enum.GetValues<LicenseBasis>())
        {
            var status = new LicenseStatus(LicenseTier.Free, basis, Now.AddDays(3));
            Assert.False(string.IsNullOrWhiteSpace(LicenseText.Title(Locale.En, status)));
            Assert.False(string.IsNullOrWhiteSpace(LicenseText.Detail(Locale.En, status)));
        }

        foreach (var outcome in Enum.GetValues<PurchaseOutcome>())
        {
            Assert.False(string.IsNullOrWhiteSpace(LicenseText.Purchase(Locale.En, outcome)));
        }

        Assert.Equal("Developer build", LicenseText.Title(Locale.En, new LicenseStatus(LicenseTier.Unrestricted, LicenseBasis.DeveloperBuild)));
        Assert.Contains("views", LicenseText.Refusal(Locale.En, new LicenseUsage(3, 3), 0, 1), StringComparison.Ordinal);
        Assert.Contains("widgets", LicenseText.Refusal(Locale.En, new LicenseUsage(10, 1), 1, 0), StringComparison.Ordinal);
    }
}
