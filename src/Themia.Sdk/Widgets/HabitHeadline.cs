using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Habits;

/// <summary>
/// [S-20830] What the habit widgets say in a card too small for one row or one week of them: how many of the list's habits are
/// done in the current period, one item on the row base. Pure.
/// </summary>
public static class HabitHeadline
{
    /// <summary>[S-20830] Its parts: the lead, the widget's name over the period, the count.</summary>
    public static ItemShape Shape { get; } = ItemShape.Device with { Bar = false, Even = false };

    /// <summary>[S-20830] The widest its count gets, all of <paramref name="count"/> done: it never moves as habits are ticked.</summary>
    public static ReadoutText Widest(Locale locale, int count) => new(LocaleFormat.Integer(locale, count), Of(locale, count));

    /// <summary>[S-20830] The item: <paramref name="name"/> with <paramref name="glyph"/>, <paramref name="done"/> of <paramref name="count"/> in <paramref name="period"/> ("today").</summary>
    public static Item Item(Locale locale, string glyph, string name, string period, int done, int count) => new(
        "habits",
        name,
        new ItemLead(glyph, ColourRole.TextPrimary),
        period,
        ItemEnd.Reading(LocaleFormat.Integer(locale, done), Of(locale, count)),
        Tooltip: $"{name} · {period}: {LocaleFormat.Integer(locale, done)}{Of(locale, count)}");

    private static string Of(Locale locale, int count) => "/" + LocaleFormat.Integer(locale, count);
}
