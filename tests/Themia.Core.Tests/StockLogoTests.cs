using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-17708] A company's logo from Yahoo's search: only an https address on its image host, of the symbol itself.</summary>
public sealed class StockLogoTests
{
    [Theory]
    [InlineData("https://s.yimg.com/lb/brands/150x150_microsoft.png")]
    [InlineData("  https://s.yimg.com/lb/brands/150x150_apple.png ")]
    [InlineData("https://yimg.com/a.png")]
    public void S17708_an_https_address_on_yahoo_s_image_host_is_a_logo(string raw)
    {
        var logo = StockLogos.Parse(raw);
        Assert.NotNull(logo);
        Assert.Equal(Uri.UriSchemeHttps, logo.Scheme);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not a url")]
    [InlineData("/lb/brands/150x150_microsoft.png")]
    [InlineData("http://s.yimg.com/lb/brands/150x150_microsoft.png")]
    [InlineData("https://s2.coinmarketcap.com/static/img/coins/64x64/1.png")]
    [InlineData("https://evilyimg.com/a.png")]
    [InlineData("https://s.yimg.com.evil.example/a.png")]
    [InlineData("https://user:pw@s.yimg.com/a.png")]
    [InlineData("https://s.yimg.com:8443/a.png")]
    [InlineData("file:///C:/logo.png")]
    [InlineData("data:image/png;base64,iVBORw0KGgo=")]
    public void S17708_anything_else_is_no_logo(string? raw)
        => Assert.Null(StockLogos.Parse(raw));

    [Fact]
    public void S17708_the_logo_is_the_symbol_s_own_hit_never_a_near_name_s()
    {
        LogoCandidate[] hits =
        [
            new("MSFU", "https://s.yimg.com/lb/brands/other.png"),
            new("msft", "https://s.yimg.com/lb/brands/150x150_microsoft.png"),
            new("MSFT.TO", null),
        ];

        Assert.Equal("https://s.yimg.com/lb/brands/150x150_microsoft.png", StockLogos.Match(hits, "MSFT")?.LogoUrl);
        Assert.Null(StockLogos.Match(hits, "MSFT.TO")?.LogoUrl);
        Assert.Null(StockLogos.Match(hits, "AAPL"));
        Assert.Null(StockLogos.Match(hits, " "));
        Assert.Null(StockLogos.Match([], "MSFT"));
    }
}
