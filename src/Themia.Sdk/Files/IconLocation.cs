using System.Globalization;

namespace Themia.Sdk;

/// <summary>
/// [S-24771] Where Windows says an icon is (a <c>DefaultIcon</c> value): a file and the icon in it, <c>%SystemRoot%\System32\imageres.dll,-55</c>.
/// A negative number is a resource id, any other a position; none is the first.
/// </summary>
public readonly record struct IconLocation(string File, int Index)
{
    /// <summary>The location <paramref name="value"/> names; null for one that names no file. Variables stay as they are.</summary>
    public static IconLocation? Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim();
        var index = 0;
        var comma = text.LastIndexOf(',');
        if (comma >= 0 && int.TryParse(text.AsSpan(comma + 1), NumberStyles.AllowLeadingSign | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture, out var number))
        {
            index = number;
            text = text[..comma];
        }

        text = text.Trim().Trim('"').Trim();
        return text.Length == 0 ? null : new IconLocation(text, index);
    }
}
