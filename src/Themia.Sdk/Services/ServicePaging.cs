namespace Themia.Sdk.Services;

/// <summary>[S-9906] How an account service names a list's next page.</summary>
public enum PagingKind
{
    /// <summary>A cursor the body names (Google's <c>nextPageToken</c>), sent with the next request.</summary>
    PageToken,

    /// <summary>An absolute next address the body names (Graph's <c>@odata.nextLink</c>), followed only on the page's https origin.</summary>
    BodyLink,
}

/// <summary>Where the next page starts: a closed set.</summary>
public abstract record PageAt
{
    private PageAt()
    {
    }

    /// <summary>A page token the last page named.</summary>
    public sealed record Cursor(string Value) : PageAt;

    /// <summary>The next address the last page named.</summary>
    public sealed record Address(Uri Next) : PageAt;
}

/// <summary>Why paging stopped.</summary>
public enum PageStop
{
    /// <summary>Not stopped: there is a next page to ask.</summary>
    More,

    /// <summary>The service said there is no next page.</summary>
    End,

    /// <summary>The caller has what it asked for.</summary>
    Enough,

    /// <summary>The most pages a list may take.</summary>
    Bound,

    /// <summary>An empty page.</summary>
    EmptyPage,

    /// <summary>A cursor or address seen before: the service loops, a bad response, never an endless fetch.</summary>
    Loop,

    /// <summary>A next address on another origin: not followed (the token would go with it); what was read stands, the rest was never seen.</summary>
    Elsewhere,
}

/// <summary>
/// [S-9906] The one paging loop of every account list: it stops at the items wanted, at the most pages, on an
/// empty page, on the service's own end, on a cursor that repeats (a loop is a bad response), and before an
/// address on another origin. One instance per fetch.
/// </summary>
public sealed class ServicePager
{
    private readonly HashSet<string> _seen = new(StringComparer.Ordinal);

    /// <param name="stopOnEmptyPage">False for a change round, whose pages may be empty before its end.</param>
    public ServicePager(PagingKind paging, int wanted, int maxPages, bool stopOnEmptyPage = true)
    {
        StopOnEmptyPage = stopOnEmptyPage;
        Paging = paging;
        Wanted = Math.Max(1, wanted);
        MaxPages = Math.Max(1, maxPages);
    }

    public PagingKind Paging { get; }

    public int Wanted { get; }

    public int MaxPages { get; }

    public bool StopOnEmptyPage { get; }

    /// <summary>Pages taken so far.</summary>
    public int Pages { get; private set; }

    /// <summary>Items taken so far.</summary>
    public int Items { get; private set; }

    /// <summary>Why the last <see cref="Next"/> stopped, or <see cref="PageStop.More"/>.</summary>
    public PageStop Stop { get; private set; } = PageStop.More;

    /// <summary>
    /// After a page (of a list or a change round): where the next one starts, or null with <see cref="Stop"/> saying
    /// why not. <paramref name="count"/> is what the page held, <paramref name="next"/> the token or address its body named.
    /// </summary>
    public PageAt? Next(Uri requested, int count, string? next)
    {
        ArgumentNullException.ThrowIfNull(requested);

        Pages++;
        Items += count;

        if (count == 0 && StopOnEmptyPage)
        {
            return Stopped(PageStop.EmptyPage);
        }

        if (Items >= Wanted)
        {
            return Stopped(PageStop.Enough);
        }

        if (Pages >= MaxPages)
        {
            return Stopped(PageStop.Bound);
        }

        if (string.IsNullOrEmpty(next))
        {
            return Stopped(PageStop.End);
        }

        PageAt? nextPage = Paging == PagingKind.PageToken
            ? new PageAt.Cursor(next)
            : Uri.TryCreate(next, UriKind.Absolute, out var address) ? new PageAt.Address(address) : null;
        if (nextPage is null)
        {
            return Stopped(PageStop.End);
        }

        if (nextPage is PageAt.Address { Next: var to } && !SameHttpsOrigin(requested, to))
        {
            return Stopped(PageStop.Elsewhere);
        }

        if (!_seen.Add(nextPage is PageAt.Address a ? a.Next.AbsoluteUri : next) || (nextPage is PageAt.Address again && again.Next == requested))
        {
            return Stopped(PageStop.Loop);
        }

        Stop = PageStop.More;
        return nextPage;
    }

    /// <summary>Whether a page address may carry the first page's token: https and the same origin.</summary>
    public static bool SameHttpsOrigin(Uri first, Uri next)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(next);
        return next.IsAbsoluteUri && next.Scheme == Uri.UriSchemeHttps && first.Scheme == Uri.UriSchemeHttps
            && string.Equals(first.IdnHost, next.IdnHost, StringComparison.OrdinalIgnoreCase) && first.Port == next.Port
            && string.IsNullOrEmpty(next.UserInfo);
    }

    private PageAt? Stopped(PageStop why)
    {
        Stop = why;
        return null;
    }
}
