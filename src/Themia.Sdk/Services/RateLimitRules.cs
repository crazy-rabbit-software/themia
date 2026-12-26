using System.Globalization;

namespace Themia.Core.Accounts;

/// <summary>
/// [S-518] [S-2694] Reading a throttle from an HTTP answer (the account services, the web), so it is waited out rather
/// than retried. A 429 is one; a 403 or a 503 is one when it names a time to come back: read as a plain refusal it
/// would be asked again on the next tick, which is how a budget stays spent.
/// </summary>
public static class RateLimitRules
{
    /// <summary>
    /// The longest a wait is believed. The services' windows are an hour at most; an end further out than this is a
    /// clock problem or a hostile header, and must not silence a widget for days.
    /// </summary>
    public static readonly TimeSpan MaxWait = TimeSpan.FromHours(2);

    /// <summary>What to wait when a throttle names no end: at least a minute.</summary>
    public static readonly TimeSpan DefaultWait = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Null when the answer is no throttle; else when asking again is worth it: its <c>Retry-After</c>, a minute for a
    /// 429 that names no time, never past <see cref="MaxWait"/>. The caller's schedule waits for it; nothing waits
    /// inside the request.
    /// </summary>
    public static DateTimeOffset? PlainThrottle(int status, IReadOnlyDictionary<string, string>? headers, DateTimeOffset now)
    {
        var after = headers is not null && headers.TryGetValue("Retry-After", out var said) ? RetryAfterHeader.Parse(said, now) : null;
        if (status != 429 && (status is not (403 or 503) || after is null))
        {
            return null;
        }

        var wait = after ?? DefaultWait;
        return now + (wait > MaxWait ? MaxWait : wait);
    }
}

/// <summary>[S-518] The standard <c>Retry-After</c> header, read one way everywhere.</summary>
public static class RetryAfterHeader
{
    /// <summary>
    /// Delta seconds (what most services send) or an HTTP date. Null when absent or unreadable, so the
    /// caller falls back to its own back-off; never more than a day.
    /// </summary>
    public static TimeSpan? Parse(string? header, DateTimeOffset now)
    {
        var text = header?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        if (long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds))
        {
            return TimeSpan.FromSeconds(Math.Min(seconds, (long)TimeSpan.FromDays(1).TotalSeconds));
        }

        if (DateTimeOffset.TryParseExact(text, "r", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at))
        {
            var delta = at - now;
            return delta < TimeSpan.Zero ? TimeSpan.Zero : delta;
        }

        return null;
    }
}
