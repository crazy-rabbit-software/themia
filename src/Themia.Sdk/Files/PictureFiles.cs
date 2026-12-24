using Themia.Core.Widgets;

namespace Themia.Sdk;

/// <summary>[S-9503] The picture files a user may choose as a desktop icon's own icon. The path is untrusted: checked as it is chosen, on load and before it is read.</summary>
public static class PictureFiles
{
    /// <summary>
    /// The picture files a cell draws as a picture: the bitmaps XAML decodes, <c>.ico</c> (through the
    /// shell, which picks the icon's best size) and <c>.svg</c>. Anything else is refused, never guessed at.
    /// </summary>
    public static IReadOnlyList<string> PictureExtensions { get; } = [".png", ".jpg", ".jpeg", ".bmp", ".gif", ".ico", ".svg"];

    /// <summary>A picture past this is not read: an icon is drawn at 96 pixels at most.</summary>
    public const long MaxPictureBytes = 16L * 1024 * 1024;

    /// <summary>Whether <paramref name="path"/> may be a shortcut's picture: a local, probe-able file of a picture type.</summary>
    public static bool IsPicture(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        var target = LaunchTargets.Classify(path);
        if (target.Kind != LaunchKind.LocalPath || !LaunchTargets.MayProbe(target))
        {
            return false;
        }

        var extension = Path.GetExtension(target.Value);
        return PictureExtensions.Any(allowed => string.Equals(allowed, extension, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Whether the picture is drawn through the shell's icon (an <c>.ico</c>) rather than decoded as a picture.</summary>
    public static bool IsIconFile(string path) => string.Equals(Path.GetExtension(path), ".ico", StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether the picture is a vector drawing (<c>.svg</c>).</summary>
    public static bool IsSvg(string path) => string.Equals(Path.GetExtension(path), ".svg", StringComparison.OrdinalIgnoreCase);
}
