using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Widget.Battery;

/// <summary>[S-21440] What the battery does now, each with its own words.</summary>
public enum BatteryStanding
{
    /// <summary>The hub has not read it yet.</summary>
    Reading,

    /// <summary>Windows does not answer.</summary>
    Unread,

    /// <summary>This PC has none.</summary>
    None,

    /// <summary>There is one, and Windows does not say how full it is.</summary>
    Unsaid,

    /// <summary>It runs the PC.</summary>
    Draining,

    /// <summary>It takes charge.</summary>
    Charging,

    /// <summary>Plugged in and full.</summary>
    Full,

    /// <summary>Plugged in, held under full (a vendor's limit), taking nothing.</summary>
    Held,
}

/// <summary>
/// [S-21440] The battery's answer to "how long do I have?": what it does, how full it is, and the time to empty or to full where
/// Windows or the pack gives one. <see cref="Ahead"/> is null where neither does: no time is ever made up. Pure.
/// </summary>
/// <param name="Percent">0..100; null exactly where the standing has no charge to say.</param>
/// <param name="Ahead">Time to empty while draining, to full while charging.</param>
public sealed record BatteryAnswer(BatteryStanding Standing, int? Percent = null, TimeSpan? Ahead = null)
{
    /// <summary>The charge a draining battery warns at: Windows' battery saver comes on at 20 % by default.</summary>
    public const int Low = 20;

    /// <summary>An estimate past two days is noise, not a time (as the pack's own, <see cref="BatteryDetailRules"/>).</summary>
    public static readonly TimeSpan Longest = TimeSpan.FromHours(48);

    /// <summary>The answer from what the hub read; <paramref name="read"/> false before its first reading.</summary>
    public static BatteryAnswer Of(bool read, BatteryPower? power, BatteryPack? pack)
    {
        if (!read)
        {
            return new(BatteryStanding.Reading);
        }

        if (power is not { } now)
        {
            return new(BatteryStanding.Unread);
        }

        if (!now.HasBattery)
        {
            return new(BatteryStanding.None);
        }

        if (now.Percent is not { } percent)
        {
            return new(BatteryStanding.Unsaid);
        }

        if (now.Charging)
        {
            return new(BatteryStanding.Charging, percent, Told(pack is { } charging ? BatteryDetailRules.TimeToFull(charging) : null));
        }

        if (now.OnMains)
        {
            return new(percent >= 99 ? BatteryStanding.Full : BatteryStanding.Held, percent);
        }

        return new(BatteryStanding.Draining, percent, Told(now.Remaining) ?? Told(pack is { } draining ? BatteryDetailRules.TimeToEmpty(draining) : null));
    }

    /// <summary>
    /// [S-21444] The colour of the leading figure and of the track's filled part: Critical at or under <see cref="Low"/> while it is not
    /// charging, else none (the figure stands in the text's own colour, the track in the accent).
    /// </summary>
    public ColourRole? Warning => Percent <= Low && Standing != BatteryStanding.Charging ? ColourRole.Critical : null;

    private static TimeSpan? Told(TimeSpan? estimate) => estimate is { } time && time > TimeSpan.Zero && time <= Longest ? time : null;
}

/// <summary>[S-21441] A sentence and the figures in it, which are read large; the words round them stand small beside them.</summary>
public sealed record BatteryLead(string Text, params IReadOnlyList<string> Figures);

/// <summary>[S-21441] The battery's words in one language, each list from the longest wording to the shortest. Pure.</summary>
/// <param name="zone">The clock's time zone: the end of the battery is said as the clock on this PC will show it.</param>
/// <param name="cycle">How the clock counts: the user's own setting unless said.</param>
public sealed class BatteryWords(Locale locale, BatteryAnswer answer, DateTimeOffset now, TimeZoneInfo zone, HourCycle cycle = HourCycle.Locale)
{
    /// <summary>"3h 41m left", "1h 2m to full"; without an estimate the charge ("78%"), without a charge "--".</summary>
    public BatteryLead Lead => answer.Ahead is { } ahead ? Sentence(ahead, whole: true)
        : answer.Percent is { } percent ? Charge(percent)
        : new("--", "--");

    /// <summary>The lead in a narrow card: "3h 41m", its word under it (<see cref="Under"/>); null where it has no shorter one.</summary>
    public BatteryLead? Short => answer.Ahead is { } ahead ? Sentence(ahead, whole: false) : null;

    /// <summary>
    /// The same sentences at the widest they can become (two digits of hours and of minutes, a whole charge), which the card is laid by: its form
    /// never follows the time left.
    /// </summary>
    public BatteryWords Widest => new(
        locale,
        answer with { Percent = answer.Percent is null ? null : 100, Ahead = answer.Ahead is null ? null : new TimeSpan(22, 58, 0) },
        DateTimeOffset.UnixEpoch,
        TimeZoneInfo.Utc,
        cycle);

    /// <summary>What stands under the short lead: "left, 78%", "to full, 64%", the charge alone where that has no room, then without the charge; empty without an estimate.</summary>
    public IReadOnlyList<string> Under => answer is { Ahead: not null, Percent: { } percent }
        ? [(Charging ? BatteryStr.Battery_Under_ToFull : BatteryStr.Battery_Under_Left).Format(locale, ("percent", LocaleFormat.Percent(locale, percent))), LocaleFormat.Percent(locale, percent), (Charging ? BatteryStr.Battery_Under_ToFullAlone : BatteryStr.Battery_Under_LeftAlone).Text(locale)]
        : [];

