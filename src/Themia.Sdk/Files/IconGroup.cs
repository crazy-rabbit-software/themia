namespace Themia.Core.Desktop;

/// <summary>[S-23460] What an icon of Add icon is of, in the order the groups stand: this PC's own things first, its networks, which can be many, last.</summary>
public enum IconGroup
{
    /// <summary>An icon the user points at a file, an app, a folder or a website.</summary>
    Own = 0,

    Drives = 1,

    Devices = 2,

    /// <summary>[S-24065] The readings of this PC.</summary>
    System = 3,

    /// <summary>[S-24069] Windows' quick settings.</summary>
    QuickSettings = 4,

    /// <summary>[S-24071] Shut down, sleep, lock and the others.</summary>
    Power = 5,

    /// <summary>[S-24074] The weather at a place.</summary>
    Weather = 6,

    /// <summary>[S-24075] Stocks, coins and exchange rates.</summary>
    Markets = 7,

    /// <summary>[S-24079] Today's calendar and the unread emails.</summary>
    CalendarMail = 8,

    /// <summary>[S-24084] What is playing.</summary>
    Music = 9,

    Wifi = 10,

    Adapters = 11,
}
