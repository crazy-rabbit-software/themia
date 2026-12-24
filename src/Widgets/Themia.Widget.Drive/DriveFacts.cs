using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.Drive;

/// <summary>[S-21454] A drive's answer as the facts the meters' card lays (<see cref="MeterFacts"/>). No graph: a drive has no history, its track is its picture. Pure.</summary>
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

        // Every live figure at its widest, so the card's form never follows it: three digits free, a whole share.
        var (most, whole) = (Widest(locale), Formatting.Percent(locale, 1));
        string[] under = [DriveStr.Drive_Under_Free.Format(locale, ("percent", whole)), .. answer.Under.Skip(1)];
        MeterWord Held(MeterWord figure, MeterWord widest) => figure with { Held = widest.Value, HeldUnit = widest.Unit };
        return new MeterFacts(answer.Title, MeterWords.ShareFigure(locale, 1 - used))
        {
            ShortTitles = brief,
            Role = answer.Warning ?? ColourRole.TextPrimary,
            Lead = [Held(MeterWord.In(answer.Lead, answer.Free), MeterWord.In(DriveStr.Drive_Lead_Free.Format(locale, ("space", most)), most))],
            ShortLead = [Held(MeterWord.Of(answer.Free), MeterWord.Of(most))],
            ShortLeadContexts = [.. answer.Under.Zip(under, static (text, widest) => new MeterWording(text, FigureTemplate.Of(widest)))],
            FigureAtEnd = true,

            // The figures all say what is free; a track fills with what is used, as every track does.
            Share = used,
            SmallContexts = [new MeterWording(answer.Lead, DriveStr.Drive_Lead_Free.Format(locale, ("space", most))), answer.Under[^1]],
            SmallKeeps = true,
            Contexts = [answer.Whole],
            Asides = [new MeterWording(answer.Taken, DriveStr.Drive_Context_Used.Format(locale, ("space", most)))],
            AsideStays = true,
            TrackInRow = true,
            TrackInCard = true,
            Programs = [.. answer.Others.Select(d => Row(d) with { Held = most })],
            ProgramsTitles = [DriveStr.Drive_Others_Title.Text(locale), DriveStr.Drive_Others_Short.Text(locale)],
            Tooltip = ReadingTexts.Values([answer.Title, answer.Lead, answer.Whole, answer.Taken, answer.Under[0]]),
        };
    }

    /// <summary>The widest a drive's room is written ("888 MB", its widest unit; [S-21450]).</summary>
    private static string Widest(Locale locale) => DriveAnswer.Space(locale, 888UL << 20);

    /// <summary>Another drive's row; one that fills up warns in its figure and its track, so a row too narrow for the track still says it ([S-20955]).</summary>
    private static MeterRow Row(OtherDrive drive)
    {
        var row = MeterRow.Thing(drive.Name, drive.Free, drive.Letter, drive.Used);
        return drive.Warning is { } warning ? row with { Fact = row.Fact with { BarRole = warning, Values = [.. row.Fact.Values.Select(v => v.In(warning))] } } : row;
    }

    private static IReadOnlyList<MeterWording> Worded(IReadOnlyList<string> wordings) => [.. wordings.Select(MeterWording.FromString)];
}
