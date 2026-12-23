namespace Themia.Sdk.Kit;

/// <summary>
/// [S-7000] One row's worth of a source's data, already validated and cut to its bounds
/// (<see cref="KitItems.Clean"/>): the one shape every list widget built on the kit draws. Plain
/// text only: a title is never markup, a link is never a command.
/// </summary>
/// <param name="Id">Stable across refreshes: the keyboard cursor and the menus follow it.</param>
/// <param name="Title">The headline; empty is the spec's "Untitled" sentence.</param>
/// <param name="Subtitle">One line: the site, the sender, the repository.</param>
/// <param name="Preview">Wraps to the plan's preview lines.</param>
/// <param name="Lead">What leads the row (an icon, the site's own icon, a dot).</param>
/// <param name="When">Drawn per the spec's <see cref="KitTime"/>.</param>
/// <param name="Tone">The row's accent: unread, failing, overdue.</param>
/// <param name="Emphasis">Unread or "needs you": the title in the strong body style.</param>
/// <param name="Badges">Short labels after the title ("Draft", "3").</param>
/// <param name="Link">The primary open target: a web address the item rules accepted.</param>
/// <param name="Group">The group the row is in; its heading is drawn by the kit.</param>
/// <param name="Tooltip">The row's hover text, when the spec writes one (whom a message is from, its date); else its link.</param>
/// <param name="Schedule">[S-7036] A scheduled item's time column and details (the agenda's look).</param>
/// <param name="Due">[S-7037] The day an item of the check look is due, in its words.</param>
/// <param name="Value">[S-7072] A reading drawn as the row's value in place of its time (a battery's level), in the item's tone.</param>
/// <param name="Search">[S-20452] What the head's search reads instead of the title and the subtitle, for an item that draws less (or
/// other words) than it holds: whole, never cut to a bound, never drawn or logged. Null: the title and the subtitle.</param>
/// <param name="SmallSubtitle">[S-20530] The subtitle small where a density's row draws it on the title's line (<c>Item.SmallSubtitle</c>).</param>
public sealed record KitItem(
    string Id,
    string Title,
    string? Subtitle = null,
    string? Preview = null,
    KitLead Lead = default,
    KitWhen? When = null,
    KitTone Tone = KitTone.Neutral,
    bool Emphasis = false,
    IReadOnlyList<KitBadge>? Badges = null,
    Uri? Link = null,
    KitGroup? Group = null,
    string? Tooltip = null,
    KitSchedule? Schedule = null,
    KitDue? Due = null,
    string? Value = null,
    string? Search = null,
    bool SmallSubtitle = false);

/// <summary>
/// [S-7036] What a scheduled item's row shows beside its title, written by the source's rules: the
/// time column (the start over the end, or a word such as "All day" or "Now" in the strong step, or
/// the item's lead glyph when it has no time), the span the narrow row writes under the title, where
/// and who, a note that always takes the second line (a birthday), and the calendar's own colour.
/// </summary>
/// <param name="Start">The time column's first line; null for the lead glyph instead.</param>
/// <param name="End">Its second line (the end), shown where rows have two lines.</param>
/// <param name="Strong">The start in the strong step (an event under way).</param>
/// <param name="Word">The start is a word, which trims, not a clock, which is never cut.</param>
/// <param name="Span">The time as one phrase ("10:30–11:30"), for the line under the title on a narrow row.</param>
/// <param name="Mark">The stripe's colour, "#RRGGBB", the user's for its calendar; null for the item's tone or none.</param>
public sealed record KitSchedule(
    string? Start,
    string? End = null,
    bool Strong = false,
    bool Word = false,
    string? Span = null,
    string? Where = null,
    string? Who = null,
    string? Note = null,
    string? Mark = null);

/// <summary>What leads a row. <see cref="KitLeadKind.Icon"/> names a <see cref="KitIcon"/>; <see cref="KitLeadKind.SiteIcon"/> a web address whose site's own icon it is.</summary>
public readonly record struct KitLead(KitLeadKind Kind, string? Value = null, KitTone Tone = KitTone.Neutral)
{
    public static KitLead None => default;

    /// <summary>[S-1304] The site's own icon for <paramref name="link"/> (a globe until it arrives, or when the site has none).</summary>
    public static KitLead Site(Uri link) => new(KitLeadKind.SiteIcon, link.AbsoluteUri);

    /// <summary>[S-7037] The check: done or not, its ring in <paramref name="tone"/> while open (a late item's critical).</summary>
    public static KitLead Check(bool done, KitTone tone = KitTone.Neutral) => new(KitLeadKind.Check, done ? CheckDone : null, tone);

    /// <summary>The value of a done check.</summary>
    public const string CheckDone = "done";

    /// <summary>Whether this lead is a check that is done.</summary>
    public bool IsDone => Kind == KitLeadKind.Check && Value == CheckDone;
}

