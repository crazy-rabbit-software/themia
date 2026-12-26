using Themia.Core.Diagnostics;

namespace Themia.Core.Links;

/// <summary>
/// [S-3300] What widgets on one view can share with each other. A closed set: a topic is a piece of
/// code that publishes and a piece that listens, so it is an enum member, never a string a typo
/// could invent.
/// </summary>
public enum LinkTopicId
{
    /// <summary>[S-3310] The app under the pointer (or the keyboard cursor) in a screen-time widget.</summary>
    HoveredApp = 0,

    /// <summary>[S-3310] The app a screen-time widget was clicked on; sticky.</summary>
    SelectedApp = 1,

    /// <summary>[S-3311] A day picked in a date widget (a calendar); sticky.</summary>
    SelectedDate = 2,

    /// <summary>[S-3311] The days a date widget shows right now (a calendar's month or week); sticky.</summary>
    VisibleRange = 3,

    /// <summary>[S-3623] The calendar event under the pointer in a calendar widget.</summary>
    HoveredEvent = 4,

    /// <summary>[S-11910] A moment in time under the pointer on a history chart, with what the chart is of.</summary>
    HoveredInstant = 5,

    /// <summary>[S-11920] A day under the pointer: a calendar's cell, a forecast's day, a task's due day.</summary>
    HoveredDate = 6,

    /// <summary>[S-11940] A person under the pointer: a contact, a meeting's organiser line.</summary>
    HoveredPerson = 7,

    /// <summary>[S-11945] A file or folder under the pointer, by its full path.</summary>
    HoveredFile = 8,

    /// <summary>[S-11950] A drive under the pointer, by its root.</summary>
    HoveredDrive = 9,

    /// <summary>[S-11955] A Bluetooth device under the pointer, by its address.</summary>
    HoveredDevice = 10,

    /// <summary>[S-11966] A mail message under the pointer, by its account and the provider's id.</summary>
    HoveredMessage = 11,

    /// <summary>[S-24540] A place under the pointer: a weather or air card's, by its rounded coordinates.</summary>
    HoveredPlace = 12,

    /// <summary>[S-24541] A task under the pointer, by its list and id.</summary>
    HoveredTask = 13,
}

/// <summary>[S-3302] How long a shared value lives.</summary>
public enum LinkLifetime
{
    /// <summary>
    /// Ephemeral: belongs to the member that set it, and goes when that member clears it or leaves
    /// (its widget detaches, which a view switch does). Never kept, never persisted.
    /// </summary>
    Hover = 0,

    /// <summary>
    /// Kept until a member changes or clears it, for as long as the app runs: a view switched away
    /// from and back to still has it. Never persisted: a restart starts with nothing selected.
    /// </summary>
    Sticky = 1,
}

/// <summary>[S-3301] A topic without its value type, for the board's bookkeeping.</summary>
public abstract class LinkTopic
{
    private protected LinkTopic(LinkTopicId id, LinkLifetime lifetime, LinkTopicId? picks)
    {
        Id = id;
        Lifetime = lifetime;
        Picks = picks;
    }

    public LinkTopicId Id { get; }

    public LinkLifetime Lifetime { get; }

    /// <summary>The hover topic whose thing this one picks (<see cref="LinkTopics.SelectedDate"/>: a day), or null.</summary>
    public LinkTopicId? Picks { get; }

    public override string ToString() => Id.ToString();
}

/// <summary>
/// [S-3301] A topic and the type of value it carries. The value is a record, so "the same value"
/// is value equality and setting it again is no change.
/// </summary>
public sealed class LinkTopic<T> : LinkTopic
    where T : class, IEquatable<T>
{
    internal LinkTopic(LinkTopicId id, LinkLifetime lifetime, LinkTopicId? picks = null)
        : base(id, lifetime, picks)
    {
    }
}

/// <summary>[S-3623] One calendar event: its account, its calendar (null for the default one) and the provider's id.</summary>
public sealed record EventLink(string Account, string? Calendar, string Event);

/// <summary>[S-3310] An app, by its screen-time key (the lower-case executable stem, or "Other").</summary>
public sealed record AppLink(string App);

/// <summary>[S-3311] [S-11920] One calendar day.</summary>
public sealed record DateLink(DateOnly Date);

/// <summary>
/// [S-11910] A moment on a history chart and what the chart is of (<see cref="Subject"/>: a series key, a
/// symbol, a pair), so the reading of the same subject can show its value then.
/// </summary>
public sealed record InstantLink(DateTimeOffset At, string Subject);

