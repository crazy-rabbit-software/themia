using Themia.Core.Localization;

namespace Themia.Sdk.Readings;

/// <summary>[S-20964] What a program is called on a card. Pure.</summary>
public static class MeterPrograms
{
    /// <summary>
    /// What a program is called: what it calls itself, its image name where it says nothing or only that it is a part of Windows; for the
    /// few of Windows' own everybody has, a name that says what they do. With a short one only where that is a name of its own: else it is cut.
    /// </summary>
    public static (string Name, string? Short) Names(Locale locale, string image, string? own, int count)
    {
        ArgumentNullException.ThrowIfNull(image);
        string Say(Str key) => Strings.Get(locale, key);
        string Counted(Str key) => Strings.Format(locale, key, ("count", LocaleFormat.Integer(locale, count)));
        var plain = image.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? image[..^4] : image;
        var self = string.IsNullOrWhiteSpace(own) || (own.StartsWith("Microsoft", StringComparison.Ordinal) && own.EndsWith("Operating System", StringComparison.Ordinal)) ? plain : own;
        return plain.ToUpperInvariant() switch
        {
            "DWM" => (Say(Str.Readings_AppDwm), Say(Str.Readings_AppDwmShort)),
            "MEMORY COMPRESSION" => (Say(Str.Readings_AppCompression), Say(Str.Readings_AppCompressionShort)),
            "SVCHOST" => (Counted(Str.Readings_AppServices), Counted(Str.Readings_AppServicesShort)),
            "SEARCHHOST" => (Say(Str.Readings_AppSearch), null),
            "EXPLORER" => (self, Say(Str.Readings_AppExplorerShort)),
            _ => (self, null),
        };
    }
}
