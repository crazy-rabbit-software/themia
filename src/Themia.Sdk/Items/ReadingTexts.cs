using Themia.Core.Localization;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-18900] [S-18901] A reading's two item texts (WR-77, owner 2026-12-11: "generally speaking apply the pattern: Disk (C:/) /
/// Metric1 12B/s - Metric2 15B/s - etc..."): its title the kind's name with the one thing it reads in brackets where it is
/// about one chosen thing among several ("Disk (C:)", the language orders them, <see cref="Str.Shell_Items_TitleOf"/>), its
/// subtitle its live values joined by the family's separator (<see cref="Separator"/>, as every item's subtitle joins its
/// parts), never a static name. Pure.
/// </summary>
public static class ReadingTexts
{
    /// <summary>The family's separator between the parts of an item's subtitle ("3.41 GHz · 52 °C").</summary>
    public const string Separator = " · ";

    /// <summary>
    /// [S-18900] <paramref name="name"/> with <paramref name="thing"/> after it in brackets ("Disk (C:)"); the name alone where
    /// there is no one thing (a blank <paramref name="thing"/>: the processor, the memory, every drive together).
    /// </summary>
    public static string Title(Locale locale, string name, string? thing)
    {
        ArgumentNullException.ThrowIfNull(name);
        return string.IsNullOrWhiteSpace(thing) ? name : Strings.Format(locale, Str.Shell_Items_TitleOf, ("name", name), ("thing", thing.Trim()));
    }

    /// <summary>[S-18900] <see cref="Title(Locale, string, string?)"/> in the language in force.</summary>
    public static string Title(string name, string? thing) => Title(Strings.Current, name, thing);

    /// <summary>
    /// [S-18901] The values that are read joined by <see cref="Separator"/>, in their order; one not read (null or blank) is left
    /// off and takes no separator; none read is empty.
    /// </summary>
    public static string Values(params IEnumerable<string?> parts)
        => string.Join(Separator, (parts ?? []).Where(part => !string.IsNullOrWhiteSpace(part)));
}
