using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.Drive;

/// <summary>[S-21454] A drive's answer as the facts the meters' card lays (<see cref="MeterFacts"/>). A drive has no history: its bars are its used share ([S-22605]). Pure.</summary>
public static class DriveFacts
{
    public static MeterFacts Of(Locale locale, DriveAnswer answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        IReadOnlyList<string> brief = answer.ShortTitle == answer.Title ? [] : [answer.ShortTitle];
        if (answer.Used is not { } used)
        {
            return new MeterFacts(answer.Title, new MeterWord("--"))
            {
                ShortTitles = brief,
                Role = ColourRole.TextSecondary,
                Contexts = Worded(answer.Why),
                Bare = true,
                Tooltip = ReadingTexts.Values([answer.Title, answer.Why[0]]),
            };
        }

        // Every live figure at its widest, so the card's form never follows it: three digits free.
        var most = Widest(locale);
        return new MeterFacts(answer.Title, MeterWords.ShareFigure(locale, used))
        {
            ShortTitles = brief,
            Role = answer.Warning ?? ColourRole.TextPrimary,

            // [S-22605] As the memory beside it: how full, then what is free. Its bars are what is used.
            ShareName = DriveStr.Drive_Used_Alone.Text(locale),
            Meaning = Strings.Get(locale, Str.Details_Drive_Used),
            Share = used,
            Level = true,
            Regions = MeterPressures.Sections(PressureScale.Usage),
            Contexts = [new MeterWording(answer.Lead, DriveStr.Drive_Lead_Free.Format(locale, ("space", most)))],
            Tooltip = ReadingTexts.Values([answer.Title, answer.Lead, answer.Whole, answer.Taken]),
        };
    }

    /// <summary>The widest a drive's room is written ("888 MB", its widest unit; [S-21450]).</summary>
    private static string Widest(Locale locale) => DriveAnswer.Space(locale, 888UL << 20);

    private static IReadOnlyList<MeterWording> Worded(IReadOnlyList<string> wordings) => [.. wordings.Select(MeterWording.FromString)];
}
