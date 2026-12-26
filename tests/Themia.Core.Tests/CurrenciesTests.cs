using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24511]..[S-24514] The currencies found by what one types for them, and a pair's two picks.</summary>
public sealed class CurrenciesTests
{
    private static string First(Locale locale, string typed) => Currencies.Find(locale, typed).FirstOrDefault() ?? "none";

    [Theory]
    [InlineData("chf", "CHF")]
    [InlineData(" Chf ", "CHF")]
    [InlineData("ch", "CHF")]
    [InlineData("franc", "CHF")]
    [InlineData("SWISS FRANC", "CHF")]
    [InlineData("Franken", "CHF")]
    [InlineData("frank", "CHF")]
    [InlineData("Schweiz", "CHF")]
    [InlineData("Switzerland", "CHF")]
    [InlineData("switz", "CHF")]
    [InlineData("Fr.", "CHF")]
    [InlineData("€", "EUR")]
    [InlineData("eu", "EUR")]
    [InlineData("Österreich", "EUR")]
    [InlineData("osterreich", "EUR")]
    [InlineData("germany", "EUR")]
    [InlineData("bulgarien", "EUR")]
    [InlineData("$", "USD")]
    [InlineData("us-dollar", "USD")]
    [InlineData("dollar", "USD")]
    [InlineData("usa", "USD")]
    [InlineData("£", "GBP")]
    [InlineData("pound", "GBP")]
    [InlineData("pfund", "GBP")]
    [InlineData("uk", "GBP")]
    [InlineData("yen", "JPY")]
    [InlineData("¥", "JPY")]
    [InlineData("zloty", "PLN")]
    [InlineData("Złoty", "PLN")]
    [InlineData("kc", "CZK")]
    [InlineData("rmb", "CNY")]
    public void S24511_a_currency_is_found_by_its_code_name_sign_or_country(string typed, string code)
        => Assert.Equal(code, First(Locale.De, typed));

    [Theory]
    [InlineData(Locale.Fr, "suisse", "CHF")]
    [InlineData(Locale.Fr, "etats-unis", "USD")]
    [InlineData(Locale.Tr, "isviçre", "CHF")]
    [InlineData(Locale.Ja, "フラン", "CHF")]
    [InlineData(Locale.Zh, "瑞士", "CHF")]
    [InlineData(Locale.Ru, "ФРАНК", "CHF")]
    [InlineData(Locale.Hi, "फ़्रैंक", "CHF")]
    [InlineData(Locale.Ja, "yen", "JPY")]
    public void S24511_in_the_user_s_language_and_in_english(Locale locale, string typed, string code)
        => Assert.Equal(code, First(locale, typed));

    [Fact]
    public void S24511_the_most_traded_come_first_among_what_is_found_alike_and_the_code_before_a_name()
    {
        Assert.Equal(["USD", "CAD", "AUD"], Currencies.Find(Locale.En, "dollar").Take(3));
        Assert.Equal(["SEK", "NOK", "DKK", "ISK"], Currencies.Find(Locale.En, "kr").Where(c => c != "KRW").Take(4));
        Assert.Equal("USD", First(Locale.En, "us"));
        Assert.Equal("INR", First(Locale.En, "in"));
    }

    [Theory]
    [InlineData("gold")]
    [InlineData("xau")]
    [InlineData("bitcoin")]
    [InlineData("eur/chf")]
    [InlineData("?!")]
    public void S24511_what_the_bank_publishes_no_rate_for_is_not_found(string typed) => Assert.Empty(Currencies.Find(Locale.En, typed));

    [Fact]
    public void S24511_nothing_typed_is_every_currency_and_every_published_one_has_a_name()
    {
        Assert.Equal(ExchangeRules.Published.Order(), Currencies.Find("  ").Order());
        Assert.Equal(ExchangeRules.Published.Order(), Currencies.All.Order());
        Assert.All(LanguageResolver.All, locale => Assert.All(Currencies.All, code => Assert.NotEqual(code, Currencies.Name(locale, code))));
    }

    /// <summary>The ECB publishes no lev since Bulgaria pays in euros (2026): picking it showed "Not published".</summary>
    [Fact]
    public void S5142_bulgaria_pays_in_euros()
    {
        Assert.Null(ExchangeRules.Normalise("BGN"));
        Assert.Equal("EUR", RegionCurrency.For("BG"));
    }

    [Theory]
    [InlineData("eur/chf")]
    [InlineData("EUR / CHF")]
    [InlineData("eurchf")]
    [InlineData("eur chf")]
    [InlineData("eur-chf")]
    [InlineData("eur->chf")]
    [InlineData("EURCHF=X")]
    [InlineData("euro franken")]
    [InlineData("euro schweizer franken")]
    [InlineData("€/fr")]
    public void S24513_a_pair_typed_is_that_pair_then_the_other_way_round(string typed)
        => Assert.Equal([("EUR", "CHF"), ("CHF", "EUR")], Currencies.Pairs(Locale.De, typed).Take(2));

    [Fact]
    public void S24513_half_a_pair_offers_what_may_follow()
    {
        Assert.Equal(["EUR/USD", "USD/EUR", "EUR/CHF"], Currencies.Pairs(Locale.En, "eur/").Take(3).Select(p => $"{p.Base}/{p.Quote}"));
        Assert.Equal(["EUR/CHF", "CHF/EUR", "EUR/CNY", "EUR/CAD", "EUR/CZK"], Currencies.Pairs(Locale.En, "eur/c").Take(5).Select(p => $"{p.Base}/{p.Quote}"));
        Assert.Empty(Currencies.Pairs(Locale.En, "chf/chf"));
        Assert.Empty(Currencies.Pairs(Locale.En, "chf"));
        Assert.Empty(Currencies.Pairs(Locale.En, "btc/usd"));
    }

    [Theory]
    [InlineData("eur/chf", "EUR/CHF")]
    [InlineData("usdjpy", "USD/JPY")]
    [InlineData("$ €", "USD/EUR")]
    [InlineData("dollar general", null)]
    [InlineData("BTC-USD", null)]
    [InlineData("euro yen", null)]
    [InlineData("MSFT", null)]
    public void S24513_only_codes_and_signs_say_a_pair_where_anything_is_searched(string typed, string? pair)
        => Assert.Equal(pair, Currencies.Exact(typed) is var (basis, quote) ? $"{basis}/{quote}" : null);

    private sealed class Pair(string basis, string quote) : IExchangePair
    {
        public string BaseCurrency { get; set; } = basis;

        public string QuoteCurrency { get; set; } = quote;

        public string Says => $"{ExchangePairs.EffectiveBase(this)}/{ExchangePairs.EffectiveQuote(this)}";
    }

    [Fact]
    public void S24514_a_pick_of_the_other_side_s_currency_turns_the_pair_round()
    {
        var pair = new Pair("CHF", "USD");
        ExchangePairs.SetBase(pair, "USD");
        Assert.Equal("USD/CHF", pair.Says);
        ExchangePairs.SetQuote(pair, "USD");
        Assert.Equal("CHF/USD", pair.Says);

        // The default price is the euro's, and the dollar's for a euro base: a rule of its own, never turned round.
        var plain = new Pair("CHF", string.Empty);
        ExchangePairs.SetBase(plain, "EUR");
        Assert.Equal("EUR/USD", plain.Says);

        // The base the region's (the euro here) and the euro picked as the price: said it was picked and showed the default.
        var region = new Pair(string.Empty, "CHF");
        var own = ExchangePairs.EffectiveBase(region);
        ExchangePairs.SetQuote(region, own);
        Assert.Equal($"CHF/{own}", region.Says);
    }
}
