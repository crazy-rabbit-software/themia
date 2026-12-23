using Themia.Core.SystemData;
using Themia.Core.Widgets;

namespace Themia.Widget.Ping;

/// <summary>[S-21380] How quick a host answers, in one word.</summary>
internal enum PingPace
{
    /// <summary>To <see cref="PingPaces.QuickMs"/>: nothing waits for the line.</summary>
    Quick = 0,

    /// <summary>To <see cref="PingPaces.FineMs"/>: a call and a page are fine, a fast game feels it.</summary>
    Fine = 1,

    /// <summary>To <see cref="PingPaces.SlowMs"/>: a call starts to talk over itself.</summary>
    Slow = 2,

    /// <summary>Above it.</summary>
    VerySlow = 3,
}

/// <summary>[S-21380] The word of a latency: one rule over an average, in whole milliseconds as the figure is written.</summary>
internal static class PingPaces
{
    /// <summary>The slowest average that is still Quick, in milliseconds.</summary>
    public const int QuickMs = 30;

    /// <summary>The slowest average that is still Fine.</summary>
    public const int FineMs = 80;

    /// <summary>The slowest average that is still Slow; above it is Very slow.</summary>
    public const int SlowMs = 150;

    /// <summary>The word's window: a lone slow answer does not change the word, a line gone slow does within a minute.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    /// <summary>The pace of <paramref name="averageMs"/>; null for no average (nothing answered in the window).</summary>
    public static PingPace? Of(double? averageMs)
    {
        if (averageMs is not { } ms || !double.IsFinite(ms) || ms < 0)
        {
            return null;
        }

        // As it reads: 30.4 is written "30 ms" and is Quick.
        return Math.Round(ms) switch
        {
            <= QuickMs => PingPace.Quick,
            <= FineMs => PingPace.Fine,
            <= SlowMs => PingPace.Slow,
            _ => PingPace.VerySlow,
        };
    }
}

/// <summary>
/// [S-21381] What a host's held probes say, read once from the series' points (oldest first): whether it answers now, how quick
/// it was over the last minute, and the figures of the span the card shows. A point with no probe (a gap: the PC slept) counts for
/// nothing but time.
/// </summary>
/// <param name="Status">[S-1170] What the newest probe said; Checking before any.</param>
/// <param name="Pace">The word of the last minute's average; null with no answer in it.</param>
/// <param name="Stats">The figures over the span.</param>
/// <param name="SlowestAgo">How long ago the span's slowest answer was (the newest of equals); null without an answer.</param>
/// <param name="SilentFor">How long the host has not answered: the unanswered probes at the end, counted back over all that is held, past the span; zero while it answers.</param>
internal sealed record PingHour(PingStatus Status, PingPace? Pace, PingWindowStats Stats, TimeSpan? SlowestAgo, TimeSpan SilentFor)
{
    /// <summary>The probes that went unanswered in the span.</summary>
    public int Lost => Stats.Sent - Stats.Answered;

    /// <param name="points">Every point the series holds, oldest first.</param>
    /// <param name="span">How many of the newest the card shows.</param>
    /// <param name="period">The time between two points.</param>
    public static PingHour Read(IReadOnlyList<SeriesPoint> points, int span, TimeSpan period)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentOutOfRangeException.ThrowIfLessThan(span, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(period, TimeSpan.Zero);

        var minute = Math.Max(1, (int)Math.Round(PingPaces.Window / period));
        var shown = new PingWindow(span);
        var from = points.Count - span;
        var recent = new PingWindow(minute);
        double? slowest = null;
        var slowestAt = 0;
        var silent = 0;
        bool? answered = null;

        for (var i = 0; i < points.Count; i++)
        {
            var point = points[i];
            if (!Probed(point))
            {
                // Time nobody asked in is neither an answer nor silence of the host's.
                silent = 0;
                continue;
            }

            if (i >= from)
            {
                shown.Add(point.Answer);
            }

            if (i >= points.Count - minute)
            {
                recent.Add(point.Answer);
            }

            answered = point.Answer is not null;
            silent = answered == true ? 0 : silent + 1;
            if (i >= from && point.Answer is { } ms && !(ms < slowest))
            {
                slowest = ms;
                slowestAt = i;
            }
        }

        return new PingHour(
            PingStats.Status(answered is not null, answered == true),
            PingPaces.Of(recent.Stats().Average),
            shown.Stats(),
            slowest is null ? null : (points.Count - 1 - slowestAt) * period,
            silent * period);
    }

    private static bool Probed(SeriesPoint point) => point.Missed || double.IsFinite(point.First);
}
