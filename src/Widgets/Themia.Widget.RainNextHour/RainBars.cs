using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Widget.RainNextHour;

/// <summary>A quarter hour: a bar, or (<paramref name="Dry"/>) a dash.</summary>
public readonly record struct RainBar(double Left, double Width, double Height, bool Dry);

/// <summary>What the graph draws in one size; <paramref name="Moderate"/>: where moderate rain begins (null: not drawn).</summary>
public sealed record RainPlot(IReadOnlyList<RainBar> Bars, double? Moderate, IReadOnlyList<AnswerLabel> Labels);

/// <summary>[S-21203] The eight quarters as bars on a fixed scale, so a drizzle never draws as a downpour. Pure.</summary>
public static class RainBars
{
    /// <summary>The scale's top in a quarter hour: 3 mm an hour. Only heavier rain raises it, with <see cref="Air"/> over it.</summary>
    public const double Top = 0.75, Air = 1.1;

    /// <summary>Moderate rain in a quarter hour: 2.5 mm an hour ([S-5123]).</summary>
    public const double Moderate = 2.5 / 4;

    /// <summary>A bar's most width, the least room between two, the least a wet quarter and a dry one stand high.</summary>
    public const double Widest = 24, Gap = 6, LeastWet = 4, Dash = 2;

    /// <summary>From this height on the line of moderate rain and its word have their room.</summary>
    public const double Tall = 74;

    /// <summary>From this width a word stands under every second quarter; under it one every hour.</summary>
    private const double Roomy = 260;

    public static RainPlot Of(RainSky sky, double width, double height, double foot)
    {
        ArgumentNullException.ThrowIfNull(sky);
        var steps = sky.Outlook.Steps;
        var slot = width / RainRules.WindowSteps;
        var most = steps.Select(s => s.Millimetres).DefaultIfEmpty(0).Max();
        var top = Math.Max(Top, most * Air);
        var wet = RainRules.IsWet(most);
        var tall = wet && height >= Tall * Math.Max(1, FamilyType.TextScale);
        var word = AnswerType.Caption.LineHeight + FamilySpace.LeastInset;

        // The word stands over its line whole, so that line is never higher than the word needs.
        var room = Math.Max(LeastWet, tall ? Math.Min(foot - FamilySpace.S1, (foot - word) * top / Moderate) : foot - FamilySpace.S1);
        var step = width < Roomy ? 4 : 2;
        return new(
            Bars(steps, width, foot, room, top, Math.Min(Widest, slot - Gap)),
            tall ? Math.Round(foot - (Moderate / top * room)) : null,
            [.. Enumerable.Range(0, steps.Count).Where(i => i % step == 0).Select(i => new AnswerLabel(
                HourGraphRules.X(i, RainRules.WindowSteps, width),
                i == 0 ? AnswerSay.Now(sky.Locale) : Mark(sky, i),
                Now: i == 0))]);
    }

    /// <summary>A quarter's own start: "11:30 AM".</summary>
    private static string Mark(RainSky sky, int step)
    {
        var at = sky.At(sky.Outlook.Steps[step].Start);
        return LocaleFormat.Time(sky.Locale, at);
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
