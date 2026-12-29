namespace Themia.Core.Shell;

/// <summary>
/// [S-24781] The fonts Windows itself brings. Windows 11 has Segoe UI Variable and Segoe Fluent Icons; Windows 10 has neither: XAML draws its
/// text in Segoe UI there and its icons in Segoe MDL2 Assets, which lacks some of the newer glyphs.
/// </summary>
public static class WindowsFonts
{
    /// <summary>Whether this Windows is 11 or later, whose fonts the design is drawn in.</summary>
    public static bool Eleven { get; } = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000);

    /// <summary>The face of a text that names none, where one face has to be named.</summary>
    public static string Text => Eleven ? "Segoe UI Variable Text" : Segoe;

    /// <summary>Windows 10's own text font, the one XAML draws in where Segoe UI Variable is missing.</summary>
    public const string Segoe = "Segoe UI";

    /// <summary>The icon to draw: <paramref name="fluent"/>, or on Windows 10, whose icon font lacks it, <paramref name="older"/>.</summary>
    public static int Icon(int fluent, int older) => Eleven ? fluent : older;
}
