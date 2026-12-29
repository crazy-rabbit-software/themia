using Themia.Core.Localization;

namespace Themia.Core.Settings;

/// <summary>
/// [S-1072] The addresses About shows, the same ones the Store listing gives: Lometics' privacy
/// policy and Themia's support mailbox.
/// </summary>
public static class AboutLinks
{
    /// <summary>The support mailbox, as About shows it.</summary>
    public const string SupportAddress = "support@lometics.com";

    /// <summary>A mail to <see cref="SupportAddress"/>.</summary>
    public static Uri Support { get; } = new("mailto:" + SupportAddress);

    /// <summary>[S-24709] Themia's rating dialog in the Microsoft Store app.</summary>
    public static Uri Rate { get; } = new("ms-windows-store://review/?ProductId=9NHLPKKJPCV4");

    /// <summary>[S-24768] What is new in every version, on Themia's website.</summary>
    public static Uri Changelog { get; } = new("https://themia.app/changelog/");

    /// <summary>[S-24776] The Microsoft Store app, where the account that buys is signed in.</summary>
    public static Uri Store { get; } = new("ms-windows-store://home");

    /// <summary>The privacy policy in German for a German interface, else in English: the two languages it is written in.</summary>
    public static Uri Privacy(Locale locale)
        => new(locale == Locale.De ? "https://lometics.com/de/legal/privacy/" : "https://lometics.com/en/legal/privacy/");
}
