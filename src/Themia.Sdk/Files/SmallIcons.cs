using Themia.Core.Files;
using Themia.Core.Model;
using Themia.Sdk.Devices;

namespace Themia.Sdk;

/// <summary>[S-21778] Where an own icon's small icon comes from while no card draws the icon, best first.</summary>
public enum SmallIconSource
{
    /// <summary>The user's picture, while it reads.</summary>
    Picture = 0,

    /// <summary>The user's emoji.</summary>
    Emoji = 1,

    /// <summary>The glyph of the drive, the device or the network, by what is remembered of it ([S-21777]).</summary>
    Thing = 2,

    /// <summary>The shell's icon of its target, where that is on this PC.</summary>
    Target = 3,

    /// <summary>None: an app layout, whose icon is its panes'.</summary>
    None = 4,
}

/// <summary>[S-21778] An own icon as its fence draws it small, from its config alone: a fence rolled up since the start has drawn none of its icons.</summary>
public static class SmallIcons
{
    public static SmallIconSource Choose(IDesktopItemConfig own, bool pictureReadable)
    {
        ArgumentNullException.ThrowIfNull(own);
        return own.IconPicture is not null && pictureReadable ? SmallIconSource.Picture
            : own.IconEmoji is not null ? SmallIconSource.Emoji
            : own.Thing is not null ? SmallIconSource.Thing
            : own.Layout is not null ? SmallIconSource.None
            : SmallIconSource.Target;
    }

    /// <summary>What an own icon is drawn from: another is another icon.</summary>
    public static string Look(IDesktopItemConfig own)
    {
        ArgumentNullException.ThrowIfNull(own);
        return string.Join('|', own.IconPicture, own.IconEmoji, own.Target, own.Thing is { } thing ? DeskThings.Remembered(thing).Key : null);
    }

    /// <summary>The own icon under <paramref name="key"/> as an item: its name as drawn, its emoji, and what its icon is drawn from. <paramref name="own"/> null: what the key says.</summary>
    public static DesktopItem Item(string key, IDesktopItemConfig? own, KeptIcons kept)
    {
        ArgumentNullException.ThrowIfNull(kept);
        return own is null ? new DesktopItem(key, DesktopItemKeys.FallbackName(key), DesktopItemKind.File)
            : new DesktopItem(key, own.OwnName, DesktopItemKind.File) { Emoji = own.IconEmoji, Glyph = own.Thing is { } thing ? DeskThings.Remembered(thing).Glyph : null, Look = $"{Look(own)}|{kept.Stamp(key, own)}", Facts = new FenceFacts(FenceFacts.None, FenceFacts.None, FenceFacts.None, own.Target) };
    }
}

/// <summary>[S-21778] The own icons as their cards last drew them, each for as long as it is drawn from the same.</summary>
public sealed class KeptIcons
{
    private readonly Dictionary<string, (string Look, GhostIcon Picture, int Stamp)> _kept = new(DesktopItemKeys.Comparer);

    private int _stamps;

    /// <summary>Keep <paramref name="picture"/>; false where it is the one kept already.</summary>
    public bool Keep(string key, IDesktopItemConfig own, GhostIcon picture)
    {
        var look = SmallIcons.Look(own);
        if (!picture.Drawable || (_kept.TryGetValue(key, out var kept) && string.Equals(kept.Look, look, StringComparison.Ordinal)
            && (kept.Picture.Width, kept.Picture.Height, kept.Picture.KeepsColours) == (picture.Width, picture.Height, picture.KeepsColours) && kept.Picture.Bgra.AsSpan().SequenceEqual(picture.Bgra)))
        {
            return false;
        }

        _kept[key] = (look, picture, ++_stamps);
        return true;
    }

    /// <summary>The picture kept of the icon as it is now, or null.</summary>
    public GhostIcon? Of(string key, IDesktopItemConfig own) => Find(key, own)?.Picture;

    /// <summary>Which picture that is: 0 for none, another number for another picture.</summary>
    public int Stamp(string key, IDesktopItemConfig own) => Find(key, own)?.Stamp ?? 0;

    private (string Look, GhostIcon Picture, int Stamp)? Find(string key, IDesktopItemConfig own)
        => _kept.TryGetValue(key, out var kept) && string.Equals(kept.Look, SmallIcons.Look(own), StringComparison.Ordinal) ? kept : null;
}
