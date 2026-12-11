using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Alarm;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-18705] The alarm as one item on the bases (WR-59, WR-63): the alarm glyph, its name ("Wake up"), what it is doing or
/// repeats on ("Weekdays", "Ringing", "Snoozed until 6:54 AM") as its second line, the alarm's time as its value (the meridiem
/// its unit, [S-4628]), no bar, no gauge. Its one control is its switch; while it rings Snooze and Dismiss stand there, while it
/// waits out a snooze Dismiss.
/// </summary>
public static class AlarmFace
{
    /// <summary>The widest time of day in either clock: every figure an 8.</summary>
    public const string WidestTime = "88:88";

    /// <summary>
    /// [S-4628] A time of day as the value draws it: the figures, and the meridiem after them as its
    /// unit with the space that stood between ("6:45 AM" is "6:45" and " AM"). A time whose last word
    /// holds a figure, or that has no space ("06:45", a meridiem written first), is all value.
    /// </summary>
    public static (string Value, string Unit) Split(string? time)
    {
        if (string.IsNullOrEmpty(time))
        {
            return (string.Empty, string.Empty);
        }

        var space = time.LastIndexOfAny([' ', ' ', ' ']);
        if (space <= 0 || space == time.Length - 1 || time[(space + 1)..].Any(char.IsDigit) || !char.IsDigit(time[space - 1]))
        {
            return (time, string.Empty);
        }

        return (time[..space], time[space..]);
    }

    /// <summary>The widest value it is sized on: every figure an 8, the language's meridiem (WR-51: one value width).</summary>
    public static ReadoutText Worst(string unit) => new(WidestTime, unit, LineUnder: true, OneReadout: true);

    /// <summary>
    /// [S-11301] The meridiem the value is sized on: the wider of the language's AM and PM where its clock
    /// writes one ("7:00 AM"), none where it is a 24-hour clock, so the card does not move with the time.
    /// </summary>
    public static string Unit(Locale locale)
    {
        var (_, unit) = Split(LocaleFormat.Time(locale, new TimeOnly(7, 0)));
        if (unit.Length == 0)
        {
            return string.Empty;
        }

        var (am, pm) = (LocaleFormat.Am(locale), LocaleFormat.Pm(locale));
        return " " + (HeroFit.Ems(pm) > HeroFit.Ems(am) ? pm : am);
    }

    /// <summary>[S-18705] Its item's parts: the lead, the hint, the time; no bar; one control's slot (two while it rings).</summary>
    public static ItemShape Shape { get; } = new(Lead: true, Subtitle: true, End: true, Bar: false, Note: false, Reading: true, BarAt: ItemBarAt.Value, Controls: 1);

    /// <summary>[S-18705] The words its slot may hold: Snooze and Dismiss while it rings.</summary>
    public static IReadOnlyList<string> Words(Locale locale) => [Strings.Get(locale, Str.Alarm_Snooze), Strings.Get(locale, Str.Alarm_Dismiss)];

    /// <summary>
    /// [S-18705] Its card: its base's (<see cref="BaseStyles.Sizing"/>) with the switch or the ring's two answers beside the
    /// texts; the thin row holds two squares (as wide as the switch).
    /// </summary>
    public static WidgetSizing Sizing(AlarmConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        var on = config.OnBase;
        var plan = config.Plan;
        var at = new DateTime(2026, 1, 5, 12, 0, 0, DateTimeKind.Utc);
        var hints = new[]
        {
            new AlarmStatus(AlarmPhase.Off), new AlarmStatus(AlarmPhase.Ringing), new AlarmStatus(AlarmPhase.Snoozed, Until: at.AddHours(10).AddMinutes(58)),
            new AlarmStatus(AlarmPhase.Set, at.AddDays(1)),
        }.Select(s => AlarmWords.Hint(locale, s, plan, at, TimeZoneInfo.Utc));
        var lines = ItemLayout.WidestLine([AlarmWords.Name(locale, config), .. hints]);
        var shape = on == ItemBase.Thin ? Shape with { Controls = 2 } : Shape;
        return BaseStyles.Sizing(on, shape, lines, ItemLayout.ValueWidth(Worst(Unit(locale))), new GaugeSpec(Worst(Unit(locale))), Words(locale), aSwitch: true);
    }

    /// <summary>
    /// [S-18705] Its controls in <paramref name="status"/>: ringing Snooze (the primary) and Dismiss; snoozed Dismiss;
    /// else its switch, on as the alarm is.
    /// </summary>
    public static IReadOnlyList<ItemControl> ControlsOf(Locale locale, AlarmStatus status, AlarmConfig config, Action toggle, Action snooze, Action dismiss)
    {
        ArgumentNullException.ThrowIfNull(config);
        var dismissing = new ItemControl(Glyphs.Dismiss, Strings.Get(locale, Str.Alarm_Dismiss), dismiss);
        return status.Phase switch
        {
            AlarmPhase.Ringing => [new ItemControl(AlarmModule.Glyph, Strings.Get(locale, Str.Alarm_Snooze), snooze), dismissing],
            AlarmPhase.Snoozed => [dismissing],
            _ => [new ItemControl(AlarmModule.Glyph, (config.On ? AlarmStr.Alarm_SwitchOff : AlarmStr.Alarm_SwitchOn).Format(locale, ("name", AlarmWords.Name(locale, config))), toggle, On: config.On)],
        };
    }

    /// <summary>
    /// [S-18705] Its one item: the name, the hint, the time (off: secondary, [S-4628]: there, not set), its controls.
    /// </summary>
    public static Item Item(Locale locale, AlarmConfig config, AlarmStatus status, DateTime utc, TimeZoneInfo zone, IReadOnlyList<ItemControl> controls)
    {
        ArgumentNullException.ThrowIfNull(config);
        var time = AlarmWords.Time(locale, config.Plan);
        var (value, unit) = Split(time);
        var role = status.Phase == AlarmPhase.Off ? ColourRole.TextSecondary : ColourRole.TextPrimary;
        var name = AlarmWords.Name(locale, config);
        return new Item(
            "alarm",
            name,
            new ItemLead(AlarmModule.Glyph, status.Phase == AlarmPhase.Ringing ? ColourRole.Accent : ColourRole.TextSecondary),
            AlarmWords.Hint(locale, status, config.Plan, utc, zone),
            new ItemEnd(ItemEndKind.Reading, value, unit, role),
            Tooltip: $"{name} {time}")
        {
            Controls = controls,
        };
    }
}
