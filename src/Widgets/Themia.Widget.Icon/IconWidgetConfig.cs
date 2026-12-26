using Themia.App.Shell;
using Themia.Core.Model;

namespace Themia.Widget.Icon;

/// <summary>[S-15011] What one Icon widget remembers: the glyph picked (a Segoe Fluent glyph from the icon picker), or none, and its name, or none.</summary>
public sealed class IconWidgetConfig : WidgetConfig, ILightsAlone
{
    /// <summary>[S-15011] The glyph picked, one character of the icon font; empty: the default, the star.</summary>
    public string Glyph { get; set; } = string.Empty;

    /// <summary>[S-15013] The name under the icon, one line; empty: none.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>[S-15011] A stored glyph that is not one character of the icon font (a hand-edited file) is cleared, loudly.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();
        if (Glyph.Length > 0 && !Glyphs.IsIcon(Glyph))
        {
            Glyph = string.Empty;
            repairs.Add("IconWidgetConfig had a glyph that is not one icon; it shows the default");
        }

        if (IconChoice.Named(Name) is var name && name != Name)
        {
            Name = name;
            repairs.Add("IconWidgetConfig had a name that is not one short line; it is made one");
        }

        return repairs;
    }

    public override WidgetConfig Clone() => new IconWidgetConfig { Glyph = Glyph, Name = Name };
}

/// <summary>[S-15011] [S-15013] Which glyph an Icon widget draws and the name it keeps, pure.</summary>
public static class IconChoice
{
    /// <summary>The longest name kept.</summary>
    public const int MostName = 80;

    /// <summary>[S-15013] A typed name as kept: one trimmed line of at most <see cref="MostName"/> characters.</summary>
    public static string Named(string? typed)
    {
        var line = string.Join(' ', (typed ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length <= MostName ? line : line[..MostName].TrimEnd();
    }

    /// <summary>[S-15011] What the widget draws for its pick: the glyph picked, or <paramref name="fallback"/> (the star) with none.</summary>
    public static string Drawn(string? glyph, string fallback) => Glyphs.IsIcon(glyph) ? glyph! : fallback;
}
