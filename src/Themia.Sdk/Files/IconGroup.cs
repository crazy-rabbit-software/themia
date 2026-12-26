namespace Themia.Core.Desktop;

/// <summary>[S-23460] What an icon of Add icon is of, in the order the groups stand: this PC's own things first, its networks, which can be many, last.</summary>
public enum IconGroup
{
    /// <summary>[S-13700] An item of the desktop the view does not place: the Not on tab's one group, under no heading.</summary>
    Desktop = 0,

    /// <summary>An icon the user points at a file, an app, a folder or a website.</summary>
    Own = 1,

    Drives = 2,

    Devices = 3,

    /// <summary>[S-24065] The readings of this PC.</summary>
    System = 4,

    /// <summary>[S-24069] Windows' quick settings.</summary>
    QuickSettings = 5,

    /// <summary>[S-24071] Shut down, sleep, lock and the others.</summary>
    Power = 6,

    /// <summary>[S-24074] The weather at a place.</summary>
    Weather = 7,

    /// <summary>[S-24075] Stocks, coins and exchange rates.</summary>
    Markets = 8,

    /// <summary>[S-24079] Today's calendar and the unread emails.</summary>
    CalendarMail = 9,

    /// <summary>[S-24084] What is playing.</summary>
    Music = 10,

    Wifi = 11,

    Adapters = 12,
}
