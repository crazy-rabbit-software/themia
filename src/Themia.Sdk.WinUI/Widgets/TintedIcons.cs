using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-25017] The file icons in a tone (<see cref="IconTint"/>). What tells of an icon's own colours is kept beside it: a picture
/// of contents (a photo's thumbnail) is never tinted, nor is the mark drawn over an icon. A tinted copy is shared by every
/// slot that shows the icon in that tone and lives while one does: nothing tinted is held for later. UI thread.
/// </summary>
public static class TintedIcons
{
    private const string Scope = "icon";

    private sealed class Nature
    {
        public bool KeepsColours { get; set; }

        public byte[]? Mark { get; set; }

        public Dictionary<IconTint, WeakReference<WriteableBitmap>> Copies { get; } = [];
    }

    private static readonly ConditionalWeakTable<ImageSource, Nature> Natures = [];

    /// <summary><paramref name="picture"/> shows what is in a file, or was drawn in its tone already: it keeps its colours.</summary>
    public static void KeepColours(ImageSource picture) => Natures.GetOrCreateValue(picture).KeepsColours = true;

    /// <summary>The pixels of <paramref name="icon"/> that are a mark over it, one byte each (<see cref="IconTint.MarkOf"/>).</summary>
    public static void HasMark(ImageSource icon, byte[] mark) => Natures.GetOrCreateValue(icon).Mark = mark;

    /// <summary><paramref name="icon"/> in <paramref name="tint"/>, or itself: with none, or where it keeps its colours or is no bitmap of the host's.</summary>
    public static ImageSource Of(ImageSource icon, IconTint? tint)
    {
        if (tint is not { } tone || icon is not WriteableBitmap { PixelWidth: > 0, PixelHeight: > 0 } bitmap)
        {
            return icon;
        }

        var nature = Natures.GetOrCreateValue(icon);
        if (nature.KeepsColours)
        {
            return icon;
        }

        if (nature.Copies.TryGetValue(tone, out var held) && held.TryGetTarget(out var copy))
        {
            return copy;
        }

        try
        {
            var pixels = tone.Apply(bitmap.PixelBuffer.ToArray(), nature.Mark);
            copy = new WriteableBitmap(bitmap.PixelWidth, bitmap.PixelHeight);
            pixels.CopyTo(copy.PixelBuffer);
            copy.Invalidate();
        }
        catch (Exception ex)
        {
            // An icon is decoration: one that will not be tinted is drawn as it is.
            Log.Warn(Scope, $"an icon could not be tinted ({ex.GetType().Name}); it is drawn in its own colours");
            return icon;
        }

        foreach (var gone in nature.Copies.Where(c => !c.Value.TryGetTarget(out _)).Select(c => c.Key).ToList())
        {
            nature.Copies.Remove(gone);
        }

        nature.Copies[tone] = new WeakReference<WriteableBitmap>(copy);
        return copy;
    }
}
