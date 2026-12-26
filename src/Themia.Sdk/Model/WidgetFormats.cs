namespace Themia.Core.Model;

/// <summary>[S-24370] The regional formats (<see cref="RegionPreferences"/>) a widget can write on its card.</summary>
[Flags]
public enum WidgetFormats
{
    None = 0,

    /// <summary>A time of the day, on the 12- or 24-hour clock.</summary>
    Clock = 1,

    /// <summary>Days in the order of a week, or what is counted by the week.</summary>
    WeekStart = 2,

    /// <summary>A temperature outdoors.</summary>
    Temperature = 4,
}

/// <summary>
/// [S-24370] A widget that writes one of the formats every widget shares says so on its config, and its page then has the
/// format's line (<c>FormatLines</c>). A config without it writes none. Implemented explicitly: it is nothing a config stores.
/// </summary>
public interface IShowsFormats
{
    /// <summary>The formats the card writes as it is set now (an analog clock has no hours to count).</summary>
    WidgetFormats Formats { get; }
}
