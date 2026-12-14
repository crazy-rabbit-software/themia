using Themia.Core.Accounts;
using Xunit;

namespace Themia.Core.Tests;

public sealed class SignInPageTests
{
    [Fact]
    public void S19500_a_signed_in_page_carries_the_mark_the_tick_and_both_lines()
    {
        var page = SignInPage.Html("de", false, "Sie sind angemeldet.", "Sie koennen diesen Tab schliessen.", signedIn: true);

        Assert.StartsWith("<!doctype html>", page, StringComparison.Ordinal);
        Assert.Contains("<html lang=\"de\" dir=\"ltr\">", page, StringComparison.Ordinal);
        Assert.Contains("<main class=\"ok\">", page, StringComparison.Ordinal);
        Assert.Contains("<svg class=\"logo\"", page, StringComparison.Ordinal);
        Assert.Contains("<h1>Sie sind angemeldet.</h1>", page, StringComparison.Ordinal);
        Assert.Contains("<p>Sie koennen diesen Tab schliessen.</p>", page, StringComparison.Ordinal);
    }

    [Fact]
    public void S19500_a_failed_page_shows_the_warning_and_runs_right_to_left_where_the_language_does()
    {
        var page = SignInPage.Html("ar", true, "x", "y", signedIn: false);

        Assert.Contains("dir=\"rtl\"", page, StringComparison.Ordinal);
        Assert.Contains("<main class=\"failed\">", page, StringComparison.Ordinal);
        Assert.Contains("<circle", page, StringComparison.Ordinal);
    }

    [Fact]
    public void S19500_the_words_are_encoded_and_the_page_fetches_and_runs_nothing()
    {
        var page = SignInPage.Html("en\"><script>", false, "<script>alert(1)</script>", "a & b", signedIn: true);

        Assert.DoesNotContain("<script", page, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", page, StringComparison.Ordinal);
        Assert.Contains("a &amp; b", page, StringComparison.Ordinal);
        Assert.DoesNotContain(" src=", page, StringComparison.Ordinal);
        Assert.DoesNotContain(" href=", page, StringComparison.Ordinal);
        Assert.DoesNotContain("@import", page, StringComparison.Ordinal);
    }
}
