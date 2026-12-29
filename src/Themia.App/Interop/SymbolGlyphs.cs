using Themia.Core.Diagnostics;

namespace Themia.App.Interop;

/// <summary>
/// [S-24781] Which icons this PC's icon fonts have. The icon picker offers Segoe Fluent Icons' whole set, of which Windows 10's Segoe MDL2
/// Assets lacks more than a hundred: each would be an empty box. Asked of the fonts XAML draws icons in, once a process.
/// </summary>
internal static unsafe class SymbolGlyphs
{
    private const string Scope = "symbol-glyphs";
    private const uint DefaultCharset = 1;
    private const uint MarkMissing = 1;
    private const ushort Missing = 0xFFFF;
    private const uint Failed = 0xFFFFFFFF;
    private const int Range = 0xF8FF - 0xE000 + 1;

    /// <summary>XAML's symbol fonts (<c>SymbolThemeFontFamily</c>), the first first.</summary>
    private static readonly string[] Faces = ["Segoe Fluent Icons", "Segoe MDL2 Assets"];

    private static readonly Lazy<bool[]?> Known = new(Read);

    /// <summary>Whether an icon font of this PC draws <paramref name="code"/>; true when the fonts could not be asked, or it is outside the plane they fill.</summary>
    public static bool Has(int code) => Known.Value is not { } known || code is < 0xE000 or > 0xF8FF || known[code - 0xE000];

    private static bool[]? Read()
    {
        try
        {
            using var dc = Gdi.MemoryDc.Create(0, Scope, "icon fonts' device context");
            if (dc is null)
            {
                return null;
            }

            var known = new bool[Range];
            var asked = false;
            foreach (var face in Faces)
            {
                asked |= Add(dc.DangerousGetHandle(), face, known);
            }

            if (!asked)
            {
                Log.Warn(Scope, "no icon font could be asked for its glyphs; the icon picker offers every icon");
                return null;
            }

            return known;
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "the icon fonts could not be asked for their glyphs; the icon picker offers every icon", ex);
            return null;
        }
    }

    /// <summary>Mark what <paramref name="face"/> has; false when it is not installed (GDI gives another font for it) or does not answer.</summary>
    private static bool Add(nint dc, string face, bool[] known)
    {
        using var font = Gdi.GdiObject.Own(Gdi.CreateFont(-16, 0, 0, 0, 400, 0, 0, 0, DefaultCharset, 0, 0, 0, 0, face), Scope, "icon font");
        if (font is null)
        {
            return false;
        }

        using var selected = new Gdi.Selected(dc, font.DangerousGetHandle());
        const int FaceSize = 32;
        var name = stackalloc char[FaceSize];
        var length = Gdi.GetTextFace(dc, FaceSize, name);
        if (!selected.In || length <= 0 || !new string(name).Equals(face, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var text = new char[Range];
        var indices = new ushort[Range];
        for (var i = 0; i < Range; i++)
        {
            text[i] = (char)(0xE000 + i);
        }

        fixed (char* chars = text)
        fixed (ushort* found = indices)
        {
            if (Gdi.GetGlyphIndices(dc, chars, Range, found, MarkMissing) == Failed)
            {
                return false;
            }
        }

        for (var i = 0; i < Range; i++)
        {
            known[i] |= indices[i] != Missing;
        }

        return true;
    }
}
