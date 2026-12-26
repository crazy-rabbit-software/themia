using Themia.Sdk.Services;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-9906] The one paging loop of the account lists: where it goes on, and every reason it stops.</summary>
public sealed class AccountPagingTests
{
    private static readonly Uri FirstPage = new("https://api.hub.example/search?q=x");

    [Fact]
    public void S9906_the_pager_stops_at_the_count_the_bound_an_empty_page_and_the_end()
    {
        var enough = new ServicePager(PagingKind.PageToken, wanted: 3, maxPages: 5);
        Assert.Equal(new PageAt.Cursor("c1"), enough.Next(FirstPage, 2, "c1"));
        Assert.Null(enough.Next(FirstPage, 2, "c2"));
        Assert.Equal(PageStop.Enough, enough.Stop);

        var bounded = new ServicePager(PagingKind.PageToken, wanted: 100, maxPages: 2);
        bounded.Next(FirstPage, 2, "a");
        Assert.Null(bounded.Next(FirstPage, 2, "b"));
        Assert.Equal(PageStop.Bound, bounded.Stop);

        var empty = new ServicePager(PagingKind.PageToken, 100, 5);
        Assert.Null(empty.Next(FirstPage, 0, "a"));
        Assert.Equal(PageStop.EmptyPage, empty.Stop);

        var end = new ServicePager(PagingKind.PageToken, 100, 5);
        Assert.Null(end.Next(FirstPage, 2, null));
        Assert.Equal(PageStop.End, end.Stop);
    }

    [Fact]
    public void S9906_a_page_that_repeats_is_a_loop_never_an_endless_fetch()
    {
        var pager = new ServicePager(PagingKind.PageToken, 100, 10);
        Assert.NotNull(pager.Next(FirstPage, 2, "same"));
        Assert.Null(pager.Next(FirstPage, 2, "same"));
        Assert.Equal(PageStop.Loop, pager.Stop);

        var links = new ServicePager(PagingKind.BodyLink, 100, 10);
        Assert.Null(links.Next(FirstPage, 2, FirstPage.AbsoluteUri));
        Assert.Equal(PageStop.Loop, links.Stop);
    }

    [Theory]
    [InlineData("https://elsewhere.example/search?skip=4")]
    [InlineData("http://api.hub.example/search?skip=4")]
    [InlineData("https://api.hub.example:8443/search?skip=4")]
    [InlineData("https://user:pw@api.hub.example/search?skip=4")]
    public void S9906_a_next_address_is_followed_on_the_same_https_origin_only(string elsewhere)
    {
        var pager = new ServicePager(PagingKind.BodyLink, 100, 10);
        Assert.Equal(new PageAt.Address(new Uri("https://api.hub.example/search?skip=2")), pager.Next(FirstPage, 2, "https://api.hub.example/search?skip=2"));

        Assert.Null(pager.Next(FirstPage, 2, elsewhere));
        Assert.Equal(PageStop.Elsewhere, pager.Stop);
    }

    [Fact]
    public void S9906_a_change_round_reads_past_an_empty_page()
    {
        var round = new ServicePager(PagingKind.PageToken, 100, 10, stopOnEmptyPage: false);
        Assert.Equal(new PageAt.Cursor("t2"), round.Next(FirstPage, 0, "t2"));
        Assert.Null(round.Next(FirstPage, 0, null));
        Assert.Equal(PageStop.End, round.Stop);
    }
}
