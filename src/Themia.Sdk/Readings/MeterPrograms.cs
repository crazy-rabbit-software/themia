using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;

namespace Themia.Sdk.Readings;

/// <summary>[S-20964] The programs that use a thing most, as rows. Pure.</summary>
public static class MeterPrograms
{
    /// <summary>The most a card lists.</summary>
    public const int Most = 8;

    /// <summary>
    /// Each program once with all its processes, the heaviest first. <paramref name="samples"/> null: not read yet, which they are only while
    /// a row stands; the rows' places are then held empty, so the card does not lay itself again. <paramref name="app"/>: a program's
    /// executable and what it calls itself, each null where not known.
    /// </summary>
    public static IReadOnlyList<MeterRow> Rows(Locale locale, IReadOnlyList<ProcessSample>? samples, ProcessSort by, Func<ProcessSample, (string? Path, string? Name)>? app = null)
        => samples is null
            ? [.. Enumerable.Repeat(new MeterRow(new FactRow(string.Empty)), Most)]
            : [.. ProcessTable.Rank(samples, by, group: true).Take(Most).Select(s =>
            {
                var (path, own) = app?.Invoke(s) ?? default;
                var (name, brief) = Names(locale, s.Name, own, s.Count);
                return MeterRow.Program(name, by == ProcessSort.Memory ? Formatting.Bytes(locale, s.Memory) : Formatting.Percent(locale, s.Cpu), path ?? string.Empty, brief);
            })];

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
