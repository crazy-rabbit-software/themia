namespace Themia.Core.Settings;

/// <summary>
/// [S-22968] The well-known services behind a protocol, so people see which server's card is theirs (owner, 2026-12-25: "there should
/// be shown the most famous mail server logos on the right side so that people know where to setup what. same for caldav and carddav").
/// Only services that take a password there: Microsoft's and Google's calendars do not. Each mark is the icon the service publishes for
/// itself, unchanged, a file beside <c>Themia.exe</c>: the page tells no service that it is looked at.
/// </summary>
public static class ServiceMarks
{
    public static IReadOnlyList<MenuPicture> Mail { get; } = [MenuPicture.Gmail, MenuPicture.ICloud, MenuPicture.Yahoo, MenuPicture.Gmx, MenuPicture.Fastmail];

    /// <summary>CalDAV's and CardDAV's: the same services keep both.</summary>
    public static IReadOnlyList<MenuPicture> Dav { get; } = [MenuPicture.ICloud, MenuPicture.Nextcloud, MenuPicture.Fastmail, MenuPicture.Synology];

    /// <summary>A service's file under <c>Assets/services</c> and its name; null for a picture that is no such mark.</summary>
    public static (string File, string Name)? Of(MenuPicture picture) => picture switch
    {
        MenuPicture.Gmail => ("gmail.png", "Gmail"),
        MenuPicture.ICloud => ("icloud.png", "iCloud"),
        MenuPicture.Yahoo => ("yahoo.png", "Yahoo Mail"),
        MenuPicture.Gmx => ("gmx.png", "GMX"),
        MenuPicture.Fastmail => ("fastmail.png", "Fastmail"),
        MenuPicture.Nextcloud => ("nextcloud.png", "Nextcloud"),
        MenuPicture.Synology => ("synology.png", "Synology"),
        _ => null,
    };
}
