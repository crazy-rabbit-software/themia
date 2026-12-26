using System.Globalization;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Settings;

/// <summary>[S-20124] What a moment's input asks for.</summary>
public enum MomentParts
{
    /// <summary>A day.</summary>
    Date,

    /// <summary>A time of day.</summary>
    Time,

    /// <summary>A day and a time of it, one moment in one row.</summary>
    Both,
}

/// <summary>
/// [S-20124] A day, a time of day or both (owner, 2026-12-22: "in Countdown widget the time and date have to be entered
/// manually without having the option of a date selector or time selector. this should not be"): a box at the row's end that
/// says it as the user's formats write it and takes it typed, and a selector opened in the row's card, a calendar and
/// a clock dial. <see cref="Set"/> gets the day and the time picked, null for a part it does not ask for (both
/// null: cleared, where <see cref="AllowEmpty"/>).
/// </summary>
public sealed record SettingsMoment(string Key, string Text, string? Glyph, MomentParts Parts, DateOnly? Date, TimeOnly? Time, Action<DateOnly?, TimeOnly?> Set) : SettingsLine(Key)
{
    /// <summary>[S-11751] What its box says in place of its value (Mixed); null for that.</summary>
    public string? ValueText { get; init; }

    /// <summary>An emptied box is kept (the moment cleared); else what holds is put back.</summary>
    public bool AllowEmpty { get; init; }

    /// <summary>[S-24011] The minutes its dial goes by (1, or 15 for a quarter of an hour).</summary>
    public int Step { get; init; } = 1;

    /// <summary>[S-24011] The span this time is one end of; null for a time alone.</summary>
    public MomentSpan? Span { get; init; }

    /// <summary>What it says: the moment in the user's formats, null while nothing is set.</summary>
    public string? Value => ValueText ?? MomentEntry.Shown(Parts, Date, Time);

    /// <summary>A day alone.</summary>
    public static SettingsMoment Day(string key, string text, string? glyph, DateOnly? day, Action<DateOnly> set)
    {
        ArgumentNullException.ThrowIfNull(set);
        return new SettingsMoment(key, text, glyph, MomentParts.Date, day, null, (picked, _) => Changed(picked, day, set));
    }

    /// <summary>A time of day alone.</summary>
    public static SettingsMoment TimeOfDay(string key, string text, string? glyph, TimeOnly? time, Action<TimeOnly> set)
    {
        ArgumentNullException.ThrowIfNull(set);
        return new SettingsMoment(key, text, glyph, MomentParts.Time, null, time, (_, picked) => Changed(picked, time, set));
    }

    /// <summary>A day and a time of it.</summary>
    public static SettingsMoment Both(string key, string text, string? glyph, DateTime? moment, Action<DateTime> set)
    {
        ArgumentNullException.ThrowIfNull(set);
        return new SettingsMoment(key, text, glyph, MomentParts.Both, moment is { } d ? DateOnly.FromDateTime(d) : null, moment is { } t ? TimeOnly.FromDateTime(t) : null, (day, time) =>
        {
            if (day is { } onDay && time is { } at)
            {
                Changed(onDay.ToDateTime(at), moment, set);
            }
        });
    }

    /// <summary>What holds already is not stored again.</summary>
    private static void Changed<T>(T? picked, T? held, Action<T> set)
        where T : struct
    {
        if (picked is { } value && !EqualityComparer<T?>.Default.Equals(picked, held))
        {
            set(value);
        }
    }
}

/// <summary>
/// [S-24011] A time that is one end of a span and may take the other along. While its dial is open the other end is moved from where it stood as the
/// dial opened, never from where the last touch left it: on a 12-hour clock six in the evening is picked as six, then PM, and six in the morning on
/// the way there changes nothing for good.
/// </summary>
/// <param name="Read">The time and the other end as they hold now.</param>
/// <param name="Restore">Puts the other end back without storing; a pick follows.</param>
public sealed record MomentSpan(Func<(TimeOnly Time, TimeOnly Other)> Read, Action<TimeOnly> Restore)
{
    /// <summary>
    /// Runs <paramref name="set"/> for a pick of the dial. <paramref name="kept"/> is what the last pick returned, null for the dial's first; one that
    /// no longer fits (the other end was set elsewhere since) is let go.
    /// </summary>
    public string Pick(string? kept, Action set)
    {
        ArgumentNullException.ThrowIfNull(set);
        var other = Read().Other;
        var stood = kept?.Split('|') is [var was, var left] && left == Text(other) ? TimeOnly.ParseExact(was, Written, CultureInfo.InvariantCulture) : other;
        if (stood != other)
        {
            Restore(stood);
        }

        set();
        return Text(stood) + "|" + Text(Read().Other);
    }

    private const string Written = "HH:mm";

    private static string Text(TimeOnly time) => time.ToString(Written, CultureInfo.InvariantCulture);
}

/// <summary>[S-20124] A moment's input as pure rules: what its box says, how it is typed, what a pick and a key come to.</summary>
public static class MomentEntry
{
    /// <summary>The moment in the user's formats ("24 Dec 2026", "18:30", both); null while a part it asks for is missing.</summary>
    public static string? Shown(MomentParts parts, DateOnly? date, TimeOnly? time)
    {
        var day = date is { } d ? LocaleFormat.Date(d, DateStyle.Medium) : null;
        var at = time is { } t ? LocaleFormat.Time(t) : null;
        return parts switch
        {
            MomentParts.Date => day,
            MomentParts.Time => at,
            _ => day is null ? null : at is null ? day : day + ", " + at,
        };
    }