public enum KitLeadKind
{
    None,
    Icon,
    Initials,
    SiteIcon,
    StatusDot,

    /// <summary>[S-7037] The item's check: a ring, or a filled tick when done; a click toggles it.</summary>
    Check,
}

/// <summary>A short label after the title: "Draft", a count, a label's name.</summary>
public readonly record struct KitBadge(string Text, KitTone Tone = KitTone.Neutral);

/// <summary>The accents a kit row may carry; the App maps each to a theme brush, never a colour.</summary>
public enum KitTone
{
    Neutral,
    Accent,
    Success,
    Caution,
    Critical,
}

/// <summary>How an item's <see cref="KitWhen"/> is written (always through <see cref="Localization.LocaleFormat"/>).</summary>
public enum KitTime
{
    None,

    /// <summary>[S-1302] "Just now", "5 min. ago" for a week, then the date ("Mar 4", with the year once it is not this year's).</summary>
    Age,

    /// <summary>The clock time ("10:42").</summary>
    Clock,

    /// <summary>The day ("Mar 4").</summary>
    Date,

    /// <summary>[S-548] An age in a list's few characters: "now", "5m", "3h", "2d", then the date ("Sep 28").</summary>
    Compact,

    /// <summary>[S-548] A table's time: the clock time today, the weekday within the week, then the date.</summary>
    Stamp,
}

/// <summary>
/// [S-7001] An instant, or a day without a time (a due date, an all-day event): exactly one of the
/// two. A day is never turned into midnight UTC, so "due today" does not move with the time zone.
/// </summary>
public readonly record struct KitWhen
{
    private KitWhen(DateTimeOffset? at, DateOnly? day)
    {
        At = at;
        Day = day;
    }

    public DateTimeOffset? At { get; }

    public DateOnly? Day { get; }

    public static KitWhen Instant(DateTimeOffset at) => new(at, null);

    public static KitWhen OnDay(DateOnly day) => new(null, day);
}

/// <summary>
/// A group: a day (its heading written by the kit) or a named key whose heading the rules give (a
/// repository, a project).
/// </summary>
/// <param name="Selected">[S-3622] The group stands out (the day selected on the view): its heading in the accent.</param>
public readonly record struct KitGroup(string Key, string? Heading = null, DateOnly? Day = null, bool Selected = false);

/// <summary>
/// The line above a list ("main · checks passing"). <paramref name="Fraction"/> draws the thin
/// progress band under it; never a control.
/// </summary>
public sealed record KitSummary(string Text, string? Detail = null, double? Fraction = null, KitTone Tone = KitTone.Neutral);

/// <summary>
/// The glyphs a kit item or action may name. A closed set: the App maps each member to a
/// <c>Glyphs</c> entry in one switch (<c>KitIcons</c>), and a test fails on a member without one.
/// </summary>
public enum KitIcon
{
    /// <summary>The action kind's own glyph.</summary>
    Default,
    Open,
    Web,
    Link,
    Copy,
    Refresh,
    Rename,
    Delete,
    Check,
    Feed,
    Mail,
    Task,
    Event,
    Warning,
    Reply,
    MailRead,
    MailUnread,
    Archive,
    Junk,
    Compose,
    Sort,
    Undo,
    Gift,

    /// <summary>[S-7072] A peripheral by kind (a battery list's lead): headphones, mouse, keyboard, phone, controller, pen, watch, any other device.</summary>
    Headphones,
    Mouse,
    Keyboard,
    Phone,
    Gamepad,
    Pen,
    Watch,
    Device,

    /// <summary>[S-7012] The lists that moved onto the kit ([S-7060]): a file's folder, a drive's eject, a notification's dismiss, clearing an entry, a level's mute and reset, an app hidden, an app opened.</summary>
    Folder,
    Eject,
    Dismiss,
    Clear,
    Mute,
    Unmute,
    Reset,
    Hide,
    App,
    Bluetooth,
}
