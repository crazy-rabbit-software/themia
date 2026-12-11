using Themia.Core.Localization;
using Themia.Widget.PingFacts;

namespace Themia.Core.Widgets;

/// <summary>[S-2426]..[S-2429] The ping statistics widget's sheet.</summary>
public static class PingDetailRules
{
    /// <summary>"999 ms".</summary>
    public const string HeroWorst = "999 ms";

    /// <summary>
    /// [S-2429] The sheet: the latest latency as the hero (dimmed "--" while checking or after a lost
    /// probe) with the status (Online, Offline, Checking…) under it; then average, minimum, maximum, jitter, packet loss
    /// and how many probes were answered. Before any probe is back only the status is said: [S-12801] never the host,
    /// which a group's Header widget names once.
    /// </summary>
    /// <param name="status">What the last probe said ([S-1170]), for the hero's tooltip.</param>
    public static DetailSheet Sheet(Locale locale, PingWindowStats stats, PingStatus status)
    {
        var facts = new List<DetailFact>(6);

        if (stats.Sent > 0)
        {
            string Ms(double? value) => value is { } v ? Formatting.Latency(locale, v) : "--";

            facts.Add(new(PingFactsStr.Details_Ping_Average.Text(locale), Ms(stats.Average), stats.Average is not null, "average", stats.Average));
            facts.Add(new(PingFactsStr.Details_Ping_Minimum.Text(locale), Ms(stats.Min), stats.Min is not null, "minimum", stats.Min));
            facts.Add(new(PingFactsStr.Details_Ping_Maximum.Text(locale), Ms(stats.Max), stats.Max is not null, "maximum", stats.Max));
            facts.Add(new(PingFactsStr.Details_Ping_Jitter.Text(locale), Ms(stats.Jitter), stats.Jitter is not null, "jitter", stats.Jitter));
            facts.Add(new(PingFactsStr.Details_Ping_Loss.Text(locale), Formatting.Percent(locale, stats.Loss ?? 0), Key: "loss", Number: stats.Loss ?? 0));
            facts.Add(new(PingFactsStr.Details_Ping_Answered.Text(locale), PingFactsStr.Details_Ping_AnsweredOf.Format(locale,
                ("answered", LocaleFormat.Integer(locale, stats.Answered)), ("sent", LocaleFormat.Integer(locale, stats.Sent))), Key: "answered"));
        }

        return stats.Last is { } last
            ? new DetailSheet(Formatting.Latency(locale, last), PingStats.StatusText(locale, status), facts, [])
            : new DetailSheet("--", PingStats.StatusText(locale, status), facts, [], Note: PingStats.StatusText(locale, status), HeroAvailable: false);
    }
}
