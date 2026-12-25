using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.RecycleBin;

/// <summary>
/// [S-21692] The Recycle Bin's answer as the facts the meters' card lays (<see cref="MeterFacts"/>): how much it holds, how many items, and how
/// much of the size Windows allows it that is. A bin has no history: its bar is a level. Pure.
/// </summary>
public static class BinFacts
{
    public static MeterFacts Of(Locale locale, RecycleBinState? state)
    {
        var name = RecycleBinStr.WidgetsC_Location_RecycleBin.Text(locale);
        IReadOnlyList<string> brief = [RecycleBinStr.RecycleBin_Short.Text(locale)];
        if (state is not { } bin)
        {
            return new MeterFacts(name, new MeterWord("--"))
            {
                ShortTitles = brief,
                Role = ColourRole.TextSecondary,
                Contexts = [MeterWording.FromString(RecycleBinStr.RecycleBin_Counting.Text(locale))],
                Bare = true,
                Tooltip = name,
            };
        }

        var share = bin.Share;
        var facts = new MeterFacts(name, Figure(locale, bin))
        {
            ShortTitles = brief,
            Role = bin.IsEmpty ? ColourRole.TextSecondary : MeterWarning.Figure(MeterPressures.For(PressureScale.Usage, share), available: true),
            Share = share,
            Level = true,
            Regions = MeterPressures.Sections(PressureScale.Usage),
            Tooltip = RecycleBinState.Tooltip(locale, name, bin),
        };
        return bin.IsEmpty ? facts : facts with
        {
            Detail = new MeterWord(RecycleBinStr.RecycleBin_Items.Plural(locale, bin.Items), Held: RecycleBinStr.RecycleBin_Items.Plural(locale, 888)),
        };
    }

    /// <summary>"1.2 GB"; an empty bin's is the word, never "0 B".</summary>
    private static MeterWord Figure(Locale locale, RecycleBinState bin)
        => bin.IsEmpty ? new MeterWord(RecycleBinStr.RecycleBin_EmptyWord.Text(locale))
            : MeterWord.Of(Formatting.Bytes(locale, bin.Bytes)) with { Held = LocaleFormat.Integer(locale, 888), HeldUnit = ReadoutRules.Split(Formatting.Bytes(locale, 888L << 20)).Unit };
}
