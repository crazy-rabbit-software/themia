using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Widget.RainNextHour;

/// <summary>A quarter hour: a bar, or (<paramref name="Dry"/>) a dash.</summary>
public readonly record struct RainBar(double Left, double Width, double Height, bool Dry);

/// <summary>
/// What the graph draws in one size; <paramref name="Moderate"/>: where moderate rain begins (null: not drawn), <paramref name="Word"/>: the left
/// and the top of its word.
/// </summary>
public sealed record RainPlot(IReadOnlyList<RainBar> Bars, double? Moderate, (double Left, double Top) Word, IReadOnlyList<AnswerLabel> Labels);

/// <summary>[S-21203] The eight quarters as bars on a fixed scale, so a drizzle never draws as a downpour. Pure.</summary>
public static class RainBars
{
    /// <summary>The scale's top in a quarter hour: 3 mm an hour. Only heavier rain raises it, with <see cref="Air"/> over it.</summary>
    public const double Top = 0.75, Air = 1.1;

    /// <summary>Moderate rain in a quarter hour: 2.5 mm an hour ([S-5123]).</summary>
    public const double Moderate = 2.5 / 4;

    /// <summary>A bar's most width, the least room between two, the least a wet quarter and a dry one stand high.</summary>
    public const double Widest = 24, Gap = 6, LeastWet = 4, Dash = 2;

    /// <summary>Over bars up to so much heavier rain the word still names its line.</summary>
    private const double Near = 1.25;

    /// <summary>From this height on the line of moderate rain and its word have their room.</summary>
    public const double Tall = 74;

    /// <summary>From this width a word stands under every second quarter; under it one every hour.</summary>
    private const double Roomy = 260;

    /// <summary>The graph of <paramref name="sky"/>.</summary>
    /// <param name="sky">What the card is told.</param>
    /// <param name="width">The graph's width.</param>
    /// <param name="height">Its height, the axis in it.</param>
    /// <param name="foot">Where the bars stand.</param>
    /// <param name="said">How wide the word of moderate rain is.</param>
    /// <param name="inset">What a word keeps from the card's sides.</param>
    public static RainPlot Of(RainSky sky, double width, double height, double foot, double said, double inset)
    {
        ArgumentNullException.ThrowIfNull(sky);
        var steps = sky.Outlook.Steps;
        var slot = width / RainRules.WindowSteps;
        var most = steps.Select(s => s.Millimetres).DefaultIfEmpty(0).Max();
        var top = Math.Max(Top, most * Air);
        var wet = RainRules.IsWet(most);
        var word = AnswerType.Caption.LineHeight + FamilySpace.LeastInset;

        // The word never stands on a bar: right over its line where the bars under it stay as low, the drier end first, else over the bars at
        // that end, which then leave it its line. Over bars so much higher than the line it would name the wrong height: neither is drawn.
        var (first, last) = (inset, width - inset - said);
        var stops = sky.Outlook.Headline is RainHeadline.StopsIn or RainHeadline.Continues;
        IEnumerable<int> Under(double left) => Enumerable.Range(0, steps.Count).Where(i => (i + 1) * slot > left && i * slot < left + said);
        double[] ends = stops ? [last, first] : [first, last];
        var clear = ends.Cast<double?>().FirstOrDefault(left => Under(left!.Value).All(i => steps[i].Millimetres <= Moderate));

        // The word stands whole in the graph, so its line, or the bars under it, are never higher than it needs.
        var reach = clear is null ? Under(ends[0]).Max(i => steps[i].Millimetres) : Moderate;
        var whole = foot - FamilySpace.S1;
        var tall = wet && height >= Tall * Math.Max(1, FamilyType.TextScale) && reach <= Moderate * Near;
        var room = Math.Max(LeastWet, tall ? Math.Min(whole, (foot - word) * top / reach) : whole);
        var step = width < Roomy ? 4 : 2;
        return new(
            Bars(steps, width, foot, room, top, Math.Min(Widest, slot - Gap)),
            tall ? Math.Round(foot - (Moderate / top * room)) : null,
            (clear ?? ends[0], Math.Round(foot - (reach / top * room)) - AnswerType.Caption.LineHeight),
            [.. Enumerable.Range(0, steps.Count).Where(i => i % step == 0).Select(i => new AnswerLabel(
                HourGraphRules.X(i, RainRules.WindowSteps, width),
                i == 0 ? AnswerSay.Now(sky.Locale) : Mark(sky, i),
                Now: i == 0))]);
    }

    /// <summary>A quarter's own start: "11 AM", "11:30 AM".</summary>
    private static string Mark(RainSky sky, int step)
    {
        var at = sky.At(sky.Outlook.Steps[step].Start);
        return RainSay.Clock(sky.Locale, at);
    }

    /// <summary>The small bars at a row's end and a tile's foot: the same quarters on the same scale.</summary>
    public static IReadOnlyList<RainBar> Small(RainOutlook outlook, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(outlook);
        var top = Math.Max(Top, outlook.Steps.Select(s => s.Millimetres).DefaultIfEmpty(0).Max() * Air);
        return Bars(outlook.Steps, width, height, height, top, (width / RainRules.WindowSteps) - Dash);
    }

    private static IReadOnlyList<RainBar> Bars(IReadOnlyList<RainStep> steps, double width, double foot, double room, double top, double bar)
    {
        var slot = width / RainRules.WindowSteps;
        return
        [
            .. steps.Take(RainRules.WindowSteps).Select((s, i) => RainRules.IsWet(s.Millimetres)
                ? new RainBar((i * slot) + ((slot - bar) / 2), bar, Math.Min(foot, Math.Max(LeastWet, s.Millimetres / top * room)), Dry: false)
                : new RainBar((i * slot) + ((slot - bar) / 2), bar, Dash, Dry: true)),
        ];
    }
}