    /// <summary>The moment as the box holds it while it is typed into, read back by <see cref="Read"/> whatever the language ("2026-12-24 18:30").</summary>
    public static string Typable(MomentParts parts, DateOnly? date, TimeOnly? time)
    {
        var day = date is { } d ? TypedTime.DateText(d) : string.Empty;
        var at = time is { } t ? t.ToString("HH:mm", CultureInfo.InvariantCulture) : string.Empty;
        return parts switch
        {
            MomentParts.Date => day,
            MomentParts.Time => at,
            _ => (day + " " + at).Trim(),
        };
    }

    /// <summary>
    /// What <paramref name="typed"/> says: a day, a time or both ("2026-12-24 18:30", "24.12.2026 6:30 pm"), a part of both left
    /// out as it was held (a day typed alone keeps its time, midnight where there is none; a time alone its day). Null where it
    /// does not read, or where a time has no day to fall on.
    /// </summary>
    public static (DateOnly? Date, TimeOnly? Time)? Read(MomentParts parts, string? typed, DateOnly? heldDate, TimeOnly? heldTime)
    {
        static TimeOnly? At(string text) => TypedTime.TimeOfDay(text) is { } minutes ? TimeOnly.MinValue.AddMinutes(minutes) : null;

        var words = (typed ?? string.Empty).Trim();
        switch (parts)
        {
            case MomentParts.Date:
                return TypedTime.Date(words) is { } day ? (day, null) : null;
            case MomentParts.Time:
                return At(words) is { } time ? (null, time) : null;
        }

        if (TypedTime.Date(words) is { } dayAlone)
        {
            return (dayAlone, heldTime ?? TimeOnly.MinValue);
        }

        for (var i = words.IndexOf(' ', StringComparison.Ordinal); i >= 0; i = words.IndexOf(' ', i + 1))
        {
            if (TypedTime.Date(words[..i].TrimEnd(',')) is { } onDay && At(words[(i + 1)..]) is { } at)
            {
                return (onDay, at);
            }
        }

        return heldDate is { } kept && At(words) is { } timeAlone ? (kept, timeAlone) : null;
    }

    /// <summary>Why a typed text cannot be kept, by what it was to be.</summary>
    public static string Refusal(MomentParts parts) => parts switch
    {
        MomentParts.Date => Str.SettingsPages_Moment_DateRefused.Text(),
        MomentParts.Time => Str.SettingsPages_Moment_TimeRefused.Text(),
        _ => Str.SettingsPages_Moment_BothRefused.Text(),
    };

    /// <summary>
    /// The day <paramref name="key"/> moves to from <paramref name="day"/> in the month's grid: Left and Right a day
    /// (<paramref name="mirrored"/>: the other way), Up and Down a week, Page Up and Page Down a month, Home and End the week's
    /// first and last. Null for a key that moves nothing or off the calendar.
    /// </summary>
    public static DateOnly? Move(DateOnly day, MomentKey key, Themia.Core.Model.WeekStartDay start, bool mirrored = false)
    {
        try
        {
            return key switch
            {
                MomentKey.Left => day.AddDays(mirrored ? 1 : -1),
                MomentKey.Right => day.AddDays(mirrored ? -1 : 1),
                MomentKey.Up => day.AddDays(-7),
                MomentKey.Down => day.AddDays(7),
                MomentKey.PageUp => day.AddMonths(-1),
                MomentKey.PageDown => day.AddMonths(1),
                MomentKey.Home => CalendarDays.StartOfWeek(day, start),
                MomentKey.End => CalendarDays.StartOfWeek(day, start).AddDays(6),
                _ => null,
            };
        }
        catch (ArgumentOutOfRangeException)
        {
            // ignore: past the calendar's first or last day there is nowhere to go; the key moves nothing.
            return null;
        }
    }

    /// <summary>An hour as the dial says it: "07", or "12" for midnight and noon and "7" on a 12-hour clock.</summary>
    public static string HourText(int hour, bool use24)
        => use24 ? hour.ToString("00", CultureInfo.InvariantCulture) : (hour % 12 == 0 ? 12 : hour % 12).ToString(CultureInfo.InvariantCulture);

    /// <summary>The time with its hour picked, its minutes kept (none yet: the full hour).</summary>
    public static TimeOnly WithHour(TimeOnly? held, int hour) => new(hour, held?.Minute ?? 0);

    /// <summary>The time with its minutes picked, its hour kept (none yet: midnight's).</summary>
    public static TimeOnly WithMinute(TimeOnly? held, int minute) => new(held?.Hour ?? 0, minute);

    /// <summary>The time moved to the morning or the afternoon.</summary>
    public static TimeOnly WithHalf(TimeOnly? held, bool pm) => new((held?.Hour % 12 ?? 0) + (pm ? 12 : 0), held?.Minute ?? 0);
}

/// <summary>[S-20124] The keys that move through a month's days.</summary>
public enum MomentKey
{
    Left,
    Right,
    Up,
    Down,
    PageUp,
    PageDown,
    Home,
    End,
}
