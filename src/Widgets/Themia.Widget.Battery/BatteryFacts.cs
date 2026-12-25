using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.Battery;

/// <summary>[S-21446] The battery's answer as the facts the meters' card lays (<see cref="MeterFacts"/>). Pure.</summary>
public static class BatteryFacts
{
    /// <summary>Its name; it has no shorter one: where it does not fit, the figure stands alone.</summary>
    public static IReadOnlyList<string> Titles(Locale locale) => [BatteryStr.Widget_Battery_Label.Text(locale)];

    /// <param name="span">What the charge did over the config's span.</param>
    public static MeterFacts Of(Locale locale, BatteryAnswer answer, BatteryWords words, MeterSpan span)
    {
        ArgumentNullException.ThrowIfNull(answer);
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(span);
        var titles = Titles(locale);
        if (answer.Percent is not { } percent)
        {
            return new MeterFacts(titles[0], new MeterWord("--"))
            {
                Role = ColourRole.TextSecondary,
                Contexts = Worded(words.Context, words.Context),
                Bare = true,
                Tooltip = ReadingTexts.Values([titles[0], words.Context[0]]),
            };
        }

        var widest = words.Widest;
        var change = BatteryCourse.Change(span, answer.Standing == BatteryStanding.Charging);
        var asides = change is { } moved ? MeterWords.During(locale, span, Moved(locale, moved))[0].Text : string.Empty;
        return new MeterFacts(titles[0], MeterWords.ShareFigure(locale, percent / 100.0))
        {
            Role = answer.Warning ?? ColourRole.TextPrimary,
            Share = percent / 100.0,
            Contexts = answer.Ahead is null ? Worded(words.Context, widest.Context) : Worded(words.Small, widest.Small),
            // [S-22609] The last fifth, while it is not charging.
            Regions = answer.Standing == BatteryStanding.Charging ? [] : [new(0, BatteryAnswer.Low / 100.0, ColourRole.Critical)],
            Hover = asides,
            Plot = ChargeCourse.Plot(percent / 100.0, answer.Ahead, answer.Standing == BatteryStanding.Charging, span),
            Tooltip = ReadingTexts.Values([titles[0], words.Lead.Text, words.Share, words.Context[0], asides]),
        };
    }

    /// <summary>"13% used", held at a whole charge.</summary>
    private static MeterWording Moved(Locale locale, BatteryChange change)
    {
        string Say(int percent) => (change.Gained ? BatteryStr.Battery_Aside_Gained : BatteryStr.Battery_Aside_Used).Format(locale, ("percent", LocaleFormat.Percent(locale, percent)));
        return new(Say(change.Percent), FigureTemplate.Of(Say(100)));
    }

    /// <summary>Each wording held at the widest it can become.</summary>
    private static IReadOnlyList<MeterWording> Worded(IReadOnlyList<string> wordings, IReadOnlyList<string> widest)
        => [.. wordings.Zip(widest, static (text, held) => new MeterWording(text, FigureTemplate.Of(held)))];
}
