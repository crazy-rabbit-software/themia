using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;

namespace Themia.Widget.HabitHistory;

/// <summary>[S-21940] What the habit history says of its habits' share, every number in the locale's own way. Pure.</summary>
public static class HabitHistoryWords
{
    /// <summary>"59 %".</summary>
    public static string Percent(Locale locale, int percent) => LocaleFormat.Percent(locale, percent);

    /// <summary>"30 days", or as many as there is data for.</summary>
    public static string Window(Locale locale, HabitRecord record, HabitCadence cadence) => HabitPeriods.Units(locale, cadence.Period, record.Held(HabitRecord.Window));

    /// <summary>[S-21944] "30 days" under the share, or, of a list begun in the period it is, "today".</summary>
    public static string Span(Locale locale, HabitRecord record, HabitCadence cadence)
        => record.Held(HabitRecord.Window) == 1 ? HabitPeriods.CurrentNoun(locale, cadence.Period) : Window(locale, record, cadence);

    /// <summary>"59 % in 30 days"; on a list's first day "50 % today". <paramref name="whole"/>: with everything done, as wide as it can become.</summary>
    public static FactValue Phrase(Locale locale, HabitRecord record, HabitCadence cadence, bool whole = false)
    {
        var share = Percent(locale, whole ? 100 : record.Percent());
        return FactValue.Of(Phrase(locale, share, record.Held(HabitRecord.Window), cadence), share);
    }

    private static string Phrase(Locale locale, string share, int held, HabitCadence cadence) => held == 1
        ? HabitHistoryStr.HabitHistory_ShareNow.Format(locale, ("share", share), ("when", HabitPeriods.CurrentNoun(locale, cadence.Period)))
        : HabitHistoryStr.HabitHistory_Share.Format(locale, ("share", share), ("units", HabitPeriods.Units(locale, cadence.Period, held)));

    /// <summary>[S-21933] The figure as a card without a title bar says it: "59 %", "Habits 59 %", "Habits 59 % in 30 days".</summary>
    public static FactValue Say(HabitSays says, Locale locale, HabitRecord record, HabitCadence cadence)
        => Say(says, locale, Percent(locale, record.Percent()), record.Held(HabitRecord.Window), cadence);

    /// <summary>[S-21933] The same as wide as it can become: everything done over the whole window.</summary>
    public static FactValue Most(HabitSays says, Locale locale, HabitCadence cadence) => Say(says, locale, Percent(locale, 100), HabitRecord.Window, cadence);

    private static FactValue Say(HabitSays says, Locale locale, string share, int held, HabitCadence cadence) => says switch
    {
        HabitSays.Figure => FactValue.Of(share, share),
        HabitSays.Named => FactValue.Of(HabitHistoryStr.HabitHistory_Word.Format(locale, ("share", share)), share),
        HabitSays.Phrase => FactValue.Of(HabitHistoryStr.HabitHistory_Word.Format(locale, ("share", Phrase(locale, share, held, cadence))), share),
    };

    /// <summary>[S-21933] <paramref name="said"/> with the subject before it.</summary>
    public static FactValue Named(Locale locale, FactValue said)
    {
        ArgumentNullException.ThrowIfNull(said);
        return FactValue.Of(HabitHistoryStr.HabitHistory_Word.Format(locale, ("share", said.Text)), said.Pieces.First(p => !p.Quiet).Text);
    }

    /// <summary>"59 % in 30 days, as in the 30 before", or with the share it was; the phrase alone while there is no window before. <paramref name="whole"/> as in <see cref="Phrase(Locale, HabitRecord, HabitCadence, bool)"/>.</summary>
    public static FactValue Compared(Locale locale, HabitRecord record, HabitCadence cadence, bool whole = false)
    {
        var share = Percent(locale, whole ? 100 : record.Percent());
        var units = Window(locale, record, cadence);
        return record.Trend switch
        {
            HabitTrend.Same => FactValue.Of(HabitHistoryStr.HabitHistory_ShareSame.Format(locale, ("share", share), ("units", units), ("count", LocaleFormat.Integer(locale, HabitRecord.Window))), share),
            HabitTrend.Other => FactValue.Of(HabitHistoryStr.HabitHistory_ShareBefore.Format(locale, ("share", share), ("units", units), ("before", Percent(locale, record.Before!.Value))), share),
            HabitTrend.None => Phrase(locale, record, cadence, whole),
        };
    }
}