/// <summary>[S-11940] A person, by <see cref="LinkKeys.Person"/>: the address lower-cased, else the name folded.</summary>
public sealed record PersonLink(string Person);

/// <summary>[S-11945] A file or folder, by <see cref="LinkKeys.File"/>: its full path, case-folded.</summary>
public sealed record FileLink(string Path);

/// <summary>[S-11950] A drive, by <see cref="LinkKeys.Drive"/>: its root ("C:").</summary>
public sealed record DriveLink(string Root);

/// <summary>[S-11955] A Bluetooth device, by <see cref="LinkKeys.Device"/>: its address, upper-case without separators.</summary>
public sealed record DeviceLink(string Address);

/// <summary>
/// [S-11966] One mail message, by <see cref="LinkKeys.Message"/>: its account and the provider's id (the same raw id
/// in two mailboxes is two messages), never its sender.
/// </summary>
public sealed record MessageLink(string Account, string Message);

/// <summary>[S-24540] A place, by <see cref="LinkKeys.Place"/>: its coordinates to a hundredth of a degree.</summary>
public sealed record PlaceLink(string Spot);

/// <summary>[S-24541] One task: the account or the list on this PC that holds it, and its id there.</summary>
public sealed record TaskLink(string List, string Task);

/// <summary>[S-3311] A run of days, both ends included. Built in order whichever way round the ends are given.</summary>
public sealed record RangeLink
{
    public RangeLink(DateOnly first, DateOnly last)
    {
        First = first <= last ? first : last;
        Last = first <= last ? last : first;
    }

    public DateOnly First { get; }

    public DateOnly Last { get; }

    public bool Contains(DateOnly day) => day >= First && day <= Last;
}

/// <summary>[S-3301] Every topic there is. Add one here, with its enum member, and nowhere else.</summary>
public static class LinkTopics
{
    public static readonly LinkTopic<AppLink> HoveredApp = new(LinkTopicId.HoveredApp, LinkLifetime.Hover);

    public static readonly LinkTopic<AppLink> SelectedApp = new(LinkTopicId.SelectedApp, LinkLifetime.Sticky, LinkTopicId.HoveredApp);

    public static readonly LinkTopic<DateLink> SelectedDate = new(LinkTopicId.SelectedDate, LinkLifetime.Sticky, LinkTopicId.HoveredDate);

    public static readonly LinkTopic<RangeLink> VisibleRange = new(LinkTopicId.VisibleRange, LinkLifetime.Sticky);

    public static readonly LinkTopic<EventLink> HoveredEvent = new(LinkTopicId.HoveredEvent, LinkLifetime.Hover);

    public static readonly LinkTopic<InstantLink> HoveredInstant = new(LinkTopicId.HoveredInstant, LinkLifetime.Hover);

    public static readonly LinkTopic<DateLink> HoveredDate = new(LinkTopicId.HoveredDate, LinkLifetime.Hover);

    public static readonly LinkTopic<PersonLink> HoveredPerson = new(LinkTopicId.HoveredPerson, LinkLifetime.Hover);

    public static readonly LinkTopic<FileLink> HoveredFile = new(LinkTopicId.HoveredFile, LinkLifetime.Hover);

    public static readonly LinkTopic<DriveLink> HoveredDrive = new(LinkTopicId.HoveredDrive, LinkLifetime.Hover);

    public static readonly LinkTopic<DeviceLink> HoveredDevice = new(LinkTopicId.HoveredDevice, LinkLifetime.Hover);

    public static readonly LinkTopic<MessageLink> HoveredMessage = new(LinkTopicId.HoveredMessage, LinkLifetime.Hover);

    public static readonly LinkTopic<PlaceLink> HoveredPlace = new(LinkTopicId.HoveredPlace, LinkLifetime.Hover);

    public static readonly LinkTopic<TaskLink> HoveredTask = new(LinkTopicId.HoveredTask, LinkLifetime.Hover);

    /// <summary>Every topic, in its id's order.</summary>
    public static IReadOnlyList<LinkTopic> All { get; } =
        [HoveredApp, SelectedApp, SelectedDate, VisibleRange, HoveredEvent, HoveredInstant, HoveredDate, HoveredPerson, HoveredFile, HoveredDrive, HoveredDevice, HoveredMessage, HoveredPlace, HoveredTask];
}
