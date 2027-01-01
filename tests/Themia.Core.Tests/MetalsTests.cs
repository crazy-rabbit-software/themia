using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

public sealed class MetalsTests
{
    [Theory]
    [InlineData("XAU", "GC=F")]
    [InlineData(" xau/usd ", "GC=F")]
    [InlineData("XAUUSD", "GC=F")]
    [InlineData("XAUUSD=X", "GC=F")]
    [InlineData("xau eur", "GC=F")]
    [InlineData("XAG-USD", "SI=F")]
    [InlineData("XPT", "PL=F")]
    [InlineData("xpdchf", "PA=F")]
    [InlineData("XAUT", null)]
    [InlineData("XAUT-USD", null)]
    [InlineData("XAU/", null)]
    [InlineData("EUR/USD", null)]
    [InlineData("gold", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void S24897_issue_116_a_metal_is_found_by_its_code(string? typed, string? symbol)
    {
        var hit = Metals.Find(typed);
        Assert.Equal(symbol, hit?.Symbol);
        if (hit is not null)
        {
            Assert.True(WebInput.IsPlausibleSymbol(hit.Symbol));
            Assert.Equal(hit.Asset, MarketQuote.Classify(hit.Symbol, hit.Market, null));
        }
    }
}