    /// <summary>The charge at the end of the lead's line, where the lead is a time; else empty: never the same figure twice.</summary>
    public string Share => answer is { Ahead: not null, Percent: { } percent } ? LocaleFormat.Percent(locale, percent) : string.Empty;

    /// <summary>The line under the lead: when it ends by the clock, in every wording; without an estimate what the battery does or why there is no charge.</summary>
    public IReadOnlyList<string> Context => answer.Ahead is null ? State
        : Charging
            ? [Say(BatteryStr.Battery_Context_FullAt, "time", Clock), Say(BatteryStr.Battery_Context_Full, "time", Clock)]
            : [Say(BatteryStr.Battery_Context_LastsUntil, "time", Clock), Say(BatteryStr.Battery_Context_Until, "time", Clock)];

    /// <summary>The line under the lead where its graph stands beside it and the charge has no place of its own: "78%, until 14:23", "64%, full 11:44".</summary>
    public IReadOnlyList<string> Beside => answer is not { Ahead: not null, Percent: { } percent } ? Context
        : Charging
            ? [Both(BatteryStr.Battery_Beside_Full, percent), LocaleFormat.Percent(locale, percent)]
            : [Both(BatteryStr.Battery_Beside_Until, percent), LocaleFormat.Percent(locale, percent)];

    /// <summary>What stands beside the name where the charge is the figure (the small forms): the time left, in the least room without its words, else the state.</summary>
    public IReadOnlyList<string> Small => answer.Ahead is not { } ahead ? State
        : Charging
            ? [Say(BatteryStr.Battery_Small_FullIn, "time", Length(ahead).Text), Length(ahead).Text]
            : [Sentence(ahead, whole: true).Text, Length(ahead).Text];

    /// <summary>What the far end of the way ahead is: "Empty", "Full"; empty where no way is known.</summary>
    public string End => answer.Ahead is null ? string.Empty : (Charging ? BatteryStr.Battery_End_Full : BatteryStr.Battery_End_Empty).Text(locale);

    /// <summary>The app's one wording of a time ("3h 41m", <see cref="Formatting.Duration(Locale, TimeSpan)"/>), at least a minute; its figures are its digits.</summary>
    public BatteryLead Length(TimeSpan span)
    {
        var text = Formatting.Duration(locale, span < TimeSpan.FromMinutes(1) ? TimeSpan.FromMinutes(1) : span);
        var figures = new List<string>(2);
        for (var i = 0; i < text.Length; i++)
        {
            var from = i;
            while (i < text.Length && char.IsDigit(text[i]))
            {
                i++;
            }

            if (i > from)
            {
                figures.Add(text[from..i]);
            }
        }

        return new(text, figures);
    }

    /// <summary>
    /// The clock at the end of the estimate ("14:23"), in the clock's own zone at that moment; empty from a day on, as a time alone would mean
    /// today or tomorrow: the time left says it, and what would have the clock in it says nothing in the room it is held.
    /// </summary>
    private string Clock
    {
        get
        {
            var ahead = answer.Ahead ?? TimeSpan.Zero;
            var then = TimeZoneInfo.ConvertTime(now + ahead, zone);
            return ahead < TimeSpan.FromDays(1) ? LocaleFormat.Time(locale, TimeOnly.FromDateTime(then.DateTime), cycle) : string.Empty;
        }
    }

    private bool Charging => answer.Standing == BatteryStanding.Charging;

    private IReadOnlyList<string> State => answer.Standing switch
    {
        BatteryStanding.Reading => [Strings.Get(locale, Str.Common_Loading)],
        BatteryStanding.Unread or BatteryStanding.Unsaid => [Strings.Get(locale, Str.Shell_Meter_Unavailable)],
        BatteryStanding.None => [Strings.Get(locale, Str.WidgetsB_Battery_None)],
        BatteryStanding.Charging => [Strings.Get(locale, Str.Details_Battery_Charging)],
        BatteryStanding.Full => [Strings.Get(locale, Str.Details_Battery_Full)],
        BatteryStanding.Held => [Strings.Get(locale, Str.Details_Battery_PluggedIn), BatteryStr.Battery_State_PluggedIn.Text(locale)],
        _ => [Strings.Get(locale, Str.Details_Battery_OnBattery)],
    };

    private BatteryLead Sentence(TimeSpan ahead, bool whole)
    {
        var length = Length(ahead);
        return whole ? length with { Text = Say(Charging ? BatteryStr.Battery_Lead_ToFull : BatteryStr.Battery_Lead_Left, "time", length.Text) } : length;
    }

    private BatteryLead Charge(int percent) => new(LocaleFormat.Percent(locale, percent), LocaleFormat.Integer(locale, percent));

    private string Say(BatteryStr sentence, string name, string value) => value.Length == 0 ? string.Empty : sentence.Format(locale, (name, value));

    /// <summary>The charge and the clock at the end; the charge alone where no clock is said.</summary>
    private string Both(BatteryStr sentence, int percent)
        => Clock is { Length: > 0 } clock ? sentence.Format(locale, ("percent", LocaleFormat.Percent(locale, percent)), ("time", clock)) : LocaleFormat.Percent(locale, percent);
}
